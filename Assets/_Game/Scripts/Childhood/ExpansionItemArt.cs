using System;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal static partial class ExpansionItemArt
    {
        private const int ItemCount = 13;
        private static readonly string[] Ids = {
            "sound_collapse", "screaming_mirror", "broken_frequency", "nervous_system", "dead_channel",
            "inner_demons", "pressure_point", "damaged_eardrum", "aftershock", "uncontrolled_anger",
            "dead_pixels", "memory_loss", "deep_breath"
        };
        private static readonly Color32[] Accent = {
            new(83, 171, 183, 255), new(141, 196, 209, 255), new(215, 164, 79, 255),
            new(230, 169, 79, 255), new(101, 173, 165, 255), new(164, 131, 173, 255),
            new(203, 158, 109, 255), new(189, 113, 132, 255), new(215, 166, 98, 255),
            new(216, 92, 54, 255), new(115, 182, 198, 255), new(223, 204, 160, 255), new(114, 175, 161, 255)
        };
        private static readonly Mesh[] Meshes = new Mesh[Ids.Length];
        private static readonly Sprite[] Icons = new Sprite[Ids.Length];
        private static Material prop;
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");

        internal static bool IsExpansion(string id) => Index(id) >= 0;
        internal static int Index(string id) => Array.IndexOf(Ids, id);

        internal static Transform Model(string id, Transform parent)
        {
            int index = Index(id);
            if (index < 0)
                return null;
            if (id == "deep_breath" && BellowsModel() is GameObject bellows)
                return UnityEngine.Object.Instantiate(bellows, parent, false).transform;
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            // Render-only approved replacements. ItemMesh and Icon deliberately
            // keep their original sculpture data and cached atlas portraits.
            if (id is "uncontrolled_anger" or "inner_demons" or "screaming_mirror" or "sound_collapse" or "broken_frequency" or "nervous_system" or "dead_channel" or "pressure_point" or "damaged_eardrum" or "aftershock" or "dead_pixels" or "memory_loss")
            {
                var approved = Resources.Load<GameObject>("ExpansionItemModels/" + id);
                if (approved != null && approved.TryGetComponent(out MeshFilter approvedMesh) &&
                    approvedMesh.sharedMesh != null && approved.TryGetComponent<MeshRenderer>(out _))
                {
                    var item = UnityEngine.Object.Instantiate(approved, parent, false);
                    item.name = "Item art · " + id;
                    return item.transform;
                }
            }
#endif
            var instance = new GameObject("Item art · " + id);
            instance.transform.SetParent(parent, false);
            instance.AddComponent<MeshFilter>().sharedMesh = ItemMesh(index);
            var view = instance.AddComponent<MeshRenderer>();
            if (prop == null)
            {
                Shader shader = Resources.Load<Shader>("ExpansionItemProp");
                if (shader == null)
                    shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (shader != null)
                    prop = new Material(shader) { name = "Expansion item · painted facets", hideFlags = HideFlags.DontSave };
            }
            if (prop != null)
            {
                view.sharedMaterial = prop;
                if (prop.HasProperty(ColorId))
                {
                    var color = new MaterialPropertyBlock();
                    color.SetColor(ColorId, Accent[index]);
                    view.SetPropertyBlock(color);
                }
            }
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            return instance.transform;
        }

        internal static Sprite Icon(string id)
        {
            int index = Index(id);
            if (index < 0)
                return null;
            if (Icons[index] != null)
                return Icons[index];
            Texture2D texture = PaintIcon(ItemMesh(index));
            texture.name = "Item icon · " + id;
            var icon = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), Vector2.one * .5f,
                texture.width, 0u, SpriteMeshType.FullRect);
            icon.name = texture.name;
            icon.hideFlags = HideFlags.DontSave;
            return Icons[index] = icon;
        }

        private static GameObject BellowsModel() => Resources.Load<GameObject>("PsycheRooms/DeepBreath");

        private static Mesh ItemMesh(int index)
        {
            if (Meshes[index] != null)
                return Meshes[index];
            if (Ids[index] == "deep_breath" && BellowsModel()?.GetComponentInChildren<MeshFilter>() is MeshFilter filter &&
                filter.sharedMesh != null && filter.sharedMesh.isReadable)
                return Meshes[index] = filter.sharedMesh;
            return Meshes[index] = Sculpt(index).Build("Collectible · " + Ids[index]);
        }

        // Orthographic portrait of the identical mesh used by the pickup. Software rasterization
        // avoids a UI camera, RenderTexture allocation, and project/import dependencies.
        private static Texture2D PaintIcon(Mesh model)
        {
            const int size = 72, ss = 2, resolution = size * ss;
            var vertices = model.vertices;
            var normals = model.normals;
            var colors = model.colors32;
            var depth = new float[resolution * resolution];
            var texels = new Color32[depth.Length];
            var paper = new Color32[size * size];
            var projected = new Vector3[vertices.Length];
            Vector3 eye = new Vector3(.35f, .72f, .81f).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, eye).normalized;
            Vector3 up = Vector3.Cross(eye, right).normalized;
            Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < vertices.Length; i++)
            {
                var point = vertices[i];
                projected[i] = new Vector3(Vector3.Dot(point, right), Vector3.Dot(point, up), Vector3.Dot(point, eye));
                min = Vector2.Min(min, new Vector2(projected[i].x, projected[i].y));
                max = Vector2.Max(max, new Vector2(projected[i].x, projected[i].y));
            }
            Vector2 mid = (min + max) * .5f;
            float scale = resolution * .77f / Mathf.Max(.001f, Mathf.Max(max.x - min.x, max.y - min.y));
            for (int i = 0; i < projected.Length; i++)
            {
                Vector3 p = projected[i];
                projected[i] = new Vector3((p.x - mid.x) * scale + resolution * .5f,
                    (p.y - mid.y) * scale + resolution * .5f, p.z);
            }
            for (int d = 0; d < depth.Length; d++)
                depth[d] = float.NegativeInfinity;

            var key = new Vector3(-.39f, .84f, .39f).normalized;
            var tris = model.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                int i = tris[t];
                if (Vector3.Dot(normals[i], eye) <= 0f)
                    continue;
                var a = projected[i];
                var b = projected[tris[t + 1]];
                var c = projected[tris[t + 2]];
                float area = Edge(a, b, c.x, c.y);
                if (Mathf.Abs(area) < .001f)
                    continue;
                float light = .70f + .30f * Mathf.Max(0f, Vector3.Dot(normals[i], key));
                Color32 baseInk = colors[i];
                Color32 shade = new((byte)(baseInk.r * light), (byte)(baseInk.g * light), (byte)(baseInk.b * light), 255);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), 0, resolution - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))), 0, resolution - 1);
                int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), 0, resolution - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))), 0, resolution - 1);
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float u = Edge(b, c, x + .5f, y + .5f) / area;
                    float v = Edge(c, a, x + .5f, y + .5f) / area;
                    float w = 1f - u - v;
                    if (u < -.0001f || v < -.0001f || w < -.0001f)
                        continue;
                    float z = a.z * u + b.z * v + c.z * w;
                    int at = x + y * resolution;
                    if (z <= depth[at])
                        continue;
                    depth[at] = z;
                    texels[at] = shade;
                }
            }

            // Dark hand-cut silhouette around the portrait; no generic badge or solid backplate.
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int r = 0, g = 0, b = 0, sum = 0;
                for (int oy = 0; oy < ss; oy++)
                for (int ox = 0; ox < ss; ox++)
                {
                    int xs = x * ss + ox, ys = y * ss + oy;
                    var ink = texels[xs + ys * resolution];
                    if (ink.a == 0 && HasPortrait(texels, xs, ys, resolution))
                        ink = new Color32(27, 21, 29, 215);
                    r += ink.r * ink.a;
                    g += ink.g * ink.a;
                    b += ink.b * ink.a;
                    sum += ink.a;
                }
                if (sum > 0)
                    paper[x + y * size] = new Color32((byte)(r / sum), (byte)(g / sum), (byte)(b / sum),
                        (byte)(sum / (ss * ss)));
            }
            var pic = new Texture2D(size, size, TextureFormat.RGBA32, false, false) {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            pic.SetPixels32(paper);
            pic.Apply(false, true);
            return pic;
        }

        private static float Edge(Vector3 a, Vector3 b, float x, float y) =>
            (x - a.x) * (b.y - a.y) - (y - a.y) * (b.x - a.x);

        private static bool HasPortrait(Color32[] texels, int x, int y, int resolution)
        {
            for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
            {
                int ix = x + dx, iy = y + dy;
                if (dx * dx + dy * dy > 9 || ix < 0 || iy < 0 || ix >= resolution || iy >= resolution)
                    continue;
                if (texels[ix + iy * resolution].a > 0)
                    return true;
            }
            return false;
        }
    }
}

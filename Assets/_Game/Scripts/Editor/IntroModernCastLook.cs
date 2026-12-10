using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    /// <summary>Cinematic variants for the existing cast, with no animation binding changes.</summary>
    internal static class IntroModernCastLook
    {
        private const string Root = "Assets/_Game/Cinematics/Intro/ModernCast";
        private const string Generated = Root + "/Generated";
        private static readonly string[] Adults = { "Mother", "Father", "Aunt" };

        internal static void Apply(Scene scene)
        {
            if (!scene.isLoaded || scene.path != "Assets/_Game/Scenes/Intro.unity")
                throw new ArgumentException("Apply the cinematic-only cast pass to the opening scene.");
            EnsureFolder();
            var apartment = scene.GetRootGameObjects().Single(root => root.name == "Apartment · connected sets");
            var actors = apartment.transform.Find("Family");
            var materials = new Dictionary<string, Material>();
            var meshes = new Dictionary<Mesh, Mesh>();

            foreach (string role in Adults)
            {
                Transform actor = actors.GetComponentsInChildren<Transform>(true).Single(candidate => candidate.name == role);
                Transform opticalAttachment = actor.Find("Head/Cinematic spectacles");
                if (opticalAttachment != null)
                    Object.DestroyImmediate(opticalAttachment.gameObject);
                foreach (Renderer renderer in actor.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                        continue;
                    Material[] slots = renderer.sharedMaterials;
                    for (int i = 0; i < slots.Length; ++i)
                    {
                        if (slots[i] == null) continue;
                        slots[i] = AdultSurface(role, renderer.name, slots[i], materials);
                    }
                    renderer.sharedMaterials = slots;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    if (renderer.TryGetComponent(out MeshFilter filter))
                        Refine(role, filter, meshes);
                }
                if (role == "Father")
                    Spectacles(actor.Find("Head"));
            }

            // Dining, hallway and bedroom actors intentionally share surface assets,
            // not scene objects; the linked CHILDHOOD arrival actor is not in this scene.
            int heroCount = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform cast in root.GetComponentsInChildren<Transform>(true))
            {
                if (!cast.name.StartsWith("Герой · ", StringComparison.Ordinal))
                    continue;
                foreach (SkinnedMeshRenderer renderer in cast.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (renderer.sharedMesh == null)
                        continue;
                    var slots = renderer.sharedMaterials;
                    for (int i = 0; i < slots.Length; ++i)
                    {
                        Material original = slots[i];
                        if (original == null) continue;
                        if (original.name.StartsWith("Cinematic cast · ", StringComparison.Ordinal))
                            continue;
                        bool body = renderer.name == "Body";
                        string key = body ? "Adam body " + original.name : "Adam accessory " + original.name;
                        if (!materials.TryGetValue(key, out Material modern))
                        {
                            modern = NewLit(original);
                            modern.SetColor("_BaseColor", original.GetColor("_BaseColor"));
                            Texture color = original.GetTexture("_BaseMap");
                            if (color != null)
                                modern.SetTexture("_BaseMap", color);
                            if (body && color != null && color.name.Contains("Opening"))
                            {
                                modern.SetTexture("_MetallicGlossMap", Texture("AdamSurface"));
                                modern.EnableKeyword("_METALLICSPECGLOSSMAP");
                                modern.SetFloat("_Smoothness", 1f);
                            }
                            else
                                modern.SetFloat("_Smoothness", body ? .28f : .32f);
                            Detail(modern, body ? "SkinPoreNormal" : "CottonWeaveNormal",
                                body ? .16f : .22f, body ? 6f : 5f);
                            modern = SaveMaterial(modern, key);
                            materials.Add(key, modern);
                        }
                        slots[i] = modern;
                    }
                    renderer.sharedMaterials = slots;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    if (renderer.name == "Body")
                    {
                        if (renderer.sharedMesh.blendShapeCount < 1)
                            throw new InvalidOperationException("The existing Adam close-up mouth and blink bindings must be preserved.");
                        ++heroCount;
                    }
                }
            }
            if (heroCount != 3)
                throw new InvalidOperationException($"Expected Adam's dining, hall and bedroom bodies, got {heroCount}.");
            AssetDatabase.SaveAssets();
        }

        private static Material AdultSurface(string role, string meshName, Material original,
            IDictionary<string, Material> cache)
        {
            string rootName = original.name;
            if (rootName.StartsWith("Cinematic cast · ", StringComparison.Ordinal))
                return original;

            // Eyes/lips intentionally diverge even if legacy surfaces shared one material.
            string style = meshName switch
            {
                "Iris" => "iris", "Pupil" => "pupil", "Eye white under lids" => "sclera",
                "Dry lip surface" => "lip", _ => "body"
            };
            string key = role + " " + style + " " + rootName;
            if (cache.TryGetValue(key, out var saved))
                return saved;

            var material = NewLit(original);
            string baseName = rootName.ToLowerInvariant();
            if (style == "iris")
            {
                material.SetColor("_BaseColor", Color.white);
                material.SetTexture("_BaseMap", Texture(role + "Iris"));
                material.SetFloat("_Smoothness", .52f);
            }
            else if (style == "sclera" || style == "pupil" || style == "lip")
            {
                if (style == "sclera")
                    material.SetColor("_BaseColor", new Color(.69f, .62f, .54f));
                material.SetFloat("_Smoothness", style == "lip" ? .33f : .5f);
            }
            else if (baseName.Contains("painted portrait"))
            {
                material.SetTexture("_BaseMap", Texture(role + "Skin"));
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", role == "Father" ? .31f : .35f);
                Detail(material, "SkinPoreNormal", .27f, 4f);
            }
            else if (baseName.Contains("skin"))
            {
                material.SetFloat("_Smoothness", .32f);
                Detail(material, "SkinPoreNormal", .22f, 3f);
            }
            else if (baseName.Contains("hair"))
            {
                material.SetFloat("_Smoothness", .40f);
                Detail(material, "HairFibreNormal", .34f, 2.5f);
            }
            else if (baseName.Contains("wardrobe") || baseName.EndsWith("cloth", StringComparison.Ordinal))
            {
                if (baseName.Contains("fabric") || baseName.EndsWith("cloth", StringComparison.Ordinal))
                    material.SetTexture("_BaseMap", Texture(role + "Cloth"));
                string weave = role is "Mother" or "Father" ? "KnitWeaveNormal" : "CottonWeaveNormal";
                bool suede = baseName.Contains("leather");
                material.SetFloat("_Smoothness", suede ? .33f : .22f);
                Detail(material, suede ? "SkinPoreNormal" : weave, suede ? .21f : .45f, suede ? 3f : 5f);
            }
            else
            {
                // Preserve intended metal or painted mutes for costume hardware.
                if (original.HasProperty("_Smoothness"))
                    material.SetFloat("_Smoothness", Mathf.Clamp(original.GetFloat("_Smoothness"), .18f, .66f));
            }

            saved = SaveMaterial(material, key);
            cache.Add(key, saved);
            return saved;
        }

        private static Material NewLit(Material original)
        {
            // Derive from the original URP asset so culling, opacity, and authored textures
            // remain valid even for special seams; keep reflective detail local to intro.
            var result = new Material(original);
            if (result.HasProperty("_SpecularHighlights"))
            {
                result.SetFloat("_SpecularHighlights", 1f);
                result.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            if (result.HasProperty("_EnvironmentReflections"))
            {
                result.SetFloat("_EnvironmentReflections", 1f);
                result.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            }
            return result;
        }

        private static Texture2D Texture(string name)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + name + ".png");
            return texture ?? throw new InvalidOperationException($"Missing cinematic texture: {name}");
        }

        private static void Detail(Material material, string textureName, float weight, float scale)
        {
            material.SetTexture("_DetailNormalMap", Texture(textureName));
            material.SetFloat("_DetailNormalMapScale", weight);
            material.SetTextureScale("_DetailAlbedoMap", Vector2.one * scale);
            material.SetTextureScale("_DetailNormalMap", Vector2.one * scale);
            material.EnableKeyword("_DETAIL_SCALED");
        }

        private static Material SaveMaterial(Material material, string key)
        {
            material.name = "Cinematic cast · " + key;
            return Save(material, MaterialPath(key));
        }

        private static string MaterialPath(string key) => Generated + "/Mat-" + Token(key) + ".mat";

        private static string Token(string value)
        {
            uint hash = 2166136261;
            foreach (char c in value) unchecked { hash = (hash ^ c) * 16777619; }
            return new string(value.Where(c => char.IsLetterOrDigit(c) || c == '-').Take(36).ToArray())
                + "-" + hash.ToString("x8");
        }

        private static T Save<T>(T asset, string path) where T : Object
        {
            T previous = AssetDatabase.LoadAssetAtPath<T>(path);
            if (previous != null)
            {
                EditorUtility.CopySerialized(asset, previous);
                EditorUtility.SetDirty(previous);
                Object.DestroyImmediate(asset);
                return previous;
            }
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(Root))
                throw new InvalidOperationException("Import the authored ModernCast folder and textures first.");
            if (!AssetDatabase.IsValidFolder(Generated))
                AssetDatabase.CreateFolder(Root, "Generated");
        }

        private static void Refine(string role, MeshFilter filter, IDictionary<Mesh, Mesh> cache)
        {
            Mesh source = filter.sharedMesh;
            if (source == null || !source.isReadable || source.name.StartsWith("Cinematic form · ", StringComparison.Ordinal))
                return;

            string meshName = filter.name;
            if (meshName == "Iris")
            {
                string eyePath = Generated + "/Optical eye insert.asset";
                Mesh eye = AssetDatabase.LoadAssetAtPath<Mesh>(eyePath);
                if (eye == null) eye = Save(Eye(), eyePath);
                filter.sharedMesh = eye;
                return;
            }

            float maximumRounding =
                meshName.StartsWith("Continuous face", StringComparison.Ordinal) ? .00024f :
                meshName.StartsWith("Palm, four", StringComparison.Ordinal) ? .00060f :
                meshName.StartsWith("Ear ·", StringComparison.Ordinal) ? .00055f :
                meshName == "Tailored torso" || meshName == "Creased leather" ? .00132f :
                meshName == "Fitted hair mass" || meshName == "Tied low bun" ? .00120f : 0f;
            if (maximumRounding <= 0f || source.vertexCount > 8000 || source.subMeshCount != 1)
                return;
            if (!cache.TryGetValue(source, out Mesh mesh))
            {
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long fileId);
                string key = role + " " + meshName + " " + guid + " " + fileId;
                mesh = Save(Round(source, maximumRounding), Generated + "/Form-" + Token(key) + ".asset");
                cache.Add(source, mesh);
            }
            filter.sharedMesh = mesh;
        }

        // Curved edge-midpoint refinement, not Shrinkwrap. Existing vertices and
        // paired facial mounts remain exactly where the animation expects them.
        internal static Mesh Round(Mesh source, float maximumRounding)
        {
            var p = new List<Vector3>(source.vertices);
            var n = new List<Vector3>(source.normals);
            var uv = new List<Vector2>(source.uv);
            if (n.Count != p.Count || uv.Count != p.Count)
                throw new ArgumentException("Round requires an authored UV and normal per vertex.");
            var subdivision = new List<int>(source.GetIndexCount(0) > int.MaxValue / 4 ? 0 : (int)source.GetIndexCount(0) * 4);
            var edges = new Dictionary<(int, int), int>();
            var triangles = source.GetTriangles(0);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                int ab = Midpoint(a, b), bc = Midpoint(b, c), ca = Midpoint(c, a);
                subdivision.Add(a); subdivision.Add(ab); subdivision.Add(ca);
                subdivision.Add(ab); subdivision.Add(b); subdivision.Add(bc);
                subdivision.Add(ca); subdivision.Add(bc); subdivision.Add(c);
                subdivision.Add(ab); subdivision.Add(bc); subdivision.Add(ca);
            }
            var output = new Mesh { name = "Cinematic form · " + source.name };
            if (p.Count > 65535) output.indexFormat = IndexFormat.UInt32;
            output.SetVertices(p); output.SetNormals(n); output.SetUVs(0, uv);
            output.SetTriangles(subdivision, 0);
            output.RecalculateTangents();
            output.RecalculateBounds();
            return output;

            int Midpoint(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (edges.TryGetValue(key, out int index))
                    return index;
                index = p.Count;
                Vector3 edge = p[b] - p[a];
                Vector3 normal = (n[a] + n[b]).normalized;
                // Avoid beveling across an intentional sharp transition; this also
                // keeps the mouth and eyelid opening edges tight to adjacent meshes.
                Vector3 offset = Vector3.Dot(n[a], n[b]) > .52f
                    ? .125f * (Vector3.Dot(edge, n[b]) * n[b] - Vector3.Dot(edge, n[a]) * n[a])
                    : Vector3.zero;
                p.Add((p[a] + p[b]) * .5f + Vector3.ClampMagnitude(offset, maximumRounding));
                n.Add(normal.sqrMagnitude > .5f ? normal : n[a]);
                uv.Add((uv[a] + uv[b]) * .5f);
                edges.Add(key, index);
                return index;
            }
        }

        private static Mesh Eye()
        {
            // Exactly the same perimeter and local space as the original iris
            // disc. Only its centre catches a very shallow highlight.
            const int count = 40;
            var positions = new List<Vector3> { new(0, 0, -.00062f) };
            var uv = new List<Vector2> { new(.5f, .5f) };
            var triangles = new List<int>();
            for (int i = 0; i < count; ++i)
            {
                float angle = -Mathf.PI * 2f * i / count;
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                uv.Add(new Vector2(x, y) * .5f + Vector2.one * .5f);
                positions.Add(new Vector3(x, y, 0));
                triangles.Add(0); triangles.Add(i + 1); triangles.Add(1 + (i + 1) % count);
            }
            var mesh = new Mesh { name = "Cinematic form · convex optical iris" };
            mesh.SetVertices(positions); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static void Spectacles(Transform head)
        {
            // Compact real period spectacles: a continuous rounded metal rim,
            // separate engraved temple pieces and clear, non-shadowing lenses.
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new InvalidOperationException("URP Lit shader is required.");
            var rim = new Material(lit);
            rim.SetColor("_BaseColor", new Color(.119f, .112f, .102f));
            rim.SetFloat("_Metallic", .54f);
            rim.SetFloat("_Smoothness", .45f);
            rim = SaveMaterial(rim, "Viktor dark graphite optical rim");

            var lens = new Material(lit);
            lens.SetColor("_BaseColor", new Color(.65f, .73f, .74f, .047f));
            lens.SetFloat("_Smoothness", .78f);
            lens.SetFloat("_Surface", 1);
            lens.SetFloat("_Blend", 0);
            lens.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
            lens.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            lens.SetFloat("_SrcBlendAlpha", (int)BlendMode.One);
            lens.SetFloat("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
            lens.SetFloat("_ZWrite", 0);
            lens.SetFloat("_Cull", (int)CullMode.Off);
            lens.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            lens.SetOverrideTag("RenderType", "Transparent");
            lens.SetShaderPassEnabled("ShadowCaster", false);
            lens.renderQueue = (int)RenderQueue.Transparent;
            lens = SaveMaterial(lens, "Viktor clear optical glass");

            var root = new GameObject("Cinematic spectacles").transform;
            root.SetParent(head, false);
            var frameBuilder = new OpticalMesh();
            var lensBuilder = new OpticalMesh();
            for (int sign = -1; sign <= 1; sign += 2)
            {
                const int perimeter = 40;
                var circle = new Vector3[perimeter];
                for (int i = 0; i < perimeter; ++i)
                {
                    float angle = i * Mathf.PI * 2f / perimeter;
                    float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                    float x = sign * .0435f + .0297f * Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), .72f);
                    float y = .1558f + .0181f * Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), .72f)
                        + sign * .025f * (x - sign * .0435f);
                    circle[i] = new Vector3(x, y, -.0925f + .14f * Mathf.Abs(x));
                }
                frameBuilder.Tube(circle, .00165f, true);
                lensBuilder.Fan(circle, new Vector3(sign * .0435f, .1558f, -.092f + .0435f * .14f));
                frameBuilder.Tube(new[]
                {
                    new Vector3(sign * .073f,.159f,-.082f),
                    new Vector3(sign * .0805f,.160f,-.071f),
                    new Vector3(sign * .0895f,.160f,-.021f),
                    new Vector3(sign * .095f,.156f,.026f),
                    new Vector3(sign * .0945f,.146f,.049f),
                    new Vector3(sign * .0925f,.140f,.058f)
                }, .00155f, false);
            }
            frameBuilder.Tube(new[]
            {
                new Vector3(-.0165f,.161f,-.0903f),
                new Vector3(-.0075f,.1657f,-.0922f),
                new Vector3(.0075f,.1657f,-.0922f),
                new Vector3(.0165f,.161f,-.0903f)
            }, .00148f, false);
            Add("Gently rounded optical frames", frameBuilder, rim, true);
            Add("Clear optical lenses", lensBuilder, lens, false);

            void Add(string name, OpticalMesh geometry, Material material, bool shadow)
            {
                var part = new GameObject(name);
                part.transform.SetParent(root, false);
                part.AddComponent<MeshFilter>().sharedMesh = Save(geometry.Bake(name), Generated + "/" + name + ".asset");
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = shadow;
            }
        }

        private sealed class OpticalMesh
        {
            private readonly List<Vector3> v = new();
            private readonly List<int> t = new();

            public void Tube(IReadOnlyList<Vector3> points, float radius, bool closed)
            {
                const int slices = 8;
                int first = v.Count, count = points.Count;
                for (int i = 0; i < count; ++i)
                {
                    int before = closed ? (i + count - 1) % count : Mathf.Max(0, i - 1);
                    int after = closed ? (i + 1) % count : Mathf.Min(count - 1, i + 1);
                    Vector3 tangent = (points[after] - points[before]).normalized;
                    Vector3 guide = Mathf.Abs(Vector3.Dot(tangent, Vector3.forward)) > .88f ? Vector3.up : Vector3.forward;
                    Vector3 u = Vector3.Cross(tangent, guide).normalized, w = Vector3.Cross(tangent, u);
                    for (int j = 0; j < slices; ++j)
                    {
                        float a = j * Mathf.PI * 2 / slices;
                        v.Add(points[i] + radius * (u * Mathf.Cos(a) + w * Mathf.Sin(a)));
                        if (i == count - 1 && !closed) continue;
                        int k = first + i * slices;
                        int m = first + ((i + 1) % count) * slices;
                        int next = (j + 1) % slices;
                        t.Add(k + j); t.Add(k + next); t.Add(m + j);
                        t.Add(k + next); t.Add(m + next); t.Add(m + j);
                    }
                }
            }

            public void Fan(IReadOnlyList<Vector3> points, Vector3 center)
            {
                int start = v.Count;
                v.Add(center + Vector3.back * .00035f);
                v.AddRange(points);
                for (int i = 0; i < points.Count; ++i)
                {
                    t.Add(start); t.Add(start + 1 + (i + 1) % points.Count); t.Add(start + 1 + i);
                }
            }

            public Mesh Bake(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(v); mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}

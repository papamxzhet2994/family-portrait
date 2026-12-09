using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Floors
{
    /// <summary>Peripheral set dressing only. Nothing here participates in combat or changes a room's routes.</summary>
    internal sealed class ChildhoodIIBossArenaArt : MonoBehaviour
    {
        private enum Set { PuppetMaster, OtherMe, Uninvited }
        private const string RootName = "Childhood II · Boss room dressing";

        private static readonly Color32[][] Palettes =
        {
            new Color32[]{new(52,37,42,255), new(98,49,53,255), new(123,85,56,255), new(173,138,88,255),
                new(56,58,66,255), new(188,163,128,255), new(103,45,43,255)},
            new Color32[]{new(40,47,63,255), new(74,81,104,255), new(99,123,136,255), new(147,171,174,255),
                new(49,62,80,255), new(164,183,179,255), new(78,98,118,255)},
            new Color32[]{new(39,46,48,255), new(67,82,72,255), new(106,82,64,255), new(152,121,82,255),
                new(59,63,57,255), new(172,162,136,255), new(99,82,70,255)}
        };

        private Mesh bakedMesh;
        private Material[] finishes;

        internal static void Dress(Transform roomRoot, string arenaId, Vector2 dimensions, Vector3 rewardAnchor)
        {
            if (roomRoot == null || roomRoot.Find(RootName) != null ||
                !TrySet(arenaId, out var set) || dimensions.x < 9f || dimensions.y < 7f)
                return;
            Shader surface = Shader.Find("Universal Render Pipeline/Lit") ??
                Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
            if (surface == null)
                return;

            var host = new GameObject(RootName);
            host.transform.SetParent(roomRoot, false);
            var art = host.AddComponent<ChildhoodIIBossArenaArt>();
            var sketch = new Builder(dimensions * .5f, rewardAnchor);
            switch (set)
            {
                case Set.PuppetMaster:
                    PuppetTheatre(sketch);
                    break;
                case Set.OtherMe:
                    MirrorGallery(sketch);
                    break;
                case Set.Uninvited:
                    EmptySupper(sketch);
                    break;
            }

            art.bakedMesh = sketch.Finish(set + " · apartment scenery");
            host.AddComponent<MeshFilter>().sharedMesh = art.bakedMesh;
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            art.finishes = new Material[Palettes[(int)set].Length];
            for (int i = 0; i < art.finishes.Length; i++)
            {
                var m = new Material(surface) { name = set + " · finish " + i };
                Color paint = Palettes[(int)set][i];
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", paint);
                else m.color = paint;
                if (m.HasProperty("_Smoothness"))
                    m.SetFloat("_Smoothness", set == Set.OtherMe && (i == 2 || i == 3) ? .56f : .19f);
                if (m.HasProperty("_Metallic"))
                    m.SetFloat("_Metallic", set == Set.OtherMe && (i == 2 || i == 3) ? .32f : 0f);
                art.finishes[i] = m;
            }
            renderer.sharedMaterials = art.finishes;

            // Gentle stationary practicals, never flashing, never affecting the telegraph colors.
            foreach (int side in new[] { -1, 1 })
            {
                var practical = new GameObject("Indirect far-wall practical").AddComponent<Light>();
                practical.transform.SetParent(host.transform, false);
                practical.transform.localPosition = new Vector3(side * (sketch.Half.x * .64f), 1.30f,
                    sketch.Half.y - 1.4f);
                practical.type = LightType.Point;
                practical.color = set switch
                {
                    Set.PuppetMaster => new Color(1f, .66f, .42f),
                    Set.OtherMe => new Color(.56f, .80f, 1f),
                    _ => new Color(.73f, .82f, .63f)
                };
                practical.intensity = .72f;
                practical.range = 4.25f;
                practical.shadows = LightShadows.None;
            }
        }

        private static bool TrySet(string id, out Set set)
        {
            switch (id)
            {
                case "ch2-puppet-master":
                case "ch2-puppet-master-arena":
                case "ch2-boss-puppet-master":
                    set = Set.PuppetMaster;
                    return true;
                case "ch2-other-me":
                case "ch2-other-me-arena":
                case "ch2-boss-other-me":
                    set = Set.OtherMe;
                    return true;
                case "ch2-uninvited":
                case "ch2-uninvited-arena":
                case "ch2-boss-uninvited":
                    set = Set.Uninvited;
                    return true;
                default:
                    set = default;
                    return false;
            }
        }

        private void OnDestroy()
        {
            if (bakedMesh != null) Destroy(bakedMesh);
            if (finishes != null)
                foreach (var m in finishes)
                    if (m != null) Destroy(m);
        }

        private static void PuppetTheatre(Builder b)
        {
            foreach (int sign in new[] { -1, 1 })
            {
                Vector3 p = b.Rear(sign);
                const float stageWidth = 2.25f;
                if (b.Safe(p, stageWidth * .5f, .62f))
                {
                    b.Box(p + Y(.080f), new Vector3(2.22f, .16f, 1.05f), 0);
                    b.Box(p + Y(.195f), new Vector3(2.15f, .070f, .95f), 2);
                    // Parted pleated flats, splintered frame, quiet brass fixings.
                    for (int i = 0; i < 9; i++)
                    {
                        float x = -.96f + i * .24f;
                        float length = .92f + .50f * Mathf.Abs(x) + .06f * (i % 3);
                        float z = .31f + .039f * (i % 2);
                        b.Box(p + new Vector3(x, .23f + length * .5f, z),
                            new Vector3(.255f, length, .073f), i % 3 == 0 ? 6 : 1,
                            Quaternion.Euler(0f, (i % 2 == 0 ? 14f : -13f), (i - 4f) * 1.1f));
                    }
                    b.Beam(p + new Vector3(-1.06f,.20f,.22f),p + new Vector3(-1.03f,1.76f,.27f),.084f,2);
                    b.Beam(p + new Vector3(1.05f,.20f,.22f),p + new Vector3(1.01f,1.65f,.27f),.084f,2);
                    b.Beam(p + new Vector3(-1.07f,1.72f,.24f),p + new Vector3(1.07f,1.66f,.24f),.10f,2);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -.61f + i * .39f;
                        Vector3 spool = p + new Vector3(x, .55f + i % 3 * .15f, -.06f);
                        b.Beam(spool + new Vector3(.05f, .05f, 0), p + new Vector3(x + .13f,1.62f,.22f), .015f, 5);
                        b.Box(spool, new Vector3(.21f,.095f,.19f), 3, Quaternion.Euler(12f,15f,-19f+i*8f));
                        b.Box(spool + Y(.052f), new Vector3(.109f,.106f,.101f), 4);
                    }
                }
                // Visible rows of stitch-holes near the apron are decorative (never pulse like a tell).
                for (int i = 0; i < 11; i++)
                {
                    var q = new Vector3(sign * (b.Half.x * .62f), .026f, b.Half.y - 2.27f - i * .285f);
                    if (b.Safe(q, .14f, .11f)) b.Box(q, new Vector3(.20f,.018f,.033f), i % 4 == 0 ? 3 : 2);
                }

                Vector3 rack = b.FrontCorner(sign);
                if (b.Safe(rack, .65f, .56f))
                {
                    b.Box(rack + Y(.22f), new Vector3(1.08f,.44f,.67f), 0, Quaternion.Euler(0, sign * 17f, 0));
                    b.Box(rack + Y(.46f), new Vector3(1.16f,.068f,.71f), 2, Quaternion.Euler(0, sign * 17f, 0));
                    for (int i = 0; i < 4; i++)
                        b.Box(rack + new Vector3(-.34f + i * .21f, .51f + i % 2 * .055f, 0),
                            new Vector3(.135f,.16f,.17f), i % 2 == 0 ? 3 : 1, Quaternion.Euler(i * 16f, sign * 14f, 5f));
                }
            }
        }

        private static void MirrorGallery(Builder b)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 p = b.Rear(side);
                if (b.Safe(p, 1.18f, .58f))
                {
                    b.Box(p + Y(.095f), new Vector3(2.23f,.19f,.83f), 0);
                    for (int i = 0; i < 3; i++)
                    {
                        var center = p + new Vector3((i - 1) * .66f, .90f + .14f * (i % 2), .17f);
                        float top = 1.32f + .21f * (i % 2), lean = (i - 1) * -.059f;
                        b.Box(center, new Vector3(.61f, top, .124f), 1,
                            Quaternion.Euler(-5f, side * (i - 1) * 7f, lean * 95f));
                        // Broad dark and light beveled facets rather than a second moving silhouette.
                        Vector3 a = center + new Vector3(-.25f, -.54f, -.081f);
                        Vector3 c = center + new Vector3(.25f, .52f, -.081f);
                        Vector3 d = center + new Vector3(.11f, -.10f, -.094f);
                        Vector3 left = center + new Vector3(-.24f + lean,.47f,-.076f);
                        Vector3 right = center + new Vector3(.25f + lean,-.47f,-.076f);
                        b.Triangle(a, left, d, 4);
                        b.Triangle(left, c, d, 2);
                        b.Triangle(c, right, d, 3);
                        b.Triangle(right, a, d, 2);
                        b.Beam(d, left + new Vector3(.06f,.03f,-.019f), .016f, 5);
                        b.Beam(d, right + new Vector3(0f,.20f,-.02f), .012f, 5);
                        b.Box(center + new Vector3(0f,-.64f,.08f), new Vector3(.30f,.16f,.30f), 0);
                    }
                }
                Vector3 q = b.FrontCorner(side);
                if (b.Safe(q, .75f, .56f))
                    for (int i = 0; i < 7; i++)
                    {
                        float x = (i % 3 - 1) * .25f, z = (i / 3 - 1) * .29f;
                        var position = q + new Vector3(x, .048f + .009f * i, z);
                        b.Triangle(position + new Vector3(-.11f,0f,-.10f), position + new Vector3(0f,.10f,.12f),
                            position + new Vector3(.14f,0f,-.015f), i % 3 == 0 ? 3 : 2, twoSided: true);
                    }
                for (int i = 0; i < 7; i++)
                {
                    var seam = new Vector3(side * (b.Half.x * .63f + (i % 3 - 1) * .16f), .02f,
                        b.Half.y - 2.50f - i * .35f);
                    if (b.Safe(seam, .17f, .15f))
                        b.Box(seam, new Vector3(.075f,.012f,.28f), i % 3 == 0 ? 2 : 4,
                            Quaternion.Euler(0f, side * i * 11f, 0f));
                }
            }
        }

        private static void EmptySupper(Builder b)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 p = b.Rear(side);
                if (b.Safe(p, 1.23f, .75f))
                {
                    // The usual dining furniture is pushed to the edges; the paired empty settings are the focal point.
                    b.Box(p + Y(.38f), new Vector3(2.13f,.61f,.69f), 0);
                    b.Box(p + Y(.70f), new Vector3(2.24f,.105f,.81f), 2);
                    b.Box(p + new Vector3(.07f,.76f,-.07f), new Vector3(1.06f,.025f,.58f), 1,
                        Quaternion.Euler(0f, side * 4f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -.69f + .69f * i;
                        b.Box(p + new Vector3(x, .37f, -.367f), new Vector3(.61f,.40f,.032f), 2);
                        b.Box(p + new Vector3(x, .44f, -.391f), new Vector3(.12f,.023f,.015f), 3);
                        Vector3 seat = p + new Vector3(x, .77f, -.11f + i * .10f);
                        b.Dish(seat, .128f, .018f, 5);
                        b.Dish(seat + Y(.020f), .095f, .016f, 4);
                        b.Box(seat + new Vector3(.18f,.016f,0f), new Vector3(.019f,.016f,.21f), 3,
                            Quaternion.Euler(0f,i*16f,0f));
                    }
                    b.Box(p + new Vector3(-side * .68f,.89f,.21f), new Vector3(.107f,.25f,.095f), 5);
                }

                Vector3 shutter = b.FrontCorner(side);
                if (b.Safe(shutter, .70f, .58f))
                {
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 d = shutter + new Vector3((i - 2) * .184f, .42f, (i % 2 - .5f) * .11f);
                        b.Box(d, new Vector3(.177f,.84f - i*.057f,.109f), i % 3 == 0 ? 4 : 1,
                            Quaternion.Euler(11f, side * (14f - 3f*i), side * (13f - 2f*i)));
                    }
                    b.Box(shutter + new Vector3(0f,.07f,.17f), new Vector3(.91f,.090f,.29f), 0,
                        Quaternion.Euler(0f, side * 17f, 0f));
                }
                for (int i = 0; i < 8; i++)
                {
                    var line = new Vector3(side * (b.Half.x * .66f + (i % 2) * .12f), .025f,
                        b.Half.y - 2.25f - i * .31f);
                    if (b.Safe(line, .14f, .13f))
                        b.Box(line, new Vector3(.24f,.009f,.073f), i % 3 == 0 ? 6 : 4,
                            Quaternion.Euler(0, side * (i * 13f % 29f - 9f), 0));
                }
            }
        }

        private static Vector3 Y(float height) => Vector3.up * height;

        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new(2048);
            private readonly List<int>[] pieces =
                { new(), new(), new(), new(), new(), new(), new() };
            private readonly Vector3 reward;
            internal readonly Vector2 Half;

            internal Builder(Vector2 half, Vector3 rewardAnchor)
            {
                Half = half;
                reward = new Vector3(rewardAnchor.x, 0f, rewardAnchor.z);
            }

            internal Vector3 Rear(int sign) => new(sign * (Half.x * .59f), 0f, Half.y - .92f);
            internal Vector3 FrontCorner(int sign) => new(sign * (Half.x - 1.35f), 0f, -Half.y + 1.54f);

            internal bool Safe(Vector3 point, float xExtent, float zExtent)
            {
                // Place physical-looking art in peripheral corners, away from all four cardinal
                // approaches, and leave the reward pedestal readable even on authored variants.
                float x = Mathf.Abs(point.x), z = Mathf.Abs(point.z);
                Vector3 delta = new Vector3(point.x, 0f, point.z) - reward;
                return x - xExtent >= 1.61f && z - zExtent >= 1.58f &&
                    x + xExtent <= Half.x - .10f && z + zExtent <= Half.y - .10f &&
                    delta.sqrMagnitude >= (1.14f + Mathf.Max(xExtent, zExtent)) *
                        (1.14f + Mathf.Max(xExtent, zExtent));
            }

            internal void Beam(Vector3 a, Vector3 b, float thickness, int paint)
            {
                Vector3 axis = b - a;
                float length = axis.magnitude;
                if (length <= .001f)
                    return;
                Box((a + b) * .5f, new Vector3(thickness, thickness, length), paint,
                    Quaternion.FromToRotation(Vector3.forward, axis / length));
            }

            internal void Dish(Vector3 center, float radius, float height, int paint)
            {
                const int sides = 10;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * (Mathf.PI * 2f / sides), b = (i + 1) * (Mathf.PI * 2f / sides);
                    var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                    var q = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * radius;
                    Quad(center + p, center + p + Y(height), center + q + Y(height), center + q, paint);
                    Triangle(center + Y(height), center + q + Y(height), center + p + Y(height), paint);
                }
            }

            internal void Box(Vector3 center, Vector3 size, int paint, Quaternion? orientation = null)
            {
                Quaternion rotation = orientation ?? Quaternion.identity;
                Vector3 x = rotation * Vector3.right * (size.x * .5f);
                Vector3 y = rotation * Vector3.up * (size.y * .5f);
                Vector3 z = rotation * Vector3.forward * (size.z * .5f);
                Vector3 a = center - x - y - z, b = center + x - y - z,
                    c = center + x + y - z, d = center - x + y - z,
                    e = center - x - y + z, f = center + x - y + z,
                    g = center + x + y + z, h = center - x + y + z;
                Quad(a,d,c,b,paint); Quad(b,c,g,f,paint); Quad(f,g,h,e,paint);
                Quad(e,h,d,a,paint); Quad(d,h,g,c,paint); Quad(e,a,b,f,paint);
            }

            internal void Triangle(Vector3 a, Vector3 b, Vector3 c, int paint, bool twoSided = false)
            {
                int index = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                var indices = pieces[paint];
                indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                if (twoSided)
                {
                    // Duplicate back vertices so the corresponding facet keeps usable normals.
                    int reverse = vertices.Count;
                    vertices.Add(a); vertices.Add(c); vertices.Add(b);
                    indices.Add(reverse); indices.Add(reverse + 1); indices.Add(reverse + 2);
                }
            }

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int paint)
            {
                int index = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                var indices = pieces[paint];
                indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
                indices.Add(index); indices.Add(index + 2); indices.Add(index + 3);
            }

            internal Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.subMeshCount = pieces.Length;
                for (int i = 0; i < pieces.Length; i++)
                    mesh.SetTriangles(pieces[i], i, false);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}

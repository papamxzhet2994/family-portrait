using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    // One room-owned mesh. Ballistic flight and splashes share the boss's scaled death clock.
    internal sealed class BigMouthBurst : MonoBehaviour
    {
        private enum Kind { Blood, Flesh, Tooth }

        private struct Fragment
        {
            public Kind kind;
            public Vector3 start, end, forward;
            public float size, lift, duration, spin, delay, seed;
        }

        private List<Vector3> vertices = new(20000);
        private List<Color32> colors = new(20000);
        private List<int> indices = new(90000);
        private readonly System.Random noise = new(731);
        private Fragment[] fragments;
        private Mesh mesh;
        private Bounds limits;
        private Vector3 center;
        private float lastLanding;
        private static readonly Color Blood = new(.52f, .005f, .009f);
        private static readonly Color Clot = new(.062f, .001f, .004f);
        private static readonly Color Gum = new(.71f, .122f, .078f);
        private static readonly Color Ivory = new(.92f, .74f, .48f);

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)noise.NextDouble());

        internal static BigMouthBurst Create(Transform boss, Vector3 mouth, Bounds arena, Material material)
        {
            var host = new GameObject("Big Mouth · remains", typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetPositionAndRotation(boss.position, Quaternion.identity);
            host.transform.SetParent(boss, true);
            var view = host.GetComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = ShadowCastingMode.Off;
            var burst = host.AddComponent<BigMouthBurst>();
            burst.mesh = new Mesh { name = "Big Mouth · blood, tissue and enamel" };
            burst.mesh.MarkDynamic();
            host.GetComponent<MeshFilter>().sharedMesh = burst.mesh;
            burst.limits = arena;
            burst.limits.center -= boss.position;
            burst.center = Vector3.ProjectOnPlane(mouth - boss.position, Vector3.up) * .32f;
            burst.Seed();
            return burst;
        }

        private Vector3 Inside(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, limits.min.x + .26f, limits.max.x - .26f);
            p.z = Mathf.Clamp(p.z, limits.min.z + .26f, limits.max.z - .26f);
            return p;
        }

        private void Seed()
        {
            int chunks = CombatVisuals.Details(43, 4);
            int teeth = CombatVisuals.Details(17, 3);
            fragments = new Fragment[chunks + teeth + CombatVisuals.Details(182)];
            for (int i = 0; i < fragments.Length; i++)
            {
                Kind kind = i < chunks ? Kind.Flesh : i < chunks + teeth ? Kind.Tooth : Kind.Blood;
                float angle = 2.4f * i + Range(-.35f, .35f);
                Vector3 dir = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float height = Range(.7f, 2.55f);
                float vy = Range(-3.8f, 7.3f);
                const float gravity = 22f;
                float flight = (vy + Mathf.Sqrt(vy * vy + 2f * gravity * height)) / gravity;
                float distance = Mathf.Min(Range(.75f, 7.7f), flight * Range(7f, 19f));
                if (kind == Kind.Flesh && i % 3 == 0) distance *= .38f;
                fragments[i] = new Fragment
                {
                    kind = kind, forward = dir, spin = Range(-680f, 680f), seed = Range(0, 100),
                    start = center + Vector3.up * height + dir * Range(.12f, .99f),
                    end = Inside(center + dir * distance),
                    duration = flight, lift = gravity * .5f * flight * flight,
                    delay = i < 10 || i % 3 == 0 ? 0f : Range(0, .078f),
                    size = kind == Kind.Tooth ? Range(.085f, .155f) :
                        kind == Kind.Flesh ? Range(.10f, .31f) : Range(.022f, .105f)
                };
                lastLanding = Mathf.Max(lastLanding, flight + fragments[i].delay + .24f);
            }
        }

        internal void Draw(float elapsed)
        {
            if (fragments == null) return;
            vertices.Clear();
            indices.Clear();
            colors.Clear();
            float spread = Mathf.SmoothStep(.32f, 1f, elapsed / .36f);
            Pool(center, Vector3.forward, 1.94f * spread, 1.58f * spread, 47, 2.5f);
            for (int i = 0; i < CombatVisuals.Details(23); i++)
            {
                float a = i * 2.4f;
                Vector3 ray = new(Mathf.Cos(a), 0, Mathf.Sin(a));
                float amount = Mathf.Clamp01((elapsed - .045f) / (.16f + .029f * (i % 7)));
                if (amount <= 0) continue;
                float reach = (1.35f + .26f * (i % 9)) * amount;
                Pool(center + ray * (reach * .7f), ray, reach * .64f, .07f + .04f * (i % 5), 17, i * .72f);
            }
            for (int i = 0; i < fragments.Length; i++)
            {
                ref readonly Fragment f = ref fragments[i];
                float age = elapsed - f.delay;
                if (age < 0) continue;
                float flight = Mathf.Clamp01(age / f.duration);
                float landed = age - f.duration;
                Vector3 p = Vector3.Lerp(f.start, f.end, flight) + Vector3.up * (f.lift * flight * (1f - flight));
                if (landed >= 0)
                {
                    float reach = f.size * Mathf.SmoothStep(.45f, 1f, landed / .09f);
                    if (f.kind != Kind.Tooth)
                    {
                        Pool(f.end, f.forward, reach * 2.8f, reach * 1.64f, 12, f.seed);
                        for (int k = 1; k <= 3; k++)
                        {
                            float arc = Mathf.Clamp01(landed / (.12f + k * .036f));
                            Vector3 spray = Quaternion.AngleAxis(47 * k - 100 + 26 * Mathf.Sin(f.seed), Vector3.up) * f.forward;
                            Vector3 drop = Inside(f.end + spray * (reach * (3 + k) * arc));
                            drop.y = arc * (1f - arc) * (.35f + k * .21f);
                            Pool(drop, spray, reach * .58f, reach * .41f, 6, k);
                        }
                    }
                    if (f.kind == Kind.Blood) continue;
                    float bounce = Mathf.Clamp01(landed / .23f);
                    p = Inside(p + f.forward * (bounce * f.size * 2f));
                    if (bounce > .55f)
                        Pool(p, f.forward, 1.25f * f.size, f.size, 9, f.seed, true);
                    p.y = bounce * (1 - bounce) * f.size * (f.kind == Kind.Tooth ? 6f : 1.8f);
                }

                if (f.kind == Kind.Blood)
                {
                    Vector3 velocity = f.end - f.start + Vector3.up * f.lift * (1f - 2f * flight);
                    float length = Mathf.Min(.78f, velocity.magnitude * .11f) * (1 - .83f * flight);
                    if (i % 3 == 0) length = 1.3f * f.size;
                    Vector3 tail = velocity.normalized * length;
                    Solid(p - tail * .72f, Quaternion.LookRotation(velocity), f, length, 4, 3);
                }
                else
                {
                    p.y += f.size * .73f;
                    float turn = f.spin * Mathf.Min(age, f.duration + .22f);
                    Quaternion rotation = Quaternion.LookRotation(f.forward) *
                        Quaternion.Euler(turn * (1 - Mathf.Clamp01(landed / .22f)), f.seed * 5, turn);
                    float shape = f.kind == Kind.Tooth ? 1.78f : 1.51f + .56f * Mathf.Sin(f.seed);
                    Solid(p, rotation, f, f.size * shape, 8, 6);
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            if (elapsed < lastLanding) return;
            mesh.UploadMeshData(true);
            fragments = null;
            vertices = null;
            indices = null;
            colors = null;
        }

        private void Point(Vector3 p, Color ink)
        {
            vertices.Add(p);
            colors.Add(ink);
        }

        private void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        // A scalloped, dark lip and a shallow reflective centre, broken up by smaller satellite drops.
        private void Pool(Vector3 p, Vector3 dir, float length, float width, int count, float seed, bool shadow = false)
        {
            int root = vertices.Count;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            p.y += shadow ? .031f : .005f + .0013f * (seed % 5);
            Point(Inside(p) + Vector3.up * .016f, shadow ? Clot : Color.Lerp(Clot, Blood, .52f));
            for (int j = 0; j < count; j++)
            {
                float a = j * (2 * Mathf.PI / count);
                float r = .86f + .12f * Mathf.Sin(5*a + seed) + .11f * Mathf.Sin(9*a - seed);
                Vector3 offset = (dir * (Mathf.Cos(a) * length) + side * (Mathf.Sin(a) * width)) * r;
                Point(Inside(p + offset * .84f) + Vector3.up * .011f, shadow ? Clot : Color.Lerp(Clot, Blood, r * .84f));
                Point(Inside(p + offset), Clot);
                int n = root + 1 + j * 2, next = root + 1 + ((j + 1) % count) * 2;
                Triangle(root, n, next);
                Triangle(n, n + 1, next);
                Triangle(next, n + 1, next + 1);
            }
        }

        // Ring profiles form tapered jets, ragged cuts of muscle and teeth with a bloodied root.
        private void Solid(Vector3 p, Quaternion rotation, in Fragment f, float length, int sides, int rings)
        {
            bool tooth = f.kind == Kind.Tooth;
            for (int ring = 0; ring <= rings; ring++)
            {
                float t = (float)ring / rings;
                float width = f.kind switch
                {
                    Kind.Tooth => t < .66f ? .15f + t * 1.25f : 1f - (t - .66f) * 1.18f,
                    Kind.Blood => t < .5f ? t * 1.45f : 1f,
                    _ => .96f * Mathf.Sin(t * Mathf.PI) + .15f
                };
                if (ring == 0 || ring == rings) width = 0;
                for (int side = 0; side < sides; side++)
                {
                    float a = (side + .22f * ring) * (2 * Mathf.PI / sides);
                    float cut = Mathf.Sin(f.seed + ring * 3.74f + side * 4.12f);
                    float radius = width * f.size * (1 + (tooth ? .08f : .32f) * cut);
                    Vector3 local = new(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * .78f, (2*t - 1)*length);
                    if (tooth) local.x += .55f * f.size * (t - 1) * (t - 1);
                    Color dye = f.kind switch
                    {
                        Kind.Tooth => Color.Lerp(Blood, Ivory, Mathf.SmoothStep(0, 1, (t - .12f) * 2.1f)),
                        Kind.Flesh => Color.Lerp(Clot, cut > .75f ? Gum : Blood, .64f + .32f * cut),
                        _ => Color.Lerp(Blood, Gum, .16f * t)
                    };
                    int n = vertices.Count;
                    Point(p + rotation * local, dye);
                    if (ring == 0) continue;
                    int next = side + 1 == sides ? n - side : n + 1;
                    if (ring > 1) Triangle(n - sides, next - sides, n);
                    if (ring < rings) Triangle(n, next - sides, next);
                }
            }
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}

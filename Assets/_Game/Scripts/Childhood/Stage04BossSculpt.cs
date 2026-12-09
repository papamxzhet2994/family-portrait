using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Childhood
{
    // One static mesh per moving bone. Independent of encounter, collision and hit detection.
    internal sealed class Stage04BossSculpt
    {
        private readonly List<Vector3> corners = new(420), normals = new(420);
        private readonly List<Color> paint = new(420);
        private readonly List<int> topology = new(420);
        private static Material skin;

        internal static Transform Joint(Transform parent, string name, Vector3 rest)
        {
            Transform bone = new GameObject(name).transform;
            bone.SetParent(parent, false);
            bone.localPosition = rest;
            return bone;
        }

        internal static Color Tone(Color ink, float light) =>
            new(Mathf.Clamp01(ink.r * light), Mathf.Clamp01(ink.g * light), Mathf.Clamp01(ink.b * light), ink.a);

        internal MeshRenderer Attach(Transform parent, string name)
        {
            if (corners.Count == 0)
                return null;
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetColors(paint);
            mesh.SetTriangles(topology, 0, true);
            var view = Joint(parent, name, Vector3.zero);
            view.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var render = view.gameObject.AddComponent<MeshRenderer>();
            if (SharedSkin != null)
                render.sharedMaterial = SharedSkin;
            render.shadowCastingMode = ShadowCastingMode.Off;
            render.receiveShadows = false;
            var owned = parent.GetComponentInParent<Stage04BossMeshLease>(true);
            if (owned == null)
                owned = parent.gameObject.AddComponent<Stage04BossMeshLease>();
            owned.Own(mesh);
            return render;
        }

        internal static Material SharedSkin
        {
            get
            {
                if (skin != null)
                    return skin;
                Shader shader = Resources.Load<Shader>("Stage04BossSkin");
                if (shader == null)
                    shader = Resources.Load<Shader>("ExpansionItemProp");
                if (shader == null)
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null)
                    skin = new Material(shader) { hideFlags = HideFlags.DontSave, name = "CHILDHOOD II boss material" };
                return skin;
            }
        }

        internal void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 toward, Color ink)
        {
            Vector3 face = Vector3.Cross(b - a, c - a);
            float area = face.sqrMagnitude;
            if (area < 1E-12f)
                return;
            if (Vector3.Dot(face, toward) < 0f)
            {
                (b, c) = (c, b);
                face = -face;
            }
            face *= 1f / Mathf.Sqrt(area);
            topology.Add(corners.Count);
            topology.Add(corners.Count + 1);
            topology.Add(corners.Count + 2);
            corners.Add(a);
            corners.Add(b);
            corners.Add(c);
            for (int i = 0; i < 3; i++)
            {
                normals.Add(face);
                paint.Add(ink);
            }
        }

        internal void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward, Color ink)
        {
            Triangle(a, b, c, toward, ink);
            Triangle(a, c, d, toward, ink);
        }

        internal void Box(Vector3 center, Vector3 dims, Color color)
        {
            Vector3 x = Vector3.right * (dims.x * .5f), y = Vector3.up * (dims.y * .5f),
                z = Vector3.forward * (dims.z * .5f);
            Vector3 a = center - x - y - z, b = center + x - y - z, c = center + x + y - z,
                d = center - x + y - z;
            Vector3 e = a + 2f * z, f = b + 2f * z, g = c + 2f * z, h = d + 2f * z;
            Face(a, b, c, d, -z, Tone(color, .75f));
            Face(e, f, g, h, z, color);
            Face(a, e, h, d, -x, Tone(color, .79f));
            Face(b, f, g, c, x, Tone(color, .89f));
            Face(d, c, g, h, y, Tone(color, 1.12f));
            Face(a, b, f, e, -y, Tone(color, .72f));
        }

        internal void Orb(Vector3 center, Vector3 radii, Color color, int sides = 10, int rings = 6, float asym = 0f)
        {
            for (int lat = 0; lat < rings; lat++)
            for (int lon = 0; lon < sides; lon++)
            {
                Vector3 a = Skin(lon, lat), b = Skin(lon + 1, lat),
                    c = Skin(lon + 1, lat + 1), d = Skin(lon, lat + 1);
                Vector3 outward = (a + b + c + d) * .25f - center;
                Color facet = Tone(color, .84f + .17f * Noise(lon, lat));
                Triangle(a, b, c, outward, facet);
                Triangle(a, c, d, outward, Tone(facet, .94f + .12f * Noise(lat + 2, lon)));
            }
            Vector3 Skin(int x, int y)
            {
                float u = (x % sides) * 2f * Mathf.PI / sides;
                float v = Mathf.PI * y / rings;
                float oval = Mathf.Sin(v);
                float ripple = 1f + (Noise(x % sides, y) - .55f) * asym;
                float cut = oval * ripple;
                return center + new Vector3(Mathf.Cos(u) * cut * radii.x + asym * .25f * radii.x * Mathf.Cos(v),
                    Mathf.Cos(v) * radii.y, Mathf.Sin(u) * cut * radii.z);
            }
        }

        internal void Rod(Vector3 from, Vector3 to, float ra, float rb, Color color, int sides = 8)
        {
            Vector3 axis = (to - from).normalized;
            if (axis.sqrMagnitude < .5f)
                return;
            Axes(axis, out var u, out var v);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Polar(u, v, i, sides), b = Polar(u, v, i + 1, sides);
                Face(from + a * ra, from + b * ra, to + b * rb, to + a * rb, a + b,
                    Tone(color, .82f + .23f * Noise(i, sides)));
                Triangle(from, from + a * ra, from + b * ra, -axis, Tone(color, .76f));
                Triangle(to, to + a * rb, to + b * rb, axis, color);
            }
        }

        internal void Torus(Vector3 center, Vector3 axis, float radius, float tube, Color color, int spans = 12, int sides = 5)
        {
            axis = axis.normalized;
            Axes(axis, out var u, out var v);
            for (int i = 0; i < spans; i++)
            {
                Vector3 a = Polar(u, v, i, spans), b = Polar(u, v, i + 1, spans);
                Vector3 aMid = center + a * radius, bMid = center + b * radius;
                for (int j = 0; j < sides; j++)
                {
                    Vector3 c = Polar(a, axis, j, sides), d = Polar(a, axis, j + 1, sides),
                        e = Polar(b, axis, j, sides), f = Polar(b, axis, j + 1, sides);
                    Face(aMid + c * tube, bMid + e * tube, bMid + f * tube, aMid + d * tube,
                        c + d + e + f, Tone(color, .84f + .17f * Noise(i, j)));
                }
            }
        }

        // Convex or star-shaped XY silhouette, extruded toward the back (+Z is the face).
        internal void Plate(Vector2[] outline, float front, float depth, Color color)
        {
            if (outline.Length < 3)
                return;
            Vector2 middle = Vector2.zero;
            for (int i = 0; i < outline.Length; i++)
                middle += outline[i];
            middle /= outline.Length;
            Vector3 z = Vector3.forward * depth;
            Vector3 center = new(middle.x, middle.y, front);
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 v = outline[i], w = outline[(i + 1) % outline.Length];
                Vector3 a = new(v.x, v.y, front), b = new(w.x, w.y, front);
                Triangle(center, a, b, Vector3.forward, Tone(color, .93f + .09f * Noise(i, 2)));
                Triangle(center - z, a - z, b - z, Vector3.back, Tone(color, .74f));
                Face(a, b, b - z, a - z, (a + b) * .5f - center, Tone(color, .69f + .16f * Noise(i, 3)));
            }
        }

        private static void Axes(Vector3 axis, out Vector3 u, out Vector3 v)
        {
            u = Vector3.Cross(Mathf.Abs(axis.y) > .91f ? Vector3.forward : Vector3.up, axis).normalized;
            v = Vector3.Cross(axis, u);
        }

        private static Vector3 Polar(Vector3 u, Vector3 v, int step, int count)
        {
            float a = step * (2f * Mathf.PI / count);
            return u * Mathf.Cos(a) + v * Mathf.Sin(a);
        }

        private static float Noise(int a, int b) => ((a * 71 + b * 97 + (a + 9) * (b + 3) * 17) & 127) / 127f;
    }

    [DisallowMultipleComponent]
    internal sealed class Stage04BossMeshLease : MonoBehaviour
    {
        private readonly List<Mesh> owned = new(24);
        internal void Own(Mesh mesh) => owned.Add(mesh);
        private void OnDestroy()
        {
            foreach (Mesh mesh in owned)
                if (mesh != null)
                    Destroy(mesh);
        }
    }
}

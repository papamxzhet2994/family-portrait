using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    // One dynamic, opaque mesh for the entire volley. Local up is the arena normal.
    internal sealed class BigMouthFangs
    {
        private const int Sides = 7;
        private static readonly Vector2[] Section =
        {
            new(-.88f, -.67f), new(.32f, -.93f), new(.89f, -.62f), new(1f, .29f),
            new(.54f, .86f), new(-.54f, .91f), new(-1f, .21f)
        };
        private static readonly float[] Heights = { 0, .20f, .51f, .84f, 1f };
        private static readonly float[] Widths = { .63f, .90f, 1f, .79f, .38f };
        private readonly List<Vector3> vertices = new(2048);
        private readonly List<Vector2> uv = new(2048);
        private readonly List<int> indices = new(10000);
        private readonly List<Color32> colors = new(2048);
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private Color32 root, tip;

        internal BigMouthFangs(Transform anchor, Material enamel)
        {
            var teeth = new GameObject("Enamel and roots", typeof(MeshFilter), typeof(MeshRenderer));
            teeth.transform.SetParent(anchor, false);
            mesh = new Mesh { name = "Big Mouth · dentition" };
            mesh.MarkDynamic();
            teeth.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer = teeth.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = enamel;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
        }

        internal void Begin()
        {
            vertices.Clear();
            indices.Clear();
            colors.Clear();
            uv.Clear();
            root = CombatVisuals.Hazard(new Color(.78f, .065f, .045f));
            tip = new Color(1f, .88f, .69f);
        }

        internal void Grow(Vector3 origin, Vector3 inward, float height, float halfWidth, float bend, int seed)
        {
            if (height <= .012f) return;
            Vector3 side = Vector3.Cross(Vector3.up, inward);
            // Broken molars have a broad cupped crown. The longer canines twist toward the bite.
            bool molar = seed % 5 <= 1;
            float tilt = Mathf.Sin(3.49f * seed + .3f);
            float lean = tilt * halfWidth * .81f;
            float chip = seed % 3 == 0 ? .32f : .08f;
            float crownWidth = molar ? .96f : seed % 5 == 3 ? .55f : .20f;
            halfWidth *= molar ? 1.24f : .93f;
            height *= molar ? .81f : 1f;
            var ivory = Color32.Lerp(tip, new Color(.56f, .32f, .19f), .19f + .18f * tilt);
            int start = vertices.Count;
            for (int j = 0; j < Heights.Length; j++)
            {
                float t = Heights[j];
                float radius = (j == 4 ? crownWidth : molar && j == 3 ? 1.14f : Widths[j]) * halfWidth;
                Vector3 center = origin + inward * (bend * t * t) + side * (lean * t);
                float twist = tilt * t * .61f;
                Vector3 lateral = side * Mathf.Cos(twist) + inward * Mathf.Sin(twist);
                Vector3 depth = Vector3.Cross(lateral, Vector3.up);
                Color32 shade = Color32.Lerp(root, ivory, Mathf.SmoothStep(0f, 1f, (t - .13f) * 2.45f));
                for (int i = 0; i < Sides; ++i)
                {
                    Vector2 corner = Section[i];
                    float crown = j == 4 ? (i == seed % Sides ? 1f - chip : .97f + corner.x * tilt * .12f) : 1f;
                    vertices.Add(center + lateral * (corner.x * radius) + depth * (corner.y * radius * .76f)
                        + Vector3.up * (t * height * crown));
                    uv.Add(new Vector2(corner.x + seed * 1.37f, t));
                    colors.Add(j == 1 && (i + seed) % 3 == 0 ? (Color32)new Color(.18f,.035f,.025f) : shade);
                    if (j == 0) continue;
                    int a = start + (j - 1) * Sides + i;
                    int b = start + (j - 1) * Sides + (i + 1) % Sides;
                    Face(a, a + Sides, b);
                    Face(b, a + Sides, b + Sides);
                }
            }
            int pit = vertices.Count;
            int cap = pit - Sides;
            vertices.Add(origin + inward * bend + side * lean + Vector3.up * (height * (molar ? .83f : 1.02f)));
            uv.Add(new Vector2(seed * 1.37f, 1));
            colors.Add(molar ? (Color32)new Color(.24f, .11f, .07f) : ivory);
            for (int i = 0; i < Sides; ++i)
                Face(pit, cap + (i + 1) % Sides, cap + i);
        }

        private void Face(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        internal void Upload()
        {
            if (vertices.Count == 0) { Hide(); return; }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            renderer.enabled = true;
        }

        internal void Hide() => renderer.enabled = false;
        internal void Release() => Object.Destroy(mesh);
    }
}

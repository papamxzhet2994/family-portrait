using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Combat
{
    internal sealed class AttackEffectMesh
    {
        internal enum Brush { Flat, Ink, Dust, Refraction, PackSmoke, PackSpark, PackSlash, PackTrace }

        private static Material warning;
        private readonly List<Vector3> vertices;
        private readonly List<Color> colors;
        private readonly List<Vector4> coordinates;
        private readonly List<int> indices;
        private readonly Mesh mesh;
        private readonly MeshRenderer surface;
        private readonly bool hazard;
        private bool safe;
        private AttackSolids solids;
        private readonly Material solidFinish;
        internal AttackSolids Solids(Matrix4x4 frame, float strength)
        {
            if (solids == null)
            {
                solids = new AttackSolids(vertices,colors,coordinates,new List<int>(4096));
                surface.sharedMaterials = new[] { warning, solidFinish ? solidFinish : AttackSolids.Finish };
            }
            solids.Frame = frame;
            solids.Strength = strength;
            return solids;
        }

        internal AttackEffectMesh(Component owner, string name, int capacity = 512, bool hazard = false,
            Material solidFinish = null, Mesh reuse = null)
        {
            this.solidFinish = solidFinish;
            this.hazard = hazard;
            vertices = new List<Vector3>(capacity);
            colors = new List<Color>(capacity);
            coordinates = new List<Vector4>(capacity);
            indices = new List<int>(capacity * 2);
            mesh = reuse ? reuse : new Mesh { name = name };
            mesh.MarkDynamic();
            owner.GetComponent<MeshFilter>().sharedMesh = mesh;
            surface = owner.GetComponent<MeshRenderer>();
            // All enemy tells use the same material. A cold Resources lookup for
            // every cue on every actor is particularly expensive in the editor.
            if (!warning) warning = Resources.Load<Material>("Stage02EnemyWarning");
            surface.sharedMaterial = warning;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = solidFinish != null;
            Hide();
        }

        internal void Begin(bool safe = false)
        {
            this.safe = safe;
            vertices.Clear();
            colors.Clear();
            coordinates.Clear();
            indices.Clear();
            solids?.Indices.Clear();
        }

        internal void Upload()
        {
            if ((indices.Count == 0 && (solids == null || solids.Indices.Count == 0)) || surface.sharedMaterial == null)
            {
                Hide();
                return;
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, coordinates);
            mesh.subMeshCount = solids == null ? 1 : 2;
            mesh.SetTriangles(indices, 0, solids == null);
            if (solids != null) mesh.SetTriangles(solids.Indices,1,true);
            if (solidFinish) mesh.RecalculateNormals();
            surface.enabled = true;
        }

        internal void Hide() => surface.enabled = false;
        internal void Release() => Object.Destroy(mesh);

        internal void Line(Vector3 start, Vector3 end, float width, Color color,
            Brush brush = Brush.Flat) => Ribbon(start, end, width, width, color, color, Vector3.up, brush);

        internal void Ribbon(Vector3 start, Vector3 end, float startWidth, float endWidth,
            Color near, Color far, Vector3 normal, Brush brush = Brush.Ink, float bend = 0f)
        {
            Vector3 across = Vector3.Cross(end - start, normal);
            if (across.sqrMagnitude < .000001f)
                return;
            across.Normalize();
            Vector3 a = across * (startWidth * .5f);
            Vector3 b = across * (endWidth * .5f);
            // A stable dark backing makes the contour readable on pale boards without a bloom flash.
            float edge = hazard ? CombatVisuals.DangerEdge : 0f;
            if (edge > 0f && (brush is Brush.Flat or Brush.Ink) && Mathf.Max(near.a, far.a) > .22f)
            {
                float width = 1f + .72f * edge;
                Color shadow = new(.055f, .043f, .035f, Mathf.Max(near.a, far.a) * edge);
                Quad(start - a * width, start + a * width, end + b * width, end - b * width, shadow, shadow);
            }
            Quad(start - a, start + a, end + b, end - b, near, far, brush, bend);
        }

        internal void Stamp(Vector3 center, Vector3 axis, Vector3 lift, Color ink, Brush brush)
            => Quad(center - axis - lift, center + axis - lift, center + axis + lift,
                center - axis + lift, ink, ink, brush);

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color near, Color far,
            Brush brush = Brush.Flat, float bend = 0f)
        {
            if (brush == Brush.Refraction)
            {
                bend *= CombatVisuals.Flash(.15f) * CombatVisuals.Density;
                if (bend <= .001f)
                    return;
            }
            int index = vertices.Count;
            Vertex(a, near, 0f, 0f, brush, bend);
            Vertex(b, near, 1f, 0f, brush, bend);
            Vertex(c, far, 1f, 1f, brush, bend);
            Vertex(d, far, 0f, 1f, brush, bend);
            indices.Add(index);
            indices.Add(index + 1);
            indices.Add(index + 2);
            indices.Add(index);
            indices.Add(index + 2);
            indices.Add(index + 3);
        }

        internal void Triangle(Vector3 a, Vector3 b, Vector3 c, Color baseInk, Color tipInk)
        {
            int index = vertices.Count;
            Vertex(a, baseInk, 0f, 0f, Brush.Flat, 0f);
            Vertex(b, baseInk, 1f, 0f, Brush.Flat, 0f);
            Vertex(c, tipInk, .5f, 1f, Brush.Flat, 0f);
            indices.Add(index);
            indices.Add(index + 1);
            indices.Add(index + 2);
        }

        private void Vertex(Vector3 position, Color color, float u, float v, Brush brush, float bend)
        {
            vertices.Add(position);
            colors.Add(!hazard ? color : safe ? CombatVisuals.Safe(color) : CombatVisuals.Hazard(color));
            coordinates.Add(new Vector4(u, v, (float)brush, bend));
        }

        internal static Color Ink(Color color, float alpha) => new(color.r, color.g, color.b, alpha);
    }
}

using System.Collections.Generic;
using FamilyPortrait.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class NoSignalCue : MonoBehaviour
    {
        [SerializeField] private Material ribbon;
        private readonly List<Vector3> vertices = new(400);
        private readonly List<int> indices = new(608);
        private readonly List<Color> colors = new(400);
        private Mesh mesh;
        private MeshRenderer surface;
        private Material temporary;
        private float height;

        private void Awake()
        {
            surface = GetComponent<MeshRenderer>();
            if (ribbon != null)
                surface.sharedMaterial = ribbon;
            else if (surface.sharedMaterial == null &&
                Shader.Find("FamilyPortrait/ScreamRibbon") is Shader shader)
            {
                temporary = new Material(shader);
                surface.sharedMaterial = temporary;
            }
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            mesh = new Mesh { name = "No Signal · danger layout" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            Clear();
        }

        public void Clear()
        {
            if (surface != null)
                surface.enabled = false;
        }

        internal void Draw(NoSignalAttack mode, Rect area, Vector2 origin, Vector2 facing, Vector2 cableEnd,
            float floor, float progress, bool conducting, bool flipped, float cableWidth, int channel)
        {
            if (mesh == null)
                return;
            vertices.Clear(); colors.Clear(); indices.Clear();
            float t = Mathf.Clamp01(progress);
            float gain = AudioPreferences.ReducedFlashes ? .69f : .89f;
            var ink = mode switch
            {
                NoSignalAttack.Static => new Color(.57f, .84f, .72f),
                NoSignalAttack.Broadcast => new Color(.96f, .66f, .29f),
                _ => new Color(.90f, .49f, .43f)
            };
            ink.a = gain * (conducting ? .88f : Mathf.Lerp(.56f, .79f, t));
            Color fill = new(ink.r, ink.g, ink.b, ink.a * (conducting ? .29f : .13f));
            height = floor + .041f;
            if (mode == NoSignalAttack.Static)
            {
                for (int i = 0; i < 4; i++)
                {
                    Rect tile = NoSignalPattern.Tile(area, i, flipped);
                    if (channel == 1 && (i == 0 || i == 3))
                        continue;
                    Patch(tile, ink, fill);
                    for (int z = 1; z < 5; z++)
                    {
                        float dz = Mathf.Lerp(tile.yMin, tile.yMax, z / 5f);
                        Line(new Vector2(tile.xMin + .12f, dz), new Vector2(tile.xMax - .12f, dz), .027f, ink * .61f);
                    }
                }
            }
            else if (mode == NoSignalAttack.Broadcast)
            {
                Vector2 left = Rotate(facing, -29f);
                Vector2 right = Rotate(facing, 29f);
                Vector2 begin = NoSignalPattern.ClampInside(area, origin);
                Vector2 a = NoSignalPattern.ClampInside(area, begin + left * 10f);
                Vector2 b = NoSignalPattern.ClampInside(area, begin + right * 10f);
                Triangle(begin, a, b, fill);
                Line(begin, a, .058f, ink);
                Line(begin, b, .058f, ink);
                for (int i = 1; i < 5; i++)
                {
                    float f = i * .2f;
                    Vector2 head = NoSignalPattern.ClampInside(area, begin + facing * (1f + 9f * f));
                    Vector2 arm = new(-facing.y, facing.x);
                    float wing = .21f + f * 1.12f;
                    Line(head - arm * wing - facing * wing * .46f, head, .071f, ink);
                    Line(head, head + arm * wing - facing * wing * .46f, .071f, ink);
                }
            }
            else
            {
                Vector2 heading = (cableEnd - origin).normalized;
                Vector2 side = new Vector2(-heading.y, heading.x) * cableWidth;
                Quad(origin - side, origin + side, cableEnd + side, cableEnd - side, fill);
                Line(origin - side, cableEnd - side, .044f, ink);
                Line(origin + side, cableEnd + side, .044f, ink);
                if (conducting)
                {
                    float length = Vector2.Distance(origin, cableEnd);
                    Vector2 previous = origin;
                    for (int i = 1; i <= 14; i++)
                    {
                        float u = i / 14f;
                        Vector2 next = origin + heading * length * u + side * (.48f * Mathf.Sin(u * 30f)) *
                            Mathf.Sin(Mathf.PI * u);
                        Line(previous, next, .14f * (1f - .6f * u), ink);
                        previous = next;
                    }
                }
                else
                {
                    for (int i = 1; i < 9; i++)
                    {
                        float u = i / 9f;
                        Vector2 start = Vector2.Lerp(origin, cableEnd, u);
                        Line(start, start + side * ((i & 1) == 0 ? 1f : -1f) + heading * .29f, .044f, ink);
                    }
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, true);
            surface.enabled = true;
        }

        private void Patch(Rect tile, Color outline, Color fill)
        {
            Vector2 a = tile.min, b = new(tile.xMax, tile.yMin), c = tile.max, d = new(tile.xMin, tile.yMax);
            Quad(a, b, c, d, fill);
            Line(a, b, .067f, outline); Line(b, c, .067f, outline);
            Line(c, d, .067f, outline); Line(d, a, .067f, outline);
        }

        private void Line(Vector2 a, Vector2 b, float width, Color ink)
        {
            Vector2 step = (b - a).normalized;
            Vector2 offset = new Vector2(-step.y, step.x) * (width * .5f);
            Quad(a - offset, a + offset, b + offset, b - offset, ink);
        }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int i = vertices.Count;
            Point(a, tint); Point(b, tint); Point(c, tint); Point(d, tint);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int i = vertices.Count;
            Point(a, tint); Point(b, tint); Point(c, tint);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
        }

        private void Point(Vector2 point, Color tint)
        {
            vertices.Add(transform.InverseTransformPoint(new Vector3(point.x, height, point.y)));
            colors.Add(tint);
        }

        private static Vector2 Rotate(Vector2 value, float degrees)
        {
            float t = degrees * Mathf.Deg2Rad, c = Mathf.Cos(t), s = Mathf.Sin(t);
            return new Vector2(value.x * c - value.y * s, value.x * s + value.y * c);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (temporary != null) Destroy(temporary);
        }
    }
}

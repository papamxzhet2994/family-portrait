using System.Collections.Generic;
using FamilyPortrait.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    internal enum CuddlesAttack { Hug, Leap, Stomp }

    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MrCuddlesCue : MonoBehaviour
    {
        [SerializeField] private Material ribbon;
        private Mesh mesh;
        private MeshRenderer surface;
        private readonly List<Vector3> vertices = new(450);
        private readonly List<int> indices = new(650);
        private readonly List<Color> colors = new(450);
        private float height;

        private void Awake()
        {
            surface = GetComponent<MeshRenderer>();
            if (ribbon != null)
                surface.sharedMaterial = ribbon;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            mesh = new Mesh { name = "Cuddles · sewn warning lines" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            Clear();
        }

        public void Clear()
        {
            if (surface != null)
                surface.enabled = false;
        }

        internal void Draw(CuddlesAttack attack, Vector3 start, Vector3 end, float radius, bool active, bool second, float phase)
        {
            vertices.Clear(); indices.Clear(); colors.Clear();
            float level = AudioPreferences.ReducedFlashes ? .61f : .89f;
            float fraction = Mathf.Clamp01(phase);
            Color ink = new(.93f, .52f, .39f, level);
            Color fill = new(.76f, .35f, .27f, level * (active ? .32f : .12f));
            var a = new Vector2(start.x, start.z);
            var b = new Vector2(end.x, end.z);
            height = start.y + .044f;
            switch (attack)
            {
                case CuddlesAttack.Hug:
                {
                    Vector2 aim = (b - a).normalized;
                    Vector2 normal = new Vector2(-aim.y, aim.x) * radius;
                    Quad(a - normal, a + normal, b + normal, b - normal, fill);
                    Bar(a - normal, b - normal, .057f, ink);
                    Bar(a + normal, b + normal, .057f, ink);
                    for (int i = 1; i < 7; i++)
                    {
                        Vector2 mark = Vector2.Lerp(a, b, i / 7f);
                        Bar(mark - normal * .74f - aim * .34f, mark, .052f, ink);
                        Bar(mark + normal * .74f - aim * .34f, mark, .052f, ink);
                    }
                    break;
                }
                case CuddlesAttack.Leap:
                    Ring(b, 0f, radius, fill);
                    Ring(b, radius - .092f, radius, ink);
                    Ring(b, Mathf.Lerp(radius, .2f, fraction) - .07f, Mathf.Lerp(radius, .2f, fraction), ink * .68f);
                    Bar(b - Vector2.right * .24f, b + Vector2.right * .24f, .09f, ink);
                    Bar(b - Vector2.up * .24f, b + Vector2.up * .24f, .09f, ink);
                    break;
                default:
                    Ring(a, 0f, radius, second && active ? fill * .40f : fill);
                    Ring(a, radius - .09f, radius, second && active ? ink * .40f : ink);
                    if (radius < 2.2f)
                    {
                        const float outer = 4.18f;
                        Ring(a, 2.25f, outer, second && active ? fill : fill * .63f);
                        Ring(a, 2.25f, 2.31f, ink * .72f);
                        Ring(a, outer - .08f, outer, ink * .72f);
                    }
                    break;
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, true);
            surface.enabled = true;
        }

        private void Ring(Vector2 center, float inner, float outer, Color tint)
        {
            const int segments = 32;
            for (int i = 0; i < segments; i++)
            {
                float a = i * 2f * Mathf.PI / segments, b = (i + 1) * 2f * Mathf.PI / segments;
                Vector2 x = new(Mathf.Cos(a), Mathf.Sin(a)), y = new(Mathf.Cos(b), Mathf.Sin(b));
                Quad(center + x * inner, center + y * inner, center + y * outer, center + x * outer, tint);
            }
        }

        private void Bar(Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 aim = (b - a).normalized;
            Vector2 n = new Vector2(-aim.y, aim.x) * (width * .5f);
            Quad(a - n, a + n, b + n, b - n, tint);
        }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int i = vertices.Count;
            Point(a, tint); Point(b, tint); Point(c, tint); Point(d, tint);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        private void Point(Vector2 point, Color tint)
        {
            vertices.Add(transform.InverseTransformPoint(new Vector3(point.x, height, point.y)));
            colors.Add(tint);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}

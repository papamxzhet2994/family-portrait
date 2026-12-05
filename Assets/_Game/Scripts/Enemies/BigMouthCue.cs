using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed class BigMouthCue : MonoBehaviour
    {
        private readonly List<Vector3> vertices = new(160);
        private readonly List<Color> colors = new(160);
        private readonly List<int> indices = new(240);
        private Mesh mesh;
        private MeshRenderer surface;
        private Bounds arena;

        private void Awake()
        {
            mesh = new Mesh { name = "Big Mouth attack marks" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            surface = GetComponent<MeshRenderer>();
            surface.sharedMaterial = Resources.Load<Material>("Stage02EnemyWarning");
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            Hide();
        }

        internal void Draw(BigMouthAttack attack, Vector3 origin, Vector3 forward,
            float distance, float radiusOrAngle, float[] angles, Bounds room, bool locked = true)
        {
            arena = room;
            transform.SetPositionAndRotation(origin + .075f * Vector3.up, Quaternion.LookRotation(forward));
            ResetGeometry();
            switch (attack)
            {
                case BigMouthAttack.Shout:
                    Color red = locked ? new(.97f, .29f, .23f, .72f) : new(.94f, .60f, .36f, .39f);
                    Vector3 last = Point(-radiusOrAngle, distance);
                    Line(Vector3.zero, last, .056f, red);
                    for (int i = 1; i <= 16; ++i)
                    {
                        Vector3 next = Point(Mathf.Lerp(-radiusOrAngle, radiusOrAngle, i / 16f), distance);
                        Line(last, next, .046f, red);
                        Triangle(Vector3.zero, last, next, new Color(red.r, red.g, red.b, .12f));
                        last = next;
                    }
                    Line(Vector3.zero, last, .056f, red);
                    break;
                case BigMouthAttack.Bite:
                    Color pale = new(.95f, .74f, .49f, .66f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = radiusOrAngle * side;
                        Line(new Vector3(x, 0, 0), new Vector3(x, 0, distance), .052f, pale);
                    }
                    for (int i = 1; i <= 4; i++)
                    {
                        float z = distance * i / 4f;
                        Line(new Vector3(-.25f, 0f, z - .24f), new Vector3(0f, 0f, z), .055f, pale);
                        Line(new Vector3(.25f, 0f, z - .24f), new Vector3(0f, 0f, z), .055f, pale);
                    }
                    break;
                default:
                    Color ink = attack switch
                    {
                        BigMouthAttack.Outburst => new(1f, .64f, .21f, .75f),
                        BigMouthAttack.Laughter => new(.95f, .43f, .70f, .75f),
                        _ => new(.94f, .47f, .23f, .75f)
                    };
                    foreach (float angle in angles)
                    {
                        for (int i = 1; i <= 4; i++)
                            Line(Point(angle, distance * (i - .60f) / 4f),
                                Point(angle, distance * i / 4f), .047f, ink);
                    }
                    break;
            }
            Upload();
        }

        internal void ShowShoutFront(float depth, float angle)
        {
            ResetGeometry();
            Vector3 last = Point(-angle, depth);
            Color red = new(1f, .52f, .26f, .88f);
            for (int i = 1; i <= 16; ++i)
            {
                float a = Mathf.Lerp(-angle, angle, i / 16f);
                Vector3 next = Point(a, depth);
                Line(last, next, .11f, red);
                Line(last + Vector3.up * .32f, next + Vector3.up * .32f, .079f,
                    new Color(red.r, red.g, red.b, .58f));
                last = next;
            }
            Upload();
        }

        private void ResetGeometry()
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();
        }

        private void Upload()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            surface.enabled = surface.sharedMaterial != null;
        }

        internal void Hide() => surface.enabled = false;

        private Vector3 Point(float degrees, float depth)
        {
            Vector3 localDirection = Quaternion.AngleAxis(degrees, Vector3.up) * Vector3.forward;
            Vector3 direction = transform.TransformDirection(localDirection);
            Vector3 origin = transform.position;
            Vector3 minimum = arena.min + Vector3.one * .12f;
            Vector3 maximum = arena.max - Vector3.one * .12f;
            float x = LimitAxis(origin.x, direction.x, minimum.x, maximum.x);
            float z = LimitAxis(origin.z, direction.z, minimum.z, maximum.z);
            return localDirection * Mathf.Clamp(depth, 0f, Mathf.Min(x, z));
        }

        private static float LimitAxis(float start, float direction, float minimum, float maximum)
        {
            if (Mathf.Abs(direction) < .001f)
                return float.PositiveInfinity;
            return Mathf.Max(0f, ((direction > 0f ? maximum : minimum) - start) / direction);
        }

        private void Line(Vector3 from, Vector3 to, float width, Color tint)
        {
            Vector3 side = Vector3.Cross(to - from, Vector3.up).normalized * (width * .5f);
            Triangle(from - side, from + side, to + side, tint);
            Triangle(from - side, to + side, to - side, tint);
        }

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color tint)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            colors.Add(tint);
            colors.Add(tint);
            colors.Add(tint);
            indices.Add(start);
            indices.Add(start + 1);
            indices.Add(start + 2);
        }

        private void OnDestroy() => Destroy(mesh);
    }
}

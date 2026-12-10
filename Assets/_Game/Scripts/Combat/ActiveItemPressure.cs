using FamilyPortrait.Childhood;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Combat
{
    // Five reusable procedural traces, rendered using the project's existing pressure shader.
    internal sealed class ActiveItemPressure : MonoBehaviour
    {
        private const int Segments = 32, Layers = 3, PoolSize = 5;

        private sealed class Trace
        {
            public Mesh Mesh;
            public Transform Node;
            public Transform Follow;
            public Vector3 Origin;
            public ActiveItemKind Kind;
            public float Start, End, Radius;
            public readonly Vector3[] Points = new Vector3[(Segments + 1) * 2 * Layers];
            public readonly Color32[] Tints = new Color32[(Segments + 1) * 2 * Layers];
        }

        private readonly Trace[] pool = new Trace[PoolSize];
        private int cursor;

        internal void Configure(Material material)
        {
            int[] indices = new int[Layers * Segments * 6];
            for (int j = 0; j < Layers; ++j)
                for (int i = 0; i < Segments; ++i)
                {
                    int a = (j * (Segments + 1) + i) * 2;
                    int t = (j * Segments + i) * 6;
                    indices[t] = a;
                    indices[t + 1] = a + 1;
                    indices[t + 2] = a + 2;
                    indices[t + 3] = a + 1;
                    indices[t + 4] = a + 3;
                    indices[t + 5] = a + 2;
                }
            var emptyUvs = new Vector4[(Segments + 1) * 2 * Layers];
            for (int i = 0; i < pool.Length; ++i)
            {
                var node = new GameObject("Active pressure trace", typeof(MeshFilter), typeof(MeshRenderer));
                node.transform.SetParent(transform, true);
                var mesh = new Mesh { name = "Item pressure strip" };
                mesh.MarkDynamic();
                var trace = new Trace { Mesh = mesh, Node = node.transform };
                pool[i] = trace;
                mesh.vertices = trace.Points;
                mesh.SetUVs(0, emptyUvs);
                mesh.SetTriangles(indices, 0, false);
                node.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = node.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterial = material;
                node.SetActive(false);
            }
        }

        internal void Trigger(ActiveItemKind kind, Vector3 at, float radius, Transform follow)
        {
            var trace = pool[cursor];
            cursor = (cursor + 1) % pool.Length;
            trace.Kind = kind;
            trace.Start = Time.time;
            trace.End = trace.Start + (kind == ActiveItemKind.PanicButton ? .53f : .65f);
            trace.Radius = Mathf.Clamp(radius, .5f, 7f);
            // Protection/utility adornments frame the character; they are not target areas.
            if (kind is ActiveItemKind.ComfortBlanket or ActiveItemKind.CassetteRewind or ActiveItemKind.OldPhotograph)
                trace.Radius = Mathf.Min(trace.Radius, 1.65f);
            trace.Follow = follow;
            trace.Origin = at;
            trace.Node.SetPositionAndRotation(at, Quaternion.identity);
            trace.Node.gameObject.SetActive(true);
            Draw(trace, .02f);
        }

        internal void Clear()
        {
            foreach (var trace in pool)
                if (trace != null)
                    trace.Node.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
                return;
            foreach (var trace in pool)
            {
                if (trace == null || !trace.Node.gameObject.activeSelf)
                    continue;
                if (Time.time >= trace.End)
                {
                    trace.Node.gameObject.SetActive(false);
                    continue;
                }
                trace.Node.SetPositionAndRotation(trace.Follow != null ? trace.Follow.position : trace.Origin,
                    Quaternion.identity);
                Draw(trace, Mathf.InverseLerp(trace.Start, trace.End, Time.time));
            }
        }

        private static void Draw(Trace trace, float progress)
        {
            var palette = trace.Kind switch
            {
                ActiveItemKind.PanicButton => new Color32(244, 139, 102, 255),
                ActiveItemKind.BrokenMegaphone => new Color32(236, 191, 107, 255),
                ActiveItemKind.CassetteRewind => new Color32(173, 155, 218, 255),
                ActiveItemKind.DeadSilence => new Color32(128, 183, 199, 255),
                ActiveItemKind.ComfortBlanket => new Color32(220, 147, 159, 255),
                ActiveItemKind.EmergencyBattery => new Color32(217, 220, 140, 255),
                ActiveItemKind.OldPhotograph => new Color32(210, 170, 124, 255),
                _ => new Color32(167, 146, 207, 255)
            };
            Color32 safeTint = CombatVisuals.Safe(palette);
            for (int layer = 0; layer < Layers; ++layer)
            {
                float t = Mathf.Clamp01((progress - layer * .07f) / .86f);
                float rise = t * t * (3f - 2f * t);
                float fade = 1f - t;
                var color = safeTint;
                color.a = (byte)(255f * fade * (1f - layer * .17f) *
                    (.61f * CombatVisuals.Flash(.45f)));
                if (layer >= CombatVisuals.Details(Layers, 1))
                    color.a = 0;
                for (int i = 0; i <= Segments; ++i)
                {
                    float turn = i / (float)Segments;
                    float a = turn * Mathf.PI * 2f;
                    float r = trace.Radius * (.18f + .82f * rise);
                    float offset = .07f + layer * .16f;
                    float width = .028f + .031f * fade;
                    switch (trace.Kind)
                    {
                        case ActiveItemKind.PanicButton: // Expanding pressure rings climb out of the floor.
                            r *= 1f - .13f * layer + .042f * Mathf.Cos(7f * a + layer);
                            offset += rise * (.23f - layer * .04f) * (.8f + .2f * Mathf.Sin(7f * a));
                            width += .038f * fade;
                            break;
                        case ActiveItemKind.BrokenMegaphone:
                            r *= .88f + .25f * Mathf.Cos(3f * a + layer * .48f);
                            offset += .48f + layer * .23f + .09f * Mathf.Sin(a * 3f);
                            break;
                        case ActiveItemKind.CassetteRewind:
                            a += (layer % 2 == 0 ? 1f : -1f) * rise * 2.2f;
                            r *= .70f + .17f * layer + .18f * Mathf.Sin(5f * a);
                            offset += .22f + .62f * (1f - rise) + .22f * Mathf.Cos(2f * a);
                            break;
                        case ActiveItemKind.DeadSilence:
                            r *= .95f - layer * .14f;
                            offset += (1f - rise) * (.84f + layer * .19f);
                            break;
                        case ActiveItemKind.ComfortBlanket:
                            r = trace.Radius * (.62f + .19f * rise - layer * .13f);
                            // Protection curls around Adam's feet rather than covering the body.
                            offset += .05f + layer * .10f + .06f * Mathf.Sin(6f * a);
                            break;
                        case ActiveItemKind.EmergencyBattery:
                            r *= i % 2 == 0 ? 1.08f : .64f;
                            a += t * 1.35f;
                            offset += .16f + .14f * layer + (i % 2 == 0 ? .25f : 0f);
                            break;
                        case ActiveItemKind.OldPhotograph:
                            a += .24f * t;
                            r *= .88f / Mathf.Max(.72f, Mathf.Abs(Mathf.Cos(a)) + Mathf.Abs(Mathf.Sin(a)));
                            offset += .45f + layer * .20f + .37f * rise;
                            break;
                        case ActiveItemKind.FaultySpeaker:
                            r *= 1f - .14f * layer + .16f * Mathf.Cos(3f * a);
                            offset += t * (.37f + layer * .14f);
                            break;
                    }
                    var axis = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    int v = (layer * (Segments + 1) + i) * 2;
                    trace.Points[v] = axis * Mathf.Max(.015f, r - width) + Vector3.up * offset;
                    trace.Points[v + 1] = axis * (r + width) + Vector3.up * (offset + width * .50f);
                    // A soft notch per quadrant leaves the floor visible even when
                    // two effects touch. The outer reach is still drawn in four arcs.
                    float notch = Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(.07f, .29f, Mathf.Abs(Mathf.Sin(turn * Mathf.PI * 4f + layer * .53f))));
                    var lit = color;
                    lit.a = (byte)(color.a * notch);
                    trace.Tints[v] = lit;
                    var edge = lit;
                    edge.a = (byte)(edge.a * .27f);
                    trace.Tints[v + 1] = edge;
                }
            }
            trace.Mesh.vertices = trace.Points;
            trace.Mesh.colors32 = trace.Tints;
            trace.Mesh.bounds = new Bounds(Vector3.up, new Vector3(trace.Radius * 4f, 4f, trace.Radius * 4f));
        }

        private void OnDestroy()
        {
            foreach (var trace in pool)
                if (trace != null)
                    Destroy(trace.Mesh);
        }
    }
}

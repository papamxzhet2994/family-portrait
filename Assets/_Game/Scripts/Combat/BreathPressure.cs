using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Combat
{
    // One dynamic mesh for the entire breath. Incoming wisps fold into the mouth,
    // then a train of uneven pressure fronts travels away along the same axis.
    [DefaultExecutionOrder(80)]
    internal sealed class BreathPressure : MonoBehaviour
    {
        private readonly List<Vector3> points = new(2560);
        private readonly List<Color> colors = new(2560);
        private readonly List<Vector4> displacement = new(2560);
        private readonly List<int> indices = new(7680);
        private Mesh mesh;
        private const float Tau = Mathf.PI * 2f;
        private Color pearl, mist;
        private float drawLength;
        private Transform socket;

        internal static BreathPressure Create(Transform owner, Transform socket, Material material)
        {
            var node = new GameObject("Deep breath · air folds", typeof(MeshFilter), typeof(MeshRenderer));
            node.transform.SetParent(owner, false);
            var view = node.AddComponent<BreathPressure>();
            view.socket = socket;
            view.mesh = new Mesh { name = "Adam · breath fronts" };
            view.mesh.MarkDynamic();
            node.GetComponent<MeshFilter>().sharedMesh = view.mesh;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return view;
        }

        private void LateUpdate()
        {
            // HeroRig finishes its additive chest and neck pose after PlayerCombat samples input.
            if (socket != null)
                transform.position = socket.position;
        }

        private void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }

        internal void Draw(Vector3 mouth, Vector3 heading, float length, float radius, float age, float charge)
        {
            transform.SetPositionAndRotation(mouth, Quaternion.LookRotation(heading, Vector3.up));
            gameObject.SetActive(true);
            points.Clear();
            colors.Clear();
            displacement.Clear();
            indices.Clear();
            pearl = CombatVisuals.Safe(new Color(1f, .87f, .61f));
            mist = CombatVisuals.Safe(new Color(.41f, .85f, .81f));
            drawLength = length;
            if (radius == 0f)
                Inhale(charge);
            else if (length > .04f)
                Exhale(length, radius, age, charge);
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0, displacement);
            mesh.SetTriangles(indices, 0, true);
        }

        private void Inhale(float charge)
        {
            float phase = Time.time * 1.4f;
            int threads = CombatVisuals.Details(9, 4);
            for (int j = 0; j < threads; j++)
            {
                float t = Mathf.Repeat(phase + j * .618f, 1f);
                for (int i = 0; i <= 12; i++)
                {
                    float u = i / 12f;
                    float a = j * 2.4f + .86f * t + u * 1.37f;
                    float distance = (1f - t) * (.44f + .75f * charge) * (1f - .83f * u);
                    Vector3 radial = new(Mathf.Cos(a), Mathf.Sin(a), 0);
                    Vector3 p = (radial * .67f + Vector3.forward) * distance;
                    float fade = Mathf.Sin(t * Mathf.PI) * Mathf.Sin(u * Mathf.PI);
                    Pair(p, radial * (.003f + .018f * fade), charge >= 1f ? pearl : mist,
                        fade * (.47f + charge * .44f), i, default);
                }
            }
            Ring(.22f, .13f + charge * .21f, phase, charge >= 1f ? .95f : .52f, false);
        }

        private void Exhale(float length, float radius, float age, float charge)
        {
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.69f, 1f, age));
            float phase = age * 3.4f;
            int strands = CombatVisuals.Details(7, 3);
            int rings = Mathf.Clamp(Mathf.CeilToInt(length * 1.12f), 2, 12);
            for (int j = 0; j < strands; j++)
            {
                for (int i = 0; i <= 48; i++)
                {
                    float t = i / 48f;
                    float z = t * length;
                    float a = j * Tau / strands + .56f * Mathf.Sin(z * 2.2f - phase * 3f) + z * .7f;
                    Vector3 radial = new(Mathf.Cos(a), Mathf.Sin(a), 0);
                    float r = Width(z, radius) * (.44f + .21f * Mathf.Sin(z * 4f - phase * Tau + j));
                    Vector3 p = Axis(z) + radial * r;
                    float opacity = fade * Mathf.SmoothStep(0f, 1f, (1f - t) * 7f);
                    Pair(p, radial * (.024f + r * .61f), j % 3 == 0 ? pearl : mist,
                        opacity * (.19f + .14f * charge), i, new Vector4(t, 0f, age, .25f));
                }
            }
            for (int i = 0; i < rings; i++)
            {
                float t = (i + Mathf.Repeat(phase, 1f)) / rings;
                float z = length * t;
                Ring(z, Width(z, radius), phase + i, fade * Mathf.Clamp01((1f - t) * 9f), true);
            }
            Ring(length, Width(length, radius) * (1f + age * .28f), phase, fade, true);
        }

        private static Vector3 Axis(float z) => new(0f, -.28f * Mathf.Clamp01(z * .5f), z);
        private static float Width(float z, float radius) => Mathf.Lerp(.095f, radius, Mathf.Clamp01(z * .68f));

        private void Ring(float z, float radius, float phase, float gain, bool outward)
        {
            int steps = CombatVisuals.Details(32, 18);
            for (int i = 0; i <= steps; i++)
            {
                float angle = Tau * i / steps;
                Vector3 n = new(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                float ripple = Mathf.Sin(angle * 3f + phase * 2f) * .064f + Mathf.Cos(angle * 5f - phase * 3f) * .037f;
                // Tilt and deform each crest so a side-on view still reads as a hollow wave.
                float bow = radius * (.53f * n.x + .21f * n.y + ripple * .81f);
                Vector3 center = Axis(z) + n * (radius * (1f + ripple)) + Vector3.forward * bow;
                float crest = .5f + .5f * Mathf.Sin(angle * 2f + phase);
                Vector3 edge = n * (.005f + .014f * crest) + Vector3.forward * (outward ? .014f : .009f);
                Pair(center, edge, Color.Lerp(mist, pearl, crest), gain * (.21f + crest * .54f), i, default);
            }
            if (!outward || CombatVisuals.Density < .2f)
                return;
            for (int i = 0; i <= steps; i++)
            {
                float angle = Tau * i / steps;
                Vector3 n = new(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                Vector3 p = Axis(z) + n * radius * .85f + Vector3.forward * (radius * (.53f * n.x + .21f * n.y));
                Vector3 shift = n * (.05f * gain * CombatVisuals.Flash(.15f));
                Pair(p, n * radius * .24f + Vector3.forward * .08f, mist, gain * .24f, i,
                    new Vector4(shift.x, shift.y, 0f, 1f));
            }
        }

        private void Pair(Vector3 p, Vector3 half, Color ink, float alpha, int index, Vector4 uv)
        {
            int a = points.Count;
            points.Add(p - half);
            points.Add(p + half);
            if (drawLength > 0f)
                alpha *= Mathf.Clamp01((drawLength - p.z) * 9f);
            ink.a = alpha;
            colors.Add(ink);
            colors.Add(ink);
            displacement.Add(uv);
            if (uv.w == .25f)
                uv.y = 1f;
            else if (uv.w == 1f)
                uv.w = 2f;
            displacement.Add(uv);
            if (index == 0)
                return;
            indices.Add(a - 2); indices.Add(a - 1); indices.Add(a);
            indices.Add(a); indices.Add(a - 1); indices.Add(a + 1);
        }
    }
}

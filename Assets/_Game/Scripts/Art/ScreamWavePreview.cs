using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Art
{
    public enum ScreamWaveStyle { Arcs, Fractures, Resonance }

    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ScreamWavePreview : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float lifetime = 0.68f;
        [SerializeField, Min(0.5f)] private float reach = 2.28f;
        [SerializeField] private Color ink = new Color(0.79f, 0.81f, 0.74f, 1f);
        [SerializeField] private Color undertone = new Color(0.53f, 0.64f, 0.60f, 1f);

        private readonly List<Vector3> vertices = new List<Vector3>(640);
        private readonly List<Color> colors = new List<Color>(640);
        private readonly List<int> indices = new List<int>(1200);
        private Mesh mesh;
        private MeshRenderer surface;
        private float age;
        private ScreamWaveStyle style;
        private bool sampled;

        private void Awake()
        {
            mesh = new Mesh { name = "Scream pressure ribbons" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            surface = GetComponent<MeshRenderer>();
            surface.enabled = false;
        }

        public void Emit(Vector3 position, Vector3 direction, ScreamWaveStyle appearance)
        {
            sampled = false;
            SetFrame(position, direction, appearance, 0f);
        }

        public void Sample(Vector3 position, Vector3 direction, ScreamWaveStyle appearance, float seconds)
        {
            sampled = true;
            if (seconds < 0f || seconds >= lifetime)
            {
                Stop();
                return;
            }

            SetFrame(position, direction, appearance, seconds);
        }

        private void SetFrame(Vector3 position, Vector3 direction, ScreamWaveStyle appearance, float seconds)
        {
            Vector3 planar = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (planar.sqrMagnitude < 0.01f)
                return;

            transform.SetPositionAndRotation(position, Quaternion.LookRotation(planar.normalized));
            age = seconds;
            style = appearance;
            surface.enabled = true;
            Draw();
        }

        public void Stop() => surface.enabled = false;

        private void LateUpdate()
        {
            if (sampled || !surface.enabled)
                return;

            age += Time.deltaTime;
            if (age >= lifetime)
            {
                surface.enabled = false;
                return;
            }

            Draw();
        }

        private void Draw()
        {
            mesh.Clear();
            vertices.Clear();
            colors.Clear();
            indices.Clear();

            float phase = age / lifetime;
            int bands = style == ScreamWaveStyle.Fractures ? 5 : 4;
            for (int band = 0; band < bands; band++)
            {
                float progress = phase - 0.10f * band;
                if (progress <= 0f)
                    continue;

                float radius = 0.115f + 0.78f * progress;
                float distance = 0.10f + reach * progress;
                float opacity = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * (1f - 0.13f * band);
                if (style == ScreamWaveStyle.Arcs)
                {
                    Ribbon(radius, distance, 0.72f, -2.63f + band * 0.42f, 2.40f + band * 0.42f, 28, opacity, band);
                }
                else if (style == ScreamWaveStyle.Fractures)
                {
                    Ribbon(radius * 1.18f, distance, 0.61f, band * 1.19f, band * 1.19f + 0.86f,
                        7, opacity * 0.9f, band);
                    Ribbon(radius * 0.7f, distance + 0.08f, 0.66f, band * 1.19f + 0.70f,
                        band * 1.19f + 1.47f, 6, opacity * 0.61f, band + 1);
                }
                else
                {
                    float rotation = band * 0.71f + progress * 0.85f;
                    Ribbon(radius * 1.07f, distance, 0.43f, rotation, rotation + Mathf.PI * 2f, 32, opacity * 0.83f, band);
                    Ribbon(radius * 0.66f, distance + 0.12f, 0.82f, -rotation, -rotation + Mathf.PI * 1.64f,
                        20, opacity * 0.45f, band + 1);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        private void Ribbon(float radius, float distance, float squash, float from, float to,
            int segments, float opacity, int band)
        {
            int start = vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(from, to, t);
                float tremor = Mathf.Sin(angle * 10f + band + age * 32f) * 0.045f;
                if (style == ScreamWaveStyle.Fractures)
                    tremor += (i % 2 == 0 ? 1f : -1f) * 0.095f;
                float crest = radius * (1f + tremor);
                float taper = Mathf.Sin(t * Mathf.PI) * 0.68f + 0.32f;
                float thickness = (0.025f + 0.043f * opacity) * taper;
                var color = Color.Lerp(ink, undertone, (band + (i % 2) * 0.25f) * 0.19f);
                color.a = opacity * taper * 0.94f;

                float z = distance + (Mathf.Sin(angle * 4f + band) * 0.064f) - 0.09f * Mathf.Cos(angle);
                vertices.Add(new Vector3(crest * Mathf.Cos(angle), crest * squash * Mathf.Sin(angle), z));
                vertices.Add(new Vector3((crest - thickness) * Mathf.Cos(angle),
                    (crest - thickness) * squash * Mathf.Sin(angle), z + 0.036f));
                colors.Add(color);
                color.a *= 0.11f;
                colors.Add(color);
                if (i == 0)
                    continue;

                int current = start + i * 2;
                indices.Add(current - 2);
                indices.Add(current);
                indices.Add(current - 1);
                indices.Add(current - 1);
                indices.Add(current);
                indices.Add(current + 1);
            }
        }

        private void OnDestroy()
        {
            Destroy(mesh);
        }
    }
}

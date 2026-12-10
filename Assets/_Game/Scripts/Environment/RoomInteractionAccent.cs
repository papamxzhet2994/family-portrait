using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One small opaque mesh per accent. No light, particles, collider, audio or random
    // calls. Each mark contracts into the surface rather than filling the screen.
    internal sealed class RoomInteractionAccent : MonoBehaviour
    {
        internal enum Kind { Debris, Threshold, RarePickup, BossReward }
        private const int Capacity = 10;
        private static int active;
        private static Material ink;
        private Mesh mesh;
        private Vector3[] vertices;
        private Kind kind;
        private int count;
        private float time, duration, radius;

        internal static float ArrivalOffset(float seconds, float depth)
        {
            float t = Mathf.Clamp01(seconds / .34f);
            float remainder = 1f - t;
            return -depth * remainder * remainder * remainder;
        }

        internal static void Emit(Transform roomParent, Vector3 position, Kind cue, float radius = 1f)
        {
            int details = CombatVisuals.Details(cue == Kind.Debris ? 7 : cue == Kind.Threshold ? 4 : 5,
                cue == Kind.Debris ? 0 : 2);
            if (details < 1 || active >= (cue == Kind.Debris ? Capacity - 3 : Capacity))
                return;
            if (ink == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (shader == null)
                    return;
                ink = new Material(shader) { name = "Room interaction ink", hideFlags = HideFlags.HideAndDontSave };
            }
            var host = new GameObject("Room accent: " + cue);
            if (roomParent != null)
                host.transform.SetParent(roomParent, true);
            host.transform.position = position;
            var accent = host.AddComponent<RoomInteractionAccent>();
            active++;
            accent.kind = cue;
            accent.count = details;
            accent.duration = cue == Kind.Debris ? .39f : .45f;
            accent.vertices = new Vector3[details * 6];
            var indices = new int[details * 6];
            for (int i = 0; i < indices.Length; i++)
                indices[i] = i;
            accent.mesh = new Mesh { name = "Folded interaction marks" };
            accent.mesh.MarkDynamic();
            accent.UpdateMarks(0f, radius);
            accent.mesh.triangles = indices;
            accent.mesh.bounds = new Bounds(Vector3.zero, new Vector3(3.2f, 3.2f, 3.2f));
            host.AddComponent<MeshFilter>().sharedMesh = accent.mesh;
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ink;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var color = CombatVisuals.Informative(cue switch
            {
                Kind.Debris => new Color(.46f, .37f, .29f),
                Kind.Threshold => new Color(.58f, .62f, .58f),
                Kind.BossReward => new Color(.77f, .59f, .42f),
                _ => new Color(.73f, .64f, .47f)
            });
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
            accent.radius = radius;
        }

        private void Update()
        {
            time += Time.deltaTime;
            if (time >= duration)
            {
                Destroy(gameObject);
                return;
            }
            UpdateMarks(time / duration, radius);
        }

        private void UpdateMarks(float t, float size)
        {
            float arc = t * (1f - t);
            float fold = 1f - Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < count; i++)
            {
                float angle = (i * 2.399963f) + .42f;
                Vector3 ray = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 tangent = new Vector3(-ray.z, 0f, ray.x);
                float unequal = .72f + .12f * (i % 3);
                Vector3 p;
                Vector3 tip;
                Vector3 width;
                if (kind == Kind.Debris)
                {
                    p = ray * (size * (.13f + t * .70f * unequal));
                    p.y = -.13f * t + arc * (.81f + .16f * (i % 3));
                    tip = (ray * Mathf.Cos(t * 3f) + Vector3.up * Mathf.Sin(t * 3f)) * (.10f * fold * unequal);
                    width = tangent * (.038f * fold);
                }
                else
                {
                    float baseRadius = kind == Kind.Threshold ? .15f : .31f;
                    p = ray * ((baseRadius + t * .27f) * unequal * size);
                    p.y = .02f + arc * (kind == Kind.BossReward ? 1.14f : .68f);
                    tip = (Vector3.up + ray * .21f) * (.13f * fold * unequal);
                    width = tangent * (.026f * fold);
                }
                int j = i * 6;
                vertices[j] = p - width;
                vertices[j + 1] = p + width;
                vertices[j + 2] = p + tip;
                vertices[j + 3] = p + width;
                vertices[j + 4] = p - width;
                vertices[j + 5] = p + tip;
            }
            mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        private void OnDisable()
        {
            if (mesh != null && gameObject.scene.isLoaded && Application.isPlaying)
                Destroy(gameObject); // An obscured/retired room must not retain an accent for a later visit.
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                active = Mathf.Max(0, active - 1);
                Destroy(mesh);
            }
        }
    }
}

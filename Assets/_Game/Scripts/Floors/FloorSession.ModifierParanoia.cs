using System.Collections;
using System.Collections.Generic;
using FamilyPortrait.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private const float ParanoiaLife = .85f;
        private static readonly int ParanoiaInk = Shader.PropertyToID("_Ink");

        // Called only on room entry, never by restore, wave spawns, or room clear itself.
        private void TryPlayParanoia(FloorRoom room, RoomInstance entry, Vector3 playerEntry)
        {
            if (!HasModifier(FloorModifier.Paranoia) || room.Kind != RoomKind.Combat ||
                entry.State != Visit.Cleared || entry.ParanoiaSeen || entry.SpawnSpace == null)
                return;
            uint key = ParanoiaKey(Layout.Seed, room.ContentSeed);
            if (key % 100u >= 29u)
                return;

            var shader = Resources.Load<Shader>("RunModifierEffects/ParanoiaSilhouette");
            if (shader == null || !entry.SpawnSpace.TryParanoiaPosition(playerEntry, key, out var position))
                return;
            var shadow = new GameObject("Paranoia · harmless afterimage", typeof(MeshFilter), typeof(MeshRenderer));
            shadow.transform.SetParent(entry.Root.transform, false);
            var toward = Vector3.ProjectOnPlane(playerEntry - position, Vector3.up);
            shadow.transform.SetPositionAndRotation(position, Quaternion.LookRotation(toward));
            Mesh mesh = BuildParanoiaShape();
            var ink = new Material(shader);
            shadow.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shadow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ink;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // Delayed disposal remains scheduled even if the room or scene leaves before the animation ends.
            Destroy(shadow, ParanoiaLife + .04f);
            Destroy(mesh, ParanoiaLife + .04f);
            Destroy(ink, ParanoiaLife + .04f);
            entry.ParanoiaSeen = true;
            run.MarkCheckpointDirty();
            Stage02Audio.Active?.PlayWhiteNoiseBurst(position, .20f);
            StartCoroutine(FadeParanoia(shadow, renderer, room, (key & 256u) != 0u));
        }

        internal static uint ParanoiaKey(int seed, int contentSeed)
        {
            unchecked
            {
                uint x = (uint)seed ^ (uint)contentSeed * 0x9E3779B9u ^ 0x2BB69321u;
                x = (x ^ (x >> 16)) * 0x7FEB352Du;
                x = (x ^ (x >> 15)) * 0x846CA68Bu;
                return x ^ (x >> 16);
            }
        }

        private IEnumerator FadeParanoia(GameObject shadow, MeshRenderer renderer, FloorRoom room, bool right)
        {
            float until = Time.time + ParanoiaLife;
            var block = new MaterialPropertyBlock();
            while (shadow != null && Time.time < until && Current == room && HasModifier(FloorModifier.Paranoia))
            {
                float t = Mathf.Clamp01(1f - (until - Time.time) / ParanoiaLife);
                float fade = Mathf.SmoothStep(0f, 1f, t / .14f)
                    * (1f - Mathf.SmoothStep(0f, 1f, (t - .33f) / .67f));
                float opacity = Mathf.Lerp(.58f, .79f, AccessibilitySettings.FlashIntensity);
                block.SetColor(ParanoiaInk, new Color(.15f, .09f, .12f, opacity * fade));
                renderer.SetPropertyBlock(block);
                shadow.transform.localRotation = Quaternion.AngleAxis(Time.deltaTime * (right ? 13f : -13f), Vector3.up)
                    * shadow.transform.localRotation;
                yield return null;
            }
            if (shadow != null)
                shadow.SetActive(false);
        }

        // A hunched toy/human silhouette drawn from asymmetrical low-poly ellipsoids.
        // Unlike an enemy prefab, this is a single renderer without bones, health, AI or colliders.
        private static Mesh BuildParanoiaShape()
        {
            var verts = new List<Vector3>(84);
            var indices = new List<int>(432);
            Part(new Vector3(0f, .78f, -.06f), new Vector3(.255f, .45f, .19f), -24f);
            Part(new Vector3(.045f, 1.24f, .13f), new Vector3(.265f, .30f, .22f), 18f);
            Part(new Vector3(.04f, 1.09f, .28f), new Vector3(.165f, .105f, .095f), 14f);
            Part(new Vector3(-.25f, .58f, .10f), new Vector3(.085f, .395f, .075f), 10f);
            Part(new Vector3(.24f, .66f, .19f), new Vector3(.095f, .34f, .08f), -16f);
            Part(new Vector3(-.11f, .27f, -.075f), new Vector3(.107f, .27f, .09f), 6f);
            Part(new Vector3(.115f, .25f, .02f), new Vector3(.103f, .25f, .09f), -10f);
            var mesh = new Mesh { name = "Paranoia silhouette" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;

            void Part(Vector3 center, Vector3 radii, float lean)
            {
                const int sides = 6;
                int first = verts.Count;
                var rotation = Quaternion.Euler(lean, 0f, -lean * .2f);
                verts.Add(center + rotation * new Vector3(0f, radii.y, 0f));
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i < sides; i++)
                    {
                        float a = Mathf.PI * 2f * (i + ring * .15f) / sides;
                        verts.Add(center + rotation * new Vector3(Mathf.Cos(a) * radii.x * .9f,
                            (ring == 0 ? .43f : -.43f) * radii.y, Mathf.Sin(a) * radii.z * .9f));
                    }
                int bottom = verts.Count;
                verts.Add(center - rotation * new Vector3(0f, radii.y, 0f));
                for (int i = 0; i < sides; i++)
                {
                    int n = (i + 1) % sides;
                    int u = first + 1 + i, upperNext = first + 1 + n;
                    int l = u + sides, lowerNext = upperNext + sides;
                    Tri(first, upperNext, u);
                    Tri(u, upperNext, lowerNext);
                    Tri(u, lowerNext, l);
                    Tri(l, lowerNext, bottom);
                }
            }

            void Tri(int a, int b, int c)
            {
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }
        }

        private sealed partial class EncounterSpace
        {
            internal bool TryParanoiaPosition(Vector3 near, uint key, out Vector3 position)
            {
                position = default;
                Vector3 local = root.InverseTransformPoint(near);
                local.y = 0f;
                bool[] connected = ReachableFrom(local);
                int start = (int)(key % (uint)connected.Length);
                int solid = LayerMask.GetMask("EnvironmentSolid");
                float best = float.PositiveInfinity;
                for (int offset = 0; offset < connected.Length; offset++)
                {
                    int index = (start + offset) % connected.Length;
                    if (!connected[index])
                        continue;
                    Vector3 candidate = Point(index);
                    float d = Vector3.Distance(candidate, local);
                    if (d < 2.8f || d > 5.2f || InDoorLane(candidate))
                        continue;
                    float score = Mathf.Abs(d - 3.8f) + .11f * candidate.magnitude;
                    if (score >= best)
                        continue;
                    Vector3 world = root.TransformPoint(candidate);
                    if (Physics.Linecast(near + Vector3.up * .94f, world + Vector3.up * .94f,
                        solid, QueryTriggerInteraction.Ignore))
                        continue;
                    best = score;
                    position = world;
                }
                return !float.IsPositiveInfinity(best);
            }
        }
    }
}

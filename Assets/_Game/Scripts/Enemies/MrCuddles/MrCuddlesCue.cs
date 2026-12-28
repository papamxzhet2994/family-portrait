using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    internal enum CuddlesAttack { Hug, Leap, Stomp, Stitch, Button, Yarn, Carousel }

    internal static class CuddlesTiming
    {
        internal const float LeapImpact = .56f, StompImpact = .21f, StompOuterImpact = .56f;
        internal const float StompInnerRadius = 2.25f, StompOuterRadius = 4.18f;
        internal const float HugStart = .16f, HugEnd = .56f;
        private const float HugRamp = .075f;
        internal const float LeapPeakHeight = 1.72f;

        // Short bodily anticipation rather than a separate ground targeting stage.
        internal static float Windup(CuddlesAttack attack) => attack switch
        {
            CuddlesAttack.Hug => .24f,
            CuddlesAttack.Leap => .39f,
            CuddlesAttack.Stitch => .36f,
            CuddlesAttack.Button => .39f,
            CuddlesAttack.Yarn => .36f,
            CuddlesAttack.Carousel => .40f,
            _ => .33f
        };

        // Continuous, asymmetric arc: quick lift, zero vertical velocity at the
        // apex, accelerating drop to the exact impact frame.
        internal static float LeapHeight(float progress)
        {
            float t = Mathf.Clamp01(progress);
            const float apex = .40f;
            float u = t <= apex ? 1f - t / apex : (t - apex) / (1f - apex);
            return LeapPeakHeight * (1f - u * u);
        }

        internal const float OuterWaveDuration = .18f;
        internal const float StitchExtension = .16f;

        internal static float StitchReach(float age)
        {
            float t = Mathf.Clamp01(age / StitchExtension);
            return 1f - (1f - t) * (1f - t);
        }

        internal static float OuterWaveRadius(float age) => Mathf.Lerp(StompInnerRadius, StompOuterRadius,
            Mathf.Clamp01(age / OuterWaveDuration));

        internal static bool OuterWaveCrosses(float from, float to, float distance)
        {
            if (to < StompOuterImpact || from > StompOuterImpact + OuterWaveDuration ||
                distance < StompInnerRadius || distance > StompOuterRadius)
                return false;
            return distance >= OuterWaveRadius(from - StompOuterImpact) &&
                distance <= OuterWaveRadius(to - StompOuterImpact);
        }

        internal static int ScuffCount(float distance) => Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f,distance) / 1.08f),0,4);

        internal static float Recoil(float age) => age <= 0f ? 0f :
            Mathf.Sin(age*24f)*Mathf.Exp(-age*10f);

        internal static float Grip(float age,float contact)
        {
            // In a miss the paws shut at full reach. On contact they close immediately,
            // then hold for a short moment instead of playing an unrelated swing.
            float start = contact >= 0f ? contact : HugEnd-.10f;
            float peak = contact >= 0f ? Mathf.Min(.60f,contact+.07f) : HugEnd;
            float release = Mathf.Min(.71f,Mathf.Max(peak+.10f, .52f));
            return Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(start,peak,age)) *
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(release,.72f,age)));
        }

        private const float HugPeakSpeed = (HugEnd - HugStart) * 11.6f / (HugEnd - HugStart - HugRamp);

        internal static bool InHug(Vector2 from, Vector2 to, Vector2 aim, Vector2 player, float radius)
        {
            Vector2 delta = player-from;
            float along = Vector2.Dot(delta,aim);
            float reach = Vector2.Dot(to-from,aim) + 1.16f;
            if (along < 0f || along > reach) return false;
            return (delta - aim*along).sqrMagnitude <= radius*radius;
        }

        // Cumulative movement budget: smooth first/last frames, same total reach,
        // and no dropped travel when a frame straddles either end of the lunge.
        internal static float HugDistanceAt(float age)
        {
            float t = Mathf.Clamp(age - HugStart, 0f, HugEnd - HugStart);
            const float brakeAt = HugEnd - HugStart - HugRamp;
            if (t <= HugRamp)
                return HugPeakSpeed * t * t / (2f * HugRamp);
            if (t <= brakeAt)
                return HugPeakSpeed * (t - HugRamp * .5f);
            float brake = t - brakeAt;
            return HugPeakSpeed * (t - HugRamp * .5f - brake * brake / (2f * HugRamp));
        }
    }

    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MrCuddlesCue : MonoBehaviour
    {
        [SerializeField] private Material ribbon;
        private Mesh mesh;
        private MeshRenderer surface;
        private readonly List<Vector3> vertices = new(800);
        private readonly List<int> indices = new(1200);
        private readonly List<Color> colors = new(800);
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

        internal void Draw(CuddlesAttack attack, Vector3 start, Vector3 end, float radius, bool active,
            bool first, bool second, float phase, float age)
        {
            if (mesh == null)
                return;
            ResetGeometry(start.y);
            float level = Mathf.Lerp(.65f, .89f, AccessibilitySettings.FlashIntensity);
            float fraction = Mathf.Clamp01(phase);
            Color ink = CombatVisuals.Hazard(new Color(.93f, .52f, .39f, level));
            Color fill = CombatVisuals.Hazard(new Color(.76f, .35f, .27f, level * (active ? .32f : .12f)));
            var a = new Vector2(start.x, start.z);
            var b = new Vector2(end.x, end.z);
            switch (attack)
            {
                case CuddlesAttack.Stitch:
                case CuddlesAttack.Hug:
                    Clear();
                    return;
                case CuddlesAttack.Leap:
                    DrawLanding(b, radius, active, first, fraction, age, ink, fill);
                    break;
                default:
                    DrawStomp(a, radius, active, first, second, fraction, age, ink, fill);
                    break;
            }
            CommitGeometry();
        }

        private void DrawLanding(Vector2 center, float radius, bool airborne, bool landed,
            float warningProgress, float age, Color ink, Color fill)
        {
            // Fixed perimeter = hit zone. The moving indicator never reopens at takeoff.
            float progress = airborne ? Mathf.Lerp(.63f, 1f, age / CuddlesTiming.LeapImpact) :
                .63f * warningProgress;
            float impactFade = landed ? 1f - Mathf.InverseLerp(CuddlesTiming.LeapImpact, CuddlesTiming.LeapImpact + .08f, age) : 1f;
            Ring(center, 0f, radius, Fade(fill, landed ? .48f * impactFade : 1f));
            Ring(center, radius - .094f, radius, Fade(ink, impactFade));
            if (!landed)
            {
                float countdownRadius = Mathf.Lerp(radius - .17f, .22f, progress);
                Ring(center, countdownRadius - .059f, countdownRadius, Fade(ink, .77f));
                Bar(center - Vector2.right * .24f, center + Vector2.right * .24f, .09f, ink);
                Bar(center - Vector2.up * .24f, center + Vector2.up * .24f, .09f, ink);
            }
        }

        private void DrawStomp(Vector2 center, float radius, bool active, bool first, bool second,
            float warningProgress, float age, Color ink, Color fill)
        {
            const float inner = CuddlesTiming.StompInnerRadius, outer = CuddlesTiming.StompOuterRadius;
            Color seam = CombatVisuals.Hazard(new Color(1f, .86f, .68f, ink.a * .84f));
            if (!first)
            {
                Ring(center, 0f, radius, fill);
                Ring(center, radius - .09f, radius, ink);
                float progress = active ? Mathf.Lerp(.68f, 1f, age / CuddlesTiming.StompImpact) : .68f * warningProgress;
                float position = Mathf.Lerp(radius - .18f, .23f, progress);
                Ring(center, position - .065f, position, seam);
            }
            // Second impact is stitched while waiting for the first. Once the center hits,
            // keep only the actual next danger band, with its safe gap unpainted.
            if (!second)
            {
                Ring(center, inner, outer, Fade(fill, first ? 1f : .45f));
                if (first)
                {
                    Ring(center, inner, inner + .065f, ink);
                    Ring(center, outer - .083f, outer, ink);
                    float waiting = Mathf.InverseLerp(CuddlesTiming.StompImpact, CuddlesTiming.StompOuterImpact, age);
                    // The stitching brightens progressively around the outer band. It never
                    // touches the safe center and isn't a third ring that can deal damage.
                    StitchedEdge(center, (inner + outer) * .5f, seam, 1 + Mathf.FloorToInt(waiting * 23f));
                }
                else
                {
                    StitchedEdge(center, inner + .028f, Fade(ink, .78f));
                    StitchedEdge(center, outer - .04f, Fade(ink, .78f));
                }
            }
            else if (active)
            {
                float fade = 1f - Mathf.InverseLerp(CuddlesTiming.StompOuterImpact, CuddlesTiming.StompOuterImpact + .19f, age);
                Ring(center, inner, outer, Fade(fill, fade * .44f));
                Ring(center, inner, inner + .065f, Fade(ink, fade));
                Ring(center, outer - .083f, outer, Fade(ink, fade));
            }
        }

        private void StitchedEdge(Vector2 center, float radius, Color ink, int visible = 24)
        {
            const int count = 24;
            for (int i = 0; i < Mathf.Min(count, visible); i++)
            {
                Vector2 a = Radial(i * 2f * Mathf.PI / count);
                Vector2 b = Radial((i + .58f) * 2f * Mathf.PI / count);
                Bar(center + a * radius, center + b * radius, .052f, ink);
            }
        }

        internal void DrawRecovery(Vector3 at, float floor, float progress)
        {
            if (mesh == null)
                return;
            ResetGeometry(floor);
            var center = new Vector2(at.x, at.z);
            Color thread = CombatVisuals.Safe(new Color(.83f, .91f, .78f, Mathf.Lerp(.59f, .74f, AccessibilitySettings.FlashIntensity)));
            int stitches = Mathf.CeilToInt(12f * (1f - Mathf.Clamp01(progress)));
            const float spacing = Mathf.PI / 6f;
            for (int i = 0; i < stitches; i++)
            {
                Vector2 radial = Radial(i * spacing);
                Vector2 tangent = new(-radial.y, radial.x);
                Vector2 mark = center + radial * 1.15f;
                Bar(mark - (tangent + radial) * .095f, mark + (tangent + radial) * .095f, .063f, thread);
            }
            CommitGeometry();
        }

        private static Vector2 Radial(float radians) => new(Mathf.Cos(radians), Mathf.Sin(radians));
        private static Color Fade(Color color, float alpha) => new(color.r, color.g, color.b, color.a * alpha);

        private void ResetGeometry(float floor)
        {
            vertices.Clear(); indices.Clear(); colors.Clear();
            height = floor + .044f;
        }

        private void CommitGeometry()
        {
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
            float contrast = CombatVisuals.DangerEdge;
            if (contrast > 0f)
            {
                Vector2 backing = n * (1f + .72f * contrast);
                Quad(a - backing, a + backing, b + backing, b - backing,
                    new Color(.044f, .036f, .029f, tint.a * contrast));
            }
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

using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Enemies
{
    internal sealed partial class BigMouthCue
    {
        private const float SocketRadius = 1.21f;
        private const float RingReach = 8.6f;
        private const float HalfBand = .30f;
        private const int Segments = 54;
        private static readonly Color Soot = new(.056f, .021f, .022f);
        private static readonly Color Bone = new(.95f, .88f, .74f);
        private static readonly Color Carmine = new(.96f, .073f, .045f);
        private readonly Vector3[] sockets = new Vector3[3];
        private readonly Vector3[] rays = new Vector3[Segments + 1];
        private readonly float[] ends = new float[Segments + 1];
        private int socketCount;
        private float opening, halfGap;
        private BigMouthFangs fangs;

        internal void BindTeeth(Material enamel)
        {
            if (enamel) fangs = new BigMouthFangs(transform, enamel);
        }

        // All markers and damage use this frozen local frame. Never retarget during the wind-up.
        internal void SetDentition(Vector3 player, int phase, float side)
        {
            halfGap = phase == 3 ? 34f : 40f;
            // Keep the near edge of the exit reachable when Adam is against a wall.
            float distance = transform.InverseTransformPoint(player).z;
            float exitAngle = side * (52f - halfGap);
            if (BoundDistance(Ray(exitAngle)) < distance + .35f &&
                BoundDistance(Ray(-exitAngle)) > BoundDistance(Ray(exitAngle)))
                side = -side;
            opening = side * 48f;
            for (int i = 0; i <= Segments; i++)
            {
                rays[i] = Ray(opening + halfGap + (360f - 2f * halfGap) * i / Segments);
                ends[i] = BoundDistance(rays[i]);
            }
            Vector3 center = transform.InverseTransformPoint(player);
            center.y = 0;
            sockets[0] = center;
            socketCount = 1;
            // Keep each exit usable against walls. Never stack two jaws on a corner.
            for (int j = 0; j < (phase >= 3 ? 2 : 1); j++)
            {
                float sign = j == 0 ? side : -side;
                Vector3 p = center + new Vector3(sign * 2.92f, 0, -.54f);
                if (Fits(p)) sockets[socketCount++] = p;
                else if (phase < 3)
                {
                    p.x = center.x - sign * 2.92f;
                    if (Fits(p)) sockets[socketCount++] = p;
                }
            }
        }

        private bool Fits(Vector3 point)
        {
            Vector3 world = transform.TransformPoint(point);
            return world.x > arena.min.x + SocketRadius && world.x < arena.max.x - SocketRadius &&
                world.z > arena.min.z + SocketRadius && world.z < arena.max.z - SocketRadius;
        }

        internal int SocketCount => socketCount;
        internal Vector3 Center(int index)
        {
            var point = transform.TransformPoint(sockets[index]);
            point.y = transform.position.y - .075f;
            return point;
        }
        internal static float SnapAt(int index) => .17f + index * .236f;
        internal static float RingRadius(float t) => Mathf.Lerp(1.05f, RingReach, Mathf.InverseLerp(.11f, .93f, t));

        internal static bool InJaw(float distance, float before, float now, int index) =>
            distance <= SocketRadius && now >= SnapAt(index) && before < SnapAt(index) + .086f;

        internal static bool InCrest(float distance, float angle, float gap, float margin, float before, float now) =>
            now >= .11f && before < .93f && Mathf.Abs(Mathf.DeltaAngle(angle, gap)) > margin &&
            distance >= RingRadius(before) - HalfBand && distance <= RingRadius(now) + HalfBand;

        internal bool InRing(Vector3 player, float before, float now)
        {
            var local = transform.InverseTransformPoint(player);
            local.y = 0;
            return InCrest(local.magnitude, Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg,
                opening, halfGap, before, now);
        }

        internal void Strike(float t)
        {
            inkMesh.Begin();
            fangs?.Begin();
            if (attack == BigMouthAttack.MilkTeeth) DrawSockets(t, false);
            else DrawCrest(t, false);
            inkMesh.Upload();
            fangs?.Upload();
        }

        private void DrawSockets(float t, bool warning)
        {
            for (int j = 0; j < socketCount; ++j)
            {
                float age = warning ? -1 : t - SnapAt(j);
                if (age >= .32f) continue;
                float charge = .78f - j * .21f;
                float inset = warning ? t * charge : Mathf.Lerp(charge, 1, Mathf.Clamp01(t / SnapAt(j)));
                float opacity = (1 - Mathf.InverseLerp(.09f, .32f, age)) * CombatVisuals.Flash(.72f);
                float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.052f, .012f, age));
                float shut = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .091f, age));
                float height = rise * (1 - Mathf.InverseLerp(.102f, .296f, age));
                Vector3 center = sockets[j];
                for (int i = 0; i < 24; ++i)
                {
                    Vector3 u = Ray(i * 15), v = Ray((i + 1) * 15);
                    Vector3 a = ClampGround(center + u * SocketRadius);
                    Vector3 b = ClampGround(center + v * SocketRadius);
                    inkMesh.Triangle(a, b, center, Ink(Carmine, (.09f + .25f * inset) * opacity), Ink(Soot, (.69f + .30f * height) * opacity));
                    if (height > 0)
                    {
                        Vector3 inner = Vector3.Lerp(center, a, .65f - .29f * shut);
                        Vector3 next = Vector3.Lerp(center, b, .65f - .29f * shut);
                        float curl = height * (.15f + .1f * Mathf.Cos(i * 2.32f));
                        inkMesh.Quad(a, b, next + Vector3.up * curl, inner + Vector3.up * curl,
                            Ink(Blood, .75f * opacity), Ink(Soot, opacity));
                        inkMesh.Triangle(inner, next, center, Ink(Soot, height), Ink(Color.black, height));
                    }
                    inkMesh.Line(a, b, .145f, Ink(Soot, .94f * opacity));
                    inkMesh.Line(a, b, .065f, Ink(age < 0 ? Carmine : Bone, opacity));
                    if (age < 0 && i < inset * 24)
                    {
                        Vector3 head = Vector3.Lerp(a, b, inset * 24 - i);
                        inkMesh.Line(Vector3.Lerp(center, a, .90f), Vector3.Lerp(center, head, .90f),
                            .065f, Ink(Bone, opacity), Brush.Ink);
                        if (i + 1 >= inset * 24)
                            inkMesh.Stamp(head, Vector3.right * .24f, Vector3.forward * .24f, Ink(Bone, opacity), Brush.Dust);
                    }
                    if (i % 2 == 0 && (a-b).sqrMagnitude > .018f)
                    {
                        Vector3 fang = Vector3.Lerp(center, a, .84f);
                        if (age < 0)
                            inkMesh.Triangle(fang + (b-a)*.35f, fang - (b-a)*.35f,
                                Vector3.Lerp(fang,center,.24f), Ink(Bone,.85f * opacity), Ink(Carmine,opacity));
                        if (height > 0 && (fang-center).sqrMagnitude > .62f)
                            fangs?.Grow(fang - Vector3.up * .09f, -u, height * (1.13f + .28f * Mathf.Cos(i * 2.5f)),
                                .198f, .69f * shut * height, i + 13*j);
                    }
                    if (i % 3 == 0 && age >= 0) Splinter(a, u, i + 3*j, age / .32f);
                }
            }
        }

        private void DrawCrest(float t, bool warning)
        {
            float radius = warning ? Mathf.Lerp(1.05f, 3.35f, t) : RingRadius(t);
            float gain = CombatVisuals.Flash(.76f) * (1 - Mathf.InverseLerp(.93f, 1, t));
            float height = warning ? 0 : Mathf.InverseLerp(.058f, .12f, t) * gain;
            for (int i = 0; i < Segments; ++i)
            {
                Vector3 a = rays[i] * Mathf.Min(ends[i], radius);
                Vector3 b = rays[i + 1] * Mathf.Min(ends[i + 1], radius);
                if (Mathf.Max(ends[i], ends[i + 1]) < radius - HalfBand) continue;
                if (warning)
                {
                    Vector3 end = rays[i] * Mathf.Min(ends[i], RingReach);
                    Vector3 next = rays[i+1] * Mathf.Min(ends[i+1], RingReach);
                    inkMesh.Triangle(end, next, Vector3.zero, Ink(Carmine,.04f), Ink(Carmine,.23f));
                    if (i % 3 == 0)
                        inkMesh.Line(a, end, .039f, Ink(Blood,.55f), Brush.Ink);
                }
                else
                {
                    float lift = (.40f + .23f * Mathf.Sin(i * 2.17f + t * 17)) * height;
                    float trail = (.81f + .30f * Mathf.Sin(i * 5.79f + t * 14)) * height;
                    inkMesh.Quad(a, b, b - rays[i+1] * trail, a - rays[i] * trail,
                        Ink(Soot, .92f * gain), Ink(Soot, 0));
                    if (i % 2 == 0)
                    {
                        Vector3 flank = Vector3.Cross(Vector3.up, rays[i]);
                        inkMesh.Stamp(a, flank * .59f, rays[i] * .58f, Ink(Soot, .86f * gain), Brush.Dust);
                        if (CombatVisuals.Density > .01f)
                        {
                            var ash = a - rays[i] * trail * .60f + Vector3.up * lift;
                            inkMesh.Stamp(ash, Vector3.right * .67f, Vector3.up * (.51f + lift),
                                Ink(Soot, .66f * height * CombatVisuals.Density), Brush.PackSmoke);
                            inkMesh.Ribbon(ash, a, .009f, .066f, Ink(Soot, 0), Ink(Carmine, .8f * gain),
                                flank, Brush.Ink);
                        }
                    }
                    Vector3 back = a - rays[i] * .33f, backNext = b - rays[i+1] * .33f;
                    Vector3 peak = back + Vector3.up * lift, nextPeak = backNext + Vector3.up * lift;
                    inkMesh.Quad(a, b, nextPeak, peak, Ink(Carmine,.90f * gain), Ink(Soot,.58f * gain), Brush.Ink);
                    inkMesh.Ribbon(peak, nextPeak, .036f, .012f, Ink(Bone,.84f * gain), Ink(Carmine,.44f * gain), Vector3.up);
                    inkMesh.Quad(back, backNext, nextPeak, peak, Ink(Soot,.3f * gain),
                        Ink(Bone,.53f * gain), Brush.Refraction, .75f);
                    if (i % 2 == 0 && ends[i] >= radius)
                        fangs?.Grow(a - Vector3.up * .11f, rays[i], .94f * height * (1 + .26f * Mathf.Sin(i)),
                            Mathf.Min(.215f, radius * .072f), .27f * height, i);
                    if (i % 3 == 1) Splinter(back, -rays[i], i, Mathf.Repeat(t * 3f + i*.29f, 1f));
                }
                inkMesh.Line(a,b,warning ? .18f : .59f,Ink(Soot,.78f * gain));
                inkMesh.Line(a,b,warning ? .089f : .26f,Ink(Carmine,gain),Brush.Ink);
                inkMesh.Line(a,b,.055f,Ink(Bone,.96f * gain));
            }
            // Two ivory seams border the actual safe sector, even with particles turned off.
            foreach (int i in GapEdges)
            {
                Vector3 edge = rays[i] * Mathf.Min(ends[i], RingReach);
                Vector3 start = rays[i] * Mathf.Min(ends[i], warning ? .9f : radius);
                inkMesh.Line(start,edge,.15f,Ink(Soot,gain));
                inkMesh.Line(start,edge,.074f,Ink(Bone,gain),Brush.Ink);
            }
        }

        private static readonly int[] GapEdges = { 0, Segments };

        // A funnel of charcoal and red threads tightens around the animated mouth.
        private void DrawBreath(Vector3 socket, float scale, float progress, float spin)
        {
            float strength = CombatVisuals.Flash(.5f) * CombatVisuals.Density;
            int strands = CombatVisuals.Details(9);
            for (int strand = 0; strand < strands; strand++)
            {
                float seed = strand * 2.39996f;
                float phase = Mathf.Repeat(progress * 1.95f + strand * .38f, 1);
                Vector3 previous = socket;
                for (int k = 0; k < 8; k++)
                {
                    float depth = Mathf.Clamp01(1f - phase + (k - 3) * .052f);
                    float angle = seed + spin * (progress * 3.8f - depth * 2.65f);
                    float radius = scale * (.12f + depth * 1.46f);
                    Vector3 point = socket + Vector3.forward * (depth * 1.96f) +
                        (Vector3.right * Mathf.Cos(angle) + ArchUp * Mathf.Sin(angle)) * radius;
                    float a = Mathf.Sin(phase * Mathf.PI) * strength;
                    if (k > 0)
                    {
                        Color shade = strand % 3 == 0 ? Bone : strand % 2 == 0 ? Carmine : Soot;
                        inkMesh.Ribbon(previous, point, .045f, .061f,
                            Ink(shade, a * (8-k) * .10f), Ink(shade, a * (7-k) * .10f), ArchNormal, Brush.Ink);
                        if (k == 1)
                            inkMesh.Stamp(point, Vector3.right * .22f, ArchUp * .16f, Ink(shade,a*.56f),Brush.Dust);
                    }
                    previous = point;
                }
            }
        }

        private void Splinter(Vector3 at, Vector3 heading, int seed, float flight)
        {
            float density = CombatVisuals.Density;
            if (density <= .01f || flight >= 1) return;
            Vector3 side = Vector3.Cross(Vector3.up, heading);
            float height = 4 * flight * (1 - flight);
            Vector3 pivot = ClampGround(at + heading * (.81f * flight) + Vector3.up * (.87f + .3f * Mathf.Sin(seed)) * height);
            Vector3 axis = side * Mathf.Cos(7 * flight + seed) + Vector3.up * Mathf.Sin(7 * flight + seed);
            inkMesh.Ribbon(pivot - heading * .32f, pivot, .009f, .083f, Ink(Blood,0), Ink(Bone,height * density), axis);
            inkMesh.Stamp(pivot, axis * .21f, ArchUp * .19f, Ink(Blood, .73f * height * density), Brush.Dust);
            // A tumbling splinter with two differently lit facets and a dark contact shadow.
            Vector3 length = axis * (.18f * height * density);
            Vector3 across = (heading + Vector3.up * .32f) * (.075f * height * density);
            inkMesh.Triangle(pivot - length, pivot + length, pivot + across, Ink(Bone, density), Ink(Blood, density));
            inkMesh.Triangle(pivot - length, pivot + length, pivot - across, Ink(Soot, density), Ink(Blood, density));
            pivot.y = 0;
            inkMesh.Stamp(pivot, side * .25f, heading * .16f, Ink(Soot, .71f * height * density), Brush.Dust);
        }
    }
}

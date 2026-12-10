using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        private enum Flourish { Hand, Thread, Voice, Wave, Summon, Phase, Fall }
        private struct Mark
        {
            public Flourish Kind;
            public Vector3 Position, Heading;
            public float Start, Length, Opacity, Salt;
        }

        private readonly Mark[] impactMarks = new Mark[12];
        private int impactCursor;
        private AttackEffectMesh impactArt;
        private Transform impactRoot;

        private static readonly Color[] Surface = { new(.82f, .52f, .23f), new(.54f, .73f, .94f), new(.91f, .53f, .37f) };
        private static readonly Color[] Inner = { new(.98f, .77f, .46f), new(.92f, .81f, 1f), new(.94f, .77f, .64f) };

        private void Burst(Flourish kind, Vector3 position, Vector3 heading, float strength = 1f)
        {
            int index = impactCursor;
            impactCursor = (impactCursor + 1) % impactMarks.Length;
            impactMarks[index] = new Mark
            {
                Kind = kind, Position = position, Heading = heading.sqrMagnitude < .01f ? Vector3.forward : heading.normalized,
                Start = Time.time, Length = kind switch { Flourish.Fall => .69f, Flourish.Phase => .50f,
                    Flourish.Wave => .39f, Flourish.Voice => .28f, Flourish.Thread => .31f, _ => .37f },
                Opacity = Mathf.Clamp01(strength), Salt = (index + 1) * 2.399963f
            };
        }

        private void ClearBossArt()
        {
            System.Array.Clear(impactMarks, 0, impactMarks.Length);
            impactArt?.Hide();
        }

        private void DrawBossArt()
        {
            float now = Time.time;
            bool anything = false;
            foreach (Mark mark in impactMarks)
                anything |= mark.Length > 0 && now - mark.Start < mark.Length;
            bool thread = threadLive && clock >= threadAt;
            if (!anything && !thread)
            {
                impactArt?.Hide();
                return;
            }

            if (impactArt == null)
            {
                impactRoot = new GameObject("Boss impact effects", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                impactRoot.SetParent(transform, false);
                impactArt = new AttackEffectMesh(impactRoot, "Authored Childhood II boss accents", 1088);
            }

            impactArt.Begin();
            float density = CombatVisuals.Density;
            foreach (Mark mark in impactMarks)
            {
                if (mark.Length <= 0 || now - mark.Start >= mark.Length) continue;
                float age = Mathf.Clamp01((now - mark.Start) / mark.Length);
                float alpha = mark.Opacity * (1f - age) * (.28f + .32f * density);
                Vector3 p = mark.Position, forward = mark.Heading;
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                var edge = CombatVisuals.Informative(AttackEffectMesh.Ink(Surface[variant], alpha * .72f));
                var vein = CombatVisuals.Informative(AttackEffectMesh.Ink(Inner[variant], alpha));
                switch (mark.Kind)
                {
                    case Flourish.Thread:
                        // Short recoil at the source. The live strand below alone shows where damage is.
                        for (int j = -1; j <= 1; j++)
                        {
                            Vector3 from = p + Vector3.up * (.47f + .32f * (j + 1));
                            Vector3 to = from + forward * (.31f + .63f * age) + side * (.18f * j);
                            Ribbon(from, to, .045f, .014f, vein, edge, Brush.Ink);
                        }
                        Flecks(p + Vector3.up * .74f, forward, side, age, mark.Salt, vein, edge, CombatVisuals.Details(6, 2), .72f);
                        break;
                    case Flourish.Voice:
                        // Angled glass contours rise from the same mouth as the actual projectile.
                        for (int row = 0; row < CombatVisuals.Details(3, 1); row++)
                        {
                            Vector3 center = p + Vector3.up * (.87f + row * .07f) + forward * (.23f + age * .66f + row * .14f);
                            float span = .22f + .36f * age + row * .035f;
                            float height = span * .69f;
                            Vector3 last = center + side * span;
                            for (int i = 1; i <= 6; i++)
                            {
                                float x = i * Mathf.PI / 3f;
                                Vector3 next = center + side * (Mathf.Cos(x) * span) + Vector3.up * (Mathf.Sin(x) * height);
                                if ((i + row) % 4 != 0)
                                    Ribbon(last, next, .033f, .046f, edge, vein, Brush.Ink);
                                last = next;
                            }
                        }
                        Flecks(p + Vector3.up * .84f, forward, side, age, mark.Salt, vein, edge, CombatVisuals.Details(6, 2), .66f);
                        break;
                    case Flourish.Wave:
                        // Departure only. Never draw a fake traveling wave where Dead Pixels may
                        // already have frozen the real projectile.
                        float away = .27f + .73f * age;
                        Vector3 head = p + forward * away + Vector3.up * .085f;
                        float width = .20f + .23f * age;
                        Ribbon(head - side * width - forward * .12f, head, .095f, .052f, edge, vein, Brush.Dust);
                        Ribbon(head, head + side * width - forward * .12f, .052f, .095f, vein, edge, Brush.Dust);
                        if (density > .3f)
                            Flecks(head, forward, side, age, mark.Salt, vein, edge, 2, .38f);
                        break;
                    case Flourish.Hand:
                        // Broad motion consequence close to the impact line, without adding a fake hazard.
                        float length = .57f + .64f * age;
                        Vector3 hand = p + Vector3.up * (.61f - .32f * age);
                        float spread = .31f + .26f * age;
                        Ribbon(hand - side * spread, hand + forward * length, .08f, .036f, edge, vein, Brush.Ink);
                        Ribbon(hand + side * spread, hand + forward * length, .08f, .036f, edge, vein, Brush.Ink);
                        Flecks(hand, forward, side, age, mark.Salt, vein, edge, CombatVisuals.Details(8, 3), 1f);
                        break;
                    case Flourish.Summon:
                        Flecks(p + Vector3.up * .24f, forward, side, age, mark.Salt, vein, edge, CombatVisuals.Details(8, 3), .66f);
                        break;
                    case Flourish.Phase:
                        Flecks(p + Vector3.up * .97f, forward, side, age, mark.Salt, vein, edge,
                            CombatVisuals.Details(10, 4), 1.05f);
                        break;
                    case Flourish.Fall:
                        // Source fragments, then a smaller contact puff as the knees give.
                        // Preserve the character silhouette instead of filling the arena.
                        Flecks(p + Vector3.up * (.92f - .53f * age), forward, side, age, mark.Salt,
                            vein, edge, CombatVisuals.Details(variant == 2 ? 10 : 8, 2), 1.12f);
                        if (age > .38f && density > .2f)
                        {
                            float drift = Mathf.InverseLerp(.38f, 1f, age);
                            Flecks(p + Vector3.up * .13f, forward, side, drift, mark.Salt + 1.1f,
                                edge, edge, CombatVisuals.Details(5, 1), .63f);
                        }
                        break;
                }
            }

            if (thread)
            {
                float t = threadProgress;
                Vector3 head = Vector3.Lerp(threadLane.From, threadLane.To, t);
                Vector3 tail = Vector3.Lerp(threadLane.From, threadLane.To, Mathf.Max(0f, t - .27f));
                Vector3 facing = Direction(tail, threadLane.To), side = Vector3.Cross(Vector3.up, facing);
                var hot = CombatVisuals.Hazard(AttackEffectMesh.Ink(Inner[0], .86f));
                var cool = CombatVisuals.Hazard(AttackEffectMesh.Ink(Surface[0], .29f));
                Vector3 lift = Vector3.up * .095f;
                Ribbon(tail + lift, head + lift, .025f, .10f, cool, hot, Brush.Flat);
                Ribbon(head + lift - side * (threadLane.Width * .5f) - facing * .15f,
                    head + lift, .047f, .059f, cool, hot, Brush.Flat);
                Ribbon(head + lift, head + lift + side * (threadLane.Width * .5f) - facing * .15f,
                    .059f, .047f, hot, cool, Brush.Flat);
            }

            impactArt.Upload();
        }

        private void Flecks(Vector3 p, Vector3 forward, Vector3 side, float t, float salt, Color bright, Color dim,
            int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float a = salt + i * 2.399963f;
                float weight = .33f + (i % 5) * .17f;
                Vector3 along = side * Mathf.Sin(a) + forward * Mathf.Cos(a);
                Vector3 center = p + along * (scale * weight * t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * weight * .6f - t * t * .16f);
                Vector3 edge = along * (.043f + weight * .063f);
                Vector3 cross = (Vector3.up + side * Mathf.Sin(a * 2f)) * (.03f + weight * .054f);
                impactArt.Triangle(ArtLocal(center - edge), ArtLocal(center + edge), ArtLocal(center + cross), dim, bright);
            }
        }

        private Vector3 ArtLocal(Vector3 at) => impactRoot.InverseTransformPoint(at);

        private void Ribbon(Vector3 a, Vector3 b, float w0, float w1, Color near, Color far, Brush brush)
        {
            Vector3 from = ArtLocal(a), to = ArtLocal(b);
            Vector3 diff = (to - from).normalized;
            impactArt.Ribbon(from, to, w0, w1, near, far, Mathf.Abs(diff.y) > .72f ? Vector3.forward : Vector3.up, brush);
        }
    }
}

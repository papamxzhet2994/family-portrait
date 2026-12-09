using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Combat
{
    internal sealed partial class EnemyAttackEffects
    {
        private static readonly Color CrtBlue = new(.32f, .65f, 1f);
        private static readonly Color CrtWhite = new(.81f, .99f, 1f);
        private static readonly Color HotAmber = new(1f, .69f, .32f);

        private bool DrawAttackSilhouette(Matrix4x4 frame, EnemyAttackFx kind, float t, float size,
            float fade, float seed, bool reduced)
        {
            switch (kind)
            {
                case EnemyAttackFx.WhisperRush:
                case EnemyAttackFx.CrawlerClaw:
                case EnemyAttackFx.TantrumRush:
                    RushCut(frame, t, size, fade, seed, kind, reduced);
                    return true;
                case EnemyAttackFx.BossShout:
                case EnemyAttackFx.SignalBroadcast:
                case EnemyAttackFx.WatcherShot:
                case EnemyAttackFx.MockeryVolley:
                    PressureWake(frame, t, size, fade, seed, kind, reduced);
                    return true;
                default:
                    return false;
            }
        }

        // A short white impact, then physical debris and rolling, nearly monochrome dust.
        private void ImpactCrown(Matrix4x4 frame, float t, float size, float fade, float seed, bool reduced, bool admitted,
            bool plush)
        {
            Color graphite = new(.11f, .105f, .10f);
            Color ashGrey = new(.56f, .545f, .51f);
            Color chalk = new(.98f, .96f, .89f);
            float flash = (1f - Mathf.SmoothStep(0f, 1f, t / .23f)) * CombatVisuals.Flash() * CombatVisuals.Density * (admitted ? 1f : 0f);
            // Soft contact at the impact point. Keep the floor warnings independent.
            if (flash > .015f)
            {
                Stamp(frame, Vector3.up * .016f, Vector3.right * (size * .72f),
                    Vector3.forward * (size * .68f), Ink(chalk, flash * .57f), Brush.Dust);
                Stamp(frame, Vector3.up * .019f, Vector3.right * (size * .36f),
                    Vector3.forward * (size * .34f), Ink(chalk, flash * .76f), Brush.Dust);
            }

            int clouds = reduced ? 3 : 7;
            float bloom = Mathf.SmoothStep(0f, 1f, t / .32f);
            float dustOpacity = bloom * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, 1f, t))) * (reduced ? .52f : .76f);
            float drift = 1f - (1f - t) * (1f - t);
            // Low, uneven bank behind the rising smoke. Crossed masks alone leave X-shaped wisps.
            for (int i = 0; i < CombatVisuals.Details(reduced ? 2 : 4, 1); i++)
            {
                Vector3 ray = Ray(seed + i * 2.4f);
                Vector3 side = Vector3.Cross(Vector3.up, ray);
                float spread = size * Mathf.Lerp(.32f, .74f, drift);
                Vector3 p = ray * (size * (.14f + .70f * drift)) + Vector3.up * (.09f + .12f * drift);
                Stamp(frame, p, side * spread, (ray + Vector3.up * .32f) * spread,
                    Ink(i % 2 == 0 ? graphite : ashGrey, dustOpacity * .72f), Brush.Dust);
            }
            for (int i = 0; i < CombatVisuals.Details(clouds); i++)
            {
                float angle = seed + i * (2f * Mathf.PI / clouds);
                float variation = .78f + .22f * Mathf.Sin(i * 3.71f + seed);
                Vector3 ray = Ray(angle);
                Vector3 side = Vector3.Cross(Vector3.up, ray);
                float width = size * Mathf.Lerp(.24f, .53f, drift) * variation;
                float height = size * Mathf.Lerp(.15f, .59f, drift) * (reduced ? .72f : 1f);
                Vector3 center = ray * (size * (.34f + .76f * drift) * variation) + Vector3.up * (height * .59f);
                Stamp(frame, center, side * width, Vector3.up * height,
                    Ink(graphite, dustOpacity), Brush.PackSmoke);
                Stamp(frame, center + Vector3.up * (height * .24f), ray * (width * .84f),
                    (Vector3.up + side * .22f) * (height * .76f),
                    Ink(ashGrey, dustOpacity * .52f), Brush.PackSmoke);
            }

            // One falloff, not repeated pulses. No screen flash or light objects.
            if (flash > .015f)
            {
                int count = reduced ? 8 : 13;
                float reach = size * Mathf.Lerp(.29f, .91f, Mathf.Clamp01(t / .23f));
                for (int i = 0; i < count; i++)
                {
                    float a = seed + i * (2f * Mathf.PI / count);
                    float b = a + 1.5f * Mathf.PI / count;
                    Vector3 middle = Ray((a + b) * .5f);
                    float height = size * (.19f + .36f * Mathf.Abs(Mathf.Sin(i * 2.71f + seed))) * flash;
                    Vector3 left = Ray(a) * reach + Vector3.up * .031f;
                    Vector3 right = Ray(b) * (reach * .94f) + Vector3.up * .031f;
                    Vector3 crest = middle * (reach * .94f) + Vector3.up * height;
                    Vector3 inner = middle * (reach * .57f) + Vector3.up * .043f;
                    VolumeFace(frame, left, right, crest, Ink(ashGrey, flash * .22f), Ink(chalk, flash * .91f));
                    VolumeFace(frame, inner, left, crest, Ink(chalk, flash * .45f), Ink(chalk, flash * .82f));
                }
            }

            int countDebris = reduced ? 4 : 11;
            for (int i = 0; i < CombatVisuals.Details(countDebris); i++)
            {
                float angle = seed + i * 2.399963f;
                Vector3 ray = Ray(angle);
                Vector3 side = Vector3.Cross(Vector3.up, ray);
                float variation = .66f + .36f * Mathf.Abs(Mathf.Sin(i * 2.61f + seed));
                float landing = .51f + variation * .26f;
                float flight = Mathf.Clamp01(t / landing);
                float skid = Mathf.InverseLerp(landing, 1f, t);
                float bounce = Mathf.Clamp01((t - landing) / .16f);
                float height = (4f * flight * (1f - flight) + .21f * 4f * bounce * (1f - bounce)) *
                    variation * size * (reduced ? .38f : .91f);
                float spin = seed + i * 2.3f + flight * 7f + Mathf.Sqrt(skid) * 2.4f;
                float fragment = size * (.069f + .043f * variation) * (i % 3 == 0 ? 1.24f : .81f);
                Vector3 ground = ray * (size * (.24f + (.44f + 1.19f * Mathf.Abs(Mathf.Cos(angle - seed * 2f))) * variation * flight
                    + .22f * Mathf.Sqrt(skid)));
                Vector3 center = ground + Vector3.up * (height + fragment * 1.40f);
                Vector3 x = (side * Mathf.Cos(spin) + Vector3.up * Mathf.Sin(spin)) * fragment;
                Vector3 y = ray * (fragment * .71f);
                Vector3 z = (-side * Mathf.Sin(spin) + Vector3.up * Mathf.Cos(spin)) * (fragment * 1.36f);
                float shade = Mathf.Lerp(.53f, .20f, Mathf.Clamp01(height / (size * .8f)));
                Stamp(frame, ground + Vector3.up * .012f, side * (fragment * 1.95f),
                    ray * (fragment * 1.43f), Ink(graphite, fade * shade), Brush.Dust);
                if (plush && i % 3 != 0)
                {
                    // Tufts of stuffing and loose thread read differently from the floor rubble.
                    Color cotton = Ink(new Color(.96f, .89f, .74f), fade * .92f);
                    Stamp(frame, center, x * 2.1f, z * 1.15f, cotton, Brush.Dust);
                    if (!reduced)
                    {
                        Vector3 bent = center - x * 1.24f + y * .65f;
                        Ribbon(frame, bent - x * .80f - z * .61f, bent, .022f, .032f,
                            Ink(Ash, 0f), cotton, Vector3.up);
                        Ribbon(frame, bent, center, .032f, .018f, cotton, Ink(Ash, fade * .59f), Vector3.up);
                    }
                }
                else
                    FacetedChip(frame, center, x, y, z, Ink(graphite, fade * .96f), Ink(ashGrey, fade * .92f));
                if (!reduced && flash > .07f && (i % 3) == 1)
                    Ribbon(frame, center - ray * (size * .14f) - Vector3.up * (size * .09f),
                        center, .018f, .010f, Ink(Copper, .16f * flash), Ink(chalk, .82f * flash), Vector3.up, Brush.Flat);
            }
        }

        private static Vector3 CableSpine(float u, float length, float t, float seed, bool reduced)
        {
            // Endpoints are locked for the whole attack. Only the raised volume moves.
            float arch = Mathf.Sin(u * Mathf.PI);
            float ripple = Mathf.Sin(u * (9f + length * 4.5f) + seed) * .66f +
                Mathf.Sin(u * (17f + length * 8.3f) + seed * 1.77f) * .34f;
            float release = Mathf.SmoothStep(0f, 1f, t);
            float pulse = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(u - t * 5.5f) * 2.5f);
            float lift = (reduced ? .46f : 1.17f) * (1f - .74f * release) * (.69f + .31f * pulse);
            float side = Mathf.Min(reduced ? .13f : .31f, length * .31f);
            return new Vector3(side * ripple * arch,
                .047f + lift * arch * (.62f + .38f * Mathf.Abs(ripple)), u * length);
        }

        private void CableCrown(Matrix4x4 frame, float t, float length, float fade, float seed, bool reduced, bool echo)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(length * 4.8f), 5, 35);
            Color edge = echo ? new Color(.73f, .47f, 1f) : CrtBlue;
            Color core = echo ? new Color(.96f, .78f, 1f) : CrtWhite;
            float hotAge = 1f - Mathf.SmoothStep(0f, 1f, t / .52f);
            float scale = Mathf.Min(1f, length * 1.25f) * (reduced ? .62f : 1f);
            Vector3 last = CableSpine(0f, length, t, seed, reduced);
            for (int i = 1; i <= steps; i++)
            {
                float u = i / (float)steps;
                Vector3 point = CableSpine(u, length, t, seed, reduced);
                float mid = (i - .5f) / steps;
                float running = Mathf.Clamp01(1f - Mathf.Abs(mid - t * 9f) * 2.8f) * hotAge;
                float width = scale * (.046f + .107f * hotAge + .068f * running);
                Color blue = Ink(edge, fade * (.19f + .28f * hotAge));
                Color hot = Ink(core, fade * (.49f + .47f * hotAge));
                Ribbon(frame, last, point, width * 2.35f, width * 2.15f, blue, blue, Vector3.up);
                Ribbon(frame, last, point, width * .78f, width * .70f, hot, hot, Vector3.up, Brush.Flat);
                Ribbon(frame, last, point, width * 1.38f, width * 1.15f, blue, hot, Vector3.right);

                if (i % (reduced ? 5 : 3) == 1 && i < steps)
                {
                    Vector3 foot = new(0f, .014f, point.z);
                    float spill = scale * .29f;
                    Stamp(frame, foot, Vector3.right * spill, Vector3.forward * (length / steps * 1.16f),
                        Ink(edge, .58f * fade * hotAge), Brush.Dust);
                    if (!reduced && t < .85f)
                    {
                        float sign = Mathf.Sin(i * 5.79f + seed) < 0f ? -1f : 1f;
                        Vector3 chip = point + new Vector3(sign * scale * (.08f + .16f * t),
                            .13f + .31f * Mathf.Sin(Mathf.PI * t), 0f);
                        FacetedChip(frame, chip, Vector3.right * .046f, Vector3.forward * .026f,
                            (Vector3.up + Vector3.right * sign * .35f) * (.075f + .14f * hotAge),
                            blue, Ink(core, fade * (.34f + hotAge * .61f)));
                    }
                }
                last = point;
            }
        }

        private void RushCut(Matrix4x4 frame, float t, float size, float fade, float seed,
            EnemyAttackFx kind, bool reduced)
        {
            bool claws = kind == EnemyAttackFx.CrawlerClaw;
            bool tantrum = kind == EnemyAttackFx.TantrumRush;
            int cuts = reduced ? 1 : claws ? 3 : tantrum ? 2 : 1;
            int segments = reduced ? 7 : 12;
            Color hue = claws ? Copper : tantrum ? BloodOrange : Ivory;
            Color fold = Ink(hue, .45f * fade);
            Color edge = Ink(Color.Lerp(hue, Ceramic, .48f), .89f * fade);
            Color back = Ink(Soot, .60f * fade);
            // The crest runs outwards, then folds flat while the dark volume lingers behind it.
            float advance = 1f - (1f - t) * (1f - t);
            float reach = size * Mathf.Lerp(.84f, 1.57f, advance);
            float rise = size * (reduced ? .56f : 1f) * (claws ? .74f : tantrum ? .70f : 1.18f);
            rise *= Mathf.Lerp(1f, .29f, t);
            for (int cut = 0; cut < cuts; cut++)
            {
                float offset = cut - (cuts - 1) * .5f;
                float bend = claws ? .19f : tantrum ? .29f : .45f;
                Vector3 a = RushEdge(0f, offset, bend, reach, size, rise);
                Vector3 aBack = RushFold(a, 0f, reach, size);
                for (int step = 1; step <= segments; step++)
                {
                    float u = step / (float)segments;
                    Vector3 b = RushEdge(u, offset, bend, reach, size, rise);
                    Vector3 bBack = RushFold(b, u, reach, size);
                    Vector3 keel = (aBack + bBack) * .5f - Vector3.up * (size * .10f);
                    VolumeFace(frame, aBack, bBack, keel, back, fold);
                    VolumeFace(frame, a, aBack, b, fold, edge);
                    VolumeFace(frame, aBack, bBack, b, back, edge);
                    VolumeFace(frame, b, bBack, keel, fold, back);
                    Ribbon(frame, a, b, size * .046f, size * .035f, edge, edge, Vector3.up, Brush.Flat);
                    if (!reduced && step % 4 == 2)
                    {
                        float spin = seed + step * 2.4f + t * 5.3f;
                        Vector3 chip = b + new Vector3(Mathf.Sin(spin) * size * .13f,
                            size * (.08f + .30f * t), -size * advance * .29f);
                        FacetedChip(frame, chip, Vector3.right * (size * .078f), Vector3.forward * (size * .047f),
                            new Vector3(Mathf.Cos(spin), 1f, .25f) * (size * .14f), back, edge);
                    }
                    a = b;
                    aBack = bBack;
                }
            }
        }

        private static Vector3 RushEdge(float u, float offset, float bend, float reach, float size, float rise)
        {
            float arch = Mathf.Sin(u * Mathf.PI);
            return new Vector3(size * (offset * .37f + (u - .5f) * 2f * bend),
                size * .14f + arch * rise, reach * (.08f + .84f * u + .10f * arch));
        }

        private static Vector3 RushFold(Vector3 edge, float u, float reach, float size) =>
            edge + new Vector3(-size * (.08f + .14f * u), -edge.y * .38f, -reach * (.11f + .06f * u));

        private void PressureWake(Matrix4x4 frame, float t, float size, float fade, float seed,
            EnemyAttackFx kind, bool reduced)
        {
            int shells = reduced ? 1 : kind == EnemyAttackFx.BossShout ? 3 : 2;
            Color color = kind switch
            {
                EnemyAttackFx.SignalBroadcast => CrtBlue,
                EnemyAttackFx.WatcherShot => Jade,
                EnemyAttackFx.MockeryVolley => Violet,
                _ => HotAmber
            };
            float width = size * Mathf.Lerp(.61f, 1.46f, t);
            int steps = reduced ? 9 : 14;
            for (int shell = 0; shell < shells; shell++)
            {
                float sweep = size * (.19f + 1.16f * t + .33f * shell);
                float radius = width * (1f - .18f * shell);
                float ridge = size * (.145f - .032f * shell);
                Color core = Ink(color, .83f * fade * (1f - .24f * shell));
                Color thin = Ink(color, .25f * fade);
                for (int i = 0; i < steps; i++)
                {
                    float a = -.37f + i * (2f * Mathf.PI / steps) + seed * .22f;
                    float b = a + .91f * (2f * Mathf.PI / steps);
                    Vector3 left = PressurePoint(a, radius, sweep);
                    Vector3 right = PressurePoint(b, radius, sweep);
                    Vector3 crest = PressurePoint((a + b) * .5f, radius * 1.11f, sweep + ridge);
                    Vector3 keel = PressurePoint((a + b) * .5f, radius * .77f, sweep - ridge * 1.2f);
                    VolumeFace(frame, left, right, crest, thin, core);
                    VolumeFace(frame, right, keel, crest, thin, core);
                    Ribbon(frame, left, right, ridge * .44f, ridge * .33f, core, thin, Vector3.forward);
                }
            }
        }

        private static Vector3 PressurePoint(float angle, float radius, float forward) =>
            radius * (Vector3.right * Mathf.Cos(angle) + ArchUp * (.65f * Mathf.Sin(angle))) + Vector3.forward * forward;
    }
}

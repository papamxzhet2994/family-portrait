using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        private enum Beat { Strike, Shot, Bar, Figure, Rush }
        private struct CopiedShot
        {
            public Vector3 Heading;
            public float Clock;
        }

        private const float CopyDelay = .42f, CopyExpires = 1.65f;
        private const float RushDuration = .34f;
        private struct Lane
        {
            public Vector3 From, To;
            public float Width;
            public Beat Kind;
        }
        private struct Figure
        {
            public Vector3 Origin, Position, Target;
            public float Start, End;
            public bool Active, Fired;
        }

        // Every early wheel includes four different threats; late wheels add a new
        // move, not just shorter delays. An offset from the seed varies the opener.
        private static readonly int[][][] Wheels =
        {
            new[] { new[] {0, 1, 2, 3}, new[] {1, 3, 0, 2}, new[] {4, 2, 0, 3, 1} },
            new[] { new[] {1, 0, 3, 2}, new[] {2, 3, 0, 1}, new[] {4, 0, 2, 1, 3} },
            new[] { new[] {0, 2, 1, 3}, new[] {3, 1, 2, 0}, new[] {4, 1, 0, 3, 2} }
        };
        private static readonly Color[] Ink = { new(1f, .74f, .33f), new(.82f, .62f, 1f), new(1f, .57f, .41f) };
        private readonly Lane[] lanes = new Lane[8];
        private readonly Figure[] figures = new Figure[2];
        private readonly BoxCollider[] bars = new BoxCollider[2];
        private readonly RaycastHit[] pathHits = new RaycastHit[24];
        private Stage04BossRig[] echoes;
        private Transform[] echoBodies;
        private AttackEffectMesh warningMesh;
        private Transform warningRoot;
        private int laneCount, offset = -1;
        private bool impact, rushing, landedContact, mirrorReady;
        private float startAttack, attackDuration, barsUntil, echoesUntil, rushStart, rushWidth, nextAfterFigures;
        private Vector3 facing, attackPoint, rushFrom, rushTo, previousActor, strafe;
        private readonly CopiedShot[] copied = new CopiedShot[32];
        private int copyIndex, copyCount;
        private uint seenShot;
        private readonly Vector3[] motionHistory = new Vector3[12];
        private int historyCursor;
        private float nextSample;
        private float ActionProgress => attack < 0 ? 0f : Mathf.Clamp01((clock - startAttack) / attackDuration);

        internal static int AttackFor(int boss, int phase, int index)
        {
            var wheel = Wheels[Mathf.Clamp(boss, 0, 2)][Mathf.Clamp(phase, 0, 2)];
            return wheel[(index & int.MaxValue) % wheel.Length];
        }

        private float TickFight(float dt)
        {
            if (variant == 1 && hero != null && seenShot != hero.PrimaryShotSerial)
            {
                seenShot = hero.PrimaryShotSerial;
                copied[copyIndex] = new CopiedShot { Heading = hero.LastPrimaryHeading, Clock = clock };
                copyIndex = (copyIndex + 1) % copied.Length;
                copyCount = Mathf.Min(copyCount + 1, copied.Length);
            }

            if (variant == 1 && clock >= nextSample)
            {
                nextSample = clock + .066f;
                Vector3 delta = Flat(actor.position - previousActor);
                previousActor = actor.position;
                motionHistory[historyCursor] = delta.sqrMagnitude < .24f ? delta : Vector3.zero;
                historyCursor = (historyCursor + 1) % motionHistory.Length;
            }
            if (barsUntil > 0f && clock >= barsUntil)
                HideBars();
            if (echoesUntil > 0f && clock >= echoesUntil)
                HideEchoes();
            TickFigures();

            if (attack < 0 && clock >= Mathf.Max(nextAttack, nextAfterFigures))
                PlanAttack();

            float stride = 0f;
            if (attack >= 0)
            {
                float progress = ActionProgress;
                if (!impact && progress >= .65f)
                {
                    impact = true;
                    ReleaseAttack();
                }
                if (rushing)
                {
                    StepRush();
                    stride = .95f;
                }
                if (progress >= 1f && !rushing)
                {
                    attack = -1;
                    nextAttack = clock + Mathf.Max(.48f, (variant == 2 ? .89f : .76f) - .07f * phase - (HardPatterns ? .09f : 0f));
                }
            }
            else
                stride = Reposition(dt);

            DrawWarning();
            return stride;
        }

        private float Reposition(float dt)
        {
            Vector3 at = body.position;
            Vector3 aim = Direction(at, actor.position);
            Vector3 side = Quaternion.Euler(0, ((sequence + offset) & 1) == 0 ? 90 : -90, 0) * aim;
            float distance = Flat(at - actor.position).magnitude;
            Vector3 steering;
            float speed;
            switch (variant)
            {
                case 0:
                    steering = distance > 4f ? aim + side * .24f : side - aim * .14f;
                    speed = phase == 2 ? 2f + .72f * Mathf.Abs(Mathf.Sin(clock * 10f)) : 1.65f;
                    break;
                case 1:
                    steering = phase == 0 ? (distance < 3f ? side - aim * .86f : side + aim * .37f) :
                        (strafe.sqrMagnitude > .0002f ? -strafe.normalized + aim * .41f : side + aim * .34f);
                    speed = phase == 2 ? 3.05f : 2.45f;
                    break;
                default:
                    steering = distance > 3.5f ? aim + side * .15f : side - aim * .31f;
                    speed = .68f + (phase == 2 ? 2.7f : 2.2f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 8.3f)), 4f);
                    break;
            }
            Vector3 next;
            if (!TryStep(steering, out next) &&
                !TryStep(-side - aim * .34f, out next) &&
                !TryStep(arena.center - at, out next))
                next = at;
            body.position = next;
            Vector3 look = variant == 1 && phase == 2 && Flat(next - at).sqrMagnitude > .00001f ?
                (next - at).normalized : aim;
            body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(look), dt * 480f);
            return Mathf.Clamp01(Flat(next - at).magnitude / Mathf.Max(.001f, 2.7f * dt));

            bool TryStep(Vector3 desired, out Vector3 step)
            {
                step = Clamp(at + Flat(desired).normalized * (speed * dt), 1.18f);
                if (Flat(step - at).sqrMagnitude < .000001f) return false;
                float separation = Flat(step - actor.position).sqrMagnitude;
                // When Adam moves into our space, allow retreat immediately instead of freezing
                // until he leaves the exclusion radius on his own.
                return (separation >= 1.7f || separation > distance * distance + .00001f) &&
                    ClearPath(at + Vector3.up * .55f, step + Vector3.up * .55f, .36f);
            }
        }

        private void PlanAttack()
        {
            if (offset < 0)
            {
                entropy ^= entropy >> 16;
                entropy = unchecked(entropy * 0x7FEB352Du);
                offset = (int)(entropy % 20u);
            }
            attack = AttackFor(variant, phase, sequence++ + offset);
            startAttack = clock;
            attackPoint = body.position;
            facing = Direction(attackPoint, actor.position);
            body.rotation = Quaternion.LookRotation(facing);
            attackDuration = (variant == 2 ? 1.16f : 1.04f) + (attack == 2 || attack == 3 ? .19f : 0f);
            // Even the last Hard attack leaves >= .60 s to act from the first visual cue.
            attackDuration = Mathf.Max(.94f, attackDuration - .044f * phase - (HardPatterns ? .052f : 0f));
            impact = false;
            rushing = false;
            laneCount = 0;
            Vector3 side = Quaternion.Euler(0f, 90f, 0f) * facing;
            if (variant == 1)
                strafe = motionHistory[(historyCursor + 2) % motionHistory.Length];

            if (variant == 0)
                switch (attack)
                {
                    case 0: for (int i = -1; i <= 1; i++) Ray(attackPoint, facing, 23 * i, 3.75f, .66f, Beat.Strike); break;
                    case 1: Ray(attackPoint + side * .53f, facing, -13f, 7.3f, .36f, Beat.Strike);
                            Ray(attackPoint - side * .53f, facing, 13f, 7.3f, .36f, Beat.Strike);
                            break;
                    case 2:
                        HideBars();
                        BarSite(-1f); BarSite(1f);
                        break;
                    case 3: FiguresAt(side, 2f); break;
                    case 4: Ray(attackPoint, facing, -28f, 4.15f, .86f, Beat.Strike);
                            Fan(attackPoint, facing, 3, 28f, 7.3f); break;
                }
            else if (variant == 1)
                switch (attack)
                {
                    case 0:
                        facing = DelayedReturn(facing);
                        body.rotation = Quaternion.LookRotation(facing);
                        Ray(attackPoint, facing, 0, 9.2f, .35f, Beat.Shot);
                        break;
                    case 1: Fan(attackPoint, facing, phase > 0 ? 5 : 3, 19f, 9f); break;
                    case 2:
                        ShowEchoes(side);
                        Ray(attackPoint, facing, 0, 8.8f, .33f, Beat.Shot);
                        // Copies only feint. The warm headset and the single real firing lane never lie.
                        break;
                    case 3:
                        PlanRush(3.9f, .72f);
                        Ray(attackPoint, facing, (sequence & 1) == 0 ? -51f : 51f, 3f, .58f, Beat.Strike);
                        break;
                    case 4:
                        ShowEchoes(side);
                        Fan(attackPoint, facing, 4, 26f, 9f);
                        break;
                }
            else
                switch (attack)
                {
                    case 0: PlanRush(4.15f, 1.12f); break;
                    case 1:
                        for (int i = -1; i <= 1; i++)
                            Ray(attackPoint + side * (.5f * i), facing, 57 * i, i == 0 ? 3.1f : 3.85f, .58f, Beat.Strike);
                        break;
                    case 2: Fan(attackPoint, facing, 5, 47f, 9.8f); break;
                    case 3: FiguresAt(side, 2.35f); break;
                    case 4: Ray(attackPoint, facing, -38f, 3.8f, .96f, Beat.Strike);
                            Ray(attackPoint, facing, 37f, 4.2f, .64f, Beat.Strike);
                            Fan(attackPoint, facing, 3, 44f, 8.4f); break;
                }
            Stage04BossAudio.Play(variant, 1, attack, attackPoint);

            void BarSite(float sign)
            {
                Vector3 center = attackPoint + side * (sign * 2.12f) + facing * .58f;
                Vector3 a = center - facing * 1.06f, b = center + facing * 1.06f;
                if (Within(a, 2.05f) && Within(b, 2.05f) &&
                    ClearPath(a + Vector3.up * .44f, b + Vector3.up * .44f, .31f))
                    Add(a, b, .34f, Beat.Bar);
            }
            void FiguresAt(Vector3 across, float width)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 target = Clamp(attackPoint + across * (i * width) + facing * 1.2f, 1.3f);
                    if (Flat(target - attackPoint).sqrMagnitude >= 1.1f)
                        Add(attackPoint, target, .54f, Beat.Figure);
                }
            }
        }

        private Vector3 DelayedReturn(Vector3 fallback)
        {
            for (int i = 1; i <= copyCount; i++)
            {
                CopiedShot candidate = copied[(copyIndex + copied.Length - i) % copied.Length];
                float age = clock - candidate.Clock;
                if (age > CopyExpires) break;
                if (age >= CopyDelay) return ReturnHeading(candidate.Heading, fallback);
            }
            return fallback;
        }

        internal static Vector3 ReturnHeading(Vector3 remembered, Vector3 fallback)
        {
            Vector3 flat = Flat(remembered);
            // Adam shot toward the mirror; the mirror returns the emission down the old axis.
            // Copy aim, not damage, status effects, or the player's current target lock.
            return flat.sqrMagnitude > .0001f ? -flat.normalized : fallback;
        }

        private void PlanRush(float range, float width)
        {
            Vector3 end = Clamp(ArenaEnd(attackPoint, facing, range), 1.12f);
            if (ClearPath(attackPoint + Vector3.up * .54f, end + Vector3.up * .54f, width * .5f))
                Add(attackPoint, end, width, Beat.Rush);
        }

        private void Ray(Vector3 from, Vector3 direction, float angle, float length, float width, Beat beat)
        {
            Vector3 heading = Quaternion.Euler(0, angle, 0) * direction;
            Add(from, ArenaEnd(from, heading, length), width, beat);
        }

        private void Fan(Vector3 from, Vector3 heading, int count, float gap, float range)
        {
            for (int i = 0; i < count; i++)
                Ray(from, heading, (i - (count - 1) * .5f) * gap, range, variant == 2 ? .47f : .30f, Beat.Shot);
        }

        private void Add(Vector3 from, Vector3 to, float width, Beat beat)
        {
            if (laneCount < lanes.Length && Flat(to - from).sqrMagnitude > .04f)
                lanes[laneCount++] = new Lane { From = from, To = to, Width = width, Kind = beat };
        }

        private void ReleaseAttack()
        {
            Stage04BossAudio.Play(variant, 2, attack, attackPoint);
            EnemyAttackFx fx = variant switch { 0 => EnemyAttackFx.IIPuppetCut, 1 => EnemyAttackFx.IIReflectionBreak,
                _ => EnemyAttackFx.IIGrudgeWake };
            Accent(fx, attackPoint, facing, variant == 2 ? .91f : .67f);
            if (variant == 2 && (attack == 0 || attack == 2))
                cameraFeedback?.Shake(.063f);

            int barIndex = 0, figureIndex = 0;
            landedContact = false;
            for (int i = 0; i < laneCount; i++)
            {
                Lane lane = lanes[i];
                switch (lane.Kind)
                {
                    case Beat.Strike:
                        // Same locked endpoints and width as the warning; bodies do not shield Adam.
                        if (!landedContact && TouchesAttack(actor.position, lane.From, lane.To, lane.Width) &&
                            ClearPath(lane.From + Vector3.up * .68f, actor.position + Vector3.up * .68f, .035f))
                        {
                            landedContact = true;
                            actorHealth.ApplyDirectedDamage(1f, Direction(lane.From, actor.position) * 2.7f,
                                body.gameObject, Direction(lane.From, actor.position));
                        }
                        break;
                    case Beat.Rush:
                        rushFrom = lane.From;
                        rushTo = lane.To;
                        rushStart = clock;
                        rushWidth = lane.Width;
                        rushing = true;
                        break;
                    case Beat.Shot: Fire(lane.From, lane.To, variant == 2 ? 5.5f : variant == 1 ? 7.35f : 6.8f); break;
                    case Beat.Bar:
                        if (barIndex < bars.Length && DistanceToLane(actor.position, lane.From, lane.To) > .84f &&
                            DistanceToLane(body.position, lane.From, lane.To) > .94f)
                            RaiseBar(barIndex++, lane);
                        break;
                    case Beat.Figure:
                        if (figureIndex < figures.Length)
                        {
                            Vector3 target = ArenaEnd(lane.To, Direction(lane.To, actor.position), 5.8f);
                            figures[figureIndex] = new Figure { Origin = lane.From, Position = lane.To,
                                Target = target, Start = clock, End = clock + 1.36f + .25f * figureIndex, Active = true };
                            nextAfterFigures = Mathf.Max(nextAfterFigures, figures[figureIndex].End + .09f);
                            figureIndex++;
                        }
                        break;
                }
            }
        }

        private void Fire(Vector3 start, Vector3 end, float speed)
        {
            Vector3 displacement = Flat(end - start);
            float distance = displacement.magnitude;
            if (distance < .5f)
                return;
            Vector3 direction = displacement / distance;
            shots?.SpawnEnemy(start + Vector3.up * (variant == 2 ? .43f : .83f) + direction * .22f,
                direction, body.gameObject, 1f, speed, distance - .16f, 1.7f,
                variant == 2 ? HostileShot.Shockwave : variant == 1 ? HostileShot.Broadcast : HostileShot.Shard,
                variant == 2 ? .225f : .16f);
        }

        private void TickFigures()
        {
            for (int i = 0; i < figures.Length; i++)
            {
                ref Figure figure = ref figures[i];
                if (!figure.Active) continue;
                if (!figure.Fired && clock >= figure.End - .34f)
                {
                    figure.Fired = true;
                    Stage04BossAudio.Play(variant, 2, 5, figure.Position);
                    Accent(variant == 0 ? EnemyAttackFx.IIPuppetCut : EnemyAttackFx.IIGrudgeWake,
                        figure.Position, Direction(figure.Position, figure.Target), .36f);
                    Fire(figure.Position, figure.Target, 5.55f);
                }
                if (clock >= figure.End) figure.Active = false;
            }
        }

        private void StepRush()
        {
            Vector3 from = body.position;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((clock - rushStart) / RushDuration));
            Vector3 to = Vector3.Lerp(rushFrom, rushTo, t);
            if (!ClearPath(from + Vector3.up * .54f, to + Vector3.up * .54f, rushWidth * .5f))
            {
                rushing = false;
                return;
            }

            body.position = to;
            if (!landedContact && Flat(to - from).sqrMagnitude > .000001f &&
                TouchesAttack(actor.position, from, to, rushWidth) &&
                ClearPath(from + Vector3.up * .68f, actor.position + Vector3.up * .68f, .04f))
            {
                landedContact = true;
                Vector3 push = Direction(rushFrom, rushTo);
                actorHealth.ApplyDirectedDamage(1f, push * 2.7f, body.gameObject, push);
                cameraFeedback?.Shake(.051f);
            }
            if (t >= 1f) rushing = false;
        }

        internal static bool TouchesAttack(Vector3 player, Vector3 from, Vector3 to, float width)
            => DistanceToLane(player, from, to) <= width * .5f + .18f;

        private void RaiseBar(int index, Lane lane)
        {
            if (bars[index] == null)
            {
                var bar = new GameObject("Temporary thread trellis");
                bar.transform.SetParent(transform, true);
                bars[index] = bar.AddComponent<BoxCollider>();
            }
            var item = bars[index];
            item.transform.SetPositionAndRotation((lane.From + lane.To) * .5f + Vector3.up * .46f,
                Quaternion.LookRotation(Direction(lane.From, lane.To)));
            item.size = new Vector3(.3f, .92f, Flat(lane.To - lane.From).magnitude);
            item.enabled = true;
            barsUntil = clock + 2.65f;
        }

        private void HideBars()
        {
            barsUntil = 0f;
            foreach (BoxCollider bar in bars)
                if (bar != null) bar.enabled = false;
        }

        private void ShowEchoes(Vector3 side)
        {
            if (!mirrorReady)
            {
                mirrorReady = true;
                echoes = new Stage04BossRig[2];
                echoBodies = new Transform[2];
                for (int i = 0; i < echoes.Length; i++)
                {
                    var duplicate = new GameObject("Cold decoy / no collider").transform;
                    duplicate.SetParent(transform, false);
                    echoes[i] = Stage04OtherMeArt.BuildReflection(duplicate);
                    echoBodies[i] = duplicate;
                }
            }
            echoesUntil = clock + 1.34f;
            for (int i = 0; i < echoes.Length; i++)
            {
                Vector3 point = Clamp(attackPoint + side * ((i == 0 ? -1f : 1f) * 2.13f) - facing * .68f, 1.08f);
                var duplicate = echoBodies[i];
                bool spaced = Flat(point - attackPoint).sqrMagnitude > 2.1f &&
                    Flat(point - actor.position).sqrMagnitude > 1.4f;
                duplicate.gameObject.SetActive(spaced);
                duplicate.SetPositionAndRotation(point, body.rotation);
                if (spaced) echoes[i].Pose(clock, phase, 2, 0, 0, 0, 0);
            }
        }

        private void HideEchoes()
        {
            echoesUntil = 0;
            if (echoBodies != null)
                foreach (var echo in echoBodies) echo.gameObject.SetActive(false);
        }

        private void DrawWarning()
        {
            bool tell = attack >= 0 && !impact;
            if (!tell && !rushing && barsUntil == 0 && echoesUntil == 0 && !figures[0].Active && !figures[1].Active)
            {
                warningMesh?.Hide();
                return;
            }
            if (warningMesh == null)
            {
                warningRoot = new GameObject("Boss tells / no hit geometry", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                warningRoot.SetParent(transform, false);
                warningMesh = new AttackEffectMesh(warningRoot, "Second-floor boss tells", 512, hazard: true);
            }
            var mesh = warningMesh;
            mesh.Begin();
            Color ink = CombatVisuals.Hazard(Ink[variant]);
            float t = Mathf.Clamp01(ActionProgress / .65f);
            if (tell)
                for (int i = 0; i < laneCount; i++)
                {
                    Lane lane = lanes[i];
                    if (lane.Kind == Beat.Figure)
                    {
                        Ring(lane.To, .34f, .56f, ink);
                        continue;
                    }
                    Vector3 across = Quaternion.Euler(0f, 90f, 0f) * Direction(lane.From, lane.To) * (lane.Width * .5f);
                    ink.a = Mathf.Lerp(.53f, .88f, t);
                    Stroke(lane.From - across, lane.To - across, lane.Kind == Beat.Shot ? .045f : .062f, ink);
                    Stroke(lane.From + across, lane.To + across, lane.Kind == Beat.Shot ? .045f : .062f, ink);
                    Stroke(lane.To - across, lane.To + across, .075f, ink);
                    if (lane.Kind == Beat.Rush)
                    {
                        Vector3 head = Direction(lane.From, lane.To);
                        Vector3 tick = Vector3.Lerp(lane.From, lane.To, .68f);
                        Stroke(tick - across - head * .24f, tick, .064f, ink);
                        Stroke(tick + across - head * .24f, tick, .064f, ink);
                    }
                    if (lane.Kind == Beat.Bar)
                    {
                        Stroke(lane.From - across, lane.From + across, .072f, ink);
                        for (int f = 1; f < 4; f++)
                        {
                            Vector3 mid = Vector3.Lerp(lane.From, lane.To, f * .25f);
                            Stroke(mid - across, mid + across, .055f, ink);
                        }
                    }
                }
            if (rushing)
            {
                // A fading wake behind the actual body, never ahead of the live hit.
                Vector3 trail = Vector3.Lerp(body.position, rushFrom, .4f);
                Vector3 perpendicular = Vector3.Cross(Vector3.up, Direction(rushFrom, rushTo)) * (rushWidth * .36f);
                Color wake = new(ink.r, ink.g, ink.b, .47f);
                Stroke(trail - perpendicular, body.position - perpendicular, .074f, wake);
                Stroke(trail + perpendicular, body.position + perpendicular, .074f, wake);
            }
            if (barsUntil > 0)
                foreach (var bar in bars)
                {
                    if (bar == null || !bar.enabled) continue;
                    var p = bar.transform;
                    Vector3 a = p.position - p.forward * (bar.size.z * .5f), b = p.position + p.forward * (bar.size.z * .5f);
                    Color barrier = new(.83f, .54f, .24f, Mathf.Lerp(.45f, .92f, Mathf.Clamp01(barsUntil - clock)));
                    for (int j = 0; j < 5; j++)
                    {
                        Vector3 post = Vector3.Lerp(a, b, j * .25f);
                        Stroke(post - Vector3.up * .42f, post + Vector3.up * .49f, .075f, barrier, true);
                    }
                    for (int j = 0; j < 3; j++)
                        Stroke(a + Vector3.up * ((j - 1) * .37f), b + Vector3.up * ((j - 1) * .37f), .057f, barrier, true);
                }

            if (echoesUntil > 0)
            {
                // Broken double underline under the real silhouette also works without color.
                Vector3 across = Vector3.Cross(Vector3.up, body.forward);
                Vector3 mark = body.position + body.forward * .50f;
                Color key = CombatVisuals.Informative(new Color(1f, .82f, .48f, .86f));
                Stroke(mark - across * .36f, mark - across * .08f, .078f, key);
                Stroke(mark + across * .08f, mark + across * .36f, .078f, key);
            }
            if (echoesUntil > 0)
                for (int i = 0; i < echoes.Length; i++)
                    if (echoBodies[i].gameObject.activeSelf)
                        echoes[i].Pose(clock + .11f * i, phase, 2, ActionProgress * .9f, 0, 0, 0);

            foreach (Figure figure in figures)
            {
                if (!figure.Active) continue;
                float age = clock - figure.Start;
                Vector3 p = Vector3.Lerp(figure.Origin, figure.Position, Mathf.Clamp01(age / .30f));
                DrawFigure(p, Direction(figure.Position, figure.Target), age, ink);
                if (!figure.Fired && age > .30f)
                    Stroke(figure.Position, figure.Target, .063f, new Color(ink.r, ink.g, ink.b, .64f));
            }
            mesh.Upload();
        }

        private void DrawFigure(Vector3 p, Vector3 look, float age, Color color)
        {
            Ring(p, .25f, .52f, color);
            Vector3 side = Vector3.Cross(Vector3.up, look);
            float lift = .36f + .1f * Mathf.Abs(Mathf.Sin(age * 11f));
            Vector3 q = Local(p + Vector3.up * lift, true);
            Color shaded = color * .59f; shaded.a = .86f;
            color.a = .88f;
            // Small angular mesh silhouettes, not hittable extra enemies. Puppet strings
            // and hand-fingers stay visually different from their firing line.
            if (variant == 0)
            {
                warningMesh.Stamp(q + Vector3.up * .18f, side * .11f, Vector3.up * .11f, color, Brush.Ink);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Stroke(p + Vector3.up * (lift + .13f), p + side * (.24f * sign) + Vector3.up * .25f, .075f, shaded, true);
                    Stroke(p + side * (.08f * sign) + Vector3.up * lift, p + side * (.15f * sign) + Vector3.up * .08f, .069f, color, true);
                    Stroke(p + side * (.23f * sign) + Vector3.up * .25f, p + side * (.10f * sign) + Vector3.up * .99f, .026f, color, true);
                }
                warningMesh.Stamp(q, side * .14f, Vector3.up * .13f, shaded, Brush.Dust);
            }
            else
            {
                warningMesh.Stamp(q, side * .22f, Vector3.up * .14f, shaded, Brush.Ink);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 from = p + side * ((i - 1.5f) * .102f) + Vector3.up * lift;
                    Vector3 knuckle = from + look * (.24f + .026f * i) + Vector3.up * .22f;
                    Stroke(from, knuckle, .081f, color, true);
                    Stroke(knuckle, knuckle + look * .13f - Vector3.up * .14f, .057f, shaded, true);
                }
            }
        }

        private void Ring(Vector3 center, float radius, float opacity, Color ink)
        {
            ink.a = opacity;
            for (int j = 0; j < 8; j++)
            {
                Vector3 a = Quaternion.Euler(0f, j * 45f, 0f) * Vector3.forward;
                Vector3 b = Quaternion.Euler(0f, (j + .78f) * 45f, 0f) * Vector3.forward;
                Stroke(center + a * radius, center + b * radius, .052f, ink);
            }
        }

        private Vector3 Local(Vector3 p, bool raised) =>
            warningRoot.InverseTransformPoint(raised ? p : new Vector3(p.x, transform.position.y + .056f, p.z));

        private void Stroke(Vector3 a, Vector3 b, float width, Color ink, bool upright = false)
        {
            if (upright)
            {
                Vector3 from = Local(a, true), to = Local(b, true);
                Vector3 edge = (to - from).normalized;
                Vector3 normal = Mathf.Abs(edge.y) < .78f ? Vector3.up : Vector3.forward;
                warningMesh.Ribbon(from, to, width, width, ink, ink, normal, Brush.Ink);
            }
            else warningMesh.Line(Local(a, false), Local(b, false), width, ink);
        }

        private void Accent(EnemyAttackFx kind, Vector3 p, Vector3 heading, float strength)
        {
            if (kind == EnemyAttackFx.BossPhase)
                shots?.Effects?.Play(kind, body.gameObject, p, heading, strength);
            else
                shots?.Effects?.PlayChildhoodII(kind, body.gameObject, p, heading, strength, 3.45f);
        }

        private void ClearMechanics()
        {
            HideBars();
            HideEchoes();
            figures[0] = figures[1] = default;
            warningMesh?.Hide();
            attack = -1;
            rushing = false;
        }

        private static Vector3 Flat(Vector3 value) => new(value.x, 0f, value.z);
        private static Vector3 Direction(Vector3 a, Vector3 b)
        {
            Vector3 delta = Flat(b - a);
            return delta.sqrMagnitude < .00001f ? Vector3.forward : delta.normalized;
        }

        internal static float DistanceToLane(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 delta = Flat(b - a), relative = Flat(p - a);
            float t = Mathf.Clamp01(Vector3.Dot(relative, delta) / Mathf.Max(.000001f, delta.sqrMagnitude));
            return (relative - delta * t).magnitude;
        }

        private Vector3 ArenaEnd(Vector3 from, Vector3 direction, float distance)
        {
            Vector3 max = arena.max - Vector3.one * .52f, min = arena.min + Vector3.one * .52f;
            if (direction.x > .00001f) distance = Mathf.Min(distance, (max.x - from.x) / direction.x);
            if (direction.x < -.00001f) distance = Mathf.Min(distance, (min.x - from.x) / direction.x);
            if (direction.z > .00001f) distance = Mathf.Min(distance, (max.z - from.z) / direction.z);
            if (direction.z < -.00001f) distance = Mathf.Min(distance, (min.z - from.z) / direction.z);
            return from + direction * Mathf.Max(0f, distance);
        }

        private bool Within(Vector3 p, float border) => (Flat(Clamp(p, border) - p)).sqrMagnitude <= .0001f;
        private Vector3 Clamp(Vector3 p, float border) => new(Mathf.Clamp(p.x, arena.min.x + border, arena.max.x - border),
            transform.position.y, Mathf.Clamp(p.z, arena.min.z + border, arena.max.z - border));

        private bool ClearPath(Vector3 start, Vector3 end, float radius)
        {
            Vector3 displacement = end - start;
            float length = displacement.magnitude;
            if (length < .035f)
                return true;
            int count = Physics.SphereCastNonAlloc(start, radius, displacement / length, pathHits, length, ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider blocker = pathHits[i].collider;
                if (blocker != null && blocker.GetComponentInParent<Health>() == null)
                    return false;
            }
            return true;
        }
    }
}

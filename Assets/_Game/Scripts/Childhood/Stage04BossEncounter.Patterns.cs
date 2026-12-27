using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage04BossEncounter
    {
        private enum Beat { Strike, Shot, Bar, Figure, Rush, Thread, Wave }
        private struct CopiedShot
        {
            public Vector3 Heading;
            public float Clock;
        }

        private const float CopyDelay = .42f, CopyExpires = 1.65f;
        private const float RushDuration = .34f;
        // The guest's .56 m sweep must clear the floor at both planning and travel time.
        private static readonly Vector3 RushProbe = Vector3.up*.68f;
        internal const float ThreadTravel = .28f;
        private Lane threadLane;
        private float threadAt, threadProgress;
        private bool threadLive;
        internal const float FollowWindup = .62f;
        internal const float PrimaryImpactProgress = .65f;
        private const float FollowRecovery = .16f;
        private static readonly float[] RingOffsets = { -148f, -106f, -67f, -31f, 0f, 112f, 151f };
        private struct Lane
        {
            public Vector3 From, To;
            public float Width;
            public Beat Kind;
            public bool Follow;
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
        private readonly Stage04BossMinionArt[] minions = new Stage04BossMinionArt[2];
        private readonly BoxCollider[] bars = new BoxCollider[2];
        private readonly RaycastHit[] pathHits = new RaycastHit[24];
        private Stage04BossRig[] echoes;
        private Transform[] echoBodies;
        private AttackEffectMesh warningMesh;
        private Transform warningRoot;
        private int laneCount, offset = -1;
        private bool impact, rushing, landedContact, mirrorReady, hasFollow, followReleased, followAnnounced;
        private float followAt;
        private float startAttack, attackDuration, barsUntil, echoesUntil, rushStart, rushWidth, nextAfterFigures;
        private Vector3 facing, attackPoint, rushFrom, rushTo, previousActor, strafe;
        private readonly CopiedShot[] copied = new CopiedShot[32];
        private int copyIndex, copyCount;
        private uint seenShot;
        private readonly Vector3[] motionHistory = new Vector3[12];
        private int historyCursor;
        private float nextSample;
        private float ActionProgress
        {
            get
            {
                if (attack < 0) return 0f;
                if (!impact || !hasFollow) return Mathf.Clamp01((clock - startAttack) / attackDuration);
                return FollowAction(followAt - clock);
            }
        }

        internal static float FollowAction(float left)
        {
            if (left > 0f) return .65f + .24f * (1f - Mathf.Clamp01(left / FollowWindup));
            return .89f + .11f * Mathf.Clamp01(-left / FollowRecovery);
        }

        // Sector from 0 to +/-112 degrees has no intermediate wave. At Adam's usual
        // fighting range it leaves a generous exit beside, not directly on, the aimed wave.
        internal static float WaveHeading(int index, int handedness) =>
            RingOffsets[index] * (handedness < 0 ? -1f : 1f);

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

#if UNITY_EDITOR
            if (!PreviewLabHold)
#endif
            if (attack < 0 && clock >= Mathf.Max(nextAttack, nextAfterFigures))
                PlanAttack();

            float stride = 0f;
            if (attack >= 0)
            {
                float progress = ActionProgress;
                if (!impact && progress >= PrimaryImpactProgress)
                {
                    impact = true;
                    ReleaseAttack();
                    if (hasFollow) followAt = clock + FollowWindup;
                    progress = ActionProgress;
                }
                if (impact && hasFollow && !followReleased)
                {
                    if (clock >= followAt)
                    {
                        followReleased = true;
                        ReleaseAttack(follow: true);
                    }
                    else if (!followAnnounced && clock >= followAt - .31f)
                    {
                        followAnnounced = true;
                        Stage04BossAudio.Play(variant, 1, 5, attackPoint);
                    }
                }
                if (rushing)
                {
                    StepRush();
                    stride = .95f;
                }
                if (threadLive)
                    StepThread();
                if (progress >= 1f && !rushing && !threadLive)
                {
                    attack = -1;
                    nextAttack = clock + RecoveryWindow(variant, phase, HardPatterns);
                }
            }
            else
            {
#if UNITY_EDITOR
                if (!PreviewLabHold)
#endif
                    stride = Reposition(dt);
            }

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

        internal static float PrimaryDuration(int boss, int move, int phase, bool hard)
        {
            float duration = (boss == 2 ? 1.16f : 1.04f) + (move == 2 || move == 3 ? .19f : 0f);
            return Mathf.Max(1.02f, duration - .044f * phase - (hard ? .052f : 0f));
        }

        // Hard keeps its quicker cadence, but never eliminates the window to move or counterattack.
        internal static float RecoveryWindow(int boss, int phase, bool hard) =>
            Mathf.Max(hard ? .70f : .78f, (boss == 2 ? 1.02f : .91f) - .06f * phase - (hard ? .08f : 0f));

#if UNITY_EDITOR
        internal bool PreviewLabHold { get; set; }
        internal bool PreviewLabReady => running && !dying && !aborted && !cleared &&
            actorHealth != null && !actorHealth.IsDead && attack < 0 && !threadLive && !rushing &&
            !figures[0].Active && !figures[1].Active;

        internal bool PreviewLabAttack(int selected)
        {
            if (!PreviewLabReady || selected < 0 || selected >= (phase == 2 ? 5 : 4))
                return false;
            ClearMechanics();
            shots?.Clear(hostileOnly: true);
            PlanAttackCore(selected);
            return true;
        }
#endif

        private void PlanAttack() => PlanAttackCore(-1);

        private void PlanAttackCore(int forced)
        {
            if (offset < 0)
            {
                entropy ^= entropy >> 16;
                entropy = unchecked(entropy * 0x7FEB352Du);
                offset = (int)(entropy % 20u);
            }
            int selected = AttackFor(variant, phase, sequence++ + offset);
            attack = forced >= 0 ? forced : selected;
            if (rig is UninvitedSkin guest) guest.LeadingSide = (sequence & 1) == 0 ? 1 : -1;
            startAttack = clock;
            attackPoint = body.position;
            facing = Direction(attackPoint, actor.position);
            body.rotation = Quaternion.LookRotation(facing);
            attackDuration = PrimaryDuration(variant, attack, phase, HardPatterns);
            impact = false;
            rushing = false;
            hasFollow = followReleased = followAnnounced = false;
            followAt = 0f;
            laneCount = 0;
            Vector3 side = Quaternion.Euler(0f, 90f, 0f) * facing;
            if (variant == 1)
                strafe = motionHistory[(historyCursor + 2) % motionHistory.Length];

            if (variant == 0)
                switch (attack)
                {
                    case 0:
                        for (int i=-1; i<=1; i++) Ray(attackPoint,facing,23*i,3.75f,.66f,Beat.Strike);
                        if (phase>0)
                        {
                            int hand = (sequence&1)==0 ? 1 : -1;
                            Ray(attackPoint+side*(.81f*hand),facing,-21f*hand,6.65f,.51f,Beat.Thread,follow:true);
                        }
                        break;
                    case 1:
                        int threadHand = (sequence & 1) == 0 ? 1 : -1;
                        Ray(attackPoint + side * (.72f * threadHand), facing, -15f * threadHand, 7.3f, .39f, Beat.Thread);
                        Ray(attackPoint - side * (.72f * threadHand), facing, 15f * threadHand, 7.3f, .39f, Beat.Thread, follow: true);
                        break;
                    case 2:
                        HideBars();
                        BarSite(-1f); BarSite(1f);
                        break;
                    case 3: FiguresAt(side, 2f); break;
                    case 4: Ray(attackPoint, facing, -28f, 4.15f, .86f, Beat.Strike);
                            Fan(attackPoint, facing, 3, 31f, 7.3f, follow: true); break;
                }
            else if (variant == 1)
                switch (attack)
                {
                    case 0:
                        facing = DelayedReturn(facing);
                        body.rotation = Quaternion.LookRotation(facing);
                        Ray(attackPoint, facing, 0, 9.2f, .35f, Beat.Shot);
                        // Preserve the copied shot axis as the escape lane on the reply.
                        if (phase>0) Fan(attackPoint,facing,2,56f,8.35f,follow:true);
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
                        // Offset return travels between the first set, but the decoys never launch shots.
                        Fan(attackPoint, facing, 3, 29f, 9f);
                        Fan(attackPoint, facing, 2, 29f, 8.5f, follow: true);
                        echoesUntil = clock + attackDuration * .65f + FollowWindup + .13f;
                        break;
                }
            else
                switch (attack)
                {
                    case 0:
                        PlanRush(4.15f, 1.12f);
                        if (phase>0 && laneCount==1)
                        {
                            // Two bony hands tear back along the sides of the rush.
                            var shoulder = lanes[0].To;
                            for (int s=-1; s<=1; s+=2)
                                Ray(shoulder,-facing,42f*s,6.3f,.48f,Beat.Wave,follow:true);
                        }
                        break;
                    case 1:
                        int limb = (sequence & 1) == 0 ? 1 : -1;
                        Ray(attackPoint, facing, 0, 3.1f, .57f, Beat.Strike);
                        Ray(attackPoint + side * (.5f * limb), facing, 56 * limb, 3.65f, .62f, Beat.Strike);
                        Ray(attackPoint - side * (.65f * limb), facing, -52 * limb, 4.1f, .74f, Beat.Strike, follow: true);
                        break;
                    case 2:
                        int sideOfGap = (sequence & 1) == 0 ? 1 : -1;
                        for (int i = 0; i < RingOffsets.Length; i++)
                            Ray(attackPoint, facing, WaveHeading(i, sideOfGap), 8.8f, .48f, Beat.Wave);
                        break;
                    case 3: FiguresAt(side, 2.35f); break;
                    case 4: Ray(attackPoint, facing, -38f, 3.8f, .96f, Beat.Strike);
                            Ray(attackPoint, facing, 37f, 4.2f, .64f, Beat.Strike);
                            for (int i = -1; i <= 1; i++)
                                Ray(attackPoint, facing, 43f * i, 8.4f, .48f, Beat.Wave, follow: true);
                            break;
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
            if (ClearPath(attackPoint + RushProbe, end + RushProbe, width * .5f))
                Add(attackPoint, end, width, Beat.Rush);
        }

        private void Ray(Vector3 from, Vector3 direction, float angle, float length, float width, Beat beat, bool follow = false)
        {
            Vector3 heading = Quaternion.Euler(0, angle, 0) * direction;
            Add(from, ArenaEnd(from, heading, length), width, beat, follow);
        }

        private void Fan(Vector3 from, Vector3 heading, int count, float gap, float range, bool follow = false)
        {
            for (int i = 0; i < count; i++)
                Ray(from, heading, (i - (count - 1) * .5f) * gap, range, variant == 2 ? .47f : .30f, Beat.Shot, follow);
        }

        private void Add(Vector3 from, Vector3 to, float width, Beat beat, bool follow = false)
        {
            if (laneCount >= lanes.Length || Flat(to - from).sqrMagnitude <= .04f) return;
            lanes[laneCount++] = new Lane { From = from, To = to, Width = width, Kind = beat, Follow = follow };
            hasFollow |= follow;
        }

        private void ReleaseAttack(bool follow = false)
        {
            // Each beat reuses the originally locked geometry. An animated return never re-aims.
            Stage04BossAudio.Play(variant, 2, follow ? 5 : attack, attackPoint);
            if (follow && attack==0) cameraFeedback?.Shake(.057f);
            if (!follow && variant == 2 && (attack == 0 || attack == 2))
                cameraFeedback?.Shake(.063f);

            int barIndex = 0, figureIndex = 0;
            if (!follow) landedContact = false;
            for (int i = 0; i < laneCount; i++)
            {
                Lane lane = lanes[i];
                if (lane.Follow != follow) continue;
                Vector3 heading = Direction(lane.From, lane.To);
                switch (lane.Kind)
                {
                    case Beat.Thread:
                        threadLane = lane;
                        threadAt = clock;
                        threadProgress = 0f;
                        threadLive = true;
                        Burst(Flourish.Thread, lane.From, heading);
                        break;
                    case Beat.Strike:
                        Burst(Flourish.Hand, lane.From, heading, .69f,
                            Vector3.Distance(lane.From,lane.To));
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
                        Burst(Flourish.Hand, lane.From, heading, .81f);
                        rushFrom = lane.From;
                        rushTo = lane.To;
                        rushStart = clock;
                        rushWidth = lane.Width;
                        rushing = true;
                        break;
                    case Beat.Shot:
                        Fire(lane.From, lane.To, variant == 1 ? 7.35f : 6.8f);
                        break;
                    case Beat.Wave:
                        Fire(lane.From, lane.To, follow ? 4.85f : 5.5f);
                        break;
                    case Beat.Bar:
                        if (barIndex < bars.Length && DistanceToLane(actor.position, lane.From, lane.To) > .84f &&
                            DistanceToLane(body.position, lane.From, lane.To) > .94f)
                        {
                            RaiseBar(barIndex++, lane);
                            Burst(Flourish.Thread, (lane.From + lane.To) * .5f, heading, .68f);
                        }
                        break;
                    case Beat.Figure:
                        if (figureIndex < figures.Length)
                        {
                            Vector3 target = ArenaEnd(lane.To, Direction(lane.To, actor.position), 5.8f);
                            figures[figureIndex] = new Figure { Origin = lane.From, Position = lane.To,
                                Target = target, Start = clock, End = clock + 1.36f + .25f * figureIndex, Active = true };
                            Burst(Flourish.Summon, lane.To, heading, .69f);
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
            Burst(variant == 2 ? Flourish.Wave : variant == 1 ? Flourish.Voice : Flourish.Thread, start, direction,
                distance < 1.1f ? .4f : .62f);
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
                    Fire(figure.Position, figure.Target, 5.55f);
                }
                if (clock >= figure.End)
                {
                    figure.Active = false;
                    minions[i]?.Hide();
                }
            }
        }

        internal static float ThreadFraction(float elapsed) => Mathf.Clamp01(elapsed / ThreadTravel);

        private void StepThread()
        {
            float t = ThreadFraction(clock - threadAt);
            Vector3 from = Vector3.Lerp(threadLane.From, threadLane.To, threadProgress);
            Vector3 to = Vector3.Lerp(threadLane.From, threadLane.To, t);
            if (t <= threadProgress) return;
            Vector3 up = Vector3.up * .68f;
            if (!ClearPath(from + up, to + up, .045f))
            {
                threadLive = false;
                return;
            }
            threadProgress = t;
            if (!landedContact && TouchesAttack(actor.position, from, to, threadLane.Width) &&
                ClearPath(from + up, actor.position + up, .035f))
            {
                landedContact = true;
                Vector3 force = Direction(threadLane.From, threadLane.To);
                actorHealth.ApplyDirectedDamage(1f, force * 2.7f, body.gameObject, force);
            }
            if (t >= 1f) threadLive = false;
        }

        private void StepRush()
        {
            Vector3 from = body.position;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((clock - rushStart) / RushDuration));
            Vector3 to = Vector3.Lerp(rushFrom, rushTo, t);
            if (!ClearPath(from + RushProbe, to + RushProbe, rushWidth * .5f))
            {
                rushing = false;
                if (variant==2 && attack==0) hasFollow=false;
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
            bool secondBeat = impact && hasFollow && !followReleased;
            bool tell = attack >= 0 && (!impact || secondBeat);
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
            float t = secondBeat ? 1f - Mathf.Clamp01((followAt - clock) / FollowWindup) :
                Mathf.Clamp01(ActionProgress / PrimaryImpactProgress);
            if (tell)
                for (int i = 0; i < laneCount; i++)
                {
                    Lane lane = lanes[i];
                    if (lane.Follow != secondBeat) continue;
                    if (lane.Kind is Beat.Shot or Beat.Rush or Beat.Wave)
                    {
                        DrawDeparture(lane,t,ink);
                        continue;
                    }
                    if (lane.Kind == Beat.Figure)
                    {
                        Ring(lane.To, .34f, .56f, ink);
                        continue;
                    }
                    if (lane.Kind == Beat.Thread)
                    {
                        DrawThreadTell(lane, t, ink);
                        continue;
                    }
                    Vector3 across = Quaternion.Euler(0f, 90f, 0f) * Direction(lane.From, lane.To) * (lane.Width * .5f);
                    ink.a = Mathf.Lerp(.53f, .88f, t);
                    Stroke(lane.From - across, lane.To - across, .062f, ink);
                    Stroke(lane.From + across, lane.To + across, .062f, ink);
                    Stroke(lane.To - across, lane.To + across, .075f, ink);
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
                    if (variant == 0 && CombatVisuals.Density > .01f)
                        DrawTrellisStitches(a, b, barrier);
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
                    {
                        echoes[i].Pose(clock + .11f * i, phase, 2, ActionProgress * .9f, 0, 0, 0);
                        if (variant == 1) DrawEchoGlass(echoBodies[i]);
                    }

            for (int i = 0; i < figures.Length; i++)
            {
                Figure figure = figures[i];
                if (!figure.Active) continue;
                float age = clock - figure.Start;
                float step = Mathf.Clamp01(age / .30f);
                Vector3 p = Vector3.Lerp(figure.Origin, figure.Position, step);
                Ring(p, .25f, .52f, ink);
                p.y += .14f * Mathf.Sin(step * Mathf.PI);
                float left = figure.End - clock;
                minions[i] ??= Stage04BossMinionArt.Build(transform, variant);
                minions[i].Pose(p, Direction(figure.Position, figure.Target), age,
                    figure.Fired ? 0f : 1f - Mathf.Clamp01((left - .34f) / .64f),
                    figure.Fired ? 1f - Mathf.Clamp01(left / .34f) : 0f);
                if (!figure.Fired && age > .30f)
                    Stroke(figure.Position, figure.Target, .063f, new Color(ink.r, ink.g, ink.b, .64f));
            }
            mesh.Upload();
        }

        private void DrawDeparture(Lane lane, float t, Color ink)
        {
            var form = warningMesh.Solids(warningRoot.worldToLocalMatrix,CombatVisuals.Flash(.61f));
            var head = Direction(lane.From,lane.To);
            var side = Vector3.Cross(Vector3.up,head);
            var up = Vector3.up;
            var ground = lane.From + up*.092f;
            float reach = Flat(lane.To-lane.From).magnitude;
            if (lane.Kind==Beat.Rush)
            {
                for (int i=-1;i<=1;i+=2)
                {
                    var edge = side*(i*.5f*lane.Width);
                    for (int j=0;j<6;j++)
                    {
                        var a = ground+edge+head*(reach*j/6);
                        var b = a+head*(reach*.13f);
                        form.Arc(a,a+up*(.11f+t*.13f),b,.062f,Surface[variant],ink,1,4);
                    }
                }
            }
            // Short departures keep sight of the gaps. The live projectile alone travels downrange.
            float r = Mathf.Min(reach, lane.Kind==Beat.Rush ? reach : Mathf.Lerp(1.02f,1.8f,t));
            Vector3 p = ground+head*r;
            var tint = CombatVisuals.Hazard(Inner[variant]);
            if (lane.Kind==Beat.Wave)
                form.Arc(p-side*.24f,p+up*(.28f+.24f*t)+head*.15f,p+side*.24f,.084f,ink,tint,1,7);
            else
                form.Chip(p+up*.06f,side*(.085f+.045f*t),up*.137f,head*.31f,ink,tint);
        }

        private void DrawThreadTell(Lane lane, float t, Color ink)
        {
            // Paired warded strands preserve the collision width and show tension building.
            Vector3 heading = Direction(lane.From, lane.To);
            Vector3 edge = Vector3.Cross(Vector3.up, heading) * (lane.Width * .5f);
            ink.a = Mathf.Lerp(.55f, .94f, t);
            Stroke(lane.From - edge, lane.To - edge, .06f, ink);
            Stroke(lane.From + edge, lane.To + edge, .06f, ink);
            for (int i = 1; i <= 3; i++)
            {
                Vector3 knot = Vector3.Lerp(lane.From, lane.To, i * .235f);
                Stroke(knot - edge - heading * .07f, knot + edge + heading * .07f, .053f, ink);
            }
            if (CombatVisuals.Density > .01f)
                DrawThreadTension(lane, t, ink);
        }

        // Two physical-looking twisted sewing threads tighten in the exact locked lane.
        // Ground edges remain the only hit-width instruction; no new collider or light.
        private void DrawThreadTension(Lane lane, float t, Color ink)
        {
            Vector3 axis = Direction(lane.From, lane.To);
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            float length = Flat(lane.To - lane.From).magnitude;
            float half = lane.Width * .5f;
            float inset = Mathf.Min(.06f, length * .09f);
            float span = Mathf.Max(0f, length - 2f * inset);
            if (span < .04f || half <= .01f) return;
            var form = warningMesh.Solids(warningRoot.worldToLocalMatrix,
                Mathf.Lerp(.38f, .68f, AccessibilitySettings.FlashIntensity));
            Color dark = CombatVisuals.Hazard(new Color(.29f, .16f, .095f));
            Color twine = CombatVisuals.Hazard(new Color(.84f, .58f, .35f));
            float thickness = Mathf.Min(.032f, half * .16f);
            float slack = Mathf.Lerp(.13f, .018f, Mathf.SmoothStep(0f, 1f, t));
            int strands = CombatVisuals.Details(3, 1);
            for (int strand = 0; strand < strands; strand++)
            {
                float offset = strands == 1 ? 0f : (strand / (float)(strands - 1) - .5f) * half * .74f;
                const int segments = 14;
                for (int j = 0; j <= segments; j++)
                {
                    float u = j / (float)segments;
                    float belly = Mathf.Sin(Mathf.PI * u);
                    float twist = Mathf.Sin(u * Mathf.PI * 8f + strand * 2.094f);
                    Vector3 p = lane.From + axis * (inset + span * u) +
                        side * (offset + half * .15f * twist * belly) +
                        Vector3.up * (.09f + slack * belly);
                    form.Ring(p, axis, thickness, Color.Lerp(dark, twine, .46f + twist * .22f),
                        j == 0, j == segments, .82f);
                }
            }
            // The cord's tension visibly travels toward the old target, not Adam's current position.
            Vector3 knot = lane.From + axis * (inset + span * Mathf.Lerp(.06f, .94f, t)) +
                Vector3.up * (.17f + .06f * (1f - t));
            form.Chip(knot, side * half * .36f, Vector3.up * .065f,
                axis * Mathf.Min(.085f, span * .045f), dark, twine);
        }

        private void DrawTrellisStitches(Vector3 a, Vector3 b, Color barrier)
        {
            // Crossed taut stitches and a wooden peg at each anchor make the
            // temporary collider look like a real handmade thread fence.
            Vector3 axis = Direction(a, b);
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            Color cord = CombatVisuals.Hazard(new Color(.92f, .70f, .43f, barrier.a * .72f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 l = Vector3.Lerp(a, b, i * .25f), r = Vector3.Lerp(a, b, (i + 1) * .25f);
                Stroke(l - Vector3.up * .32f, r + Vector3.up * .34f, .032f, cord, true);
                Stroke(l + Vector3.up * .34f, r - Vector3.up * .32f, .026f, cord, true);
            }
            var form = warningMesh.Solids(warningRoot.worldToLocalMatrix, CombatVisuals.Flash(.5f));
            Color wood = new(.28f, .13f, .07f);
            for (int i = 0; i <= 1; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i);
                // Keep both posts within the original .30 m wide collider.
                form.Chip(p, side * .10f, Vector3.up * .33f, axis * .07f, wood, cord);
                form.Chip(p + Vector3.up * .37f, side * .10f, Vector3.up * .055f,
                    axis * .075f, wood, cord);
            }
        }

        private void DrawEchoGlass(Transform echo)
        {
            // The cold copies are framed by broken reflections rather than a hazard circle.
            // Their fragments are purely decorative; the real boss keeps the warm underline.
            if (CombatVisuals.Density <= .01f) return;
            float fade = Mathf.Clamp01((echoesUntil - clock) / .30f);
            Color dark = CombatVisuals.Informative(new Color(.16f, .22f, .31f));
            Color silver = CombatVisuals.Informative(new Color(.56f, .76f, .91f));
            Color edge = new(silver.r, silver.g, silver.b, .47f * fade);
            Vector3 right = echo.right, forward = echo.forward;
            Vector3 at = echo.position;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outer = at + right * (.70f * side);
                Stroke(outer - forward * .50f, outer - forward * .13f, .033f, edge);
                Stroke(outer + forward * .15f, outer + forward * .52f, .033f, edge);
            }
            var form = warningMesh.Solids(warningRoot.worldToLocalMatrix,
                fade * Mathf.Lerp(.27f, .50f, AccessibilitySettings.FlashIntensity));
            int count = CombatVisuals.Details(5, 2);
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2.399963f + clock * .42f;
                Vector3 radial = right * Mathf.Cos(angle) + forward * Mathf.Sin(angle);
                Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                Vector3 p = at + radial * (.60f + .12f * Mathf.Sin(i * 3.1f)) +
                    Vector3.up * (.33f + .24f * Mathf.Sin(angle * .9f + i));
                form.Chip(p, tangent * .095f, Vector3.up * (.13f + .045f * (i % 3)),
                    radial * .045f, dark, silver);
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

        private void ClearMechanics()
        {
            HideBars();
            HideEchoes();
            figures[0] = figures[1] = default;
            foreach (Stage04BossMinionArt minion in minions) minion?.Hide();
            threadLive = false;
            ClearBossArt();
            warningMesh?.Hide();
            attack = -1;
            rushing = false;
            hasFollow = followReleased = followAnnounced = false;
            followAt = 0f;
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

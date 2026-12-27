using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    // Floor II changes attack decisions, not health, doors, projectile pooling or actor ownership.
    public sealed partial class Stage02Enemy
    {
        private enum SecondMove { Lash, Scissor, Rush, LongRush, Bolt, Fork, Repeat, Leap, ScatteringLeap }
        private struct DollMark
        {
            public EnemyVariantCue Cue;
            public Vector3 Position;
            public float Elapsed;
            public bool Spent;
        }

        private static readonly Color Ceramic = new(.55f, .87f, 1f);
        private static readonly Color Cord = new(1f, .62f, .39f);
        private static readonly Color Mirror = new(.91f, .65f, 1f);
        private static readonly Color DollInk = new(.91f, .54f, .68f);
        private const float HazardWarmup = .65f, HazardDuration = 2.45f;
        [SerializeField] private GameObject twinLeftArt, twinRightArt;
        [SerializeField] private LineRenderer twinCord;

        private Stage02Enemy twin;
        private bool linkedTwin, twinSecondary;
        private float rage, observedAt = -100f;
        private Vector3 rememberedShot, secondOrigin, secondFxOrigin, announcedLanding;
        private PlayerCombat observedCombat;
        private EnemyVariantCue secondCue, secondFlankCue, secondExtraCue;
        private DollMark[] dollMarks;
        private int nextDollMark;
        private SecondMove secondMove;
        private float secondDuration, secondWidth, secondLane;
        private bool secondResolved, secondEchoSpent;
        private Stage02Enemy[] secondRoomPeers;
        private int secondRoomSlot;
        private bool IsChildhoodII => archetype >= Archetype.Puppet && archetype <= Archetype.BrokenDoll;
        internal bool UsesSecondFloorCombat => IsChildhoodII || IsSecondFloorMinor;
        internal bool SecondFloorBackline => archetype is Archetype.Hollow or Archetype.Reflection ||
            archetype == Archetype.Twins && twinSecondary && !TwinEnraged;

        internal void ConfigureSecondFloorGroup(Stage02Enemy[] peers, int slot)
        {
            if (!UsesRoomRoles || peers.Length < 2)
                return;
            secondRoomPeers = peers;
            secondRoomSlot = slot;
            openingAttackDelay = Mathf.Min(openingAttackDelay, .27f + .08f * (slot % 3));
        }
        public float Aggression => rage;
        public bool TwinEnraged => linkedTwin && (twin == null || twin.IsDefeated);
        internal Vector3 ReplayedAim => rememberedShot;

        public void LinkTwin(Stage02Enemy other, bool secondary)
        {
            if (archetype != Archetype.Twins || other == this || other == null || other.archetype != Archetype.Twins)
                return;
            twin = other;
            linkedTwin = true;
            twinSecondary = secondary;
            if (twinLeftArt != null) twinLeftArt.SetActive(!secondary);
            if (twinRightArt != null) twinRightArt.SetActive(secondary);
            UpdateTwinCord();
        }

        private void UpdateTwinCord()
        {
            if (twinCord == null)
                return;
            bool live = linkedTwin && !twinSecondary && !IsDefeated && !TwinEnraged && twin.gameObject.activeInHierarchy;
            twinCord.enabled = live;
            if (!live) return;
            Vector3 a = LiveSkin != null ? LiveSkin["HandR"].position : transform.position + Vector3.up * .74f;
            Vector3 b = twin.LiveSkin != null ? twin.LiveSkin["HandL"].position : twin.transform.position + Vector3.up * .74f;
            Vector3 d = b - a;
            float sag = Mathf.Min(.41f, d.magnitude * .11f);
            twinCord.SetPosition(0, a);
            twinCord.SetPosition(1, a + .31f * d - Vector3.up * sag);
            twinCord.SetPosition(2, a + .67f * d - Vector3.up * sag);
            twinCord.SetPosition(3, b);
        }

        private static Profile SecondFloorProfile(Archetype type) => type switch
        {
            Archetype.Puppet => new(14f, 2.34f, 3.38f, 1.06f, 6.40f, .49f, .94f, 2.4f, .64f, 5f, 1.55f, .82f),
            Archetype.Hollow => new(14f, 1.16f, 7.30f, 1.30f, 0f, .50f, 1.05f, 1.5f, .19f, 4.1f, 1.6f, .75f, 5.2f),
            Archetype.Twins => new(10.5f, 1.62f, 5.20f, 1.24f, 5.30f, .51f, .88f, 1.8f, .55f, 4f, 1.45f, .86f, 4.85f),
            Archetype.Grudge => new(24.5f, 1.13f, 3.75f, 1.25f, 5.10f, .62f, 1.22f, 3.3f, .72f, 7.2f, 2.3f, .90f),
            Archetype.Reflection => new(17.5f, 1.72f, 7.45f, 1.25f, 0f, .64f, 1.02f, 1.5f, .16f, 4.7f, 1.55f, .99f, 5.15f),
            Archetype.BrokenDoll => new(14f, 1.82f, 3.94f, 1.22f, 5.30f, .73f, .95f, 2.15f, .92f, 4.9f, 1.65f, .89f),
            _ => Whisper
        };

        private void InitializeSecondFloorCombat()
        {
            secondCue = VariantMark("Floor II committed warning");
            if (archetype is Archetype.Hollow or Archetype.Twins or Archetype.Puppet or Archetype.Reflection)
                secondFlankCue = VariantMark("Floor II second direction");
            if (archetype is Archetype.Hollow or Archetype.Reflection)
                secondExtraCue = VariantMark("Floor II third direction");
            if (archetype == Archetype.BrokenDoll)
                dollMarks = new[]
                {
                    new DollMark { Cue = VariantMark("Broken Doll hazard A") },
                    new DollMark { Cue = VariantMark("Broken Doll hazard B") }
                };
        }

        private void BeginSecondFloorObservation()
        {
            if (archetype != Archetype.Reflection || player == null)
                return;
            observedCombat = player.GetComponentInParent<PlayerCombat>() ?? player.GetComponentInChildren<PlayerCombat>();
            if (observedCombat != null)
                observedCombat.Fired += ObserveSecondFloorScream;
        }

        private void ObserveSecondFloorScream(bool _)
        {
            if (observedCombat == null || IsDefeated || (player.position - transform.position).sqrMagnitude > 100f)
                return;
            var direction = Flatten(observedCombat.LastPrimaryHearingDirection);
            if (direction.sqrMagnitude < .04f)
                return;
            rememberedShot = direction.normalized;
            observedAt = Time.time;
        }

        private void ObserveSecondFloorHit(DamageHit hit)
        {
            if (archetype == Archetype.Grudge && hit.Amount > 0f)
                rage = Mathf.Clamp01(rage + Mathf.Min(.42f, hit.Amount * .087f));
        }

        private void EndSecondFloorCombat()
        {
            ClearSecondFloorMotion();
            if (observedCombat != null)
                observedCombat.Fired -= ObserveSecondFloorScream;
            observedCombat = null;
            if (twinCord != null) twinCord.enabled = false;
            HideSecondFloorTell();
            if (dollMarks == null)
                return;
            for (int i = 0; i < dollMarks.Length; i++)
            {
                dollMarks[i].Elapsed = 0f;
                dollMarks[i].Cue?.Hide();
            }
        }

        private void HideSecondFloorTell()
        {
            secondCue?.Hide();
            secondFlankCue?.Hide();
            secondExtraCue?.Hide();
        }

        private void UpdateSecondFloorCombat(float dt, Vector3 toward, float distance)
        {
            if (HostileActionsReady) TickDollMarks(dt);
            if (archetype == Archetype.Twins && LiveSkin == null) UpdateTwinCord();
            Vector3 start = transform.position;
            Vector3 velocity = Vector3.zero;
            if (CurrentState is State.Idle or State.Spawn or State.Hurt)
            {
                Face(toward, dt);
                if (timeLeft <= 0f)
                    ChangeState(State.Chase);
            }
            else if (CurrentState == State.Recovery)
            {
                velocity = SecondAdvance(toward, distance, dt, SecondRanged ? .82f : .52f);
                if (timeLeft <= 0f)
                    ChangeState(State.Chase);
            }
            else if (CurrentState is State.Chase or State.Reposition)
            {
                attackDelay = Mathf.Max(0f, attackDelay - dt);
                if (SecondFloorBackline && TryBacklinePeel(toward, distance, out Vector3 peel))
                {
                    velocity = peel * (Speed * .88f);
                    Face(toward, dt);
                }
                else if (EntryAttackReady && attackDelay <= 0f && distance <= CommitRange() &&
                    body.Sight(transform.position, toward, Mathf.Max(0f, distance - .25f)) &&
                    (attackPermission == null || attackPermission(this)))
                    BeginSecondFloorAttack(toward, distance);
                else
                    velocity = SecondAdvance(toward, distance, dt, 1f);
            }
            else if (CurrentState == State.Telegraph)
            {
                DrawSecondFloorTell(Mathf.Clamp01(stateAge / warningTime));
                Face(lockedAim, dt, true);
                if (timeLeft <= 0f)
                {
                    if (SecondRush || SecondLeap)
                        plannedTravel = Mathf.Min(plannedTravel, body.DashClearance(lockedAim, plannedTravel));
                    if (SecondLeap && !MatchesDollLanding(announcedLanding, transform.position + lockedAim * plannedTravel))
                    {
                        // A moving prop crossed the route after the circle was committed.
                        // Don't replace the advertised landing with a surprise one.
                        FinishSecondAttack();
                    }
                    else
                    {
                        if (SecondLeap)
                            body.SetPlayerPassThrough(true);
                        ChangeState(State.Attack, secondDuration);
                    }
                }
            }
            else if (CurrentState == State.Attack && (SecondRush || SecondLeap))
            {
                if (continuousCombat) Face(lockedAim, dt, true);
                float from = ProgressSecond((stateAge - dt) / secondDuration);
                float to = ProgressSecond(stateAge / secondDuration);
                velocity = lockedAim * (Mathf.Max(0f, to - from) * plannedTravel / dt);
            }

            else if (CurrentState == State.Attack && SecondRanged)
            {
                // Room attacks and echoed shots keep their original heading.
                if (!continuousCombat && stateAge < .08f && secondMove != SecondMove.Repeat)
                    lockedAim = toward;
                velocity = SecondAdvance(toward, distance, dt, .76f);
                Face(lockedAim, dt, true);
            }

            velocity = EaseIntoEntryCombat(velocity, toward, distance, dt);
            bool blocked = body.Move(velocity, dt);
            if (CurrentState == State.Attack && (!continuousCombat || stateAge > 0f))
                ResolveSecondFloorAttack(start, blocked);
            else if (velocity.sqrMagnitude > .32f && Flatten(transform.position - start).sqrMagnitude > .00001f)
                Footfall();

            Vector3 displacement = Flatten(transform.position - start);
            presentation.Pose(CurrentState, stateAge, secondDuration, dt,
                displacement / dt, warningTime, orbitDirection);
            SampleSecondFloorMotion(displacement.magnitude / dt, dt);
        }

        private Vector3 SecondAdvance(Vector3 toward, float distance, float dt, float factor)
        {
            Vector3 intent = SecondIntent(toward, distance).normalized;
            Vector3 steer = CurrentState == State.Attack ? body.Steer(intent) : SteerCrowd(intent, toward, distance);
            float pace = archetype switch
            {
                Archetype.Puppet => .43f + 1.12f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(stateAge * 11.6f)), 2f),
                Archetype.BrokenDoll => .52f + .64f * Mathf.Abs(Mathf.Sin(stateAge * 7f)),
                Archetype.Grudge => .91f + .38f * rage,
                Archetype.Twins when TwinEnraged => 1.27f,
                _ => 1f
            };
            Vector3 facing = archetype is Archetype.Hollow or Archetype.Reflection ? toward : steer;
            if (CurrentState != State.Attack)
                Face(facing, dt);
            return steer * (Speed * pace * factor * LocomotionPace);
        }

        private Vector3 SecondIntent(Vector3 toward, float distance)
        {
            Vector3 side = Vector3.Cross(Vector3.up, toward) * orbitDirection;
            if (archetype == Archetype.Twins && linkedTwin && !TwinEnraged)
            {
                Vector3 gap = Flatten(twin.transform.position - transform.position);
                if (gap.sqrMagnitude > 23f)
                    return gap.normalized * .79f + toward * .24f;
            }
            if (SecondFloorBackline)
            {
                Vector3 preferred = distance > 5.4f ? toward + side * .13f :
                    side + toward * (distance > 4.65f ? .30f : 0f);
                if (archetype == Archetype.Reflection && distance <= 5.4f)
                {
                    float mirroredStep = -Vector3.Dot(targetVelocity, side);
                    if (Mathf.Abs(mirroredStep) > .65f)
                        preferred = side * Mathf.Sign(mirroredStep) + toward * (distance > 4.65f ? .22f : 0f);
                }
                if (TryBacklinePeel(toward, distance, out Vector3 peel))
                    return peel;
                return BacklineWithCover(toward, distance, preferred);
            }

            if (TrySecondFloorFlank(toward, distance, out Vector3 flank))
                return flank;
            return archetype switch
            {
                Archetype.Puppet => toward + .37f * side * Mathf.Sin(stateAge * 6.6f),
                Archetype.BrokenDoll => toward + side * .35f,
                _ => toward
            };
        }

        private bool TrySecondFloorFlank(Vector3 toward, float distance, out Vector3 intent)
        {
            intent = Vector3.zero;
            if (secondRoomPeers == null || secondRoomSlot == 0 ||
                distance <= (IsChildhoodII ? CommitRange() : Reach) + .20f)
                return false;

            Vector3 right = Vector3.Cross(Vector3.up, toward);
            // The first live melee actor in this line keeps the approach; later
            // actors yield even if there is a shooter between them in the roster.
            for (int i = 0; i < secondRoomSlot; i++)
            {
                Stage02Enemy ally = secondRoomPeers[i];
                if (ally == null || ally == this || !ally.activated || !ally.isActiveAndEnabled ||
                    ally.IsDefeated || ally.CombatBackline)
                    continue;

                Vector3 toAlly = Flatten(ally.transform.position - transform.position);
                if (toAlly.sqrMagnitude > 19.36f)
                    continue;
                Vector3 allyApproach = toward * distance - toAlly;
                if (allyApproach.sqrMagnitude < .04f || Vector3.Dot(toward, allyApproach.normalized) < .78f)
                    continue;

                float lateral = Vector3.Dot(toAlly, right);
                float away = Mathf.Abs(lateral) > .24f ? -Mathf.Sign(lateral) : orbitDirection;
                Vector3 candidate = (toward * .83f + right * (.60f * away)).normalized;
                if (!body.HasStepClearance(candidate))
                    continue; // In a narrow lane use normal obstacle-aware pursuit.
                intent = candidate;
                return true;
            }
            return false;
        }

        private float CommitRange() => archetype switch
        {
            Archetype.Puppet => 2.45f,
            Archetype.Hollow or Archetype.Reflection => 6.1f,
            Archetype.Twins when !twinSecondary && !TwinEnraged => 3.35f,
            _ => profile.reach + (archetype == Archetype.Grudge && rage >= .54f ? .95f : 0f)
        };

        private void BeginSecondFloorAttack(Vector3 toward, float distance)
        {
            bool odd = (attackCount++ & 1) != 0;
            secondMove = archetype switch
            {
                Archetype.Puppet => odd ? SecondMove.Scissor : SecondMove.Lash,
                Archetype.Hollow => odd ? SecondMove.Fork : SecondMove.Bolt,
                Archetype.Twins when twinSecondary && !TwinEnraged => odd ? SecondMove.Fork : SecondMove.Bolt,
                Archetype.Twins when twinSecondary => odd ? SecondMove.Repeat : SecondMove.Rush,
                Archetype.Twins when TwinEnraged => odd ? SecondMove.Bolt : SecondMove.LongRush,
                Archetype.Twins => odd ? SecondMove.Lash : SecondMove.Rush,
                Archetype.Grudge => rage >= .54f ? SecondMove.LongRush : odd ? SecondMove.Lash : SecondMove.Rush,
                Archetype.Reflection => Time.time - observedAt < 5f && rememberedShot.sqrMagnitude > .1f && odd
                    ? SecondMove.Repeat : SecondMove.Bolt,
                _ => odd ? SecondMove.ScatteringLeap : SecondMove.Leap
            };
            bool replay = archetype == Archetype.Reflection && secondMove == SecondMove.Repeat;
            lockedAim = replay ? rememberedShot : toward;
            if (replay)
                observedAt = -100f;
            aimLocked = true;
            plannedTravel = 0f;
            secondDuration = secondMove == SecondMove.Repeat ? .87f :
                SecondLeap ? profile.attack : secondMove == SecondMove.LongRush ? .70f : profile.attack;
            secondWidth = SecondLeap ? profile.impactRadius
                : secondMove == SecondMove.LongRush ? .91f : SecondRush ? .67f : secondMove == SecondMove.Scissor ? .49f : .51f;
            secondLane = SecondRanged ? profile.reach + 1f : archetype == Archetype.Puppet ? 2.34f : 2.63f;
            if (SecondRush || SecondLeap)
            {
                float wanted = secondMove == SecondMove.LongRush ? 4.56f :
                    SecondLeap ? Mathf.Clamp(distance, .82f, 3.70f) : 2.85f;
                if (SecondLeap && !continuousCombat)
                {
                    Vector3 cut = DollCutoffDirection(toward, targetVelocity, distance);
                    if (Vector3.Dot(cut, toward) < .9999f &&
                        body.DashClearance(cut, wanted) >= wanted &&
                        body.HasGround(transform.position + cut * wanted))
                        lockedAim = cut;
                }
                plannedTravel = body.DashClearance(lockedAim, wanted);
                if (SecondLeap)
                    announcedLanding = transform.position + lockedAim * plannedTravel;
            }
            if (archetype == Archetype.Grudge)
                rage = Mathf.Max(0f, rage - (secondMove == SecondMove.LongRush ? .72f : .08f));
            secondOrigin = secondFxOrigin = transform.position;
            secondResolved = secondEchoSpent = false;
            attackSpent = false;
            if (SecondRanged || continuousCombat)
            {
                warningTime = 0f;
                if (SecondRanged || !SecondRush && !SecondLeap)
                    PlayCue(sound.tell,.52f);
                if (SecondLeap) body.SetPlayerPassThrough(true);
                if (continuousCombat) Face(lockedAim, Time.deltaTime, true);
                ChangeState(State.Attack, secondDuration);
                return;
            }

            // Only high-commitment moves have a floor marker; ordinary melee reads from the pose.
            warningTime = secondMove switch
            {
                SecondMove.LongRush => .42f,
                SecondMove.Rush => .29f,
                SecondMove.ScatteringLeap => .43f,
                SecondMove.Leap => .35f,
                _ => .16f
            };
            ChangeState(State.Telegraph, warningTime);
        }

        private bool SecondLeap => secondMove is SecondMove.Leap or SecondMove.ScatteringLeap;
        private bool SecondRush => secondMove is SecondMove.Rush or SecondMove.LongRush;
        private bool SecondRanged => secondMove is SecondMove.Bolt or SecondMove.Fork or SecondMove.Repeat;
        private float ProgressSecond(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

        private void DrawSecondFloorTell(float progress)
        {
            if (secondCue == null || !(SecondRush || SecondLeap))
                return;
            if (SecondLeap)
                secondCue.Circle(announcedLanding, secondWidth, DollInk, progress, false);
            else
                ShowSecondLane(secondCue, lockedAim, Cord, progress, secondWidth);
        }

        private Vector3 SideRay(int side)
        {
            float angle = secondMove == SecondMove.Scissor ? 18f : archetype == Archetype.Twins ? 14f : 21f;
            return Quaternion.AngleAxis(side * angle, Vector3.up) * lockedAim;
        }

        private void ShowSecondLane(EnemyVariantCue marker, Vector3 aim, Color color, float progress, float width)
        {
            if (marker == null)
                return;
            float limit = SecondRush ? plannedTravel : secondLane;
            float clear = body.Clearance(secondOrigin, aim, limit, SecondRush ? .29f : .12f);
            marker.ThreatLane(secondOrigin, aim, Mathf.Max(.19f, clear), width, color, progress, SecondRanged);
        }

        private void ResolveSecondFloorAttack(Vector3 start, bool blocked)
        {
            if (SecondRush)
            {
                // A moving body uses the ordinary capsule, not a ray going through furniture.
                TrySecondSweep(start, transform.position - start, secondWidth, false);
                bool ending = blocked || timeLeft <= 0f;
                DrawSecondRush(ending);
                if (ending) FinishSecondAttack();
                return;
            }
            if (SecondLeap)
            {
                if (blocked || timeLeft <= 0f)
                {
                    var ground = transform.position;
                    if (MatchesDollLanding(announcedLanding, ground))
                    {
                        TryAreaHit(ground, secondWidth, 1f);
                        PlantDollMark(ground);
                        if (secondMove == SecondMove.ScatteringLeap)
                        {
                            Vector3 trail = ground - lockedAim * 1.65f;
                            if (body.Sight(ground, -lockedAim, 1.65f))
                                PlantDollMark(trail);
                        }
                    }
                    projectiles?.Effects?.PlayChildhoodII(EnemyAttackFx.IIDollSpring, gameObject,
                        ground + Vector3.up * .065f, lockedAim, secondWidth, 0f);
                    FinishSecondAttack();
                }
                return;
            }

            if (!secondResolved && stateAge >= SecondContactAt)
            {
                secondResolved = true;
                PlayStrike();
                if (SecondRanged)
                {
                    secondOrigin = transform.position;
                    ReleaseSecondShot();
                }
                else if (secondMove == SecondMove.Scissor)
                {
                    TrySecondSweep(secondOrigin, SideRay(-1) * secondLane, secondWidth, true);
                    DrawSecondSweep(SideRay(-1));
                }
                else
                {
                    TrySecondSweep(secondOrigin, lockedAim * secondLane, secondWidth, true);
                    DrawSecondSweep(lockedAim);
                }
            }
            // Both blades share attackSpent. Stepping into the second arc is dangerous,
            // but crossing the overlap cannot cost two hits.
            if (secondMove == SecondMove.Scissor && secondResolved && !secondEchoSpent &&
                stateAge >= SecondContactAt + ScissorGap)
            {
                secondEchoSpent = true;
                var right = SideRay(1);
                TrySecondSweep(secondOrigin,right * secondLane,secondWidth,true);
                DrawSecondSweep(right);
                PlayCue(sound.strike,.46f);
            }
            if (secondMove == SecondMove.Repeat && secondResolved && !secondEchoSpent && stateAge >= SecondEchoAt)
            {
                secondEchoSpent = true;
                secondOrigin = transform.position;
                PlayCue(sound.strike,.51f);
                FireSecondRay(lockedAim, .75f);
            }
            if (timeLeft <= 0f)
                FinishSecondAttack();
        }

        private void ReleaseSecondShot()
        {
            if (secondMove == SecondMove.Fork)
            {
                FireSecondRay(SideRay(-1), .92f);
                if (archetype == Archetype.Hollow)
                    FireSecondRay(lockedAim, .87f);
                FireSecondRay(SideRay(1), .92f);
            }
            else
                FireSecondRay(lockedAim, 1f);

        }

        private void FireSecondRay(Vector3 direction, float factor)
        {
            if (projectiles == null)
                return;
            float range = body.Clearance(secondOrigin, direction, secondLane, .14f);
            if (range < .36f)
                return;
            Vector3 muzzle = presentation.AimOrigin(direction, offenseOrigin);
            // Bring it back inside the collision capsule if the muzzle is jammed against a wall.
            float muzzleShift = Mathf.Clamp(Vector3.Dot(muzzle - transform.position, direction), 0f, .52f);
            float exitDistance = body.Clearance(transform.position, direction, muzzleShift + .09f, .14f);
            Vector3 origin = transform.position + Vector3.up * .88f +
                direction * Mathf.Max(0f, Mathf.Min(exitDistance - .08f, muzzleShift));
            projectiles.SpawnEnemy(origin, direction, gameObject, factor * profile.damage,
                profile.shotSpeed, range, profile.knockback, archetype == Archetype.Reflection ? HostileShot.Shockwave : HostileShot.Shard);

            float clearance = range - Mathf.Max(0f, Vector3.Dot(origin - secondOrigin, direction));
            var effect = archetype == Archetype.Reflection ? EnemyAttackFx.IIReflectionBreak :
                archetype == Archetype.Twins ? EnemyAttackFx.IITwinReceiver : EnemyAttackFx.IIHollowPulse;
            projectiles.Effects?.PlayChildhoodII(effect, gameObject, origin, direction,
                factor < .80f ? .40f : .52f, Mathf.Min(1.63f, clearance));
        }

        private void DrawSecondRush(bool ending)
        {
            Vector3 moved = Flatten(transform.position - secondFxOrigin);
            float travel = moved.magnitude;
            if (travel < (ending ? .13f : .58f))
                return;
            var grudge = archetype == Archetype.Grudge;
            projectiles?.Effects?.PlayChildhoodII(grudge ? EnemyAttackFx.IIGrudgeWake : EnemyAttackFx.IITwinStriker,
                gameObject, secondFxOrigin + Vector3.up * (grudge ? .025f : .24f), moved, secondWidth, travel);
            secondFxOrigin = transform.position;
        }

        private void DrawSecondSweep(Vector3 direction)
        {
            if (projectiles?.Effects == null)
                return;
            float clear = body.Clearance(secondOrigin, direction, secondLane, .12f);
            var kind = archetype switch
            {
                Archetype.Puppet => EnemyAttackFx.IIPuppetCut,
                Archetype.Grudge => EnemyAttackFx.IIGrudgeWake,
                _ => EnemyAttackFx.IITwinStriker
            };
            var socket = LiveSkin != null && archetype != Archetype.Grudge
                ? LiveSkin[secondEchoSpent ? "HandR" : "HandL"] : null;
            projectiles.Effects.PlayChildhoodII(kind, gameObject,
                secondOrigin + Vector3.up * (archetype == Archetype.Grudge ? .035f : .44f),
                direction, secondWidth, clear, socket);
        }

        private void TrySecondSweep(Vector3 start, Vector3 displacement, float radius, bool directional)
        {
            if (attackSpent || player == null || playerHealth == null || playerHealth.IsDead)
                return;
            Vector3 travel = Flatten(displacement);
            Vector3 toActor = Flatten(player.position - start);
            float originalLength = travel.magnitude;
            if (directional && originalLength > .001f)
                travel = travel.normalized * body.Clearance(start, travel.normalized, originalLength, .12f);
            if (directional && Vector3.Dot(toActor, travel) < 0f)
                return;
            Vector3 center = start + travel * (travel.sqrMagnitude < .0001f ? 0f :
                Mathf.Clamp01(Vector3.Dot(toActor, travel) / travel.sqrMagnitude));
            if (Vector3.Dot(Flatten(player.position - center), lockedAim) < -.72f)
                return;
            if (TryAreaHit(center, radius, profile.damage))
                attackSpent = true;
        }

        private void FinishSecondAttack()
        {
            attackDelay = profile.releaseDelay * .88f * VariantRest * (TwinEnraged ? .80f : 1f) * AttackRestVariation;
            ChangeState(State.Recovery, profile.recovery * (SecondRanged ? .52f : .68f) *
                VariantRest * (TwinEnraged ? .78f : 1f));
        }

        private void PlantDollMark(Vector3 place)
        {
            if (dollMarks == null || !body.HasGround(place))
                return;
            ref var mark = ref dollMarks[nextDollMark++ % dollMarks.Length];
            mark.Position = place;
            mark.Elapsed = .001f;
            mark.Spent = false;
            mark.Cue.Circle(place, .86f, DollInk, 0f, false);
        }

        private void TickDollMarks(float dt)
        {
            if (dollMarks == null)
                return;
            for (int i = 0; i < dollMarks.Length; i++)
            {
                ref var mark = ref dollMarks[i];
                if (mark.Elapsed <= 0f)
                    continue;
                bool wasLive = mark.Elapsed > HazardWarmup;
                mark.Elapsed += dt;
                if (mark.Elapsed >= HazardDuration)
                {
                    mark.Elapsed = 0f;
                    mark.Cue.Hide();
                    continue;
                }
                bool live = mark.Elapsed > HazardWarmup;
                mark.Cue.Circle(mark.Position, .86f, DollInk, mark.Elapsed / HazardWarmup, live);
                if (live && !wasLive)
                    projectiles?.Effects?.PlayChildhoodII(EnemyAttackFx.IIDollMark, gameObject,
                        mark.Position + Vector3.up * .055f, Vector3.forward, .86f, 0f);
                if (live && !mark.Spent && TryAreaHit(mark.Position, .86f, 1f))
                    mark.Spent = true;
            }
        }
    }
}

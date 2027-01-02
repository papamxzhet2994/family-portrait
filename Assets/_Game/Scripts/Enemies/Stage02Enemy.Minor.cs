using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        internal bool IsMinorEnemy => archetype is >= Archetype.Mite and <= Archetype.SplitterWhelp || IsSecondFloorMinor;
        internal bool IsSplitterWhelp => archetype is Archetype.SplitterWhelp or Archetype.SeamScrap;
        private bool MinorLeap => archetype is Archetype.Tick or Archetype.JackSpring;
        private bool MinorRush => archetype is Archetype.WindUp or Archetype.TinSkate;
        private bool MinorShot => archetype is Archetype.Spitter or Archetype.Viewfinder;
        private const float PopperRadius = 1.65f;
        private float tickStartY;
        private bool SelfDetonated { get; set; }
        private bool ContactStrike => archetype == Archetype.Dustling;
        private bool StationaryMinorStrike => ContactStrike || MinorShot || archetype == Archetype.Popper || pullSupportCast;
        private EnemyVariantCue minorCue;
        [SerializeField] private Material minorParticleMaterial;
        private Vector3 flyDirection;
        private float flyTime, flyLength, flyFloor, flyReadyAt, flyBank;
        private float minorFxAt;
        private bool dustContactSpent;

        internal bool IsFlyingOverFurniture => flyTime > 0f;
        private Color MinorInk => archetype switch
        {
            Archetype.Mite => new(.90f,.44f,.24f),
            Archetype.Fly => new(.58f,.87f,.73f),
            Archetype.Dustling => new(.83f,.77f,.58f),
            Archetype.Tick => new(.86f,.69f,.35f),
            Archetype.Spitter => new(.72f,.88f,.37f),
            Archetype.Popper => new(1f,.48f,.31f),
            Archetype.Splitter or Archetype.SplitterWhelp => new(.78f,.53f,.78f),
            _ when IsSecondFloorMinor => SecondMinorInk,
            _ => new(1f,.72f,.33f)
        };

        private static Profile MinorProfile(Archetype type) => type switch
        {
            Archetype.Mite => new Profile(3.2f, 3.04f, 1.14f, .29f, 4.7f, .22f, .44f, 1.75f, .56f, 1.2f, .80f, .39f),
            Archetype.Fly => new Profile(4f, 2.45f, 1.77f, .36f, 4.4f, .29f, .48f, 1.55f, .61f, 1.4f, .94f, .49f),
            Archetype.Dustling => new Profile(3.5f, 1.10f, .72f, .24f, 0f, .21f, .36f, 1.16f, .73f, 1.1f, .85f, .85f),
            Archetype.WindUp => new Profile(6.6f, 1.68f, 4.0f, .43f, 6.6f, .54f, .57f, 2.3f, .63f, 2.6f, 1.1f, .61f),
            Archetype.Tick => new Profile(5.4f, 1.80f, 3.05f, .46f, 6.6f, .38f, .56f, 1.7f, .60f, 1.5f, .90f, .66f),
            Archetype.Spitter => new Profile(5.6f, 1.48f, 6.9f, .48f, 0f, .26f, .66f, 1.25f, .18f, 1.8f, .90f, 1.22f, 5.2f),
            Archetype.Popper => new Profile(4.7f, 1.63f, 1.93f, .78f, 0f, .18f, .48f, 2.2f, PopperRadius, 1.6f, .87f, .53f),
            Archetype.Splitter => new Profile(5.0f, 1.37f, 1.23f, .31f, 3.8f, .24f, .50f, 1.35f, .53f, 1.55f, .88f, .63f),
            >= Archetype.ButtonEye and <= Archetype.SeamScrap => SecondMinorProfile(type),
            _ => new Profile(1.7f, 1.69f, .92f, .32f, 3.1f, .21f, .52f, 1.08f, .46f, .83f, .61f, .68f)
        };

        private void InitializeMinorCues() => minorCue = VariantMark("Minor enemy - committed tell");
        private void ClearMinorCue()
        {
            minorCue?.Hide();
            if (CurrentState != State.Attack && CurrentState != State.Telegraph)
            {
                pullTarget = null;
                pullSupportCast = false;
            }
        }

        private void UpdateMinorEnemy(float dt, Vector3 toward, float distance)
        {
            Vector3 start = transform.position;
            Vector3 velocity = Vector3.zero;
            if (flyTime > 0f)
            {
                TickFlyHop(dt);
                PoseMinor(start, dt);
                return;
            }

            switch (CurrentState)
            {
                case State.Spawn:
                case State.Hurt:
                case State.Idle:
                    Face(toward, dt);
                    if (timeLeft <= 0f) ChangeState(State.Chase);
                    break;
                case State.Recovery:
                    if (timeLeft <= 0f) ChangeState(State.Chase);
                    if (continuousCombat && distance < 1.28f &&
                        archetype is Archetype.Mite or Archetype.Splitter or Archetype.SplitterWhelp or Archetype.ButtonEye)
                        velocity = body.Steer(-lockedAim) * (Speed * .57f * Mathf.Clamp01(timeLeft / .14f));
                    if (continuousCombat && MinorShot)
                        velocity = FirstMovingShot(toward, distance, dt, .76f);
                    // The wind-up stops fully while it resets its ratchet.
                    if (archetype == Archetype.Fly)
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, toward) * orbitDirection;
                        velocity = SteerCrowd((side - toward * .19f).normalized, toward, distance) * Speed * .62f;
                    }
                    break;
                case State.Chase:
                case State.Reposition:
                    attackDelay = Mathf.Max(0f, attackDelay - dt);
                    if (EntryAttackReady && archetype == Archetype.Fly && TryFlyHop(toward, distance))
                        break;
                    if (EntryAttackReady && attackDelay <= 0f && distance <= profile.reach &&
                        CanMinorAttack(toward, distance))
                    {
                        warningTime = continuousCombat ? 0f : profile.warning;
                        Face(lockedAim, dt, true);
                        dustContactSpent = false;
                        if (continuousCombat)
                            BeginMinorAttack(toward, distance);
                        else
                            ChangeState(State.Telegraph, warningTime);
                        break;
                    }
                    Vector3 tangent = Vector3.Cross(Vector3.up, toward);
                    float curve = archetype == Archetype.Fly ? .56f * Mathf.Sin(Time.time * 2.65f + spawnOffset * 7f) :
                        archetype == Archetype.Mite ? .19f * orbitDirection * Mathf.Sin(stateAge * 6.2f) : 0f;
                    var intent = (toward + tangent * curve).normalized;
                    if (archetype == Archetype.ButtonEye)
                        intent = (toward + tangent * (orbitDirection * Mathf.Lerp(.10f, .52f,
                            Mathf.InverseLerp(1.3f, 3.8f, distance)))).normalized;
                    if (MinorShot)
                    {
                        float rangeBias = Mathf.Clamp((distance - (archetype == Archetype.Viewfinder ? 5f : 4.5f)) * .63f, -.91f, 1.1f);
                        intent = (toward * rangeBias + tangent * (orbitDirection * .61f)).normalized;
                    }
                    var steer = SteerCrowd(intent, toward, distance);
                    Face((continuousCombat && MinorShot || steer.sqrMagnitude <= .01f) ? toward : steer, dt);
                    velocity = EaseIntoEntryCombat(steer * Speed * LocomotionPace * SecondMinorPace, toward, distance, dt);
                    break;
                case State.Telegraph:
                    Face(lockedAim, dt, true);
                    DrawMinorTell(Mathf.Clamp01(stateAge / warningTime));
                    if (timeLeft <= 0f)
                    {
                        BeginMinorAttack(toward, distance);
                        if (SelfDetonated) return;
                    }
                    break;
                case State.Attack:
                    if (continuousCombat && !MinorShot) Face(lockedAim, dt, true);
                    if (MinorLeap)
                    {
                        TickJumpAttack(dt);
                        PoseMinor(start, dt);
                        return;
                    }
                    if (continuousCombat && MinorShot)
                        velocity = FirstMovingShot(toward, distance, dt, .76f);
                    if (!StationaryMinorStrike || archetype == Archetype.Popper)
                    {
                        float duration = profile.attack;
                        float step = continuousCombat
                            ? Mathf.SmoothStep(0f, 1f, stateAge / duration) - Mathf.SmoothStep(0f, 1f, (stateAge - dt) / duration)
                            : Mathf.Clamp01(stateAge / duration) - Mathf.Clamp01((stateAge - dt) / duration);
                        velocity = lockedAim * (Mathf.Max(0f, step) * plannedTravel / dt);
                    }
                    break;
            }

            bool blocked = body.Move(velocity, dt);
            if (CurrentState == State.Attack && (!continuousCombat || stateAge > 0f))
            {
                if (archetype == Archetype.Popper && timeLeft <= 0f)
                {
                    Vector3 offset = Flatten(player.position - transform.position);
                    DetonatePopper(offset.normalized, offset.magnitude);
                    return;
                }
                bool extended = !continuousCombat || StationaryMinorStrike ||
                    stateAge >= Mathf.Min(.15f, profile.attack * .46f);
                if (ContactStrike)
                {
                    if (!dustContactSpent && distance < profile.impactRadius && HostileActionsReady &&
                        body.Sight(transform.position, toward, distance))
                    {
                        dustContactSpent = playerHealth != null &&
                            playerHealth.ApplyDamage(firstFloorBalance || tacticalDifficulty != null ? profile.damage : 1f, toward * profile.knockback, gameObject);
                    }
                }
                else if (!StationaryMinorStrike && extended)
                {
                    TryImpact(start, transform.position);
                    if (IsSecondFloorMinor) DrawSecondMinorContact(start);
                }
                if (timeLeft <= 0f || blocked && extended && !StationaryMinorStrike)
                    FinishMinorAttack();
            }
            else if (velocity.sqrMagnitude > .12f && Flatten(transform.position - start).sqrMagnitude > .00003f)
                Footfall();

            PoseMinor(start, dt);
        }

        private void BeginMinorAttack(Vector3 toward, float distance)
        {
            if (!StationaryMinorStrike)
            {
                plannedTravel = body.DashClearance(lockedAim, plannedTravel);
                if (plannedTravel < .14f)
                {
                    FinishMinorAttack();
                    return;
                }
            }
            // ChangeState clears the cue after entering Attack, retaining a PullCord ally.
            if (IsSecondFloorMinor)
            {
                secondMinorContactFx = false;
                secondMinorWakeOrigin = transform.position;
            }
            else if (archetype != Archetype.Popper)
                ReleaseMinorSparks(transform.position, lockedAim, false);
            tickStartY = transform.position.y;
            attackSpent = false;
            aimLocked = true;
            ChangeState(State.Attack, profile.attack);
            if (MinorShot)
                FireSpitterShot();
            else if (pullTarget != null)
                ReleasePullSignal();
            else if (archetype == Archetype.Popper && !continuousCombat)
                DetonatePopper(toward, distance);
        }

        private void PoseMinor(Vector3 start, float dt)
        {
            Vector3 motion = Flatten(transform.position - start) / Mathf.Max(.0001f, dt);
            presentation.Pose(CurrentState, stateAge, profile.attack, dt, motion, warningTime, orbitDirection);
            if (continuousCombat && archetype == Archetype.Popper && CurrentState == State.Attack && visual != null)
                visual.localScale *= 1f + .27f * Mathf.SmoothStep(0f, 1f, stateAge / profile.attack);
            if (IsSecondFloorMinor) PoseSecondMinor(dt, motion.magnitude);
            if (archetype == Archetype.Fly && visual != null)
            {
                float bank = flyTime > 0f ? orbitDirection * 16f * Mathf.Sin(Mathf.PI * flyTime / FlyHopDuration) : 0f;
                flyBank = Mathf.Lerp(flyBank, bank, 1f - Mathf.Exp(-dt * 17f));
                visual.localRotation *= Quaternion.Euler(0f, 0f, flyBank);
            }
        }

        private bool CanMinorAttack(Vector3 toward, float distance)
        {
            if (archetype == Archetype.PullCord)
            {
                pullSupportCast = false;
                pullTarget = FindPullSignalTarget();
                if (pullTarget != null)
                {
                    if (attackPermission == null || attackPermission(this))
                    {
                        lockedAim = Flatten(pullTarget.transform.position - transform.position).normalized;
                        plannedTravel = 0f;
                        pullSupportCast = true;
                        return true;
                    }
                    pullTarget = null;
                    return false;
                }
                if (distance > 1.42f)
                    return false;
            }
            if (!body.Sight(transform.position, toward, Mathf.Max(0f, distance - .12f)))
                return false;
            if (MinorShot && distance < (archetype == Archetype.Viewfinder ? 1.75f : 1.22f))
                return false; // Back up; do not spit point-blank.
            lockedAim = toward;
            float wish = 0f;
            if (MinorLeap)
                wish = Mathf.Min(archetype == Archetype.JackSpring ? 2.85f : 3.42f,
                    distance + (archetype == Archetype.JackSpring ? .14f : .35f));
            else if (MinorRush)
            {
                float heading = Mathf.Round(Mathf.Atan2(toward.x, toward.z) / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
                lockedAim = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
                // Quantize only if Adam is plausibly in that lane. No post-tell homing.
                if (Vector3.Dot(lockedAim, toward) < .976f)
                    lockedAim = toward;
                wish = archetype == Archetype.TinSkate ? Mathf.Min(3.12f, distance + .6f) : 3.45f;
            }
            else if (archetype == Archetype.Popper && continuousCombat)
                wish = Mathf.Min(.90f, distance);
            else if (!StationaryMinorStrike)
                wish = Mathf.Min(archetype == Archetype.Fly ? 1.28f : .91f, distance + .11f);
            plannedTravel = wish <= 0f ? 0f : body.DashClearance(lockedAim, wish);
            if (!StationaryMinorStrike && plannedTravel < (MinorLeap ? .78f : .21f))
                return false;
            if (MinorLeap && !body.HasGround(transform.position + lockedAim * plannedTravel))
                return false;
            return attackPermission == null || attackPermission(this);
        }

        private void TickJumpAttack(float dt)
        {
            Vector3 from = transform.position;
            float t = Mathf.Clamp01(stateAge / profile.attack);
            float earlier = Mathf.Clamp01((stateAge - dt) / profile.attack);
            float travel = Mathf.SmoothStep(0f, 1f, t) - Mathf.SmoothStep(0f, 1f, earlier);
            body.MoveFly(lockedAim * (plannedTravel * travel), tickStartY + (archetype == Archetype.JackSpring ? .82f : .50f) * Mathf.Sin(Mathf.PI * t), dt);
            if (archetype == Archetype.JackSpring)
            {
                if (t >= .995f) TryImpact(transform.position, transform.position, true);
            }
            else if (t >= .62f)
                TryImpact(from, transform.position, true); // No damage at takeoff or at the apex.
            if (t >= 1f)
            {
                if (IsSecondFloorMinor)
                    projectiles?.Effects?.PlayChildhoodII(EnemyAttackFx.IIJackLanding,gameObject,
                        transform.position + Vector3.up * .035f,lockedAim,profile.impactRadius,0f);
                else ReleaseMinorSparks(transform.position, lockedAim, false);
                FinishMinorAttack();
                if (SolidStrikes) LandStrike();
            }
        }

        private void FireSpitterShot()
        {
            if (attackSpent || projectiles == null || !HostileActionsReady)
                return;
            attackSpent = true;
            Vector3 origin = AttackShotOrigin();
            // The mouth cannot put a projectile through nearby furniture.
            if (!body.Sight(transform.position, lockedAim, .66f))
                return;
            projectiles.SpawnEnemy(origin, lockedAim, gameObject, profile.damage, profile.shotSpeed,
                archetype == Archetype.Viewfinder ? 7.25f : 8.3f, profile.knockback,
                archetype == Archetype.Viewfinder ? HostileShot.Shard : HostileShot.Spit,
                archetype == Archetype.Viewfinder ? profile.impactRadius : .18f);
            if (SolidStrikes) ReleaseShot(origin);
            else if (archetype == Archetype.Viewfinder)
                projectiles.Effects?.PlayChildhoodII(EnemyAttackFx.IIViewfinderSnap,gameObject,
                    origin,lockedAim,.38f,Mathf.Min(.65f,body.Clearance(transform.position,lockedAim,.75f,.11f)));
            else EmitAttackEffect(EnemyAttackFx.BossSpit,origin,.34f);
        }

        private void DetonatePopper(Vector3 toward, float distance)
        {
            if (SelfDetonated || !HostileActionsReady)
                return;
            SelfDetonated = true;
            Vector3 chest = Vector3.up * .46f;
            if (playerHealth != null && distance <= PopperRadius &&
                !Physics.Linecast(transform.position + chest, player.position + chest,
                    1 << LayerMask.NameToLayer("EnvironmentSolid"), QueryTriggerInteraction.Ignore) &&
                body.Sight(transform.position, toward, distance))
                playerHealth.ApplyDamage(profile.damage, toward * profile.knockback, gameObject);
            if (!SolidStrikes) EmitAttackEffect(EnemyAttackFx.ToyLanding, transform.position + Vector3.up * .05f, PopperRadius * .88f);
            health.ExpireFromOwnAbility();
        }

        private bool TryFlyHop(Vector3 direction, float distance)
        {
            if (Time.time < flyReadyAt || distance < 1.85f || !body.HasGround(transform.position) ||
                body.DashClearance(direction, 1.28f) >= 1.23f)
                return false;
            float length = Mathf.Min(2.42f, distance - .88f);
            if (length < 1.40f || !body.FindFlyCrossing(direction, length, .90f))
                return false;
            flyReadyAt = Time.time + 2.1f;
            flyTime = .001f;
            flyFloor = transform.position.y;
            flyDirection = direction;
            flyLength = length;
            ChangeState(State.Reposition);
            return true;
        }

        private const float FlyHopDuration = .73f;

        private void TickFlyHop(float dt)
        {
            const float length = FlyHopDuration;
            float before = Mathf.Clamp01(flyTime / length);
            flyTime += dt;
            float age = Mathf.Clamp01(flyTime / length);
            float across = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, .80f, age));
            float oldAcross = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, .80f, before));
            float lift = .90f * Mathf.Min(Mathf.SmoothStep(0f, 1f, age / .20f),
                Mathf.SmoothStep(0f, 1f, (1f - age) / .20f));
            body.MoveFly(flyDirection * flyLength * (across - oldAcross), flyFloor + lift, dt);
            Face(flyDirection, dt);
            if (age >= 1f)
            {
                flyTime = 0f;
                attackDelay = Mathf.Max(.24f, attackDelay);
                ChangeState(State.Recovery, .18f);
            }
        }

        private void FinishMinorAttack()
        {
            ClearMinorCue();
            attackDelay = profile.releaseDelay * AttackRestVariation;
            float swing = EndOfSwingPhase;
            ChangeState(State.Recovery, profile.recovery * VariantRest);
            followThrough = swing;
        }

        private void DrawMinorTell(float progress)
        {
            if (IsSecondFloorMinor || SolidStrikes || minorCue == null)
                return;
            Vector3 point = transform.position + Vector3.up * .05f;
            if (archetype == Archetype.PullCord && pullTarget != null)
                minorCue.Circle(point, .73f, MinorInk, progress, false);
            else if (MinorRush)
                minorCue.ThreatLane(point, lockedAim, Mathf.Max(.53f, plannedTravel), .23f, MinorInk, progress, false);
            else if (MinorLeap)
            {
                Vector3 landing = point + lockedAim * plannedTravel;
                minorCue.Circle(landing, profile.impactRadius * 1.11f, MinorInk, progress, false);
            }
            else if (archetype == Archetype.Popper)
                minorCue.Circle(point, PopperRadius, MinorInk, progress, progress > .80f);
            else if (archetype == Archetype.Viewfinder)
                minorCue.ThreatLane(point, lockedAim, Mathf.Min(3.5f,
                    body.Clearance(transform.position, lockedAim, 3.5f, .10f)), .15f, MinorInk, progress, false);
            else if (archetype == Archetype.Spitter)
                minorCue.Lane(point, lockedAim, 1.23f, MinorInk, progress, true);
            else
                minorCue.Circle(point, archetype == Archetype.Dustling ? .43f : .32f, MinorInk, progress, false);
        }

        private void ReleaseMinorSparks(Vector3 at, Vector3 direction, bool death)
        {
            if (SolidStrikes && (!death || SelfDetonated)) return;
            if (minorParticleMaterial == null || !death && Time.time < minorFxAt)
                return;
            int count = CombatVisuals.Details(SelfDetonated ? 15 : death ? 9 : archetype == Archetype.Spitter ? 5 : 3);
            if (count < 1) return;
            minorFxAt = Time.time + .22f;
            var host = new GameObject("Minor enemy fragments");
            host.transform.SetParent(transform.parent, true);
            host.transform.position = at + Vector3.up * .12f;
            host.transform.rotation = Quaternion.LookRotation(Vector3.up + Flatten(direction) * .32f);
            var ps = host.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.duration = .17f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.14f, death ? .51f : .30f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.45f, SelfDetonated ? 3.1f : archetype == Archetype.Dustling ? 1.30f : 2.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(.023f, archetype == Archetype.Dustling ? .090f : .059f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(MinorInk * .62f, MinorInk);
            main.gravityModifier = archetype == Archetype.Fly || archetype == Archetype.Dustling ? .34f : 1.04f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = count;
            var emissions = ps.emission;
            emissions.rateOverTime = 0f;
            emissions.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape; shape.angle = 40f; shape.radius = .12f;
            var render = ps.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial = minorParticleMaterial;
            render.shadowCastingMode = ShadowCastingMode.Off;
            render.renderMode = archetype == Archetype.WindUp ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            render.lengthScale = .85f;
            ps.Play();
        }
    }
}

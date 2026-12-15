using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        internal bool IsMinorEnemy => archetype is Archetype.Mite or Archetype.Fly or Archetype.Dustling or Archetype.WindUp;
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
            _ => new(1f,.72f,.33f)
        };

        private static Profile MinorProfile(Archetype type) => type switch
        {
            Archetype.Mite => new Profile(3.2f, 3.04f, 1.14f, .29f, 4.7f, .22f, .44f, 1.75f, .56f, 1.2f, .80f, .39f),
            Archetype.Fly => new Profile(4f, 2.45f, 1.77f, .36f, 4.4f, .29f, .48f, 1.55f, .61f, 1.4f, .94f, .49f),
            Archetype.Dustling => new Profile(3.5f, 1.10f, .72f, .24f, 0f, .21f, .36f, 1.16f, .73f, 1.1f, .85f, .85f),
            _ => new Profile(6.6f, 1.68f, 4.0f, .43f, 6.6f, .54f, .57f, 2.3f, .63f, 2.6f, 1.1f, .61f)
        };

        private void InitializeMinorCues() => minorCue = VariantMark("Minor enemy - committed tell");
        private void ClearMinorCue() => minorCue?.Hide();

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
                        warningTime = profile.warning;
                        Face(lockedAim, dt, true);
                        dustContactSpent = false;
                        ChangeState(State.Telegraph, warningTime);
                        break;
                    }
                    Vector3 tangent = Vector3.Cross(Vector3.up, toward);
                    float curve = archetype == Archetype.Fly ? .56f * Mathf.Sin(Time.time * 2.65f + spawnOffset * 7f) :
                        archetype == Archetype.Mite ? .19f * orbitDirection * Mathf.Sin(stateAge * 6.2f) : 0f;
                    var intent = (toward + tangent * curve).normalized;
                    var steer = SteerCrowd(intent, toward, distance);
                    Face(steer.sqrMagnitude > .01f ? steer : toward, dt);
                    velocity = EaseIntoEntryCombat(steer * Speed * LocomotionPace, toward, distance, dt);
                    break;
                case State.Telegraph:
                    Face(lockedAim, dt, true);
                    DrawMinorTell(Mathf.Clamp01(stateAge / warningTime));
                    if (timeLeft <= 0f)
                    {
                        plannedTravel = body.DashClearance(lockedAim, plannedTravel);
                        if (archetype != Archetype.Dustling && plannedTravel < .14f)
                            FinishMinorAttack();
                        else
                        {
                            ClearMinorCue();
                            ReleaseMinorSparks(transform.position, lockedAim, false);
                            ChangeState(State.Attack, profile.attack);
                        }
                    }
                    break;
                case State.Attack:
                    if (archetype != Archetype.Dustling)
                    {
                        float duration = profile.attack;
                        float step = Mathf.Clamp01(stateAge / duration) - Mathf.Clamp01((stateAge - dt) / duration);
                        velocity = lockedAim * (Mathf.Max(0f, step) * plannedTravel / dt);
                    }
                    break;
            }

            bool blocked = body.Move(velocity, dt);
            if (CurrentState == State.Attack)
            {
                if (archetype == Archetype.Dustling)
                {
                    if (!dustContactSpent && distance < profile.impactRadius && HostileActionsReady &&
                        body.Sight(transform.position, toward, distance))
                    {
                        dustContactSpent = playerHealth != null &&
                            playerHealth.ApplyDamage(1f, toward * profile.knockback, gameObject);
                    }
                }
                else
                    TryImpact(start, transform.position);
                if (timeLeft <= 0f || blocked && archetype != Archetype.Dustling)
                    FinishMinorAttack();
            }
            else if (velocity.sqrMagnitude > .12f && Flatten(transform.position - start).sqrMagnitude > .00003f)
                Footfall();

            PoseMinor(start, dt);
        }

        private void PoseMinor(Vector3 start, float dt)
        {
            presentation.Pose(CurrentState, stateAge, profile.attack, dt,
                Flatten(transform.position - start) / Mathf.Max(.0001f, dt), warningTime, orbitDirection);
            if (archetype == Archetype.Fly && visual != null)
            {
                visual.localRotation *= Quaternion.Euler(0f, 0f, flyBank);
                flyBank = Mathf.MoveTowards(flyBank, 0f, 84f * dt);
            }
        }

        private bool CanMinorAttack(Vector3 toward, float distance)
        {
            if (!body.Sight(transform.position, toward, Mathf.Max(0f, distance - .12f)))
                return false;
            lockedAim = toward;
            float wish = 0f;
            if (archetype == Archetype.WindUp)
            {
                float heading = Mathf.Round(Mathf.Atan2(toward.x, toward.z) / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
                lockedAim = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
                // Quantize only if Adam is plausibly in that lane. No post-tell homing.
                if (Vector3.Dot(lockedAim, toward) < .976f)
                    lockedAim = toward;
                wish = 3.45f;
            }
            else if (archetype != Archetype.Dustling)
                wish = Mathf.Min(archetype == Archetype.Fly ? 1.28f : .91f, distance + .11f);
            plannedTravel = wish <= 0f ? 0f : body.DashClearance(lockedAim, wish);
            if (archetype != Archetype.Dustling && plannedTravel < .21f)
                return false;
            return attackPermission == null || attackPermission(this);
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
            flyBank = orbitDirection * 16f;
            ChangeState(State.Reposition);
            return true;
        }

        private void TickFlyHop(float dt)
        {
            const float length = .73f;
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
            ChangeState(State.Recovery, profile.recovery * VariantRest);
        }

        private void DrawMinorTell(float progress)
        {
            if (minorCue == null)
                return;
            Vector3 point = transform.position + Vector3.up * .05f;
            if (archetype == Archetype.WindUp)
                minorCue.ThreatLane(point, lockedAim, Mathf.Max(.53f, plannedTravel), .23f, MinorInk, progress, false);
            else
                minorCue.Circle(point, archetype == Archetype.Dustling ? .43f : .32f, MinorInk, progress, false);
        }

        private void ReleaseMinorDeathEffect()
        {
            ClearMinorCue();
            ReleaseMinorSparks(body.Center, deathImpulse, true);
        }

        private void ReleaseMinorSparks(Vector3 at, Vector3 direction, bool death)
        {
            if (minorParticleMaterial == null || !death && Time.time < minorFxAt)
                return;
            int count = CombatVisuals.Details(death ? 9 : 3);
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
            main.startSpeed = new ParticleSystem.MinMaxCurve(.45f, archetype == Archetype.Dustling ? 1.30f : 2.08f);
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

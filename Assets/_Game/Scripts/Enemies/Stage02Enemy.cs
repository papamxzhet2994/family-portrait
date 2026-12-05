using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    /// <summary>Three small combat roles on the same explicit state machine. A room owns activation and clearance.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed class Stage02Enemy : MonoBehaviour
    {
        public enum Archetype { Whisper, Watcher, Toy }
        public enum State { Idle, Chase, Telegraph, Attack, Recovery, Hurt, Death }

        [Serializable]
        private struct Profile
        {
            public float health, move, reach, warning, dash, attack, recovery, damage, knockback, shotSpeed;

            public Profile(float health, float move, float reach, float warning, float dash, float attack,
                float recovery, float damage, float knockback, float shotSpeed = 0f)
            {
                this.health = health;
                this.move = move;
                this.reach = reach;
                this.warning = warning;
                this.dash = dash;
                this.attack = attack;
                this.recovery = recovery;
                this.damage = damage;
                this.knockback = knockback;
                this.shotSpeed = shotSpeed;
            }
        }

        [SerializeField] private Archetype archetype;
        [SerializeField] private Transform visual;
        [SerializeField] private Animator animator;
        [SerializeField] private Animation legacyAnimation;
        [SerializeField] private float visualYaw;
        [SerializeField] private Health health;
        [SerializeField] private ProjectilePool projectiles;
        [SerializeField] private Transform offenseOrigin;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private bool overrideTuning;
        [SerializeField] private Profile tuning = new(7f, 1.8f, 2.8f, .52f, 6.5f, .32f, .63f, 1, 2.5f);

        private static readonly Profile Whisper = new(7f, 1.78f, 2.4f, .92f, 4.8f, .51f, .85f, 1f, 2.5f);
        private static readonly Profile Watcher = new(10.5f, 1.39f, 8.8f, 1.25f, 0f, .48f, .90f, 1f, 1.7f, 4.9f);
        private static readonly Profile Toy = new(14f, 1.02f, 3.25f, 1.13f, 4.9f, .66f, 1.52f, 1f, 3.1f);
        private const float WatcherTrackingPhase = .36f;
        private static readonly string[] AnimationNames = Enum.GetNames(typeof(State));
        private static readonly int[] ShortAnimationState = Array.ConvertAll(AnimationNames, name => Animator.StringToHash(name));
        private static readonly int[] FullAnimationState = Array.ConvertAll(AnimationNames, name => Animator.StringToHash("Base Layer." + name));
        private static readonly float[] Turns = { 32f, 57f, 84f, 117f };
        private readonly RaycastHit[] hits = new RaycastHit[20];

        private CharacterController controller;
        private Stage02AttackCue cue;
        private Health playerHealth;
        private Transform player, iris;
        private Collider playerCollider;
        private Profile profile;
        private Vector3 lockedAim, push, visualBindPosition, deathImpulse;
        private Quaternion visualBindRotation;
        private float timeLeft, stateAge, attackDelay, gravity, orbitDirection, preferredSide, plannedTravel;
        private bool attackSpent, activated, deathSignalled, playsClip, ignoredPlayerCollision, aimLocked;

        public event Action<Stage02Enemy> Defeated;
        public event Action<Stage02Enemy, State> StateChanged;
        public State CurrentState { get; private set; }
        public bool IsDefeated => deathSignalled || health != null && health.IsDead;
        public Health EnemyHealth => health;
        public Archetype EnemyType => archetype;
        private float ImpactRadius => archetype == Archetype.Toy ? .8f : .66f;

        public void Configure(Archetype type, Transform model, Animator animation, ProjectilePool shotPool, Transform attackPoint = null)
        {
            archetype = type;
            visual = model;
            animator = animation;
            health = GetComponent<Health>();
            projectiles = shotPool;
            offenseOrigin = attackPoint;
        }

        internal void SetProjectilePool(ProjectilePool pool) => projectiles = pool;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (health == null)
                health = GetComponent<Health>();
            if (animator == null && visual != null)
                animator = visual.GetComponentInChildren<Animator>(true);
            if (animator != null)
                animator.applyRootMotion = false;
            if (legacyAnimation == null && visual != null)
                legacyAnimation = visual.GetComponentInChildren<Animation>(true);
            if (archetype == Archetype.Watcher && visual != null)
                foreach (Transform bone in visual.GetComponentsInChildren<Transform>(true))
                    if (bone.name == "Iris")
                    {
                        iris = bone;
                        break;
                    }
            if (visual != null && visual != transform)
            {
                visualBindPosition = visual.localPosition;
                visualBindRotation = visual.localRotation * Quaternion.Euler(0f, visualYaw, 0f);
                visual.localRotation = visualBindRotation;
            }
            profile = overrideTuning ? tuning : archetype switch
            {
                Archetype.Watcher => Watcher,
                Archetype.Toy => Toy,
                _ => Whisper
            };
            profile.reach = Mathf.Max(.2f, profile.reach);
            profile.warning = Mathf.Max(.15f, profile.warning);
            profile.attack = Mathf.Max(.09f, profile.attack);
            profile.recovery = Mathf.Max(.1f, profile.recovery);
            profile.shotSpeed = Mathf.Max(.2f, profile.shotSpeed);
            health.Configure(Mathf.Max(1f, profile.health), .05f);
            var marker = new GameObject("Attack cue");
            marker.transform.SetParent(transform, false);
            cue = marker.AddComponent<Stage02AttackCue>();
            orbitDirection = preferredSide = 1f;
            playsClip = PlayAnimation(State.Idle);
        }

        private void OnEnable()
        {
            health.Hit += HandleHit;
            health.Died += HandleDeath;
        }

        private void OnDisable()
        {
            RestorePlayerCollision();
            if (health != null)
            {
                health.Hit -= HandleHit;
                health.Died -= HandleDeath;
            }
            cue?.Hide();
        }

        public void Activate(Transform target)
        {
            if (target == null || IsDefeated)
                return;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            if (activated)
                return;
            playerHealth = target.GetComponentInParent<Health>();
            if (playerHealth == null)
                playerHealth = target.GetComponentInChildren<Health>();
            player = playerHealth != null ? playerHealth.transform : target;
            playerCollider = player.GetComponent<CharacterController>();
            if (playerCollider == null)
                playerCollider = player.GetComponent<Collider>();
            activated = true;
            attackDelay = archetype == Archetype.Watcher ? .95f : .45f;
            ChangeState(State.Chase);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!activated || dt <= 0f || CurrentState == State.Death)
                return;
            if (player == null || playerHealth != null && playerHealth.IsDead)
            {
                if (CurrentState != State.Idle)
                    ChangeState(State.Idle);
                return;
            }

            Vector3 offset = Flatten(player.position - transform.position);
            float distance = offset.magnitude;
            Vector3 toward = distance > .005f ? offset / distance : Flatten(transform.forward);
            Vector3 velocity = Vector3.zero;
            bool lunging = false;
            stateAge += dt;
            timeLeft -= dt;
            switch (CurrentState)
            {
                case State.Idle:
                    ChangeState(State.Chase);
                    break;
                case State.Chase:
                    attackDelay = Mathf.Max(0f, attackDelay - dt);
                    if (attackDelay <= 0f && distance <= profile.reach &&
                        !Blocked(transform.position, toward, Mathf.Max(0f, distance - .24f), .13f, false))
                    {
                        lockedAim = toward;
                        aimLocked = archetype != Archetype.Watcher;
                        plannedTravel = DashClearance();
                        Face(lockedAim, 1080f * dt);
                        ChangeState(State.Telegraph, profile.warning);
                    }
                    else
                    {
                        Face(toward, 705f * dt);
                        Vector3 intent = toward;
                        if (archetype == Archetype.Watcher)
                        {
                            const float retreatDistance = 3.15f;
                            const float strafeDistance = 5.85f;
                            if (distance < retreatDistance)
                                intent = -toward;
                            else if (distance < strafeDistance)
                                intent = Vector3.Cross(Vector3.up, toward) * orbitDirection;
                        }
                        velocity = Steer(intent) * profile.move;
                    }
                    break;
                case State.Telegraph:
                    if (!aimLocked)
                    {
                        lockedAim = toward;
                        aimLocked = stateAge >= profile.warning * WatcherTrackingPhase;
                    }
                    Face(lockedAim, 1100f * dt);
                    DrawWarning();
                    if (timeLeft <= 0f)
                        BeginAttack();
                    break;
                case State.Attack:
                    if (archetype != Archetype.Watcher)
                    {
                        lunging = true;
                        float from = LungeProgress((stateAge - dt) / profile.attack);
                        float to = LungeProgress(stateAge / profile.attack);
                        velocity = lockedAim * ((to - from) * plannedTravel / dt);
                    }
                    else if (timeLeft <= 0f)
                        Recover();
                    break;
                case State.Hurt:
                    if (timeLeft <= 0f)
                        Recover(.36f);
                    break;
                case State.Recovery:
                    if (timeLeft <= 0f)
                        ChangeState(State.Chase);
                    break;
            }

            gravity = controller.isGrounded ? -1.7f : Mathf.Max(-13f, gravity - 25f * dt);
            Vector3 before = transform.position;
            CollisionFlags collision = controller.Move((velocity + push + Vector3.up * gravity) * dt);
            push = Vector3.MoveTowards(push, Vector3.zero, 18f * dt);
            if (lunging)
            {
                if (archetype == Archetype.Whisper)
                    TryImpact(before, transform.position);
                if (timeLeft <= 0f || (collision & CollisionFlags.Sides) != 0)
                    Recover();
                else
                    cue.ShowRush(archetype, transform.position, lockedAim, stateAge / profile.attack,
                        Mathf.Max(0f, plannedTravel * (1f - LungeProgress(stateAge / profile.attack))), ImpactRadius);
            }
            PoseVisual();
        }

        private float LungeProgress(float progress)
        {
            float t = Mathf.Clamp01(progress);
            return archetype == Archetype.Whisper ? t * (1f + .38f * (1f - t)) : Mathf.SmoothStep(0f, 1f, t);
        }

        private void BeginAttack()
        {
            if (archetype != Archetype.Watcher)
                plannedTravel = Mathf.Min(plannedTravel, DashClearance());
            if (archetype == Archetype.Toy && playerCollider != null &&
                !Physics.GetIgnoreCollision(controller, playerCollider))
            {
                Physics.IgnoreCollision(controller, playerCollider, true);
                ignoredPlayerCollision = true;
            }
            ChangeState(State.Attack, profile.attack);
            if (archetype == Archetype.Watcher)
                Shoot();
        }

        private void RestorePlayerCollision()
        {
            if (!ignoredPlayerCollision)
                return;
            if (controller != null && playerCollider != null)
                Physics.IgnoreCollision(controller, playerCollider, false);
            ignoredPlayerCollision = false;
        }

        private void Recover(float seconds = -1f)
        {
            bool landed = archetype == Archetype.Toy && CurrentState == State.Attack;
            if (landed)
                TryLanding();
            orbitDirection *= -1f;
            attackDelay = archetype == Archetype.Watcher ? .68f : .46f;
            ChangeState(State.Recovery, seconds > 0f ? seconds : profile.recovery);
            if (landed)
            {
                cue.PlayLanding(transform.position + Vector3.up * .065f, lockedAim, ImpactRadius);
                Stage02Audio.Active?.PlayEnemyAttack(transform.position, (int)archetype);
            }
        }

        private Vector3 Steer(Vector3 direction)
        {
            float probe = Mathf.Max(.72f, controller.radius + .42f);
            float radius = Mathf.Max(.12f, controller.radius * .83f);
            if (!Blocked(transform.position, direction, probe, radius, true))
                return direction;

            foreach (float rotation in Turns)
            {
                float angle = rotation * preferredSide;
                Vector3 first = Quaternion.AngleAxis(angle, Vector3.up) * direction;
                Vector3 second = Quaternion.AngleAxis(-angle, Vector3.up) * direction;
                if (!Blocked(transform.position, first, probe, radius, true))
                    return first;
                if (!Blocked(transform.position, second, probe, radius, true))
                {
                    preferredSide *= -1;
                    return second;
                }
            }
            return Vector3.zero;
        }

        private bool Blocked(Vector3 origin, Vector3 direction, float distance, float radius, bool includeEnemies)
            => Clearance(origin, direction, distance, radius, includeEnemies) < distance;

        private float Clearance(Vector3 origin, Vector3 direction, float maximum, float radius, bool includeEnemies)
        {
            if (maximum <= 0f || direction.sqrMagnitude < .01f)
                return 0f;
            Vector3 castSource = origin + Vector3.up * Mathf.Max(.25f, controller.height * .61f);
            int count = Physics.SphereCastNonAlloc(castSource, radius, direction, hits, maximum, obstacleMask,
                QueryTriggerInteraction.Ignore);
            return NearestObstacle(count, maximum, includeEnemies);
        }

        private float DashClearance()
        {
            if (archetype == Archetype.Watcher)
                return 0f;
            float travel = Mathf.Max(0f, profile.dash * profile.attack);
            float radius = Mathf.Max(.12f, controller.radius - controller.skinWidth);
            Vector3 center = transform.TransformPoint(controller.center);
            Vector3 axis = Vector3.up * Mathf.Max(0f, controller.height * .5f - controller.radius);
            int count = Physics.CapsuleCastNonAlloc(center - axis, center + axis, radius, lockedAim, hits,
                travel, obstacleMask, QueryTriggerInteraction.Ignore);
            return NearestObstacle(count, travel, false);
        }

        private float NearestObstacle(int count, float maximum, bool includeEnemies)
        {
            float result = maximum;
            for (int i = 0; i < count; ++i)
            {
                Collider hit = hits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform) || player != null && hit.transform.IsChildOf(player))
                    continue;
                if (!includeEnemies && hit.GetComponentInParent<Stage02Enemy>() != null)
                    continue;
                result = Mathf.Min(result, hits[i].distance);
            }
            return result;
        }

        private void TryImpact(Vector3 from, Vector3 to)
        {
            if (attackSpent || playerHealth == null)
                return;
            Vector3 displacement = Flatten(to - from);
            Vector3 originToPlayer = Flatten(player.position - from);
            float alpha = displacement.sqrMagnitude > .00001f
                ? Mathf.Clamp01(Vector3.Dot(originToPlayer, displacement) / displacement.sqrMagnitude)
                : 0f;
            Vector3 point = from + displacement * alpha;
            Vector3 toPlayer = Flatten(player.position - point);
            float distance = toPlayer.magnitude;
            if (distance > ImpactRadius || Vector3.Dot(originToPlayer, lockedAim) < -.2f ||
                Blocked(point, toPlayer.normalized, distance, .11f, false))
                return;
            attackSpent = true;
            playerHealth.ApplyDamage(profile.damage, lockedAim * profile.knockback, gameObject);
        }

        private void TryLanding()
        {
            if (attackSpent || playerHealth == null)
                return;
            Vector3 delta = Flatten(player.position - transform.position);
            float distance = delta.magnitude;
            Vector3 direction = distance > .005f ? delta / distance : lockedAim;
            if (distance > ImpactRadius || Blocked(transform.position, direction, distance, .11f, false))
                return;
            attackSpent = true;
            playerHealth.ApplyDamage(profile.damage, direction * profile.knockback, gameObject);
        }

        private Vector3 ShotOrigin()
        {
            if (iris != null)
                return iris.position + lockedAim * .106f;
            if (offenseOrigin != null)
                return offenseOrigin.position;
            return transform.position + Vector3.up * 1.07f + lockedAim * .48f;
        }

        private void Shoot()
        {
            if (attackSpent || projectiles == null)
                return;

            attackSpent = true;
            Vector3 origin = ShotOrigin();
            projectiles.SpawnEnemy(origin, lockedAim, gameObject, profile.damage, profile.shotSpeed,
                profile.reach + .55f, profile.knockback);
            cue.PlayRelease(origin, lockedAim);
        }

        private void HandleHit(DamageHit hit)
        {
            if (health.IsDead)
                deathImpulse = hit.Knockback;
            if (!activated || IsDefeated)
                return;
            // Melee creatures commit to the telegraphed direction. The Watcher can still be interrupted.
            if (archetype != Archetype.Watcher && CurrentState is (State.Telegraph or State.Attack))
            {
                Stage02Audio.Active?.PlayHit(transform.position);
                return;
            }
            push = Vector3.ClampMagnitude(Flatten(hit.Knockback), 9f);
            ChangeState(State.Hurt, .23f);
        }

        private void HandleDeath(Health _)
        {
            if (deathSignalled)
                return;
            deathSignalled = true;
            ChangeState(State.Death);
            Vector3 center = transform.TransformPoint(controller.center);
            controller.enabled = false;
            EnemyDeathBurst.Spawn(transform, center, deathImpulse);
            Defeated?.Invoke(this);
            gameObject.SetActive(false);
        }

        private void ChangeState(State next, float duration = 0f)
        {
            if (next != State.Attack)
                RestorePlayerCollision();
            CurrentState = next;
            stateAge = 0f;
            timeLeft = duration;
            if (next == State.Telegraph)
            {
                attackSpent = false;
                Stage02Audio.Active?.PlayEnemyTell(transform.position, (int)archetype);
                DrawWarning();
            }
            else if (archetype != Archetype.Watcher || next != State.Recovery)
                cue.Hide();

            if (next == State.Attack && archetype != Archetype.Toy)
                Stage02Audio.Active?.PlayEnemyAttack(transform.position, (int)archetype);
            else if (next == State.Hurt)
                Stage02Audio.Active?.PlayHit(transform.position);
            else if (next == State.Death)
                Stage02Audio.Active?.PlayEnemyDeath(transform.position);

            playsClip = PlayAnimation(next);
            PoseVisual();
            StateChanged?.Invoke(this, next);
        }

        private bool PlayAnimation(State next)
        {
            int index = (int)next;
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                if (animator.HasState(0, FullAnimationState[index]))
                    animator.CrossFadeInFixedTime(FullAnimationState[index], .065f);
                else if (animator.HasState(0, ShortAnimationState[index]))
                    animator.CrossFadeInFixedTime(ShortAnimationState[index], .065f);
                else
                    return false;
                return true;
            }

            string name = AnimationNames[index];
            AnimationState legacyState = legacyAnimation != null ? legacyAnimation[name] : null;
            if (legacyState == null)
                return false;
            bool loop = next is State.Idle or State.Chase;
            legacyState.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            legacyState.speed = next switch
            {
                State.Chase => Mathf.Lerp(.70f, 1f, profile.move / Whisper.move),
                _ => timeLeft > .01f ? Mathf.Clamp(legacyState.length / timeLeft, .45f, 1.6f) : 1f
            };
            legacyState.time = 0f;
            legacyAnimation.CrossFade(name, .07f);
            return true;
        }

        private void PoseVisual()
        {
            if (visual == null || visual == transform)
                return;
            float lift = 0f;
            float pitch = 0f;
            if (archetype == Archetype.Toy && CurrentState == State.Attack)
            {
                float phase = Mathf.Clamp01(stateAge / Mathf.Max(.03f, profile.attack));
                lift = Mathf.Sin(phase * Mathf.PI) * .82f;
                pitch = Mathf.Lerp(-13f, 12f, phase);
            }
            else if (!playsClip)
            {
                pitch = CurrentState switch
                {
                    State.Telegraph => -18f,
                    State.Attack => 19f,
                    State.Hurt => -12f,
                    State.Death => 76f,
                    _ => 0f
                };
                if (CurrentState == State.Chase)
                    lift = .029f * Mathf.Abs(Mathf.Sin(stateAge * 9f));
            }

            visual.localPosition = visualBindPosition + Vector3.up * lift;
            visual.localRotation = visualBindRotation * Quaternion.Euler(pitch, 0f, 0f);
        }

        private void DrawWarning()
        {
            float length = archetype == Archetype.Watcher
                ? Clearance(transform.position, lockedAim, profile.reach + 1f, .18f, false)
                : plannedTravel;
            float phase = Mathf.Clamp01(stateAge / Mathf.Max(.01f, profile.warning));
            Vector3 start = transform.position + Vector3.up * .065f;
            cue.Show(archetype, start, lockedAim, length, phase, ImpactRadius, aimLocked, ShotOrigin());
        }

        private void Face(Vector3 direction, float maxDegrees)
        {
            if (direction.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), maxDegrees);
        }

        private static Vector3 Flatten(Vector3 value) => new(value.x, 0f, value.z);
    }
}

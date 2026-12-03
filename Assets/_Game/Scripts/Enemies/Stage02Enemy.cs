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
        [SerializeField] private LineRenderer warningLine;
        [SerializeField] private bool overrideTuning;
        [SerializeField] private Profile tuning = new(7f, 1.8f, 2.8f, .52f, 6.5f, .32f, .63f, 1, 2.5f);

        private static readonly Profile Whisper = new(7f, 2.55f, 2.4f, .53f, 8.6f, .29f, .58f, 1f, 2.5f);
        private static readonly Profile Watcher = new(10.5f, 1.85f, 8.8f, .86f, 0f, .12f, .68f, 1f, 1.7f, 6.1f);
        private static readonly Profile Toy = new(14f, 1.25f, 3.25f, .77f, 7.55f, .45f, 1.32f, 1f, 3.1f);
        private static readonly string[] AnimationNames = Enum.GetNames(typeof(State));
        private static readonly int[] ShortAnimationState = Array.ConvertAll(AnimationNames, name => Animator.StringToHash(name));
        private static readonly int[] FullAnimationState = Array.ConvertAll(AnimationNames, name => Animator.StringToHash("Base Layer." + name));
        private static readonly float[] Turns = { 32f, 57f, 84f, 117f };
        private readonly RaycastHit[] hits = new RaycastHit[20];

        private CharacterController controller;
        private Health playerHealth;
        private Transform player;
        private Profile profile;
        private Vector3 lockedAim, push, visualBindPosition;
        private Quaternion visualBindRotation;
        private float timeLeft, stateAge, attackDelay, gravity, orbitDirection, preferredSide;
        private bool attackSpent, activated, deathSignalled, playsClip;

        public event Action<Stage02Enemy> Defeated;
        public event Action<Stage02Enemy, State> StateChanged;
        public State CurrentState { get; private set; }
        public bool IsDefeated => deathSignalled || health != null && health.IsDead;
        public Health EnemyHealth => health;
        public Archetype EnemyType => archetype;

        public void Configure(Archetype type, Transform model, Animator animation, ProjectilePool shotPool, Transform attackPoint = null)
        {
            archetype = type;
            visual = model;
            animator = animation;
            health = GetComponent<Health>();
            projectiles = shotPool;
            offenseOrigin = attackPoint;
        }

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
            if (health != null)
            {
                health.Hit -= HandleHit;
                health.Died -= HandleDeath;
            }
            if (warningLine != null)
                warningLine.enabled = false;
        }

        public void Activate(Transform target)
        {
            if (target == null)
                return;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            if (activated || IsDefeated)
                return;
            playerHealth = target.GetComponentInParent<Health>();
            if (playerHealth == null)
                playerHealth = target.GetComponentInChildren<Health>();
            player = playerHealth != null ? playerHealth.transform : target;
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
            stateAge += dt;
            timeLeft -= dt;
            attackDelay = Mathf.Max(0f, attackDelay - dt);
            switch (CurrentState)
            {
                case State.Idle:
                    ChangeState(State.Chase);
                    break;
                case State.Chase:
                    if (attackDelay <= 0f && distance <= profile.reach &&
                        !Blocked(transform.position, toward, Mathf.Max(0f, distance - .24f), .13f, false))
                    {
                        lockedAim = toward;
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
                    Face(lockedAim, 1100f * dt);
                    DrawWarning();
                    if (timeLeft <= 0f)
                    {
                        ChangeState(State.Attack, profile.attack);
                        if (archetype == Archetype.Watcher)
                            Shoot();
                    }
                    break;
                case State.Attack:
                    if (archetype != Archetype.Watcher)
                    {
                        float dash = profile.dash;
                        if (archetype == Archetype.Toy)
                            dash *= Mathf.Lerp(1.14f, .74f, Mathf.Clamp01(stateAge / profile.attack));
                        velocity = lockedAim * dash;
                    }
                    if (timeLeft <= 0f)
                    {
                        velocity = Vector3.zero;
                        Recover();
                    }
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
            bool dashing = CurrentState == State.Attack && archetype != Archetype.Watcher;
            Vector3 before = transform.position;
            CollisionFlags collision = controller.Move((velocity + push + Vector3.up * gravity) * dt);
            push = Vector3.MoveTowards(push, Vector3.zero, 18f * dt);
            if (dashing)
            {
                TryImpact(before, transform.position);
                if ((collision & CollisionFlags.Sides) != 0 && !attackSpent)
                    Recover();
            }
            PoseVisual();
        }

        private void Recover(float seconds = -1f)
        {
            orbitDirection *= -1f;
            attackDelay = archetype == Archetype.Watcher ? 1f : .7f;
            ChangeState(State.Recovery, seconds > 0f ? seconds : profile.recovery);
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
            float radius = archetype == Archetype.Toy ? .8f : .66f;
            float distance = toPlayer.magnitude;
            if (distance > radius || Vector3.Dot(originToPlayer, lockedAim) < -.2f ||
                Blocked(point, toPlayer.normalized, distance, .11f, false))
                return;
            attackSpent = true;
            playerHealth.ApplyDamage(profile.damage, lockedAim * profile.knockback, gameObject);
        }

        private void Shoot()
        {
            if (attackSpent || projectiles == null)
                return;

            attackSpent = true;
            Vector3 origin = offenseOrigin != null ? offenseOrigin.position
                : transform.position + Vector3.up * .94f + lockedAim * .23f;
            projectiles.SpawnEnemy(origin, lockedAim, gameObject, profile.damage, profile.shotSpeed,
                profile.reach + .55f, profile.knockback);
        }

        private void HandleHit(DamageHit hit)
        {
            if (!activated || IsDefeated)
                return;
            push = Vector3.ClampMagnitude(Flatten(hit.Knockback), 9f);
            ChangeState(State.Hurt, .17f);
        }

        private void HandleDeath(Health _)
        {
            if (deathSignalled)
                return;
            deathSignalled = true;
            ChangeState(State.Death);
            controller.enabled = false;
            Defeated?.Invoke(this);
        }

        private void ChangeState(State next, float duration = 0f)
        {
            CurrentState = next;
            stateAge = 0f;
            timeLeft = duration;
            if (next == State.Telegraph)
            {
                attackSpent = false;
                Stage02Audio.Active?.PlayEnemyTell(transform.position, (int)archetype);
            }
            else if (warningLine != null)
                warningLine.enabled = false;

            if (next == State.Attack)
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
            legacyState.speed = timeLeft > .01f ? Mathf.Clamp(legacyState.length / timeLeft, .35f, 4f) : 1f;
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
                lift = Mathf.Sin(phase * Mathf.PI) * .68f;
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
            if (warningLine == null)
                BuildWarning();
            float length = archetype == Archetype.Watcher ? profile.reach : profile.dash * profile.attack;
            float corrected = Clearance(transform.position, lockedAim, length, .08f, false);
            float phase = Mathf.Clamp01(stateAge / Mathf.Max(.01f, profile.warning));
            Vector3 start = transform.position + Vector3.up * .045f + lockedAim * .11f;
            warningLine.enabled = corrected > .15f;
            warningLine.startWidth = Mathf.Lerp(.07f, .15f, phase);
            warningLine.endWidth = warningLine.startWidth * .58f;
            Color color = archetype switch
            {
                Archetype.Watcher => new Color(1f, .46f, .19f),
                Archetype.Toy => new Color(.93f, .20f, .30f),
                _ => new Color(1f, .70f, .22f)
            };
            color.a = Mathf.Lerp(.43f, .93f, phase);
            warningLine.startColor = color;
            color.a *= .30f;
            warningLine.endColor = color;
            warningLine.SetPosition(0, start);
            warningLine.SetPosition(1, start + lockedAim * corrected);
        }

        private void BuildWarning()
        {
            var marker = new GameObject("Attack warning");
            marker.transform.SetParent(transform, false);
            warningLine = marker.AddComponent<LineRenderer>();
            warningLine.useWorldSpace = true;
            warningLine.positionCount = 2;
            warningLine.textureMode = LineTextureMode.Stretch;
            warningLine.alignment = LineAlignment.TransformZ;
            marker.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            warningLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            warningLine.receiveShadows = false;
            warningLine.sharedMaterial = Resources.Load<Material>("Stage02EnemyWarning");
        }

        private void Face(Vector3 direction, float maxDegrees)
        {
            if (direction.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), maxDegrees);
        }

        private static Vector3 Flatten(Vector3 value) => new(value.x, 0f, value.z);
    }
}

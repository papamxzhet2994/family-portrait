using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed partial class Stage02Enemy : MonoBehaviour
    {
        public enum Archetype { Whisper, Watcher, Toy, Crawler, Mockery, Tantrum, Puppet, Hollow, Twins, Grudge, Reflection, BrokenDoll, Mite, Fly, Dustling, WindUp, Tick, Spitter, Popper, Splitter, SplitterWhelp,
            ButtonEye, JackSpring, TinSkate, Viewfinder, SeamDoll, PullCord, SeamScrap }
        public enum State { Idle, Chase, Telegraph, Attack, Recovery, Hurt, Death, Spawn, Reposition, Frenzy }

        [Serializable]
        private struct Profile
        {
            public float health, move, reach, warning, dash, attack, recovery, damage, knockback, shotSpeed;
            public float impactRadius, staggerThreshold, staggerInterval, releaseDelay;

            public Profile(float health, float move, float reach, float warning, float dash, float attack,
                float recovery, float knockback, float impactRadius, float staggerThreshold, float staggerInterval,
                float releaseDelay, float shotSpeed = 0f)
            {
                this.health = health;
                this.move = move;
                this.reach = reach;
                this.warning = warning;
                this.dash = dash;
                this.attack = attack;
                this.recovery = recovery;
                damage = 1f;
                this.knockback = knockback;
                this.shotSpeed = shotSpeed;
                this.impactRadius = impactRadius;
                this.staggerThreshold = staggerThreshold;
                this.staggerInterval = staggerInterval;
                this.releaseDelay = releaseDelay;
            }
        }

        [Serializable]
        private struct AudioCues
        {
            public AudioClip spawn, movement, tell, strike, hurt, death, frenzy;
            public AudioClip movementAlternate, hurtAlternate;
        }

        [SerializeField] private Archetype archetype;
        [SerializeField] private Transform visual;
        [SerializeField] private Animator animator;
        [SerializeField] private Animation legacyAnimation;
        [SerializeField] private float visualYaw;
        [SerializeField] private Health health;
        [SerializeField] private ProjectilePool projectiles;
        [SerializeField] private Transform offenseOrigin;
        [SerializeField] private Color windupTint;
        [SerializeField] private Mesh shotMesh;
        [SerializeField] private Material shotMaterial;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private bool overrideTuning;
        [SerializeField] private Profile tuning = Whisper;
        [SerializeField] private AudioCues sound;

        private static readonly Profile Whisper = new(7f, 1.80f, 2.45f, .92f, 4.65f, .51f, .89f, 2.5f, .63f, 3f, 1.4f, .46f);
        private static readonly Profile Watcher = new(10.5f, 1.48f, 8.6f, 1.23f, 0f, .49f, 1.05f, 1.7f, .18f, 3.4f, 1.5f, .66f, 4.9f);
        private static readonly Profile Toy = new(14f, 1.50f, 3.23f, 1.12f, 4.9f, .68f, 1.47f, 3f, .84f, 4.5f, 1.65f, .49f);
        private static readonly Profile Crawler = new(6.5f, 2.72f, 1.86f, .68f, 6.25f, .28f, .72f, 2f, .66f, 2.8f, 1.28f, .37f);
        private static readonly Profile Mockery = new(13f, .88f, 7.55f, 1.35f, 0f, .55f, 1.20f, 1.5f, .17f, 4.3f, 1.65f, .85f, 4.35f);
        private static readonly Profile Tantrum = new(15f, 1.12f, 1.88f, .99f, 4.1f, .44f, .88f, 2.3f, .66f, 3.6f, 1.4f, .49f);

        internal const int MockeryPellets = 5;
        internal const float MockerySpread = 23f, WatcherForkAngle = 13f;
        private const float DeathTime = .57f;
        private static readonly float[] EmptyFan = Array.Empty<float>();
        private readonly float[] fanClearance = new float[MockeryPellets];

        private EnemyBody body;
        private EnemyPresentation presentation;
        private Stage02AttackCue cue, hurtCue;
        private Health playerHealth;
        private Transform player;
        private Profile profile;
        private Vector3 lockedAim, deathImpulse, trackedDirection, lastPlayerPosition, targetVelocity;
        private float timeLeft, stateAge, attackDelay, orbitDirection, plannedTravel, staggerAt, footfallAt, hitSoundAt;
        private float spawnOffset, warningTime, idleAfterReposition, repositionCommitAt, openingAttackDelay;
        private int attackCount;
        private bool forkedWatcherShot, firstAttackAccentPlayed;
        private Vector3 firstMoveBlend, firstStrikeOrigin;
        internal bool UsesFirstFloorPressure { get; private set; }
        internal bool CombatBackline => Ranged || SecondFloorBackline || MinorShot;

        internal void EnableFirstFloorPressure() => UsesFirstFloorPressure = !IsChildhoodII;
        private bool legacyRefreshEnabled;
        internal void EnableLegacyRefresh()
        {
            if (archetype > Archetype.Tantrum)
                return;
            legacyRefreshEnabled = true;
            BindFirstFloorLegacyFoley();
        }
        private bool RevisedLegacy => legacyRefreshEnabled && archetype is >= Archetype.Whisper and <= Archetype.Tantrum;

        private void TuneFirstFloorLegacy()
        {
            if (!RevisedLegacy || overrideTuning)
                return;
            // Keep authored controllers, challenge HP modifiers and shared-floor tuning.
            // These are activated only by CHILDHOOD I's ordinary combat director.
            (float hp, float pace, float reach, float tell, float rest, float damage) = archetype switch
            {
                Archetype.Whisper => (6.6f, 1.94f, 2.25f, .43f, .59f, 1f),
                Archetype.Watcher => (9f, 1.32f, 7.3f, .52f, .86f, 1f),
                Archetype.Toy => (12.5f, 1.46f, 3.14f, .61f, .67f, 1f),
                Archetype.Crawler => (5.9f, 2.55f, 1.68f, .37f, .63f, 1f),
                Archetype.Mockery => (11.8f, .85f, 6.75f, .59f, 1.00f, 1f),
                _ => (13.5f, 1.15f, 1.80f, .51f, .66f, 1f)
            };
            var max = health.Max * hp / profile.health;
            profile.health = hp;
            profile.move = pace;
            profile.reach = reach;
            profile.warning = tell;
            profile.releaseDelay = rest;
            profile.damage = damage;
            if (archetype == Archetype.Watcher)
                profile.shotSpeed = 5.25f;
            health.Configure(Mathf.Max(1f, max), .05f);
        }

        private bool attackSpent, activated, deathSignalled, aimLocked, frenzy, frenzyPending, alternate, splitFan, followupPending;

        public event Action<Stage02Enemy> Defeated;
        public event Action<Stage02Enemy, State> StateChanged;
        public State CurrentState { get; private set; }
        public bool IsDefeated => deathSignalled || health != null && health.IsDead;
        public Health EnemyHealth => health;
        public Archetype EnemyType => archetype;
        private bool Ranged => archetype is Archetype.Watcher or Archetype.Mockery;
        private bool Committed => CurrentState is State.Attack or State.Spawn or State.Frenzy ||
            CurrentState == State.Telegraph && (archetype != Archetype.Watcher || aimLocked);
        private float Speed => profile.move * VariantPace * (frenzy ? 2.12f : 1f);
        private float AttackTime => profile.attack * (frenzy ? .78f : 1f) * (Faster && !Ranged ? .90f : 1f);
        private float Reach => frenzy ? profile.reach + .44f : profile.reach;

        public void Configure(Archetype type, Transform model, Animator animation, ProjectilePool shotPool, Transform attackPoint = null)
        {
            archetype = type;
            visual = model;
            animator = animation;
            health = GetComponent<Health>();
            projectiles = shotPool;
            offenseOrigin = attackPoint;
        }

        internal void AddReadingRoomLightLayer(uint layer) => presentation?.AddBodyLightLayer(layer);

        internal void SetProjectilePool(ProjectilePool pool) => projectiles = pool;
        private System.Func<Stage02Enemy, bool> attackPermission;
        internal void SetAttackPermission(System.Func<Stage02Enemy, bool> allows) => attackPermission = allows;

        internal void SetOpeningAttackDelay(float extraSeconds) => openingAttackDelay = Mathf.Max(0f, extraSeconds);

        private const float EntryReadyTime = 1.18f, EntryApproachTime = 1.95f;
        private Vector3 entryApproachAnchor;
        private float entryActivatedAt, entryFlankSide;
        private bool hasEntryApproach;

        internal void StageEntryApproach(Vector3 arrival, int slot)
        {
            if (activated)
                return;
            entryApproachAnchor = arrival;
            entryFlankSide = (slot & 1) == 0 ? 1f : -1f;
            hasEntryApproach = true;
        }

        private bool EntryAttackReady => HostileActionsReady && (!hasEntryApproach || Time.time >= entryActivatedAt + EntryReadyTime);

        private Vector3 EaseIntoEntryCombat(Vector3 velocity, Vector3 toward, float distance, float dt)
        {
            if (!hasEntryApproach || CurrentState is not (State.Chase or State.Reposition) ||
                Vector3.Dot(velocity, toward) <= .045f)
                return velocity;
            float age = Time.time - entryActivatedAt;
            if (age >= EntryApproachTime || Flatten(player.position - entryApproachAnchor).sqrMagnitude > 3.1f * 3.1f)
                return velocity;

            // Leave a walking lane through the threshold. Alternate approaches
            // rather than queuing on the line from each spawn to the door.
            float strength = 1f - Mathf.SmoothStep(0f, 1f, age / EntryApproachTime);
            var sideways = Vector3.Cross(Vector3.up, toward) * entryFlankSide;
            bool closeToEntry = distance < 3.3f;
            Vector3 intent = closeToEntry ? sideways - toward * .22f :
                velocity.normalized + sideways * (.82f * strength);
            Vector3 steer = body.Steer(intent.normalized);
            if (closeToEntry && Vector3.Dot(steer, toward) > .15f)
                steer = Vector3.zero; // Detours around furniture must not shove Adam into the sill.
            if (!CombatBackline && steer.sqrMagnitude > .01f)
                Face(steer, dt);
            return steer * (velocity.magnitude * (1f - .35f * strength));
        }

        private float challengeHealthMultiplier = 1f;

        internal void SetChallengeHealthMultiplier(float multiplier)
        {
            float next = Mathf.Clamp(multiplier, .25f, 3f);
            if (presentation != null && !activated && !Mathf.Approximately(next, challengeHealthMultiplier))
                health.Configure(Mathf.Max(1f, health.Max * next / challengeHealthMultiplier), .05f);
            challengeHealthMultiplier = next;
        }

#if UNITY_EDITOR
        public void ConfigurePreview(Transform target, ProjectilePool projectiles)
        {
            SetProjectilePool(projectiles);
            Activate(target);
        }
#endif

#if UNITY_EDITOR
        internal void ResolvePreviewArt()
        {
            if (!visual) return;
            var materials = new System.Collections.Generic.List<Material>();
            int baseColor = Shader.PropertyToID("_BaseColor");
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetSharedMaterials(materials);
                foreach (var material in materials)
                    if (material && material.HasProperty(baseColor))
                        _ = material.GetColor(baseColor);
            }
            var controller = animator ? animator : visual.GetComponentInChildren<Animator>(true);
            if (controller && controller.runtimeAnimatorController)
                _ = controller.runtimeAnimatorController.animationClips;
            var legacy = legacyAnimation ? legacyAnimation : visual.GetComponentInChildren<Animation>(true);
            if (legacy) legacy.GetClip("Idle");
        }
#endif

        private void Awake()
        {
            var controller = GetComponent<CharacterController>();
            if (health == null)
                health = GetComponent<Health>();
            profile = overrideTuning ? tuning : archetype switch
            {
                Archetype.Watcher => Watcher,
                Archetype.Toy => Toy,
                Archetype.Crawler => Crawler,
                Archetype.Mockery => Mockery,
                Archetype.Tantrum => Tantrum,
                _ when IsChildhoodII => SecondFloorProfile(archetype),
                _ when IsMinorEnemy => MinorProfile(archetype),
                _ => Whisper
            };
            profile.reach = Mathf.Max(.2f, profile.reach);
            profile.warning = Mathf.Max(.35f, profile.warning);
            profile.attack = Mathf.Max(.09f, profile.attack);
            profile.recovery = Mathf.Max(.1f, profile.recovery);
            profile.shotSpeed = Mathf.Max(.2f, profile.shotSpeed);
            profile.impactRadius = Mathf.Max(.1f, profile.impactRadius);
            profile.staggerInterval = Mathf.Max(.8f, profile.staggerInterval);
            health.Configure(Mathf.Max(1f, profile.health * challengeHealthMultiplier), .05f);
            body = new EnemyBody(controller, obstacleMask);
            if (IsSecondFloorMinor) InitializeSecondMinorArt();
            BindStrikeJoints();
            if (IsChildhoodII) BindSecondFloorMotion();
            presentation = new EnemyPresentation(transform, visual, animator, legacyAnimation, visualYaw, archetype, windupTint,
                firstSkin != null || strikeMesh && !IsSecondFloorMinor, IsSecondFloorMinor && toyModel != null);
            cue = AddCue("Attack cue");
            hurtCue = AddCue("Impact flecks");
            BuildVariant();
            if (IsChildhoodII) InitializeSecondFloorCombat();
            if (IsMinorEnemy) InitializeMinorCues();
            presentation.Enter(State.Idle, 0f, Speed);
        }

        private Stage02AttackCue AddCue(string label)
        {
            var marker = new GameObject(label);
            marker.transform.SetParent(transform, false);
            return marker.AddComponent<Stage02AttackCue>();
        }

        private void OnEnable()
        {
            health.Hit += HandleHit;
            health.Died += HandleDeath;
        }

        private void OnDisable()
        {
            strike?.Hide();
            body?.SetPlayerPassThrough(false);
            if (health != null)
            {
                health.Hit -= HandleHit;
                health.Died -= HandleDeath;
            }
            cue?.Hide();
            hurtCue?.Hide();
            ClearMinorCue();
            CleanupVariant();
            if (IsChildhoodII) EndSecondFloorCombat();
        }

        // Rooms use live combat. Standalone animation previews can still stage the
        // old aim poses without pausing enemies in an actual encounter.
        private bool continuousCombat;
        internal float AttackEndedAt { get; private set; }

        internal void ActivateInRoom(Transform target)
        {
            if (activated || target == null) return;
            continuousCombat = true;
            Activate(target);
        }

        public void Activate(Transform target)
        {
            if (target == null || IsDefeated)
                return;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            if (activated)
                return;
            TuneFirstFloorLegacy();
            TuneFirstFloorBalance();
            playerHealth = target.GetComponentInParent<Health>() ?? target.GetComponentInChildren<Health>();
            player = playerHealth != null ? playerHealth.transform : target;
            body.Track(player);
            if (continuousCombat) TuneRoomPace();
            lastPlayerPosition = player.position;
            activated = true;
            entryActivatedAt = Time.time;
            if (IsChildhoodII) BeginSecondFloorObservation();
            spawnOffset = Mathf.Abs(Mathf.Sin(transform.position.x * .713f + transform.position.z * 1.571f));
            presentation.SetStartingPhase(spawnOffset);
            orbitDirection = spawnOffset < .5f ? -1f : 1f;
            attackDelay = continuousCombat
                ? .22f + .24f * spawnOffset + openingAttackDelay
                : (Ranged ? .68f : .31f) + .42f * spawnOffset + openingAttackDelay;
            ChangeState(State.Spawn, (UsesFirstFloorPressure ? .31f : .42f) + .18f * spawnOffset);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!activated || dt <= 0f)
                return;
            float motionScale = CurrentState == State.Death || playerHealth == null ? 1f : playerHealth.HostileClockScale;
            // Preserve the actual warning and lunge windows; accelerate patrol, repositioning and recovery.
            if (playerHealth != null && CurrentState is (State.Chase or State.Idle or State.Recovery or State.Reposition))
                motionScale *= playerHealth.EncounterClockMultiplier;
            dt *= motionScale * ExpansionImpactClock;
            stateAge += dt;
            timeLeft -= dt;
            if (CurrentState == State.Death)
            {
                DeathVariantTick();
                if (timeLeft <= 0f)
                    FinishDeath();
                return;
            }
            if (player == null || playerHealth != null && playerHealth.IsDead)
            {
                if (CurrentState != State.Idle)
                    ChangeState(State.Idle);
                return;
            }
            // Horizontal attack sweeps cannot distinguish a valid lunge from one
            // below the room. Restore a hittable body and require a fresh tell.
            if (body.RecoverBelowFloor())
            {
                flyTime = 0f;
                attackSpent = true;
                counterQueuedUntil = 0f;
                InterruptCounter();
                cue.Hide();
                ChangeState(State.Recovery, .42f);
                return;
            }
            if (HostileActionsReady)
            {
                TraceTick();
                if (CounterTick(dt))
                    return;
            }
            else
            {
                InterruptCounter();
                if (CurrentState is State.Telegraph or State.Attack)
                {
                    firstMoveBlend = Vector3.zero;
                    cue.Hide();
                    ChangeState(State.Recovery, .25f);
                }
            }
            if (frenzyPending && !Committed)
            {
                frenzyPending = false;
                frenzy = true;
                ChangeState(State.Frenzy, .94f);
            }

            Vector3 playerPosition = player.position;
            Vector3 playerStep = Flatten(playerPosition - lastPlayerPosition);
            targetVelocity = Vector3.Lerp(targetVelocity,
                playerStep.sqrMagnitude < .64f ? Vector3.ClampMagnitude(playerStep / Time.deltaTime, 4.25f) : Vector3.zero,
                1f - Mathf.Exp(-dt * 13f));
            lastPlayerPosition = playerPosition;
            Vector3 offset = Flatten(playerPosition - transform.position);
            float distance = offset.magnitude;
            Vector3 toward = distance > .005f ? offset / distance : transform.forward;
            trackedDirection = toward;
            if (IsMinorEnemy)
            {
                UpdateMinorEnemy(dt, toward, distance);
                return;
            }
            if (IsChildhoodII)
            {
                UpdateSecondFloorCombat(dt, toward, distance);
                return;
            }
            Vector3 velocity = Vector3.zero;
            bool lunging = false;
            switch (CurrentState)
            {
                case State.Spawn:
                    Face(toward, dt);
                    if (timeLeft <= 0f)
                        ChangeState(State.Chase);
                    break;
                case State.Idle:
                    Face(toward, dt);
                    if (timeLeft <= 0f)
                        ChangeState(State.Chase);
                    break;
                case State.Chase:
                case State.Reposition:
                    velocity = EaseIntoEntryCombat(Pursue(toward, distance, dt), toward, distance, dt);
                    break;
                case State.Telegraph:
                    velocity = WindupStep(toward, distance);
                    break;
                case State.Attack:
                    if (Ranged)
                    {
                        UpdateVolley();
                        if (continuousCombat || UsesFirstFloorPressure && (!RevisedLegacy || archetype == Archetype.Watcher && stateAge >= .10f))
                            velocity = FirstMovingShot(toward, distance, dt, .76f);
                        if (timeLeft <= 0f)
                            Recover();
                    }
                    else
                    {
                        lunging = true;
                        if (continuousCombat) Face(lockedAim, dt, true);
                        float from = LungeProgress((stateAge - dt) / AttackTime);
                        float to = LungeProgress(stateAge / AttackTime);
                        velocity = lockedAim * ((to - from) * plannedTravel / dt);
                    }
                    break;
                case State.Recovery:
                    if (timeLeft <= 0f)
                        ResumePursuit();
                    else
                        velocity = RecoveringStep(toward, distance, dt);
                    break;
                case State.Hurt:
                case State.Frenzy:
                    if (timeLeft <= 0f)
                        ResumePursuit();
                    break;
            }

            if (UsesFirstFloorPressure || continuousCombat)
            {
                bool locomotion = CurrentState is State.Chase or State.Reposition or State.Telegraph or State.Recovery;
                if (locomotion || CurrentState == State.Attack && Ranged)
                {
                    firstMoveBlend = RevisedLegacy && CurrentState == State.Telegraph
                        ? Vector3.zero : Vector3.Lerp(firstMoveBlend, velocity, 1f - Mathf.Exp(-dt * 18f));
                    velocity = firstMoveBlend;
                }
                else
                    firstMoveBlend = Vector3.zero;
            }

            Vector3 before = transform.position;
            bool sides = body.Move(velocity, dt);
            if (CurrentState == State.Telegraph)
            {
                UpdateAim(dt);
                if (timeLeft <= 0f)
                    BeginAttack();
            }
            if (lunging)
            {
                // A close target can meet a capsule before the visible swing reaches it.
                // Keep the body blocked, then check contact at extension in the locked direction.
                bool extended = !continuousCombat || stateAge >= Mathf.Min(.17f, AttackTime * .56f);
                if (extended && archetype != Archetype.Toy)
                {
                    if (!SolidStrikes && UsesFirstFloorPressure)
                        PlayFirstMovingStrike(sides);
                    TryImpact(before, transform.position);
                }
                if (timeLeft <= 0f || sides && (extended || archetype == Archetype.Toy))
                    Recover();
                else if (!continuousCombat && !SolidStrikes && (!UsesFirstFloorPressure || archetype == Archetype.Toy || frenzy))
                    cue.ShowRush(archetype, transform.position, lockedAim, stateAge / AttackTime,
                        Mathf.Max(0f, plannedTravel * (1f - LungeProgress(stateAge / AttackTime))), profile.impactRadius);
            }
            else if (velocity.sqrMagnitude > .32f && (transform.position - before).sqrMagnitude > .00001f)
                Footfall();
            Vector3 motion = Flatten(transform.position - before) / dt;
            presentation.Pose(CurrentState, stateAge, AttackTime, dt, motion,
                CurrentState == State.Telegraph ? warningTime : 0f, orbitDirection);
        }

        private Vector3 Pursue(Vector3 toward, float distance, float dt)
        {
            attackDelay = Mathf.Max(0f, attackDelay - dt);
            bool relocating = CurrentState == State.Reposition;
            bool canCommit = !relocating || stateAge >= repositionCommitAt;
            if ((continuousCombat || UsesRoomRoles) && Ranged && TryBacklinePeel(toward, distance, out Vector3 peel))
            {
                Face(toward, dt);
                return peel * (Speed * .86f);
            }
            if (canCommit && EntryAttackReady && attackDelay <= 0f && distance <= Reach &&
                body.Sight(transform.position, toward, Mathf.Max(0f, distance - .24f)))
            {
                lockedAim = continuousCombat ? toward : EnemyTactics.Aim(archetype, toward * distance, targetVelocity, toward);
                plannedTravel = Ranged ? 0f : PlanTravel(distance);
                if ((Ranged || plannedTravel > .12f || distance <= profile.impactRadius) &&
                    (attackPermission == null || attackPermission(this)))
                {
                    splitFan = archetype == Archetype.Mockery && (attackCount & 1) == 1;
                    forkedWatcherShot = archetype == Archetype.Watcher && playerHealth?.UnwantedAttention == true &&
                        distance >= 3.4f && (attackCount + (spawnOffset >= .5f ? 1 : 0)) % 2 == 1;
                    if (continuousCombat)
                    {
                        warningTime = 0f;
                        attackSpent = false;
                        aimLocked = true;
                        Face(lockedAim, dt, true);
                        BeginAttack();
                        return Ranged ? FirstMovingShot(toward, distance, 0f, .76f) : Vector3.zero;
                    }
                    warningTime = frenzy ? Mathf.Max(.64f, profile.warning * .78f) : profile.warning;
                    if (Faster)
                        warningTime = Mathf.Max(.58f, warningTime * .89f);
                    aimLocked = EnemyTactics.Tracking(archetype, frenzy) <= 0f;
                    if (RevisedLegacy)
                    {
                        // Each tell exposes the committed direction and grants a fair
                        // response window. The lone Watcher now braces too.
                        warningTime = frenzy ? Mathf.Max(.38f, profile.warning * .84f) : profile.warning;
                        if (Faster)
                            warningTime = Mathf.Max(.34f, warningTime * .89f);
                        if (forkedWatcherShot)
                            warningTime += .09f;
                        aimLocked = true;
                    }
                    else if (UsesFirstFloorPressure)
                    {
                        if (archetype == Archetype.Watcher && !forkedWatcherShot && distance >= 2.4f &&
                            crowdPeers == null && (!hasEntryApproach || attackCount > 0))
                        {
                            attackSpent = false;
                            aimLocked = true;
                            Face(lockedAim, dt, true);
                            BeginAttack();
                            return FirstMovingShot(toward, distance, dt, .76f);
                        }
                        warningTime = archetype switch
                        {
                            Archetype.Toy => .48f,
                            Archetype.Mockery => .34f,
                            Archetype.Watcher => crowdPeers != null
                                ? (forkedWatcherShot ? .47f : .39f)
                                : forkedWatcherShot || hasEntryApproach && attackCount == 0 ? .39f : .18f,
                            Archetype.Tantrum when frenzy => .24f,
                            _ => .18f
                        };
                        aimLocked = true;
                    }
                    else if (forkedWatcherShot)
                        warningTime = Mathf.Max(1.34f, warningTime);
                    Face(lockedAim, dt, true);
                    ChangeState(State.Telegraph, warningTime);
                    return UsesFirstFloorPressure ? WindupStep(toward, distance) : Vector3.zero;
                }
            }

            if (relocating && timeLeft <= 0f)
            {
                ChangeState(idleAfterReposition > 0f ? State.Idle : State.Chase, idleAfterReposition);
                if (idleAfterReposition > 0f)
                    return Vector3.zero;
                relocating = false;
            }
            else if (!relocating && archetype == Archetype.Toy && stateAge >= .49f)
            {
                BeginReposition(.46f, continuousCombat || UsesFirstFloorPressure ? 0f : .14f, .13f);
                relocating = true;
            }
            else if (!relocating && (archetype == Archetype.Crawler || frenzy) && stateAge >= .66f)
            {
                BeginReposition(.53f, 0f, .19f);
                relocating = true;
            }
            else if (!relocating && (archetype is Archetype.Whisper or Archetype.Watcher) && stateAge >= 1.26f)
            {
                BeginReposition(.54f, 0f, .19f);
                relocating = true;
            }

            Vector3 intent = EnemyTactics.Pursuit(archetype, toward, targetVelocity, distance, orbitDirection,
                stateAge, relocating, frenzy);
            if (UsesRoomRoles)
            {
                if (Ranged)
                    intent = BacklineWithCover(toward, distance, intent);
                else if (TrySecondFloorFlank(toward, distance, out Vector3 flank))
                    intent = flank;
            }
            Vector3 direction = SteerCrowd(intent, toward, distance);
            Vector3 look = Ranged || direction.sqrMagnitude < .01f ? toward : direction;
            if (relocating && archetype == Archetype.Toy)
                look = Vector3.Slerp(direction, toward, .59f);
            Face(look, dt);
            return direction * Speed * LocomotionPace * EnemyTactics.Pace(archetype, stateAge, relocating, frenzy);
        }

        private Vector3 WindupStep(Vector3 toward, float distance)
        {
            if (RevisedLegacy)
            {
                // Commit the indicated footprint. Momentum from the preceding
                // pursuit is stopped on the state edge below.
                return Vector3.zero;
            }
            if (UsesFirstFloorPressure)
            {
                if (Ranged)
                    return FirstMovingShot(toward, distance, 0f, .55f);
                if (archetype == Archetype.Toy || distance < profile.impactRadius * 1.4f)
                    return Vector3.zero;
                return body.Steer(lockedAim) * (Speed * .36f);
            }
            if (aimLocked)
                return Vector3.zero;
            Vector3 side = Vector3.Cross(Vector3.up, toward) * orbitDirection;
            float progress = stateAge / warningTime;
            Vector3 movement = archetype switch
            {
                Archetype.Whisper when progress < .20f => (side * .92f + toward * .65f) * Speed,
                Archetype.Watcher when progress < .29f => (side * .88f - toward * (distance < 4f ? .63f : 0f)) * Speed,
                Archetype.Toy when progress < EnemyTactics.ToyTrackFraction => (side - toward * .20f) * Speed *
                    (1.1f + .7f * Mathf.Sin(Mathf.PI * progress / EnemyTactics.ToyTrackFraction)),
                _ => Vector3.zero
            };
            if (movement.sqrMagnitude < .01f || !body.HasStepClearance(movement.normalized))
                return Vector3.zero;
            return movement;
        }

        private void UpdateAim(float dt)
        {
            if (!aimLocked)
            {
                Vector3 offset = Flatten(player.position - transform.position);
                lockedAim = EnemyTactics.Aim(archetype, offset, targetVelocity, lockedAim);
                aimLocked = stateAge >= warningTime * EnemyTactics.Tracking(archetype, frenzy);
                plannedTravel = Ranged ? 0f : PlanTravel(offset.magnitude);
            }
            Face(lockedAim, dt, true);
            DrawWarning();
        }

        private Vector3 FirstMovingShot(Vector3 toward, float distance, float dt, float pace)
        {
            Vector3 side = Vector3.Cross(Vector3.up, toward) * orbitDirection;
            Vector3 intent = side + toward * (distance < 3f ? -.78f : distance > 6f ? .63f : .18f);
            if (dt > 0f)
                Face(CurrentState == State.Attack ? lockedAim : toward, dt);
            return body.Steer(intent.normalized) * (Speed * pace);
        }

        private Vector3 RecoveringStep(Vector3 toward, float distance, float dt)
        {
            if (continuousCombat || UsesFirstFloorPressure || RevisedLegacy)
            {
                if (Ranged)
                    return FirstMovingShot(toward, distance, dt, .85f);
                Vector3 side = Vector3.Cross(Vector3.up, toward) * orbitDirection;
                if (continuousCombat && distance < 1.65f && archetype != Archetype.Toy)
                {
                    // Recoil makes space for the next dodge instead of pinning the player.
                    float weight = Mathf.Clamp01(timeLeft / .17f);
                    Face(toward, dt);
                    return body.Steer((side * .62f - toward).normalized) * (Speed * .85f * weight);
                }
                if (RevisedLegacy)
                {
                    if (archetype is Archetype.Toy or Archetype.Tantrum)
                        return Vector3.zero;
                    if (archetype == Archetype.Crawler)
                        return SteerCrowd((side - toward * .38f).normalized, toward, distance) * Speed * .48f;
                }
                Vector3 intent = distance > profile.impactRadius * 1.4f ? toward + side * .32f : side;
                Face(toward, dt);
                return body.Steer(intent.normalized) * Speed * .58f;
            }
            if (!Ranged || stateAge < profile.recovery * .47f)
                return Vector3.zero;
            Vector3 direction = EnemyTactics.Pursuit(archetype, toward, targetVelocity, distance, -orbitDirection,
                stateAge, true, false);
            Face(toward, dt);
            return body.Steer(direction) * Speed * (archetype == Archetype.Watcher ? .78f : .49f);
        }

        private float PlanTravel(float distance)
        {
            float desired = profile.dash * AttackTime * (frenzy ? 1.42f : 1f);
            if (archetype == Archetype.Toy)
                desired = Mathf.Min(desired, distance);
            return body.DashClearance(lockedAim, desired);
        }

        private float LungeProgress(float progress)
        {
            float t = Mathf.Clamp01(progress);
            if (continuousCombat)
                return Mathf.SmoothStep(0f, 1f, t);
            if (UsesFirstFloorPressure)
                t = Mathf.SmoothStep(0f, 1f, t);
            return archetype switch
            {
                Archetype.Crawler => t * (1f + .65f * (1f - t)),
                Archetype.Whisper => t * (1f + .38f * (1f - t)),
                _ => Mathf.SmoothStep(0f, 1f, t)
            };
        }

        private void BeginAttack()
        {
            if (!Ranged)
                plannedTravel = Mathf.Min(plannedTravel, body.DashClearance(lockedAim, plannedTravel));
            if (archetype == Archetype.Toy)
                body.SetPlayerPassThrough(true);
            attackCount++;
            followupPending = splitFan;
            float duration = splitFan ? Mathf.Max(AttackTime, EnemyTactics.MockeryFollowupTime + .13f) : AttackTime;
            ChangeState(State.Attack, duration);
            if (Ranged)
                Shoot();
            else if (SolidStrikes)
                return;
            else if (UsesFirstFloorPressure)
            {
                firstAttackAccentPlayed = false;
                firstStrikeOrigin = transform.position;
            }
            else if (archetype != Archetype.Toy)
            {
                var effect = archetype switch
                {
                    Archetype.Crawler => EnemyAttackFx.CrawlerClaw,
                    Archetype.Tantrum => EnemyAttackFx.TantrumRush,
                    _ => EnemyAttackFx.WhisperRush
                };
                float lift = archetype == Archetype.Crawler ? .13f : .38f;
                EmitAttackEffect(effect, transform.position + Vector3.up * lift, profile.impactRadius * 1.15f);
            }
        }

        private void PlayFirstMovingStrike(bool sides)
        {
            var effects = projectiles?.Effects;
            if (effects == null)
                return;
            var kind = archetype switch
            {
                Archetype.Crawler => EnemyAttackFx.CrawlerClaw,
                Archetype.Tantrum => EnemyAttackFx.TantrumRush,
                _ => EnemyAttackFx.WhisperRush
            };
            Vector3 end = transform.position;
            if (!firstAttackAccentPlayed && (RevisedLegacy || (end - firstStrikeOrigin).sqrMagnitude > .0064f))
            {
                firstAttackAccentPlayed = true;
                effects.PlayFirstFloorAccent(kind, gameObject, firstStrikeOrigin + Vector3.up *
                    (archetype == Archetype.Crawler ? .14f : .34f), lockedAim, profile.impactRadius,
                    Mathf.Clamp(plannedTravel, .20f, 1.32f));
            }

            if (sides)
            {
                float wall = body.Clearance(end, lockedAim, .42f, .16f);
                if (wall < .42f)
                    effects.PlayFirstFloorAccent(kind, gameObject, end + lockedAim * wall + Vector3.up * .07f,
                        lockedAim, profile.impactRadius * .78f, -.3f);
            }
        }

        private void ResumePursuit()
        {
            if (CurrentState is State.Hurt or State.Frenzy)
                attackDelay = Mathf.Max(attackDelay, .39f);
            switch (archetype)
            {
                case Archetype.Watcher:
                    BeginReposition(.78f, 0f, .43f);
                    break;
                case Archetype.Mockery:
                    BeginReposition(.58f, 0f, .32f);
                    break;
                case Archetype.Whisper:
                    BeginReposition(.42f, 0f, .26f);
                    break;
                case Archetype.Tantrum when frenzy:
                    BeginReposition(.44f, 0f, .21f);
                    break;
                default:
                    ChangeState(State.Chase);
                    break;
            }
        }

        private void BeginReposition(float duration, float pause, float commitAt)
        {
            orbitDirection *= -1f;
            idleAfterReposition = pause;
            repositionCommitAt = commitAt;
            ChangeState(State.Reposition, duration);
        }

        private void Recover()
        {
            bool landed = archetype == Archetype.Toy && CurrentState == State.Attack;
            if (landed)
                TryImpact(transform.position, transform.position, true);
            if (CurrentState == State.Attack && !Ranged && plannedTravel > .45f)
                PlantTrace();
            attackDelay = profile.releaseDelay * (frenzy ? .74f : 1f) * VariantRest *
                (UsesFirstFloorPressure ? .84f : 1f) * AttackRestVariation;
            float swing = EndOfSwingPhase;
            ChangeState(State.Recovery, profile.recovery * (frenzy ? .80f : 1f) * VariantRest *
                (UsesFirstFloorPressure ? (Ranged ? .58f : .72f) : 1f));
            followThrough = swing;
            if (landed)
            {
                Vector3 floor = transform.position + Vector3.up * .065f;
                if (SolidStrikes) LandStrike();
                else if (projectiles?.Effects != null)
                    EmitAttackEffect(EnemyAttackFx.ToyLanding, floor, profile.impactRadius);
                else
                    cue.PlayLanding(floor, lockedAim, profile.impactRadius);
                PlayStrike();
            }
        }

        private void TryImpact(Vector3 from, Vector3 to, bool landing = false)
        {
            if (attackSpent || playerHealth == null || !HostileActionsReady)
                return;
            Vector3 displacement = Flatten(to - from);
            Vector3 originToPlayer = Flatten(player.position - from);
            float nearest = displacement.sqrMagnitude > .00001f
                ? Mathf.Clamp01(Vector3.Dot(originToPlayer, displacement) / displacement.sqrMagnitude) : 0f;
            Vector3 point = from + displacement * nearest;
            Vector3 toPlayer = Flatten(player.position - point);
            float distance = toPlayer.magnitude;
            Vector3 direction = distance > .005f ? toPlayer / distance : lockedAim;
            if (distance > profile.impactRadius || !landing && Vector3.Dot(originToPlayer, lockedAim) < -.2f ||
                !body.Sight(point, direction, distance))
                return;
            attackSpent = true;
            playerHealth.ApplyDamage(profile.damage, (landing ? direction : lockedAim) * profile.knockback, gameObject);
        }

        internal bool ProjectileArt(HostileShot style, out Mesh model, out Material finish)
        {
            if (SolidStrikes && style == HostileShot.Shockwave && CanCounter)
            {
                model = variantMesh;
                finish = strikeMaterial;
                return model;
            }
            model = shotMesh;
            finish = shotMaterial;
            return model && finish && (archetype == Archetype.Spitter && style == HostileShot.Spit ||
                                       archetype == Archetype.Watcher && style == HostileShot.Shard ||
                                       archetype == Archetype.Mockery && style == HostileShot.Mockery);
        }

        private void Shoot()
        {
            if (attackSpent || projectiles == null)
                return;
            attackSpent = true;
            if (archetype == Archetype.Mockery)
                FireFan(splitFan ? EnemyTactics.MockeryOpeningLanes : EnemyTactics.MockeryAllLanes);
            else
            {
                Vector3 origin = AttackShotOrigin();
                if (forkedWatcherShot)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 ray = Quaternion.Euler(0f, side * WatcherForkAngle, 0f) * lockedAim;
                        projectiles.SpawnEnemy(origin, ray, gameObject, profile.damage * .85f, profile.shotSpeed,
                            profile.reach + .55f, profile.knockback, HostileShot.Shard, profile.impactRadius);
                    }
                }
                else
                    projectiles.SpawnEnemy(origin, lockedAim, gameObject, profile.damage, profile.shotSpeed,
                        profile.reach + .55f, profile.knockback, HostileShot.Shard, profile.impactRadius);
                if (SolidStrikes) ReleaseShot(origin);
                else if (UsesFirstFloorPressure && projectiles.Effects != null)
                    projectiles.Effects.PlayFirstFloorAccent(EnemyAttackFx.WatcherShot, gameObject, origin,
                        lockedAim, .40f, forkedWatcherShot ? .75f : .46f);
                else
                    EmitAttackEffect(EnemyAttackFx.WatcherShot, origin, .42f);
            }
        }

        private void UpdateVolley()
        {
            if (!followupPending || projectiles == null)
                return;
            if (stateAge < EnemyTactics.MockeryFollowupTime)
            {
                DrawWarning(EnemyTactics.MockeryFollowupLanes, attackFollowup: true);
                return;
            }

            followupPending = false;
            FireFan(EnemyTactics.MockeryFollowupLanes);
            if (sound.strike != null)
                Stage02Audio.Active?.PlayEnemyCue(sound.strike, transform.position, .47f, 1.04f, 1.1f);
        }

        private Vector3 AttackShotOrigin()
        {
            Vector3 muzzle = presentation.AimOrigin(lockedAim, offenseOrigin);
            if (!continuousCombat && !UsesFirstFloorPressure)
                return muzzle;
            float forward = Mathf.Clamp(Vector3.Dot(muzzle - transform.position, lockedAim), 0f, .62f);
            float clear = body.Clearance(transform.position, lockedAim, forward + .08f, .16f);
            return muzzle - lockedAim * Mathf.Max(0f, forward - Mathf.Max(0f, clear - .08f));
        }

        private void FireFan(int lanes)
        {
            Vector3 origin = AttackShotOrigin();
            for (int i = 0; i < MockeryPellets; i++)
            {
                if ((lanes & (1 << i)) == 0)
                    continue;
                float speed = profile.shotSpeed * (1f - .046f * Mathf.Abs(i - MockeryPellets / 2));
                projectiles.SpawnEnemy(origin, FanDirection(lockedAim, i), gameObject, profile.damage,
                    speed, profile.reach + .55f, profile.knockback, HostileShot.Mockery, profile.impactRadius);
            }
            if (SolidStrikes) ReleaseShot(origin);
            else if (UsesFirstFloorPressure && projectiles.Effects != null)
                projectiles.Effects.PlayFirstFloorAccent(EnemyAttackFx.MockeryVolley, gameObject, origin,
                    lockedAim, .48f, .72f);
            else
                EmitAttackEffect(EnemyAttackFx.MockeryVolley, origin, .53f);
        }

        private void HandleHit(DamageHit hit)
        {
            if (health.IsDead)
            {
                deathImpulse = hit.Knockback;
                return;
            }
            if (!activated)
                return;
            ObserveVariantHit(hit);
            if (IsChildhoodII) ObserveSecondFloorHit(hit);
            presentation.Impact();
            // The compact body flash and one cue are enough to read a nonlethal hit.
            // Keep archetype-specific fragments for deaths and reserve extra sparks for committed attacks.
            if (IsMinorEnemy && !firstFloorBalance) ReleaseMinorSparks(transform.position, transform.forward, false);
            Vector3 hitDirection = firstFloorBalance && Flatten(hit.Knockback).sqrMagnitude > .025f
                ? Flatten(hit.Knockback).normalized : transform.forward;
            hurtCue.PlayHurt(body.Center, hitDirection);
            if (Time.time >= hitSoundAt)
            {
                hitSoundAt = Time.time + .14f;
                alternate = !alternate;
                var clip = alternate && sound.hurtAlternate != null ? sound.hurtAlternate : sound.hurt;
                if (clip != null)
                    Stage02Audio.Active?.PlayImpactCue(clip, transform.position, .54f);
                else
                    Stage02Audio.Active?.PlayHit(transform.position);
            }
            if (archetype == Archetype.Tantrum && !frenzy && health.Current <= health.Max * .57f)
                frenzyPending = true;
            if (Committed)
                return;
            bool stagger = hit.Amount >= profile.staggerThreshold && Time.time >= staggerAt &&
                CurrentState is (State.Chase or State.Idle or State.Reposition or State.Telegraph);
            body.Shove(hit.Knockback, (stagger ? 3f : .85f) * receivedImpulseScale);
            if (!stagger)
                return;
            InterruptCounter();
            staggerAt = Time.time + profile.staggerInterval;
            ChangeState(State.Hurt, .22f);
        }

        private void HandleDeath(Health _)
        {
            if (deathSignalled)
                return;
            deathSignalled = true;
            activated = true;
            if (IsChildhoodII) EndSecondFloorCombat();
            InterruptCounter();
            CleanupVariant();
            // Capture the last live pose position, then hide the body on the very
            // frame of lethal damage. The old death state only runs the encounter clock.
            body.Disable();
            EnemyDeathBurst.Spawn(transform, archetype, body, deathImpulse, SelfDetonated);
            presentation.HideBody();
            // A variant costume can be attached directly to the root instead of a bone.
            transform.Find($"{variant} · costume")?.gameObject.SetActive(false);
            hurtCue?.Hide();
            ChangeState(State.Death, VariantDeathTime);
            if (IsMinorEnemy) ClearMinorCue();
        }

        private void FinishDeath()
        {
            gameObject.SetActive(false);
            Defeated?.Invoke(this);
        }

        private void ChangeState(State next, float duration = 0f)
        {
            if (next != State.Attack)
                body.SetPlayerPassThrough(false);
            if (next != State.Telegraph && Faster)
                variantCue?.Hide();
            if (CurrentState == State.Attack || counterFiresAt > 0f)
                AttackEndedAt = Time.time;
            followThrough = 1f;
            landedStrike = releasedShot = false;
            CurrentState = next;
            if (IsMinorEnemy && next != State.Telegraph) ClearMinorCue();
            if (IsMinorEnemy && next is State.Hurt or State.Death) flyTime = 0f;
            if (IsChildhoodII && next != State.Telegraph) HideSecondFloorTell();
            stateAge = 0f;
            timeLeft = duration;
            if (next == State.Telegraph)
            {
                attackSpent = false;
                if (sound.tell != null)
                {
                    if (IsMinorEnemy) Stage02Audio.Active?.PlayMinorAttackTell(sound.tell, transform.position);
                    else PlayCue(sound.tell, .69f);
                }
                else
                    Stage02Audio.Active?.PlayEnemyTell(transform.position, (int)archetype);
                if (IsChildhoodII) DrawSecondFloorTell(0f);
                else if (IsMinorEnemy) DrawMinorTell(0f);
                else DrawWarning();
            }
            else if (!Ranged || next != State.Recovery)
                cue.Hide();
            if (next == State.Spawn)
            {
                if (IsMinorEnemy) Stage02Audio.Active?.PlayMinorTexture(sound.spawn, transform.position, .34f, true);
                else PlayCue(sound.spawn, .44f);
            }
            else if (next == State.Attack && archetype != Archetype.Toy && (!IsChildhoodII || SecondRush || SecondLeap))
                PlayStrike();
            else if (next == State.Frenzy)
            {
                PlayCue(sound.frenzy, .75f);
                if (!SolidStrikes) EmitAttackEffect(EnemyAttackFx.TantrumFrenzy, transform.position + Vector3.up * .065f, .62f);
            }
            else if (next == State.Death)
            {
                if (archetype == Archetype.Popper && SelfDetonated)
                {
                    // Its burst already used the attack clip, do not double the transient.
                }
                else if (sound.death != null)
                    PlayCue(sound.death, IsSplitterWhelp ? .42f : .66f);
                else
                    Stage02Audio.Active?.PlayEnemyDeath(transform.position);
            }
            if (next != State.Death)
            {
                presentation.Enter(next, duration, Speed, RevisedLegacy);
                presentation.Pose(next, 0f, AttackTime, 0f);
            }
            StateChanged?.Invoke(this, next);
        }

        private void DrawWarning(int lanes = EnemyTactics.MockeryAllLanes, bool attackFollowup = false)
        {
            if (continuousCombat || SolidStrikes) return;
            if (!RevisedLegacy && UsesFirstFloorPressure && archetype != Archetype.Toy && archetype != Archetype.Mockery &&
                !(archetype == Archetype.Watcher && forkedWatcherShot) &&
                !(archetype == Archetype.Tantrum && frenzy))
            {
                cue.Hide();
                return;
            }
            Vector3 start = transform.position + Vector3.up * .065f;
            float length = Ranged
                ? body.Clearance(transform.position, lockedAim, profile.reach + .55f, .17f) : plannedTravel;
            // A short eye trace points out the aim without covering the room.
            if (RevisedLegacy && archetype == Archetype.Watcher && !forkedWatcherShot)
                length = Mathf.Min(length, 2.35f);
            float[] fan = EmptyFan;
            if (archetype == Archetype.Mockery)
            {
                fan = fanClearance;
                for (int i = 0; i < fan.Length; i++)
                    fan[i] = body.Clearance(transform.position, FanDirection(lockedAim, i), profile.reach + .55f, .17f);
            }
            float progress = attackFollowup ? Mathf.Clamp01(stateAge / EnemyTactics.MockeryFollowupTime)
                : Mathf.Clamp01(stateAge / warningTime);
            int delayed = splitFan && !attackFollowup ? EnemyTactics.MockeryFollowupLanes : 0;
            Vector3 focus = presentation.AimOrigin(lockedAim, offenseOrigin);
            if (archetype == Archetype.Watcher && forkedWatcherShot)
            {
                float left = body.Clearance(transform.position, Quaternion.Euler(0f, -WatcherForkAngle, 0f) *
                    lockedAim, profile.reach + .55f, .17f);
                float right = body.Clearance(transform.position, Quaternion.Euler(0f, WatcherForkAngle, 0f) *
                    lockedAim, profile.reach + .55f, .17f);
                cue.ShowWatcherFork(start, lockedAim, left, right, progress, aimLocked, focus);
            }
            else
                cue.Show(archetype, start, lockedAim, length, progress, profile.impactRadius, aimLocked,
                    focus, fan, lanes, delayed);
            TellVariant(lockedAim, length, progress);
        }

        private void Face(Vector3 direction, float dt, bool urgent = false)
        {
            if (direction.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                    (urgent ? 1100f : archetype == Archetype.Toy ? 790f : 650f) * dt);
        }

        private void LateUpdate()
        {
            if (activated && !IsDefeated && LiveSkin != null && Time.deltaTime > 0f)
                PoseSecondSkin(LiveSkin);
            if (activated && SolidStrikes) DrawPhysicalStrike();
            if (activated && !IsDefeated && Time.deltaTime > 0f)
                presentation.TrackEye(CurrentState is State.Telegraph or State.Attack ? lockedAim : trackedDirection);
        }

        private void PlayStrike()
        {
            if (sound.strike != null)
                PlayCue(sound.strike, .65f);
            else
                Stage02Audio.Active?.PlayEnemyAttack(transform.position, (int)archetype);
        }

        private void EmitAttackEffect(EnemyAttackFx kind, Vector3 position, float size)
        {
            Vector3 direction = lockedAim.sqrMagnitude > .001f ? lockedAim : transform.forward;
            projectiles?.Effects?.Play(kind, gameObject, position, direction, size);
        }

        private void PlayCue(AudioClip clip, float gain)
        {
            if (clip != null)
                Stage02Audio.Active?.PlayEnemyCue(clip, transform.position, gain);
        }

        private void Footfall()
        {
            if (Time.time < footfallAt)
                return;
            if (IsMinorEnemy)
            {
                float interval = archetype switch
                {
                    Archetype.Mite => .36f,
                    Archetype.Fly => .62f,
                    Archetype.Dustling => .78f,
                    Archetype.Tick or Archetype.JackSpring => .46f,
                    Archetype.TinSkate => .39f,
                    Archetype.Viewfinder => .72f,
                    Archetype.Spitter => .63f,
                    Archetype.Popper => .58f,
                    Archetype.Splitter or Archetype.SplitterWhelp => .52f,
                    _ => .48f
                };
                footfallAt = Time.time + interval * AttackRestVariation;
                float distance = player != null ? Flatten(player.position - transform.position).magnitude : 8f;
                float proximity = 1f - .82f * Mathf.InverseLerp(2.2f, 6.8f, distance);
                Stage02Audio.Active?.PlayMinorTexture(sound.movement, transform.position, .39f * proximity);
                return;
            }
            footfallAt = Time.time + Mathf.Lerp(.64f, .33f, Mathf.InverseLerp(.85f, 2.8f, Speed));
            alternate = !alternate;
            PlayCue(alternate && sound.movementAlternate != null ? sound.movementAlternate : sound.movement,
                archetype == Archetype.Toy ? .35f : .23f);
        }

        internal static Vector3 FanDirection(Vector3 aim, int index) =>
            Quaternion.AngleAxis((index - MockeryPellets / 2) * MockerySpread, Vector3.up) * aim;

        private static Vector3 Flatten(Vector3 value) => new(value.x, 0f, value.z);
    }
}

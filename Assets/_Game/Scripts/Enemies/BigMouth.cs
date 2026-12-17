using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed class BigMouth : MonoBehaviour
    {
        public enum State { Dormant, Intro, Move, Telegraph, Attack, Recovery, PhaseTransition, Death, Defeated }

        private static readonly float[] SpitAngles = { -25f, 0f, 25f };
        private static readonly float[] LaughAngles = { -44f, -22f, 0f, 22f, 44f };
        private static readonly float[] SlamAngles = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };
        private static readonly float[] CounterbeatAngles = { -148f, -94f, -40f, 40f, 94f, 148f };
        private const float CounterbeatStep = 12f, CounterbeatPause = .68f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private const float ShoutReach = 7.2f;
        private const float ShoutAngle = 25f;
        private const float BiteWidth = 1.16f;
        private const float DeathTime = 2.2f;
        private const float BurstAt = .90f;

        [SerializeField] private Animator animator;
        [SerializeField] private Material enamel;
        [SerializeField] private Mesh bloodEye, grin, rupture;
        [SerializeField] private Material projectileFinish;

        [SerializeField] private Transform mouth;
        [SerializeField] private Transform jaw;
        [SerializeField] private GameObject phaseWounds;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField, Min(1f)] private float maximumHealth = 108f;
        [SerializeField, Min(.1f)] private float moveSpeed = 1.28f;
        [SerializeField, Min(.5f)] private float biteTravel = 4.5f;
        [SerializeField, Range(1, 3)] private int slamWaves = 2;
        [SerializeField, Min(.18f)] private float slamInterval = .29f;

        [SerializeField] private BigMouthPattern shout = new(1.24f, .72f, 1.24f, 1f);
        [SerializeField] private BigMouthPattern spit = new(1.05f, .65f, .93f, 1f);
        [SerializeField] private BigMouthPattern bite = new(1.04f, .64f, 1.45f, 1f);
        [SerializeField] private BigMouthPattern laughter = new(1.14f, .91f, .96f, 1f);
        [SerializeField] private BigMouthPattern outburst = new(1.25f, .88f, 1.1f, 1f);

        [SerializeField] private BigMouthPattern milkTeeth = new(1.38f, 1.56f, 1.22f, 1f);
        [SerializeField] private BigMouthPattern knell = new(1.72f, 2.25f, 1.36f, 1f);

        [SerializeField] private AudioClip breath, grind, laugh, inhale, shoutSound, biteSound, spitSound;
        [SerializeField] private AudioClip slam, hurt, phaseSound, death;

        [SerializeField] private AudioClip milkSnap, knellSound, hurtLow, hurtHigh, burstSound;
        [SerializeField] private Material remains;

        private int hurtVoice;
        private BigMouthBurst burst;
        private readonly BigMouthAttackChoice choice = new();
        private readonly RaycastHit[] hits = new RaycastHit[24];
        private MaterialPropertyBlock flash;
        private float nextHitFlash;
        private Renderer[] surfaces;
        private float hurtPoseUntil, gaitRate = 1f;
        private CharacterController body;
        private Health target;
        private ProjectilePool shots;
        private BigMouthCue cue;
        private RoomCameraFrame cameraFrame;
        private System.Random random;
        private Bounds arena;
        private Vector3 lockedAim, attackOrigin;
        private float time, limit, biteDistance, nextBreath, flashUntil, nextHurtSound, orbitSide = 1f;
        private int emitted, advancedTurn;
        private bool attackSpent, flashing, disengaged, followingUp, aimTracking, previewAttack;
        private BigMouthAttack? nextAttack;
        private BigMouthPattern pattern;

        public Health Health { get; private set; }
        public State CurrentState { get; private set; }
        public BigMouthAttack CurrentAttack { get; private set; }
        public bool IsFollowUp => followingUp;
        internal bool HardPatterns { get; set; }
        private bool Counterbeat => HardPatterns && Phase >= 2 && CurrentAttack == BigMouthAttack.Outburst;
        private int SlamWaves => Counterbeat ? 3 : slamWaves;
        private float SlamInterval => Counterbeat ? CounterbeatPause : slamInterval;
        public int Phase { get; private set; } = 1;
        public event Action<BigMouth> Defeated;

        internal void SetCameraFeedback(RoomCameraFrame frame) => cameraFrame = frame;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            body.enabled = false;
            Health = GetComponent<Health>();
            Health.Configure(maximumHealth, 0f);
            Health.DamageEnabled = false;
            flash = new MaterialPropertyBlock();
            surfaces = GetComponentsInChildren<Renderer>(true);
            if (phaseWounds != null)
                phaseWounds.SetActive(false);
            var marks = new GameObject("Attack marks");
            marks.transform.SetParent(transform, false);
            cue = marks.AddComponent<BigMouthCue>();
            cue.BindTeeth(enamel);
        }

        private void OnEnable()
        {
            Health.Hit += Hit;
            Health.Died += Die;
        }

        private void OnDisable()
        {
            Health.Hit -= Hit;
            Health.Died -= Die;
            if (cue != null)
                cue.Hide();
            if (flashing)
                EndFlash();
        }

        public void BeginIntro(Transform actor, ProjectilePool projectiles, Bounds bounds, int seed = 0)
        {
            if (CurrentState != State.Dormant || disengaged || actor == null)
                return;
            target = actor.GetComponentInParent<Health>();
            shots = projectiles;
            arena = bounds;
            random = new System.Random(seed);
            Face(new Vector3(.35f, 0f, -1f), 360f);
            Enter(State.Intro, "Intro", rate: 1f);
        }

        public void Activate()
        {
            if (CurrentState != State.Intro || target == null || target.IsDead)
                return;
            body.enabled = true;
            Health.DamageEnabled = true;
            BeginMove(1.28f);
        }

        public void Disengage()
        {
            if (CurrentState is State.Death or State.Defeated)
                return;
            disengaged = true;
            Health.DamageEnabled = false;
            StopAttack();
            Enter(State.Dormant, "Idle");
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;
            if (target != null && CurrentState is not (State.Death or State.Dormant or State.Defeated or State.Intro))
                delta *= target.BossClockScale;
            float before = time;
            time += delta;
            UpdateFlash();
            if (CurrentState == State.Death)
            {
                if (before < BurstAt && time >= BurstAt)
                    Rupture();
                burst?.Draw(time - BurstAt);
                if (time >= limit)
                {
                    CurrentState = State.Defeated;
                    Defeated?.Invoke(this);
                }
                return;
            }
            if (CurrentState == State.Intro)
            {
                if (Crossed(before, 1.80f))
                    Sound(laugh, .9f);
                return;
            }
            if (disengaged || CurrentState is State.Dormant or State.Defeated || target == null)
                return;
            if (target.IsDead)
            {
                Disengage();
                return;
            }

            switch (CurrentState)
            {
                case State.Move:
                    Move(delta);
                    break;
                case State.Telegraph:
                    if (aimTracking)
                        TrackShout(delta);
                    cue.ShowWarning(Mathf.Clamp01(time / limit), !aimTracking, EffectMouth);
                    if (time >= limit)
                        BeginAttack();
                    break;
                case State.Attack:
                    Attack(before);
                    if (time >= limit && CurrentState == State.Attack)
                        BeginRecovery();
                    break;
                case State.Recovery:
                    if (time >= limit)
                        FinishRecovery();
                    else
                        cue.ShowRecovery(transform.position, transform.forward, Mathf.Clamp01(time / limit), nextAttack.HasValue);
                    break;
                case State.PhaseTransition:
                    if (time >= limit)
                        NextMove();
                    break;
            }
        }

        private float Tempo => Phase switch { 2 => .88f, 3 => .79f, _ => 1f };

        private void LateUpdate()
        {
            if (Phase == 3 && Time.deltaTime > 0f && jaw != null &&
                CurrentState is State.Move or State.Recovery or State.Telegraph)
            {
                Vector3 hinge = jaw.InverseTransformDirection(transform.right);
                jaw.localRotation *= Quaternion.AngleAxis(11f, hinge);
            }
        }

        private void Move(float delta)
        {
            Vector3 aim = Aim();
            if (time >= limit)
            {
                if (TryPhaseTransition())
                    return;
                var selected = HardPatterns && Phase >= 2 && ++advancedTurn % 4 == 1
                    ? choice.Remember(BigMouthAttack.Outburst)
                    : choice.Select(random, Phase, DistanceToTarget(), BiteClearance(aim));
                BeginTelegraph(selected);
                return;
            }
            Face(aim, 175f * delta);
            float distance = DistanceToTarget();
            Vector3 lateral = Vector3.Cross(Vector3.up, aim) * orbitSide;
            float pressure = Mathf.Clamp((distance - 4.1f) * .76f, -.96f, 1.25f);
            Vector3 desired = (aim * pressure + lateral * (Phase == 1 ? .40f : .96f)).normalized;
            if (StepSpace(transform.position, desired, .72f, body.radius, body.radius + .05f) < .7f)
            {
                desired = (Flatten(arena.center - transform.position).normalized +
                    lateral * .27f).normalized;
            }
            float step = Phase == 1 ? 1f : .72f + .78f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(time / limit));
            float wantedSpeed = moveSpeed * (1f + .23f * (Phase - 1)) * step;
            Vector3 from = transform.position;
            MoveBody(desired * (wantedSpeed * delta));
            if (animator != null)
            {
                float actual = Flatten(transform.position - from).magnitude;
                float travel = Mathf.Clamp01(actual / Mathf.Max(.001f, wantedSpeed * delta));
                gaitRate = Mathf.Lerp(gaitRate, travel * (1f + .14f * (Phase - 1)), 1f - Mathf.Exp(-delta * 17f));
                if (hurtPoseUntil > 0f && Time.time >= hurtPoseUntil)
                {
                    hurtPoseUntil = 0f;
                    Play("Move", gaitRate);
                }
                else if (hurtPoseUntil <= 0f)
                    animator.speed = gaitRate;
            }

            if (Time.time >= nextBreath)
            {
                nextBreath = Time.time + 5.2f;
                Sound(breath, .29f);
            }
        }

        private void NextMove()
        {
            if (!TryPhaseTransition())
                BeginMove((Phase == 1 ? .78f : .69f) + (float)random.NextDouble() * .24f);
        }

        private void BeginMove(float seconds)
        {
            followingUp = previewAttack = false;
            nextAttack = null;
            orbitSide = random.NextDouble() <= .5d ? -1f : 1f;
            Vector3 lateral = Vector3.Cross(Vector3.up, Aim()) * orbitSide;
            if (StepSpace(transform.position, lateral, 1.3f, body.radius, body.radius + .05f) < 1.3f)
                orbitSide *= -1f;
            hurtPoseUntil = 0f;
            gaitRate = 1f + .14f * (Phase - 1);
            Enter(State.Move, "Move", seconds, rate: gaitRate);
        }

        private void BeginRecovery()
        {
            cue.Hide();
            float recovery = Counterbeat ? Mathf.Max(1.38f, pattern.Recovery) : pattern.Recovery * Tempo;
            bool missedBite = CurrentAttack == BigMouthAttack.Bite && !attackSpent;
            if (missedBite)
                recovery += .28f;
            if (!missedBite && !previewAttack && !followingUp && !PhaseThreshold &&
                BigMouthAttackChoice.TryFollowUp(random, CurrentAttack, Phase, DistanceToTarget(),
                    BiteClearance(Aim()), out BigMouthAttack followUp))
            {
                nextAttack = followUp;
                recovery = Mathf.Max(.51f, recovery * .61f);
            }
            Enter(State.Recovery, "Recovery", recovery, .86f);
        }

        private void FinishRecovery()
        {
            cue.Hide();
            if (TryPhaseTransition())
                return;
            if (nextAttack is BigMouthAttack followUp &&
                BigMouthAttackChoice.FitsFollowUp(followUp, DistanceToTarget(), BiteClearance(Aim())))
            {
                followingUp = true;
                nextAttack = null;
                BeginTelegraph(choice.Remember(followUp));
                return;
            }
            NextMove();
        }

        private bool PhaseThreshold => Health.Current / Health.Max <=
            (Phase == 1 ? .65f : Phase == 2 ? .30f : -1f);

        private bool TryPhaseTransition()
        {
            if (!PhaseThreshold)
                return false;
            Phase++;
            nextAttack = null;
            followingUp = false;
            StopAttack();
            if (phaseWounds != null && Phase == 3)
                phaseWounds.SetActive(true);
            Enter(State.PhaseTransition, "PhaseTransition", 1.28f, 1.15f);
            EmitAttackEffect(EnemyAttackFx.BossPhase, transform.position + Vector3.up * .075f, 1.18f);
            Sound(phaseSound, .92f);
            return true;
        }

        private void BeginTelegraph(BigMouthAttack attack)
        {
            CurrentAttack = attack;
            pattern = attack switch
            {
                BigMouthAttack.Shout => shout,
                BigMouthAttack.Spit => spit,
                BigMouthAttack.Bite => bite,
                BigMouthAttack.Laughter => laughter,
                BigMouthAttack.MilkTeeth => milkTeeth,
                BigMouthAttack.Knell => knell,
                _ => outburst
            };
            lockedAim = Aim();
            Face(lockedAim, 360f);
            attackOrigin = transform.position;
            biteDistance = attack == BigMouthAttack.Bite ? BiteClearance(lockedAim) : 0f;
            aimTracking = attack == BigMouthAttack.Shout;
            switch (attack)
            {
                case BigMouthAttack.MilkTeeth:
                    Warn("TelegraphMilkTeeth", grind, 1.25f, 0f, 0f, null);
                    break;
                case BigMouthAttack.Knell:
                    Warn("TelegraphKnell", inhale, 1.50f, 0f, 0f, null);
                    break;
                case BigMouthAttack.Shout:
                    Warn("TelegraphScream", inhale, 1.15f, ShoutReach, ShoutAngle, null);
                    break;
                case BigMouthAttack.Spit:
                    Warn("TelegraphSpit", grind, .95f, 5.6f, 0f, SpitAngles);
                    break;
                case BigMouthAttack.Bite:
                    Warn("TelegraphBite", grind, .92f, biteDistance + 1.50f, BiteWidth, null);
                    break;
                case BigMouthAttack.Laughter:
                    Warn("TelegraphLaugh", laugh, 1.15f, 6.4f, 0f, LaughAngles);
                    break;
                default:
                    Warn("TelegraphSlam", inhale, 1.25f, Counterbeat ? 10f : 5.5f, 0f,
                        Counterbeat ? CounterbeatAngles : SlamAngles);
                    break;
            }
        }

        private void Warn(string animation, AudioClip sound, float clipTime, float range, float width, float[] angles)
        {
            float warning = Counterbeat ? Mathf.Max(1.30f, pattern.Warning) : pattern.Warning * Tempo;
            if (CurrentAttack == BigMouthAttack.Knell) warning = Mathf.Max(1.42f, warning);
            Enter(State.Telegraph, animation, warning, clipTime);
            Vector3 origin = CurrentAttack is BigMouthAttack.Spit or BigMouthAttack.Laughter
                ? attackOrigin + lockedAim * .88f : attackOrigin;
            int additional = CurrentAttack switch
            {
                BigMouthAttack.Spit when Phase > 1 => 1,
                BigMouthAttack.Laughter when Phase == 3 => 1,
                BigMouthAttack.Outburst => Mathf.Max(0, SlamWaves - 1),
                _ => 0
            };
            cue.Prepare(CurrentAttack, origin, lockedAim, range, width, angles, arena, additional,
                Counterbeat ? CounterbeatStep : 10f);
            if (CurrentAttack is BigMouthAttack.MilkTeeth or BigMouthAttack.Knell)
                cue.SetDentition(target.transform.position, Phase, orbitSide);
            cue.ShowWarning(0f, !aimTracking, EffectMouth);
            Sound(sound, .62f);
        }

        internal static float ShoutTrackingWindow(float warning) =>
            Mathf.Clamp(warning - .74f, 0f, .24f);

        private void TrackShout(float delta)
        {
            lockedAim = Vector3.RotateTowards(lockedAim, Aim(), delta * 2.8f, 0f);
            Face(lockedAim, 180f * delta);
            cue.SetAim(lockedAim);
            aimTracking = time < ShoutTrackingWindow(limit);
            if (!aimTracking)
                for (int i = 0; i <= BigMouthCue.ShoutSegments; i++)
                {
                    Vector3 ray = Quaternion.AngleAxis(cue.ShoutAngle(i), Vector3.up) * lockedAim;
                    cue.LimitShout(i, StepSpace(attackOrigin, ray, ShoutReach, .11f, .76f));
                }
        }

        private void BeginAttack()
        {
            attackSpent = false;
            emitted = 0;
            if (CurrentAttack == BigMouthAttack.Bite)
                cue.Hide();
            var (clip, seconds) = CurrentAttack switch
            {
                BigMouthAttack.MilkTeeth => ("MilkTeeth", 1.50f),
                BigMouthAttack.Knell => ("Knell", 2.25f),
                BigMouthAttack.Shout => ("Scream", .62f),
                BigMouthAttack.Spit => ("ProjectileAttack", .60f),
                BigMouthAttack.Bite => ("Bite", .58f),
                BigMouthAttack.Laughter => ("Laugh", .85f),
                _ => ("Slam", .75f)
            };
            float duration = CurrentAttack == BigMouthAttack.Outburst
                ? Mathf.Max(pattern.Duration, .26f + (SlamWaves - 1) * SlamInterval + .18f)
                : pattern.Duration;
            Enter(State.Attack, clip, duration, seconds);
        }

        private void Attack(float before)
        {
            float t = Mathf.Clamp01(time / limit);
            switch (CurrentAttack)
            {
                case BigMouthAttack.MilkTeeth:
                    SnapTeeth(before / limit, t);
                    break;
                case BigMouthAttack.Knell:
                    if (Crossed(before, .11f))
                    {
                        Sound(knellSound, 1f);
                        cameraFrame?.Shake(.082f);
                        EmitAttackEffect(EnemyAttackFx.BossShout, EffectMouth, 1.14f);
                    }
                    cue.Strike(t);
                    if (cue.InRing(target.transform.position, before / limit, t))
                        TryDamage(attackOrigin, Aim(), 3.4f);
                    break;
                case BigMouthAttack.Shout:
                    if (Crossed(before, .11f))
                    {
                        Sound(shoutSound, 1f);
                        cameraFrame?.Shake(.063f);
                        EmitAttackEffect(EnemyAttackFx.BossShout, EffectMouth, 1.08f);
                    }
                    float front = ShoutReach * Mathf.InverseLerp(.15f, .92f, t);
                    if (front > 0f)
                        cue.ShowShoutFront(front, t);
                    Vector3 offset = Flatten(target.transform.position - attackOrigin);
                    if (front > 0f && offset.magnitude <= front && Vector3.Angle(lockedAim, offset) <= ShoutAngle)
                        TryDamage(attackOrigin, lockedAim, 3.8f);
                    break;
                case BigMouthAttack.Spit:
                    if (Crossed(before, .15f))
                    {
                        Sound(spitSound, .92f);
                        cue.Hide();
                        EmitAttackEffect(EnemyAttackFx.BossSpit, EffectMouth, .83f);
                        Shot(0f, HostileShot.Spit, 4.75f, .23f, .29f);
                        if (Phase == 1)
                            SpitSides();
                        emitted = Phase > 1 ? 1 : 2;
                    }
                    if (Phase > 1 && Crossed(before, .46f))
                    {
                        cue.Hide();
                        emitted = 2;
                        Sound(spitSound, .56f);
                        EmitAttackEffect(EnemyAttackFx.BossSpit, EffectMouth, .58f);
                        SpitSides();
                    }
                    if (emitted == 1)
                        cue.ShowPendingVolley(1, Mathf.InverseLerp(.15f, .46f, t));
                    break;
                case BigMouthAttack.Bite:
                    bool snap = Crossed(before, .38f);
                    if (snap)
                    {
                        Sound(biteSound, .95f);
                        cameraFrame?.Shake(.081f);
                    }
                    float oldProgress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .82f, before / limit));
                    float progress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .82f, t));
                    Vector3 start = transform.position;
                    MoveBody(lockedAim * (biteDistance * (progress - oldProgress)));
                    if (snap)
                        EmitAttackEffect(EnemyAttackFx.BossBite, EffectMouth, BiteWidth);
                    if (t is > .18f and < .89f)
                        cue.ShowBiteSweep(transform.position, lockedAim, Flatten(transform.position - attackOrigin).magnitude, t);
                    else if (t >= .89f)
                        cue.Hide();
                    if (t >= .36f && before <= limit * .9f)
                        BiteContact(start, transform.position);
                    break;
                case BigMouthAttack.Laughter:
                    if (Crossed(before, .10f))
                        Sound(laugh, .97f);
                    if (Crossed(before, .13f))
                    {
                        cue.Hide();
                        EmitAttackEffect(EnemyAttackFx.BossLaugh, EffectMouth, .90f);
                        foreach (float angle in LaughAngles)
                            Shot(angle, HostileShot.Laughter, 4.55f, .21f);
                        emitted = Phase == 3 ? 1 : 2;
                    }
                    if (Phase == 3 && Crossed(before, .53f))
                    {
                        cue.Hide();
                        emitted = 2;
                        EmitAttackEffect(EnemyAttackFx.BossLaugh, EffectMouth, .69f);
                        for (int i = 0; i < LaughAngles.Length - 1; ++i)
                            Shot((LaughAngles[i] + LaughAngles[i + 1]) * .5f, HostileShot.Laughter, 4.2f, .19f);
                    }
                    if (emitted == 1)
                        cue.ShowPendingVolley(1, Mathf.InverseLerp(.13f, .53f, t));
                    break;
                case BigMouthAttack.Outburst:
                    while (emitted < SlamWaves && time >= .22f + emitted * SlamInterval)
                    {
                        if (emitted == 0)
                        {
                            cue.Hide();
                            Sound(slam, 1f);
                        }
                        cameraFrame?.Shake(emitted == 0 ? .127f : .07f);
                        EmitAttackEffect(EnemyAttackFx.BossSlam, attackOrigin + Vector3.up * .075f,
                            emitted == 0 ? 1.42f : 1.03f);
                        if (emitted > 0)
                            Sound(slam, Counterbeat ? .61f : .45f);
                        foreach (float angle in Counterbeat ? CounterbeatAngles : SlamAngles)
                            Shot(angle + emitted * (Counterbeat ? CounterbeatStep : 10f), HostileShot.Shockwave,
                                4.2f + .19f * emitted, .24f);
                        emitted++;
                        if (emitted == SlamWaves)
                            cue.Hide();
                    }
                    if (emitted > 0 && emitted < SlamWaves)
                        cue.ShowPendingVolley(emitted, Mathf.InverseLerp(
                            .22f + (emitted - 1) * SlamInterval, .22f + emitted * SlamInterval, time));
                    break;
            }
        }

        private void SnapTeeth(float previous, float now)
        {
            cue.Strike(now);
            for (int i = 0; i < cue.SocketCount; i++)
            {
                Vector3 center = cue.Center(i);
                float strike = BigMouthCue.SnapAt(i);
                if (previous < strike && now >= strike)
                {
                    Stage02Audio.Active?.PlayEnemyCue(milkSnap, center, i == 0 ? .87f : .52f);
                    cameraFrame?.Shake(i == 0 ? .068f : .036f);
                    EmitAttackEffect(EnemyAttackFx.BossBite, center + Vector3.up * .14f, .85f);
                }
                Vector3 offset = Flatten(target.transform.position - center);
                if (BigMouthCue.InJaw(offset.magnitude, previous, now, i))
                    TryDamage(center, offset.sqrMagnitude > .001f ? offset.normalized : lockedAim, 2.8f);
            }
        }

        private void SpitSides()
        {
            Shot(SpitAngles[0], HostileShot.Spit, 4.1f, .23f, .14f);
            Shot(SpitAngles[2], HostileShot.Spit, 5.4f, .23f, .44f);
        }

        private Vector3 EffectMouth => mouth != null ? mouth.position :
            transform.position + lockedAim * 1.05f + Vector3.up * 1.24f;

        private void EmitAttackEffect(EnemyAttackFx kind, Vector3 position, float size)
            => shots?.Effects?.Play(kind, gameObject, position, lockedAim, size);

        private bool Crossed(float previous, float at)
        {
            float threshold = CurrentState == State.Intro ? at : limit * at;
            return previous < threshold && time >= threshold;
        }

        internal bool ProjectileArt(HostileShot kind, out Mesh model, out Material finish)
        {
            finish = projectileFinish;
            model = kind switch
            {
                HostileShot.Spit => bloodEye,
                HostileShot.Laughter => grin,
                HostileShot.Shockwave => rupture,
                _ => null
            };
            return model && finish;
        }

        private void Shot(float angle, HostileShot style, float speed, float radius, float arc = 0f)
        {
            if (shots == null)
                return;
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * lockedAim;
            Vector3 at = mouth != null ? mouth.position : transform.position + lockedAim * 1.05f;
            if (style == HostileShot.Shockwave)
                at = attackOrigin + direction * .9f;
            shots.SpawnEnemy(at, direction, gameObject, pattern.Damage, speed * (Phase == 1 ? 1f : 1.12f),
                10f, 2.65f, style, radius, arc);
        }

        private void BiteContact(Vector3 before, Vector3 after)
        {
            Vector3 toActor = Flatten(target.transform.position - before);
            float along = Vector3.Dot(toActor, lockedAim);
            float sweep = Flatten(after - before).magnitude;
            if (along < .12f || along > sweep + 1.50f || (toActor - along * lockedAim).magnitude > BiteWidth)
                return;
            TryDamage(before + lockedAim * Mathf.Min(along, sweep), lockedAim, 4.6f);
        }

        private void TryDamage(Vector3 from, Vector3 direction, float knockback)
        {
            if (attackSpent)
                return;
            Vector3 delta = Flatten(target.transform.position - from);
            float distance = delta.magnitude;
            if (distance > .01f && StepSpace(from, delta / distance, distance, .11f, .76f) < distance)
                return;
            attackSpent = true;
            target.ApplyDamage(pattern.Damage, direction * knockback, gameObject);
        }

        private float BiteClearance(Vector3 direction)
            => StepSpace(transform.position, direction, biteTravel, body.radius, body.radius + .05f);

        private float DistanceToTarget() => Flatten(target.transform.position - transform.position).magnitude;

        private Vector3 Aim()
        {
            if (target == null)
                return transform.forward;
            Vector3 offset = Flatten(target.transform.position - transform.position);
            return offset.sqrMagnitude > .0001f ? offset.normalized : transform.forward;
        }

        private void MoveBody(Vector3 displacement)
        {
            Vector3 position = transform.position;
            Vector3 destination = position + displacement;
            float inset = body.radius + .32f;
            destination.x = Mathf.Clamp(destination.x, arena.min.x + inset, arena.max.x - inset);
            destination.z = Mathf.Clamp(destination.z, arena.min.z + inset, arena.max.z - inset);
            if (body.enabled)
                body.Move(destination - position + Vector3.down * (Time.deltaTime * 2f));
        }

        private float StepSpace(Vector3 from, Vector3 direction, float range, float radius, float height = 1f)
        {
            float clearance = range;
            int count = Physics.SphereCastNonAlloc(from + Vector3.up * height, radius, direction,
                hits, range, obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = hits[i].collider;
                if (collider == null || collider.transform.IsChildOf(transform) ||
                    target != null && collider.transform.IsChildOf(target.transform))
                    continue;
                clearance = Mathf.Min(clearance, hits[i].distance);
            }
            return clearance;
        }

        private void Hit(DamageHit _)
        {
            if (CombatVisuals.TryFlash(Time.time, ref nextHitFlash))
            {
                flashUntil = Time.time + .085f;
                flashing = true;
                PaintFlash();
            }

            if (!Health.IsDead && Time.time >= nextHurtSound)
            {
                nextHurtSound = Time.time + .32f;
                Sound((hurtVoice++ % 3) switch { 1 => hurtLow, 2 => hurtHigh, _ => hurt }, .54f);
                if (CurrentState == State.Move && limit - time >= .32f)
                {
                    hurtPoseUntil = Time.time + .23f;
                    Play("Hurt", 1f);
                }
            }
        }

        private void PaintFlash()
        {
            float remaining = Mathf.Clamp01((flashUntil - Time.time) / .085f);
            float strength = .48f * remaining * remaining * AccessibilitySettings.FlashIntensity;
            foreach (Renderer surface in surfaces)
            {
                Material material = surface != null ? surface.sharedMaterial : null;
                if (material == null || !material.HasProperty(BaseColor))
                    continue;
                Color baseline = material.GetColor(BaseColor);
                surface.GetPropertyBlock(flash);
                flash.SetColor(BaseColor, Color.Lerp(baseline, new Color(1f, .77f, .68f, baseline.a), strength));
                surface.SetPropertyBlock(flash);
            }
        }

        private void UpdateFlash()
        {
            if (!flashing)
                return;
            if (Time.time < flashUntil && AccessibilitySettings.FlashIntensity > 0f)
            {
                PaintFlash();
                return;
            }
            EndFlash();
        }

        private void EndFlash()
        {
            flashUntil = Time.time;
            PaintFlash();
            flashing = false;
        }

        private void Die(Health _)
        {
            Health.DamageEnabled = false;
            body.enabled = false;
            StopAttack();
            Enter(State.Death, "Death", DeathTime, DeathTime);
            Stage02Audio.Active?.PlayEnemyCue(death, EffectMouth, .94f, 1f, 1f);
        }

        private void Rupture()
        {
            Vector3 origin = EffectMouth;
            if (animator != null) animator.enabled = false;
            foreach (Renderer surface in surfaces)
                if (surface != null) surface.enabled = false;
            if (remains != null)
                burst = BigMouthBurst.Create(transform, origin, arena, remains);
            Stage02Audio.Active?.PlayEnemyCue(burstSound, origin, 1f, 1f, 1f);
            cameraFrame?.Shake(.15f);
        }

        private void StopAttack()
        {
            shots?.ClearHostile(gameObject);
            cue.Hide();
        }

        private void Enter(State state, string animation, float duration = 0f, float clipTime = 0f, float rate = 1f)
        {
            CurrentState = state;
            time = 0f;
            limit = duration;
            Play(animation, clipTime > 0f && duration > 0f ? clipTime / duration : rate);
        }

        private void Play(string animation, float speed)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return;
            int id = Animator.StringToHash("Base Layer." + animation);
            if (!animator.HasState(0, id))
                return;
            animator.speed = speed;
            animator.CrossFadeInFixedTime(id, animation == "Move" ? .105f : animation == "Death" ? .095f : .055f, 0, 0f);
        }

        private void Face(Vector3 aim, float turn)
            => transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(aim), turn);

        private void Sound(AudioClip clip, float gain)
            => Stage02Audio.Active?.PlayEnemyCue(clip, mouth != null ? mouth.position : transform.position, gain);

        private static Vector3 Flatten(Vector3 value) => new(value.x, 0f, value.z);

#if UNITY_EDITOR
        public bool PreviewAttack(BigMouthAttack attack)
        {
            if (CurrentState is not (State.Move or State.Recovery) || target == null || target.IsDead)
                return false;
            previewAttack = true;
            followingUp = false;
            nextAttack = null;
            BeginTelegraph(attack);
            return true;
        }

        public bool PreviewPhase(int phase)
        {
            if (!Health.DamageEnabled || phase <= Phase || phase > 3)
                return false;
            float fraction = phase == 2 ? .64f : .29f;
            return Health.ApplyDamage(Health.Current - Health.Max * fraction, Vector3.zero);
        }
#endif
    }
}

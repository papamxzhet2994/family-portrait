using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal abstract class Stage04BossRig
    {
        internal float GaitPhase { get; set; } = float.NaN;
        protected float FootPhase(float authoredPhase) => float.IsNaN(GaitPhase) ? authoredPhase : GaitPhase;

        internal virtual void Release() { }
        internal abstract void Pose(float time, int phase, int attack, float action, float stride, float hurt, float death);
    }

    // One lifecycle for the three fights; room completion/checkpoints use the existing encounter contract.
    public sealed partial class Stage04BossEncounter : BossEncounter
    {
        [SerializeField] private int variant;
        [SerializeField] private GameObject uninvitedModel;
        [SerializeField] private GameObject puppetModel;
        [SerializeField] private Material puppetFinish;
        [SerializeField] private SilencedPickup fallbackReward;
        [SerializeField] private GameObject exit;
        private RunPickup reward;
        private Health health, actorHealth;
        private Transform actor, body;
        private PlayerCombat hero;
        private CapsuleCollider hurtbox;
        private Stage04BossRig rig;
        private ProjectilePool shots;
        private RoomCameraFrame cameraFeedback;
        private Bounds arena;
        private struct LocalPose
        {
            public Transform Joint;
            public Vector3 Position, Scale;
            public Quaternion Rotation;
        }
        private LocalPose[] deathFrom;
        private BossFinale finale;
        private float gaitPhase, gaitWeight, visualHurt;
        private bool introducing, running, aborted, cleared, dying;
        private float clock, introEnd, nextAttack, hurtTime, hurtCue, deathAt, resumeMusicAt, slowedUntil;
        private int attack = -1, phase, sequence;
        private uint entropy;

        private static readonly string[] Names = { "THE PUPPET MASTER", "THE OTHER ME", "THE UNINVITED" };
        private static readonly string[] Ids = { "puppet_master", "other_me", "uninvited" };
        private static readonly float[] IntroLengths = { 1.65f, 1.7f, 1.85f };
        private static readonly float[] BaseHealth = { 108f, 100f, 115f };
        internal static readonly string[][] RewardPreferences = {
            new[] { "aftershock", "broken_frequency", "delay", "chorus" },
            new[] { "screaming_mirror", "dead_channel", "second_voice", "feedback" },
            new[] { "sound_collapse", "pressure_point", "resonance", "distortion" } };

        public override string EncounterName => Names[variant];
        public override string EncounterId => Ids[variant];
        public override Health Health => health;
        public override RunPickup Reward => reward != null ? reward : fallbackReward;
        public override bool IntroActive => introducing;
        public override bool Cleared => cleared;
        public override bool NearExit => WithinExit(actor, exit, 1.18f);
        internal override float IntroProgress => Mathf.Clamp01(1f - (introEnd - Time.time) / IntroLengths[variant]);
        internal override float IntroPitch => 34f;
        internal override Bounds IntroFrame => new(body.position + Vector3.up * 1.45f, new Vector3(6.6f, 3.85f, 4.65f));
        internal override int MusicPhase => running && !dying ? phase : 0;
        internal override bool VictorySilence => dying || cleared && Time.time < resumeMusicAt;
        internal override event Action Completed;
        internal int Variant => variant;
        internal int Phase => phase;
        internal int CurrentAttack => attack;

        internal void SetBossReward(RunPickup pickup)
        {
            reward = pickup;
            if (reward != null) reward.gameObject.SetActive(false);
            if (fallbackReward != null) fallbackReward.gameObject.SetActive(false);
        }

        // Test/authoring hook; arena prefabs serialize the same fields.
        internal void Configure(int kind, SilencedPickup prize, GameObject exitAnchor)
        {
            variant = Mathf.Clamp(kind, 0, 2);
            fallbackReward = prize;
            exit = exitAnchor;
        }

        private void Awake()
        {
            if (fallbackReward != null) fallbackReward.gameObject.SetActive(false);
            if (exit != null) exit.SetActive(false);
            PrepareMemoryExit(exit, schoolMemory: true);
            body = new GameObject("Boss / bone root and hurtbox").transform;
            body.SetParent(transform, false);
            health = body.gameObject.AddComponent<Health>();
            health.Configure(BaseHealth[variant], 0f);
            health.DamageEnabled = false;
            health.Hit += Hit;
            health.Died += Die;
            hurtbox = body.gameObject.AddComponent<CapsuleCollider>();
            hurtbox.center = Vector3.up * 1.02f;
            hurtbox.height = variant == 1 ? 2.12f : 2.35f;
            hurtbox.radius = variant == 2 ? .92f : variant == 1 ? .57f : .69f;
            hurtbox.isTrigger = true; // Player motion stays free; existing projectile sweeps include triggers.
            hurtbox.enabled = false;
            if (variant == 0) PuppetFoley.Prepare();
            Stage04BossAudio.Prepare(variant);
            rig = variant switch
            {
                0 => Stage04PuppetArt.Build(body, puppetModel, puppetFinish),
                1 => Stage04OtherMeArt.Build(body),
                _ when uninvitedModel => new UninvitedSkin(Instantiate(uninvitedModel,body,false).transform),
                _ => Stage04UninvitedArt.Build(body)
            };
            rig.Pose(0, 0, -1, 0, 0, 0, 0);
            Transform[] joints = body.GetComponentsInChildren<Transform>(true);
            deathFrom = new LocalPose[joints.Length - 1];
            for (int i = 1; i < joints.Length; i++)
                deathFrom[i - 1].Joint = joints[i];
        }

        internal override void Begin(Transform player, ProjectilePool projectiles, Bounds room, int seed)
        {
            if (actor != null || cleared || aborted)
                return;
            actor = player;
            hero = player.GetComponent<PlayerCombat>();
            seenShot = hero != null ? hero.PrimaryShotSerial : 0u;
            previousActor = player.position;
            actorHealth = player.GetComponent<Health>();
            shots = projectiles;
            arena = room;
            entropy = unchecked((uint)seed) ^ (0xDA9554BFu + (uint)variant * 0x9E3779B9u);
            introducing = true;
            introEnd = Time.time + IntroLengths[variant];
            body.rotation = Quaternion.LookRotation(Direction(body.position, player.position));
            Stage04BossAudio.Play(variant, 0, 0, body.position);
        }

        internal override bool FinishIntro()
        {
            if (!introducing || Time.time < introEnd || aborted)
                return false;
            introducing = false;
            running = true;
            health.DamageEnabled = true;
            hurtbox.enabled = true;
            nextAttack = 1.04f;
            return true;
        }

        internal override void RestoreCheckpoint(Transform player, bool rewardTaken)
        {
            actor = player;
            actorHealth = player.GetComponent<Health>();
            introducing = running = dying = false;
            cleared = true;
            health.RestoreCheckpoint(health.Max, 0, 0);
            health.DamageEnabled = false;
            ClearMechanics();
            body.gameObject.SetActive(false);
            if (Reward != null) Reward.gameObject.SetActive(!rewardTaken);
            if (exit != null) exit.SetActive(true);
        }

        internal override void Abort()
        {
            aborted = true;
            finale?.Release();
            finale = null;
            introducing = running = dying = false;
            health.DamageEnabled = false;
            hurtbox.enabled = false;
            ClearMechanics();
        }

        internal override void SetCameraFeedback(RoomCameraFrame frame) => cameraFeedback = frame;
        internal void ApplyChannelSlow(float duration) => slowedUntil = Mathf.Max(slowedUntil, Time.time + duration);

        private void Hit(DamageHit _)
        {
            hurtTime = Time.time;
            if (health.IsDead)
                return;
            int nextPhase = PhaseFor(health.Current, health.Max);
            if (nextPhase != phase)
            {
                phase = nextPhase;
                Stage04BossAudio.Play(variant, 3, 0, body.position);
                Burst(Flourish.Phase, body.position, body.forward, .89f);
                // Don't reset the attack wheel, stall for a phase cutscene or invalidate a visible tell.
            }
            else if (Time.time >= hurtCue)
            {
                Stage04BossAudio.Play(variant, 4, 0, body.position);
                hurtCue = Time.time + .16f;
            }
        }

        internal static int PhaseFor(float hp, float max)
        {
            // Compare whole percentages so the phase includes exact 30% and 64% health.
            double scaled = (double)hp * 100;
            return scaled <= (double)max * 30 ? 2 : scaled <= (double)max * 64 ? 1 : 0;
        }

        private void Die(Health sender)
        {
            if (!running || aborted || cleared || dying)
                return;
            health.DamageEnabled = false;
            hurtbox.enabled = false;
            dying = true;
            running = false;
            deathAt = Time.time;
            for (int i = 0; i < deathFrom.Length; i++)
            {
                ref LocalPose pose = ref deathFrom[i];
                pose.Position = pose.Joint.localPosition;
                pose.Rotation = pose.Joint.localRotation;
                pose.Scale = pose.Joint.localScale;
            }
            ClearMechanics();
            shots?.Clear(hostileOnly: true);
            Stage04BossAudio.Play(variant, 5, 0, body.position);
            var kind = variant == 0 ? Breakup.Puppet : variant == 1 ? Breakup.Mirror : Breakup.Guest;
            finale = new BossFinale(kind, transform, body, body.position, arena);
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || Time.timeScale<=0f || cleared || aborted)
                return;
            if (dying)
            {
                float elapsed = Time.time - deathAt;
                if (body.gameObject.activeSelf)
                {
                    float death = Mathf.Clamp01(elapsed / (variant==2 ? .98f : variant==0 ? 1.04f : .86f));
                    rig.Pose(clock + death, phase, -1, 0, 0, 0, death);
                    // The lethal hit may arrive in the middle of any attack. Start the fall
                    // at that silhouette without dragging live colliders into the animation.
                    float settle = DeathPoseBlend(death);
                    if (settle < 1f)
                        foreach (LocalPose pose in deathFrom)
                        {
                            Transform joint = pose.Joint;
                            joint.localPosition = Vector3.LerpUnclamped(pose.Position, joint.localPosition, settle);
                            joint.localRotation = Quaternion.SlerpUnclamped(pose.Rotation, joint.localRotation, settle);
                            joint.localScale = Vector3.LerpUnclamped(pose.Scale, joint.localScale, settle);
                        }
                    if (rig is UninvitedSkin skin) finale.FollowGuest(skin.Collar,skin.BackHand);
                }
                if (finale.Draw(elapsed)) cameraFeedback?.Shake(variant == 2 ? .14f : .103f);
                if (elapsed >= (variant==2 ? 2.12f : variant==0 ? 2.54f : 1.83f) && actorHealth != null && !actorHealth.IsDead)
                {
                    dying = false;
                    cleared = true;
                    resumeMusicAt = Time.time + .45f;
                    body.gameObject.SetActive(false);
                    ClearBossArt();
                    if (Reward != null) Reward.gameObject.SetActive(true);
                    if (exit != null) exit.SetActive(true);
                    Completed?.Invoke();
                }
                return;
            }
            if (introducing)
            {
                rig.Pose(IntroProgress * IntroLengths[variant], 0, -2, IntroProgress, .35f * (1f - IntroProgress), 0, 0);
                return;
            }
            if (!running || actorHealth == null || actorHealth.IsDead)
                return;

            float dt = Time.deltaTime * actorHealth.BossClockScale *
                (Time.time < slowedUntil ? .82f : 1f);
            clock += dt;
            Vector3 from = body.position;
            TickFight(dt);
            float travel = Vector3.ProjectOnPlane(body.position - from, Vector3.up).magnitude;
            gaitPhase = Mathf.Repeat(gaitPhase + travel * (variant == 2 ? 3.9f : variant == 1 ? 5.2f : 4.7f), 2f * Mathf.PI);
            float stride = Mathf.Clamp01(travel / Mathf.Max(.001f, 2.7f * dt));
            gaitWeight = Mathf.Lerp(gaitWeight, stride, 1f - Mathf.Exp(-Time.deltaTime * 17f));
            rig.GaitPhase = gaitPhase;
            // Blend just the hurt contribution, not the action clock or locked tells.
            float wantedHurt = Mathf.Clamp01(1f - (Time.time - hurtTime) * 5.5f);
            visualHurt = Mathf.Lerp(visualHurt, wantedHurt, 1f - Mathf.Exp(-Time.deltaTime * 35f));
            rig.Pose(clock, phase, attack, ActionProgress, gaitWeight, visualHurt, 0);
            if (variant==2) DrawGuest();
            else if (variant==0) DrawPuppet();
            DrawBossArt();
        }

        internal static float DeathPoseBlend(float progress)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .29f, progress));

        private void OnDestroy()
        {
            if (health != null) { health.Hit -= Hit; health.Died -= Die; }
            finale?.Release();
            rig?.Release();
            guestArt?.Release();
            warningMesh?.Release();
            impactArt?.Release();
        }
    }
}

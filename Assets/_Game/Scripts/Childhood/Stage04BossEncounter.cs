using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal abstract class Stage04BossRig
    {
        internal abstract void Pose(float time, int phase, int attack, float action, float stride, float hurt, float death);
    }

    // One lifecycle for the three fights; room completion/checkpoints use the existing encounter contract.
    public sealed partial class Stage04BossEncounter : BossEncounter
    {
        [SerializeField] private int variant;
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
        public override bool NearExit => cleared && actor != null && exit != null && exit.activeInHierarchy &&
            RunPickup.Within(actor, exit.transform.position, 1.18f);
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
        internal void Configure(int kind, SilencedPickup prize, GameObject hatch)
        {
            variant = Mathf.Clamp(kind, 0, 2);
            fallbackReward = prize;
            exit = hatch;
        }

        private void Awake()
        {
            if (fallbackReward != null) fallbackReward.gameObject.SetActive(false);
            if (exit != null) exit.SetActive(false);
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
            rig = variant switch { 0 => Stage04PuppetArt.Build(body),
                1 => Stage04OtherMeArt.Build(body), _ => Stage04UninvitedArt.Build(body) };
            rig.Pose(0, 0, -1, 0, 0, 0, 0);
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

        internal static int PhaseFor(float hp, float max) => hp <= max * .30f ? 2 : hp <= max * .64f ? 1 : 0;

        private void Die(Health sender)
        {
            if (!running || aborted || cleared || dying)
                return;
            health.DamageEnabled = false;
            hurtbox.enabled = false;
            dying = true;
            running = false;
            deathAt = Time.time;
            ClearMechanics();
            shots?.Clear(hostileOnly: true);
            Stage04BossAudio.Play(variant, 5, 0, body.position);
            Burst(Flourish.Fall, body.position, body.forward);
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || cleared || aborted)
                return;
            if (dying)
            {
                float death = Mathf.Clamp01((Time.time - deathAt) / .72f);
                rig.Pose(clock + death, phase, -1, 0, 0, 0, death);
                DrawBossArt();
                if (death >= 1f && actorHealth != null && !actorHealth.IsDead)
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
            float stride = TickFight(dt);
            rig.Pose(clock, phase, attack, ActionProgress, stride, Mathf.Clamp01(1f - (Time.time - hurtTime) * 5.5f), 0);
            DrawBossArt();
        }

        private void OnDestroy()
        {
            if (health != null) { health.Hit -= Hit; health.Died -= Die; }
            warningMesh?.Release();
            impactArt?.Release();
        }
    }
}

using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class BigMouthEncounter : BossEncounter
    {
        [SerializeField] private BigMouth boss;
        [SerializeField] private SilencedPickup reward;
        [SerializeField] private GameObject exit;
        [SerializeField, Range(2f, 4f)] private float introDuration = 2.85f;
        [SerializeField, Range(26f, 42f)] private float introPitch = 32f;
        [SerializeField, Min(.5f)] private float exitRadius = 1.15f;

        private Transform actor;
        private Health actorHealth;
        private float fightAt, resumeMusicAt;
        private bool introducing, aborted;

        public const string DisplayName = "БОЛЬШОЙ РОТ";
        public override string EncounterName => DisplayName;
        public override Health Health => boss.Health;
        public BigMouth Boss => boss;
        public override RunPickup Reward => reward;
        public override bool IntroActive => introducing;
        private bool cleared;
        public override bool Cleared => cleared;
        internal override float IntroProgress => Mathf.Clamp01(1f - (fightAt - Time.time) / introDuration);
        internal override float IntroPitch => introPitch;
        internal override Bounds IntroFrame => new(boss.transform.position + Vector3.up * 1.65f,
            new Vector3(6.7f, 3.6f, 4.7f));
        public override bool NearExit => Cleared && actor != null && exit.activeInHierarchy &&
            RunPickup.Within(actor, exit.transform.position, exitRadius);
        internal override int MusicPhase => actor == null || Cleared || boss.Health.IsDead ? 0 : boss.Phase;
        internal override bool VictorySilence => actor != null && boss.Health.IsDead && !aborted &&
            (!Cleared || Time.time < resumeMusicAt);

        internal override event Action Completed;

        private void Awake()
        {
            boss.Defeated += Defeated;
            reward.gameObject.SetActive(false);
            exit.SetActive(false);
            PrepareMemoryExit(exit);
        }

        internal override void RestoreCheckpoint(Transform player, bool rewardTaken)
        {
            actor = player;
            actorHealth = player.GetComponent<Health>();
            introducing = false;
            cleared = true;
            boss.gameObject.SetActive(false);
            reward.gameObject.SetActive(!rewardTaken);
            exit.SetActive(true);
        }

        internal override void Begin(Transform player, ProjectilePool projectiles, Bounds room, int seed)
        {
            if (actor != null)
                return;
            actor = player;
            actorHealth = player.GetComponent<Health>();
            introducing = true;
            fightAt = Time.time + introDuration;
            boss.HardPatterns = HardPatterns;
            boss.BeginIntro(player, projectiles, room, seed);
        }

        internal override bool FinishIntro()
        {
            if (!introducing || Time.time < fightAt || aborted)
                return false;
            introducing = false;
            boss.Activate();
            return true;
        }

        internal override void Abort()
        {
            aborted = true;
            introducing = false;
            if (!Cleared)
                boss.Disengage();
        }

        internal override void SetCameraFeedback(RoomCameraFrame frame) => boss.SetCameraFeedback(frame);

        private void Defeated(BigMouth sender)
        {
            if (Cleared || aborted || actorHealth == null || actorHealth.IsDead)
                return;
            introducing = false;
            cleared = true;
            resumeMusicAt = Time.time + .6f;
            reward.gameObject.SetActive(true);
            exit.SetActive(true);
            Completed?.Invoke();
        }

        private void OnDestroy()
        {
            if (boss != null)
                boss.Defeated -= Defeated;
        }
    }
}

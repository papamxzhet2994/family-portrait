using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class MrCuddlesEncounter : BossEncounter
    {
        [SerializeField] private MrCuddlesBoss boss;
        [SerializeField] private SilencedPickup reward;
        [SerializeField] private GameObject exit;
        [SerializeField, Range(1f, 4f)] private float introDuration = 2.55f;
        [SerializeField, Range(26f, 42f)] private float introPitch = 37f;
        [SerializeField, Min(.5f)] private float exitRadius = 1.15f;

        private Transform actor;
        private Health actorHealth;
        private float fightAt, resumeMusicAt;
        private bool introducing, aborted, cleared;

        public override string EncounterName => "МИСТЕР ОБНИМАШКА";
        public override string EncounterId => "mr_cuddles";
        public override Health Health => boss.Health;
        public override RunPickup Reward => reward;
        public override bool IntroActive => introducing;
        public override bool Cleared => cleared;
        public override bool NearExit => cleared && actor != null && exit.activeInHierarchy &&
            RunPickup.Within(actor, exit.transform.position, exitRadius);
        internal override float IntroProgress => Mathf.Clamp01(1f - (fightAt - Time.time) / introDuration);
        internal override float IntroPitch => introPitch;
        internal override Bounds IntroFrame => new(boss.transform.position + Vector3.up * 1.5f,
            new Vector3(6.7f, 3.3f, 4.7f));
        internal override int MusicPhase => actor == null || cleared || Health.IsDead ? 0 : boss.Phase;
        internal override bool VictorySilence => actor != null && Health.IsDead && !aborted &&
            (!cleared || Time.time < resumeMusicAt);
        internal override event Action Completed;

        private void Awake()
        {
            boss.Defeated += Defeat;
            reward.gameObject.SetActive(false);
            exit.SetActive(false);
            PrepareMemoryExit(exit);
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
            boss.Begin(player, projectiles, room, seed);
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
            if (!cleared)
                boss.Abort();
        }

        internal override void RestoreCheckpoint(Transform player, bool rewardTaken)
        {
            actor = player;
            actorHealth = player != null ? player.GetComponent<Health>() : null;
            introducing = false;
            aborted = false;
            cleared = true;
            resumeMusicAt = 0f;
            boss.gameObject.SetActive(false);
            reward.gameObject.SetActive(!rewardTaken);
            exit.SetActive(true);
        }

        internal override void SetCameraFeedback(RoomCameraFrame frame) => boss.CameraFeedback = frame;

        private void Defeat()
        {
            if (cleared || aborted || actorHealth == null || actorHealth.IsDead)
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
                boss.Defeated -= Defeat;
        }
    }
}

using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class BigMouthEncounter : MonoBehaviour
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
        public Health Health => boss.Health;
        public BigMouth Boss => boss;
        public SilencedPickup Reward => reward;
        public bool IntroActive => introducing;
        public bool Cleared { get; private set; }
        internal float IntroProgress => Mathf.Clamp01(1f - (fightAt - Time.time) / introDuration);
        internal float IntroPitch => introPitch;
        internal Bounds IntroFrame => new(boss.transform.position + Vector3.up * 1.65f,
            new Vector3(6.7f, 3.6f, 4.7f));
        public bool NearExit => Cleared && actor != null && exit.activeInHierarchy &&
            RunPickup.Within(actor, exit.transform.position, exitRadius);
        internal int MusicPhase => actor == null || Cleared || boss.Health.IsDead ? 0 : boss.Phase;
        internal bool VictorySilence => actor != null && boss.Health.IsDead && !aborted &&
            (!Cleared || Time.time < resumeMusicAt);

        internal event Action Completed;

        private void Awake()
        {
            boss.Defeated += Defeated;
            reward.gameObject.SetActive(false);
            exit.SetActive(false);
        }

        internal void Begin(Transform player, ProjectilePool projectiles, Bounds room, int seed)
        {
            if (actor != null)
                return;
            actor = player;
            actorHealth = player.GetComponent<Health>();
            introducing = true;
            fightAt = Time.time + introDuration;
            boss.BeginIntro(player, projectiles, room, seed);
        }

        internal bool FinishIntro()
        {
            if (!introducing || Time.time < fightAt || aborted)
                return false;
            introducing = false;
            boss.Activate();
            return true;
        }

        internal void Abort()
        {
            aborted = true;
            introducing = false;
            if (!Cleared)
                boss.Disengage();
        }

        private void Defeated(BigMouth sender)
        {
            if (Cleared || aborted || actorHealth == null || actorHealth.IsDead)
                return;
            introducing = false;
            Cleared = true;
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

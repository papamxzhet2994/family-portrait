using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    // One room contract for boss fights: door completion, room framing, rewards, and the shared score.
    public abstract class BossEncounter : MonoBehaviour
    {
        [SerializeField] private AudioClip alternateTheme;
        public abstract string EncounterName { get; }
        public virtual string EncounterId => "big_mouth";
        internal AudioClip AlternateTheme => alternateTheme;
        internal bool HardPatterns { get; private set; }
        internal MemoryExitPresentation MemoryExit { get; private set; }

        protected void PrepareMemoryExit(GameObject marker, bool schoolMemory = false)
        {
            MemoryExit = MemoryExitPresentation.Install(marker, schoolMemory);
            if (MemoryExit != null) MemoryExit.Encounter = this;
        }

        protected bool WithinExit(Transform actor, GameObject marker, float radius) =>
            Cleared && actor != null && marker != null && marker.activeInHierarchy &&
            (RunPickup.Within(actor, marker.transform.position, radius) ||
             MemoryExit != null && MemoryExit.BesideProjector(actor));

        internal void SetHardPatterns(bool hard) => HardPatterns = hard;
        protected float TacticalRecovery { get; private set; } = 1f;
        private bool tacticalApplied;
        internal void SetTacticalBalance(FamilyPortrait.Difficulty.DifficultyDefinition rules)
        {
            if (rules == null || Cleared || Health == null || Health.IsDead || tacticalApplied) return;
            tacticalApplied = true;
            TacticalRecovery = rules.TacticalBossRecovery;
            // Reduced base DPS should mean more decisions, not a long health sponge.
            Health.SetMaximum(Mathf.Round(Health.Max * rules.TacticalBossHealth));
        }
        internal abstract void RestoreCheckpoint(Transform player, bool rewardTaken);
        public abstract Health Health { get; }
        public abstract RunPickup Reward { get; }
        public abstract bool IntroActive { get; }
        public abstract bool Cleared { get; }
        public abstract bool NearExit { get; }

        internal abstract float IntroProgress { get; }
        internal abstract float IntroPitch { get; }
        internal abstract Bounds IntroFrame { get; }
        internal abstract int MusicPhase { get; }
        internal abstract bool VictorySilence { get; }
        internal abstract event Action Completed;
        internal abstract void Begin(Transform player, ProjectilePool projectiles, Bounds room, int seed);
        internal abstract bool FinishIntro();
        internal abstract void Abort();
        internal abstract void SetCameraFeedback(RoomCameraFrame frame);
    }
}

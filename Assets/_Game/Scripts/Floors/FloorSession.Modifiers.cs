using FamilyPortrait.Saving;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private const int ModifierStateVersion = 1;
        public FloorModifier ActiveModifiers { get; private set; }
        internal FloorModifier InitialModifiers { get; private set; }
        public bool HasModifier(FloorModifier modifier) => (ActiveModifiers & modifier) != 0;

        private void PrepareModifiers(int seed, RunSnapshot handoff)
        {
            if (replayRecipe != null)
            {
                var recorded = (FloorModifier)replayRecipe.initialModifiers;
                InitialModifiers = ActiveModifiers = FloorModifierRules.IsValid(recorded)
                    ? recorded : FloorModifier.None;
                return;
            }
            // Old checkpoints were made without any modifiers, including generation effects.
            InitialModifiers = pendingCheckpoint == null
                ? (challenge?.ModifiersForSeed(seed) ?? FloorModifierRules.ForSeed(seed, difficulty.CurseChance)) :
                pendingCheckpoint.modifierStateVersion == ModifierStateVersion ?
                    (FloorModifier)pendingCheckpoint.initialModifierFlags : FloorModifier.None;
#if UNITY_EDITOR
            if (IsChildhoodStart && pendingCheckpoint == null && challenge == null)
            {
                int preview = UnityEditor.SessionState.GetInt(FloorModifierRules.PreviewOverrideKey, -1);
                UnityEditor.SessionState.EraseInt(FloorModifierRules.PreviewOverrideKey);
                if (preview >= 0 && FloorModifierRules.IsValid((FloorModifier)preview))
                    InitialModifiers = (FloorModifier)preview;
            }
#endif
            ActiveModifiers = pendingCheckpoint == null ? InitialModifiers :
                pendingCheckpoint.modifierStateVersion == ModifierStateVersion ?
                    (FloorModifier)pendingCheckpoint.activeModifierFlags : FloorModifier.None;
            if (handoff != null)
            {
                // World modifiers are run state; new geometry is deterministic even when a curse was lifted.
                InitialModifiers = handoff.modifierStateVersion == ModifierStateVersion
                    ? (FloorModifier)handoff.initialModifierFlags : FloorModifier.None;
                ActiveModifiers = handoff.modifierStateVersion == ModifierStateVersion
                    ? (FloorModifier)handoff.activeModifierFlags : FloorModifier.None;
            }
            if (!FloorModifierRules.IsValidCheckpoint(InitialModifiers, ActiveModifiers))
                InitialModifiers = ActiveModifiers = FloorModifier.None;
        }

        private bool MatchesModifierCheckpoint(RunSnapshot snapshot) =>
            snapshot.modifierStateVersion == 0
                ? InitialModifiers == FloorModifier.None && ActiveModifiers == FloorModifier.None
                : snapshot.modifierStateVersion == ModifierStateVersion &&
                  InitialModifiers == (FloorModifier)snapshot.initialModifierFlags &&
                  ActiveModifiers == (FloorModifier)snapshot.activeModifierFlags;

        private FloorModifierDefinition MirrorCurse() => Current?.Kind == RoomKind.Curse
            ? FloorModifierRules.Find(FloorModifierRules.FromMirror(Layout.Seed, Current.ContentSeed, ActiveModifiers))
            : null;

        internal bool TakeMirrorCurse(out FloorModifierDefinition curse)
        {
            curse = MirrorCurse();
            if (curse == null)
                return false;
            SetModifiers(ActiveModifiers | curse.Id);
            return true;
        }

        internal bool RemoveCurse(out FloorModifierDefinition removed)
        {
            FloorModifier flag = FloorModifierRules.ActiveCurse(ActiveModifiers);
            if (challenge != null && (challenge.ForcedModifiers & flag) != 0)
            {
                removed = null;
                return false;
            }
            removed = FloorModifierRules.Find(flag);
            if (removed == null)
                return false;
            SetModifiers(ActiveModifiers & ~flag);
            return true;
        }

        private void SetModifiers(FloorModifier next)
        {
            if (ActiveModifiers == next || !FloorModifierRules.IsValidCheckpoint(InitialModifiers, next))
                return;
            ActiveModifiers = next;
            RefreshModifierCombat();
            run.MarkCheckpointDirty();
            Changed?.Invoke();
        }
    }
}

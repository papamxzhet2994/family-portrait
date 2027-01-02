using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace FamilyPortrait.Saving
{
    // Do not reorder or reuse persisted enum values. Make schema changes explicit.
    public enum SavedRoomStatus { Unvisited = 0, Visited = 1, Cleared = 2 }
    public enum SavedBossStatus { NotEncountered = 0, Defeated = 1 }
    public enum SavedPsyche { Legacy = 0, Eligible = 1, Consolation = 2, Breakdown = 3 }
    public enum RunDifficulty { Normal = 0, Hard = 1 }

    [Flags]
    public enum RoomActionFlags
    {
        None = 0,
        RewardSpawned = 1,
        RewardTaken = 2,
        CostPaid = 4,
        ChallengeWon = 8,
        MemoryCollected = 16,
        EntranceOpened = 32,
        SwitchOn = 64,
        Consumed = 128
    }

    [Serializable]
    public sealed class RunSnapshot
    {
        public const int CurrentSchema = 1;
        public const string ChildhoodFirstFloor = "childhood-i";
        public const string ChildhoodSecondFloor = "childhood-ii";
        public const string SchoolFirstFloor = "school-i";
        public int schemaVersion = CurrentSchema;
        public string floorId;
        public string challengeId;
        public int challengeRevision;
        public float challengeBossDefeatedAt;
        public int seed; // Current floor's generation seed.
        public int campaignSeed; // Root seed on later floors; old floor-I saves have no separate seed.
        public bool advanceToSecondFloor; // Durable exit accepted, but floor II has not committed yet.
        public bool advanceToThirdFloor; // Durable exit accepted, but SCHOOL I has not committed yet.
        public int handoffCombatClears; // Source-floor clears to add once to cumulative item bonuses.
        public RunDifficulty difficulty;
        public int difficultyRevision;
        public bool hardRewardUnlock;
        public int roomFormatVersion;
        public int encounterVersion; // 0: legacy, 1: weighted, 2: minor enemies, 3: packs, 4: second wave, 5: refreshed first-floor roster, 6: first-floor balance, 7: second-floor small opponents, 8: tactical campaign.
        public int itemRecipeVersion; // Independent item-generation recipe; legacy saves keep the old catalogue rolls.
        public string[] itemHistory = Array.Empty<string>(); // Offers reserved on prior floors, including swapped/traded items.
        public ItemDrawSnapshot[] itemDraws = Array.Empty<ItemDrawSnapshot>();
        public int hazardVersion; // 0: legacy encounters; 1: CHILDHOOD II environmental encounters.
        public int routeVersion;
        public SavedPsyche psyche;
        public int specialRoomVersion; // 0: existing rooms; 1: CHILDHOOD II special spaces.
        public int modifierStateVersion;
        public int initialModifierFlags;
        public int activeModifierFlags;
        public string layoutSignature;
        public string currentRoomId;
        public string checkpointAnchorId; // Optional stable spawn marker within the current room.
        public RoomSnapshot[] rooms = Array.Empty<RoomSnapshot>();
        public PlayerSnapshot player;
        public BossSnapshot boss;
        public RunReport history;
        public float elapsedSeconds;
        public bool tookDamage;

        public bool IsSecondFloor => string.Equals(floorId, ChildhoodSecondFloor, StringComparison.Ordinal);
        public bool IsThirdFloor => string.Equals(floorId, SchoolFirstFloor, StringComparison.Ordinal);
        public int FloorIndex => IsThirdFloor ? 2 : IsSecondFloor ? 1 : 0;
        public bool HasFloorHandoff => advanceToSecondFloor || advanceToThirdFloor;
        public int PendingFloorIndex => HasFloorHandoff ? FloorIndex + 1 : FloorIndex;
        public int RootSeed => FloorIndex == 0 ? seed : campaignSeed;
    }

    [Serializable]
    public sealed class ItemDrawSnapshot
    {
        public string key;
        public string itemId;
    }

    [Serializable]
    public sealed class RoomSnapshot
    {
        public string roomId;
        public SavedRoomStatus status;
        public RoomActionFlags flags;
        public RoomActionSnapshot[] actions = Array.Empty<RoomActionSnapshot>();
        public RoomRewardSnapshot[] rewards = Array.Empty<RoomRewardSnapshot>();
        public RoomHazardSnapshot[] hazards = Array.Empty<RoomHazardSnapshot>();
        public string[] grantedRewardIds = Array.Empty<string>();
        public string[] destroyedBreakableIds = Array.Empty<string>();
        public int activeOfferState; // 0: untouched, 1: taken, 2: free swapped item.
        public string offeredActiveItemId; // Original offer, including after a swap. Absent in older saves.
        public int offeredActiveCharges;
        public int offeredActivePrice;
        public string droppedActiveItemId;
        public int droppedActiveCharges;
    }

    [Serializable]
    public sealed class RoomHazardSnapshot
    {
        public string hazardId;
        public bool spent;
        public float remainingHealth;
    }

    [Serializable]
    public sealed class RoomRewardSnapshot
    {
        public string slotId;
        public string itemId;
        public bool visible;
        public bool taken;
    }

    [Serializable]
    public sealed class RoomActionSnapshot
    {
        public string actionId;
        public RoomActionFlags flags;
    }

    [Serializable]
    public sealed class PlayerSnapshot
    {
        public const int CoinLimit = 12;
        public int coins;
        public string activeItemId;
        public int activeCharges;
        public float health;
        public float maxHealth;
        public int balanceRevision; // 0 legacy stats, 1 tactical campaign stats (including later floor handoffs).
        public string[] itemIds = Array.Empty<string>();
        public string[] spentGiftIds = Array.Empty<string>();
        public SavedStatExchange[] statExchanges = Array.Empty<SavedStatExchange>();
    }

    [Serializable]
    public sealed class SavedStatExchange
    {
        public string exchangeId;
        public SavedStatDelta[] deltas = Array.Empty<SavedStatDelta>();
    }

    [Serializable]
    public sealed class SavedStatDelta
    {
        public string statId;
        public float flatDelta;
        public float ratioDelta;
    }

    [Serializable]
    public sealed class BossSnapshot
    {
        // Null only before choosing a variant; a defeated boss must have a stable ID.
        public string bossId;
        public string templateId;
        public string[] eligibleTemplateIds = Array.Empty<string>();
        public SavedBossStatus status;
        public bool rewardClaimed;
    }

    [Serializable]
    public sealed class LayoutRoomIdentity
    {
        public string roomId;
        public string templateId;
        public int cellX;
        public int cellY;
        public int roomKind;
        public int exits;
        public int contentSeed;
    }

    public static class LayoutSignature
    {
        public static string Compute(string floorId, IEnumerable<LayoutRoomIdentity> rooms)
        {
            if (!SnapshotValidation.IsId(floorId))
                throw new ArgumentException("Expected a stable floor identifier.", nameof(floorId));
            if (rooms == null) throw new ArgumentNullException(nameof(rooms));
            LayoutRoomIdentity[] sorted = rooms.ToArray();
            if (sorted.Length == 0 || sorted.Length > SnapshotValidation.MaxRooms ||
                sorted.Any(room => room == null || !SnapshotValidation.IsId(room.roomId) ||
                    !SnapshotValidation.IsId(room.templateId)))
                throw new ArgumentException("Expected a valid room layout.", nameof(rooms));
            Array.Sort(sorted, (a, b) => StringComparer.Ordinal.Compare(a.roomId, b.roomId));

            using (var buffer = new MemoryStream())
            using (var data = new BinaryWriter(buffer, new UTF8Encoding(false, true), true))
            using (var sha = SHA256.Create())
            {
                data.Write("FamilyPortrait/layout/1");
                data.Write(floorId);
                data.Write(sorted.Length);
                var cells = new HashSet<(int x, int y)>();
                for (int i = 0; i < sorted.Length; i++)
                {
                    LayoutRoomIdentity room = sorted[i];
                    if ((i > 0 && StringComparer.Ordinal.Equals(sorted[i - 1].roomId, room.roomId)) ||
                        !cells.Add((room.cellX, room.cellY)))
                        throw new ArgumentException("Duplicate room identity or cell.", nameof(rooms));
                    data.Write(room.roomId);
                    data.Write(room.templateId);
                    data.Write(room.cellX);
                    data.Write(room.cellY);
                    data.Write(room.roomKind);
                    data.Write(room.exits);
                    data.Write(room.contentSeed);
                }
                data.Flush();
                return BitConverter.ToString(sha.ComputeHash(buffer.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
    }

    internal static class SnapshotValidation
    {
        internal const int MaxRooms = 128;
        private const int MaxEntries = 512;
        private const RoomActionFlags AllActions = RoomActionFlags.RewardSpawned | RoomActionFlags.RewardTaken |
            RoomActionFlags.CostPaid | RoomActionFlags.ChallengeWon | RoomActionFlags.MemoryCollected |
            RoomActionFlags.EntranceOpened | RoomActionFlags.SwitchOn | RoomActionFlags.Consumed;

        internal static bool IsId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id.Length <= 128 && !id.Any(char.IsControl) &&
            !id.Any(char.IsSurrogate);

        internal static bool IsSignature(string signature) => signature != null && signature.Length == 64 &&
            signature.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'));

        internal static bool IsChallengeId(string id) =>
            !string.IsNullOrEmpty(id) && id.Length <= 48 && id.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-');

        internal static bool ValidDifficulty(RunDifficulty mode, int revision) =>
            mode == RunDifficulty.Normal && revision == 0 || mode == RunDifficulty.Hard && revision == 1;

        private static bool ValidItemRecipe(RunSnapshot run)
        {
            if (run.itemRecipeVersion == 0) return (run.itemHistory?.Length ?? 0) == 0 && (run.itemDraws?.Length ?? 0) == 0;
            if (run.itemHistory == null || run.itemDraws == null || run.itemHistory.Length > 64 || run.itemDraws.Length > 128)
                return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in run.itemHistory)
                if (string.IsNullOrEmpty(id) || id.Length > 48 || !ids.Add(id)) return false;
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var draw in run.itemDraws)
                if (draw == null || string.IsNullOrEmpty(draw.key) || draw.key.Length > 48 || !keys.Add(draw.key) ||
                    string.IsNullOrEmpty(draw.itemId) || draw.itemId.Length > 48 || !ids.Add(draw.itemId)) return false;
            return true;
        }

        internal static bool IsValid(RunSnapshot run)
        {
            if (run == null || run.schemaVersion != RunSnapshot.CurrentSchema ||
                !ValidDifficulty(run.difficulty, run.difficultyRevision) ||
                run.hardRewardUnlock && run.difficulty != RunDifficulty.Hard ||
                run.routeVersion < 0 || run.routeVersion > 1 ||
                run.itemRecipeVersion is < 0 or > 1 || !ValidItemRecipe(run) ||
                (uint)run.psyche > (uint)SavedPsyche.Breakdown ||
                run.psyche != SavedPsyche.Legacy && (run.floorId != RunSnapshot.ChildhoodFirstFloor && !run.IsSecondFloor ||
                    !string.IsNullOrEmpty(run.challengeId) ||
                    run.routeVersion == 0 || run.roomFormatVersion == 0 || run.IsSecondFloor && run.specialRoomVersion == 0) ||
                run.specialRoomVersion is < 0 or > 1 || run.specialRoomVersion != 0 && !run.IsSecondFloor ||
                run.encounterVersion is < 0 or > 8 || run.encounterVersion != 0 && run.IsThirdFloor ||
                run.encounterVersion == 7 && !run.IsSecondFloor ||
                run.encounterVersion is > 1 and < 7 && run.IsSecondFloor ||
                run.hazardVersion is < 0 or > 1 || run.hazardVersion != 0 && !run.IsSecondFloor ||
                run.roomFormatVersion < 0 || run.roomFormatVersion > 3 || run.roomFormatVersion == 2 && !run.IsThirdFloor ||
                run.roomFormatVersion == 3 && !string.IsNullOrEmpty(run.challengeId) || !ValidModifierEnvelope(run) || !IsId(run.floorId) ||
                !IsId(run.currentRoomId) || (!string.IsNullOrEmpty(run.checkpointAnchorId) && !IsId(run.checkpointAnchorId)) ||
                !IsSignature(run.layoutSignature) || !IsFinite(run.elapsedSeconds) ||
                run.elapsedSeconds < 0 || !ValidatePlayer(run.player) || !ValidateBoss(run.boss) ||
                !run.IsThirdFloor && (run.encounterVersion == 8) != (run.player.balanceRevision == 1) ||
                !Unique(run.rooms, room => room?.roomId, MaxRooms) || run.rooms.Length == 0)
                return false;

            if (string.IsNullOrEmpty(run.challengeId) ? run.challengeBossDefeatedAt != 0f || run.challengeRevision != 0 :
                    !IsChallengeId(run.challengeId) || run.challengeRevision < 1 || !IsFinite(run.challengeBossDefeatedAt) ||
                    run.challengeBossDefeatedAt < 0f || run.challengeBossDefeatedAt > run.elapsedSeconds ||
                    run.challengeBossDefeatedAt > 0f && run.boss.status != SavedBossStatus.Defeated)
                return false;

            if (!string.IsNullOrEmpty(run.challengeId) && run.difficulty != RunDifficulty.Normal)
                return false;

            if (!ValidCampaignEnvelope(run))
                return false;

            if (run.challengeId == DailyRunRules.ChallengeId &&
                (run.history?.dailyRecipe == null || run.history.dailyRecipe.revision != run.challengeRevision))
                return false;
            if (run.history != null && (!run.history.IsValidCheckpoint() || run.history.seed != run.RootSeed ||
                run.history.difficulty != run.difficulty || run.history.difficultyRevision != run.difficultyRevision ||
                run.history.hardRewardUnlock != run.hardRewardUnlock ||
                !StringComparer.Ordinal.Equals(run.history.challengeId ?? "", run.challengeId ?? "") ||
                run.history.seconds > run.elapsedSeconds + .01f))
                return false;

            bool hasCurrent = false;
            var activeLocations = new HashSet<string>(StringComparer.Ordinal);
            var originalActiveOffers = new HashSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(run.player.activeItemId))
                activeLocations.Add(run.player.activeItemId);
            foreach (RoomSnapshot room in run.rooms)
            {
                if (room.status < SavedRoomStatus.Unvisited || room.status > SavedRoomStatus.Cleared ||
                    room.activeOfferState < 0 || room.activeOfferState > 2 ||
                    room.activeOfferState != 0 && room.status == SavedRoomStatus.Unvisited ||
                    !ValidateActiveOfferTerms(room, originalActiveOffers) ||
                    room.activeOfferState == 2 && (!IsId(room.droppedActiveItemId) ||
                        room.droppedActiveCharges < 0 || room.droppedActiveCharges > 16 ||
                        !activeLocations.Add(room.droppedActiveItemId)) ||
                    room.activeOfferState != 2 &&
                        (!string.IsNullOrEmpty(room.droppedActiveItemId) || room.droppedActiveCharges != 0) ||
                    !ValidFlags(room.flags) || !Unique(room.actions, action => action?.actionId) ||
                    room.actions.Any(action => !ValidFlags(action.flags)) ||
                    !Unique(room.rewards, reward => reward?.slotId, 16) ||
                    room.rewards.Any(reward => !IsId(reward.itemId) || reward.taken && reward.visible) ||
                    !Unique(room.grantedRewardIds, id => id) || !Unique(room.destroyedBreakableIds, id => id) ||
                    !ValidateHazards(room, run.hazardVersion))
                    return false;
                if (StringComparer.Ordinal.Equals(run.currentRoomId, room.roomId))
                    hasCurrent = room.status != SavedRoomStatus.Unvisited;
            }
            return hasCurrent;
        }

        private static bool ValidateActiveOfferTerms(RoomSnapshot room, HashSet<string> originalOffers)
        {
            if (string.IsNullOrEmpty(room.offeredActiveItemId))
                return room.offeredActiveCharges == 0 && room.offeredActivePrice == 0;
            return room.status != SavedRoomStatus.Unvisited && IsId(room.offeredActiveItemId) &&
                room.offeredActiveCharges is >= 1 and <= 16 && room.offeredActivePrice is >= 0 and <= 14 &&
                originalOffers.Add(room.offeredActiveItemId);
        }

        private static bool ValidateHazards(RoomSnapshot room, int version)
        {
            // Previous JSON files did not contain the field and default to version zero.
            if (version == 0)
                return room.hazards == null || room.hazards.Length == 0;
            if (!Unique(room.hazards, hazard => hazard?.hazardId, 8))
                return false;
            return room.hazards.Length == 0 || room.status == SavedRoomStatus.Cleared &&
                !room.hazards.Any(hazard => !IsFinite(hazard.remainingHealth) ||
                    hazard.remainingHealth < 0f || hazard.remainingHealth > 32f ||
                    hazard.spent && hazard.remainingHealth != 0f);
        }

        private static bool ValidCampaignEnvelope(RunSnapshot run)
        {
            if (run.advanceToSecondFloor && run.advanceToThirdFloor ||
                run.handoffCombatClears < 0 || !run.HasFloorHandoff && run.handoffCombatClears != 0)
                return false;

            if (run.FloorIndex > 0)
            {
                if (!string.IsNullOrEmpty(run.challengeId) || run.history?.floorIndex != run.FloorIndex)
                    return false;
            }
            else if ((run.campaignSeed != 0 && run.campaignSeed != run.seed) ||
                (run.history != null && run.history.floorIndex != 0))
                return false;

            if (!run.HasFloorHandoff)
                return true;

            // Both exits open on defeat, independently of boss reward pickup. Account for
            // this floor's combat clears only: the journal already holds earlier totals.
            bool correctSource = run.advanceToSecondFloor ?
                string.Equals(run.floorId, RunSnapshot.ChildhoodFirstFloor, StringComparison.Ordinal) : run.IsSecondFloor;
            return correctSource && string.IsNullOrEmpty(run.challengeId) &&
                run.boss.status == SavedBossStatus.Defeated && run.history?.bossDefeated == true &&
                run.handoffCombatClears <= run.history.cleared - run.history.priorFloorCleared;
        }

        private static bool ValidModifierEnvelope(RunSnapshot run)
        {
            // Game-layer compatibility and individual flag meanings are validated during
            // layout restore; this storage assembly intentionally knows only the envelope.
            if (run.modifierStateVersion == 0)
                return run.initialModifierFlags == 0 && run.activeModifierFlags == 0;
            return run.modifierStateVersion == 1 && run.initialModifierFlags >= 0 &&
                run.activeModifierFlags >= 0;
        }

        private static bool ValidatePlayer(PlayerSnapshot player)
        {
            // Item IDs deliberately allow duplicates: separate copies may stack.
            if (player == null || player.balanceRevision is < 0 or > 1 || !IsFinite(player.health) || !IsFinite(player.maxHealth) ||
                player.health <= 0 || player.maxHealth < player.health || player.coins < 0 || player.coins > PlayerSnapshot.CoinLimit ||
                player.activeCharges < 0 || player.activeCharges > 16 ||
                (string.IsNullOrEmpty(player.activeItemId) ? player.activeCharges != 0 : !IsId(player.activeItemId)) ||
                player.itemIds == null || player.itemIds.Length > MaxEntries || !player.itemIds.All(IsId) ||
                !Unique(player.spentGiftIds, id => id) || !Unique(player.statExchanges, exchange => exchange?.exchangeId))
                return false;

            foreach (SavedStatExchange exchange in player.statExchanges)
            {
                if (!Unique(exchange.deltas, delta => delta?.statId, 32) || exchange.deltas.Length == 0 ||
                    exchange.deltas.Any(delta => !IsFinite(delta.flatDelta) || !IsFinite(delta.ratioDelta)))
                    return false;
            }
            return true;
        }

        private static bool ValidateBoss(BossSnapshot boss) => boss != null &&
            (string.IsNullOrEmpty(boss.templateId) || IsId(boss.templateId)) &&
            Unique(boss.eligibleTemplateIds, id => id, 32) &&
            (boss.eligibleTemplateIds.Length == 0 || boss.eligibleTemplateIds.Contains(boss.templateId, StringComparer.Ordinal)) &&
            (boss.status == SavedBossStatus.NotEncountered && !boss.rewardClaimed &&
                (string.IsNullOrEmpty(boss.bossId) || IsId(boss.bossId)) ||
             boss.status == SavedBossStatus.Defeated && IsId(boss.bossId));

        private static bool ValidFlags(RoomActionFlags flags) => (flags & ~AllActions) == 0;

        private static bool IsFinite(float number) => !float.IsNaN(number) && !float.IsInfinity(number);

        private static bool Unique<T>(T[] values, Func<T, string> key, int limit = MaxEntries)
        {
            if (values == null || values.Length > limit)
                return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (T value in values)
            {
                string id = key(value);
                if (!IsId(id) || !ids.Add(id))
                    return false;
            }
            return true;
        }
    }
}

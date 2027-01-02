using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private string CheckpointFloorId => IsThirdFloor ? ChildhoodCampaign.ThirdFloorId :
            IsSecondFloor ? ChildhoodCampaign.SecondFloorId : ChildhoodCampaign.FirstFloorId;
        private const string RewardPrimary = "primary", RewardBonus = "bonus", RewardBoss = "boss";
        private const string MirrorAction = "mirror", QuietAction = "quiet-prop", TelevisionActionPrefix = "tv.";
        private const string TelephoneAction = "telephone", WardrobeAction = "wardrobe-stash";
        private const string ToyChestAction = "toy-chest", AlbumAction = "old-photo-album";
        private const string CassetteAction = "cassette-memory";
        private const string ClearResourceAction = "clear-resource";
        private const string ParanoiaAction = "paranoia-seen";
        private RunSnapshot pendingCheckpoint;
        private string checkpointSignature;
        private string bossTemplateForCheckpoint;

        internal void PrepareCheckpoint(RunSnapshot saved) => pendingCheckpoint = saved;

        private string[] checkpointBossPool = Array.Empty<string>();

        private FloorLayout GenerateCheckedLayout(FloorConfiguration source, int seed, string previousBossTemplate = null)
        {
            string[] oldPool = pendingCheckpoint?.boss?.eligibleTemplateIds;
            string templateId = pendingCheckpoint?.boss?.templateId;
            if (oldPool != null && oldPool.Length > 0 && !string.IsNullOrEmpty(templateId))
            {
                try
                {
                    var allow = new HashSet<string>(oldPool, StringComparer.Ordinal);
                    FloorLayout result = FloorGenerator.Generate(source, seed, template => allow.Contains(template.Identifier), InitialModifiers, routeVersion != 0);
                    checkpointBossPool = oldPool;
                    return result;
                }
                catch (FloorGenerationException)
                {
                    // Incompatible data should not strand the player before the failure notification.
                    // TryRestoreCheckpoint rejects any different layout and disables writes.
                }
            }

            bool Eligible(RoomTemplate template) => IsThirdFloor ? ChildhoodCampaign.AllowsThirdBoss(template) :
                IsSecondFloor ? ChildhoodCampaign.AllowsSecondBoss(template, previousBossTemplate) : AvailableBoss(template);

            // Remember the available pool, not just the selected boss. Its full set can affect room
            // selection before the boss template is drawn, and profile unlocks may change since.
            checkpointBossPool = source.Templates.Where(template => template != null &&
                    (template.RoomKinds & RoomKind.Boss) != 0 && Eligible(template))
                .Select(template => template.Identifier).Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal).ToArray();
            return FloorGenerator.Generate(source, seed, Eligible, InitialModifiers, routeVersion != 0);
        }

        // A room is logically entered before the camera and outgoing scenery finish moving.
        // Capture the new safe room immediately so quick purchases, pause and exit agree.
        internal bool CanCaptureCheckpoint => Current != null && !IsComplete && instances != null &&
            instances[Current.Id] is RoomInstance room && room.State != Visit.Active &&
            room.Combat.State != Stage02Room.Progress.Active && room.ToyChest?.TrapPending != true;

        internal RunSnapshot CaptureCheckpoint(float elapsedSeconds, bool tookDamage)
        {
            if (!CanCaptureCheckpoint)
                return null;

            EnsureLayoutIdentity();
            RoomInstance entry = instances[Current.Id];
            var snapshot = new RunSnapshot
            {
                floorId = CheckpointFloorId,
                seed = Layout.Seed,
                campaignSeed = IsSecondFloor || IsThirdFloor ? OriginalSeed : 0,
                roomFormatVersion = roomFormatVersion,
                encounterVersion = encounterVersion,
                itemRecipeVersion = itemRecipeVersion,
                itemHistory = BuildHistory(),
                itemDraws = BuildDraws(),
                hazardVersion = hazardVersion,
                routeVersion = routeVersion,
                specialRoomVersion = specialRoomVersion,
                psyche = psycheState,
                modifierStateVersion = ModifierStateVersion,
                initialModifierFlags = (int)InitialModifiers,
                activeModifierFlags = (int)ActiveModifiers,
                layoutSignature = checkpointSignature,
                currentRoomId = CheckpointId(Current),
                checkpointAnchorId = EntryId(entry.CheckpointEntry),
                elapsedSeconds = elapsedSeconds,
                tookDamage = tookDamage,
                player = run.Player.CaptureCheckpoint(),
                rooms = new RoomSnapshot[Layout.Rooms.Count]
            };
            foreach (FloorRoom room in Layout.Rooms)
            {
                RoomInstance instance = instances[room.Id];
                var saved = new RoomSnapshot { roomId = CheckpointId(room) };
                snapshot.rooms[room.Id] = saved;
                if (room.Kind == RoomKind.Boss)
                    snapshot.boss = new BossSnapshot
                    {
                        bossId = instance?.Combat.Boss?.EncounterId,
                        templateId = room.Template.Identifier,
                        eligibleTemplateIds = checkpointBossPool,
                        status = instance?.Combat.Boss?.Cleared == true ? SavedBossStatus.Defeated :
                            SavedBossStatus.NotEncountered,
                        rewardClaimed = instance?.TakenCheckpointSlots.Contains(RewardBoss) == true
                    };
                if (instance == null)
                    continue;

                saved.status = instance.State == Visit.Cleared ? SavedRoomStatus.Cleared : SavedRoomStatus.Visited;
                var actions = new List<RoomActionSnapshot>();
                AddAction(actions, MirrorAction, RoomActionFlags.CostPaid, instance.Mirror?.Paid == true);
                AddAction(actions, QuietAction, RoomActionFlags.Consumed, instance.QuietProp?.CheckpointUsed == true);
                AddAction(actions, TelephoneAction, RoomActionFlags.Consumed, instance.Telephone?.CheckpointUsed == true);
                AddAction(actions, WardrobeAction, RoomActionFlags.Consumed, instance.Stash?.CheckpointUsed == true);
                if (instance.ToyChest?.Spent == true)
                    AddAction(actions, ToyChestAction, RoomActionFlags.Consumed, true);
                else if (instance.ToyChest?.MedicineAvailable == true)
                    AddAction(actions, ToyChestAction, RoomActionFlags.RewardSpawned, true);
                AddAction(actions, AlbumAction, RoomActionFlags.MemoryCollected, instance.Album?.Read == true);
                AddAction(actions, ParanoiaAction, RoomActionFlags.Consumed, instance.ParanoiaSeen);
                AddAction(actions, CassetteAction, RoomActionFlags.MemoryCollected, instance.Amplifier?.MemoryHeard == true);
                AddAction(actions, ClearResourceAction, RoomActionFlags.Consumed, instance.ClearResourceTaken);
                foreach (ChildhoodTelevision television in instance.Televisions)
                    if (television != null && television.IsOn)
                        AddAction(actions, TelevisionActionPrefix + StableNodeId(instance, television),
                            RoomActionFlags.SwitchOn, true);
                if (MemoryLossAction(instance.MemoryLossSlot) is string memoryLoss)
                    AddAction(actions, memoryLoss, RoomActionFlags.Consumed, true);
                SaveRouteActions(room, instance, actions);
                if (instance.SpecialUsed)
                    AddAction(actions, instance.SpecialTradedAway == null ? SpecialUsedAction :
                        SpecialExchangePrefix + instance.SpecialTradedAway, RoomActionFlags.Consumed, true);
                saved.actions = actions.ToArray();
                if (saved.status == SavedRoomStatus.Cleared)
                    saved.hazards = CaptureHazards(instance);
                var rewards = new List<RoomRewardSnapshot>();
                AddReward(rewards, instance, RewardPrimary, instance.Reward);
                AddReward(rewards, instance, RewardBonus, instance.Bonus);
                AddReward(rewards, instance, RewardBoss, instance.Combat.Boss?.Reward);
                saved.rewards = rewards.ToArray();
                CaptureActiveOffer(room, instance, saved);
                saved.grantedRewardIds = instance.TakenCheckpointSlots.OrderBy(id => id, StringComparer.Ordinal).ToArray();
                saved.destroyedBreakableIds = instance.Root.GetComponentsInChildren<BreakableTarget>(true)
                    .Where(breakable => !IsHazardBreakable(breakable) && breakable.CheckpointBroken)
                    .Select(breakable => StableNodeId(instance, breakable))
                    .OrderBy(id => id, StringComparer.Ordinal).ToArray();
            }
            // Custom developer layouts without a boss cannot offer regular run checkpoints.
            return snapshot.boss != null ? snapshot : null;
        }

        internal bool TryRestoreCheckpoint(RunSnapshot saved, out Stage02Room resumedRoom)
        {
            resumedRoom = null;
            pendingCheckpoint = null;
            if (saved == null || saved.HasFloorHandoff || Layout == null || saved.floorId != CheckpointFloorId ||
                saved.seed != Layout.Seed || saved.RootSeed != OriginalSeed ||
                saved.itemRecipeVersion != itemRecipeVersion || (itemRecipeVersion != 0 && !UseBuildRecipe) || saved.encounterVersion != encounterVersion || saved.roomFormatVersion != roomFormatVersion || saved.hazardVersion != hazardVersion ||
                saved.routeVersion != routeVersion || saved.specialRoomVersion != specialRoomVersion || !MatchesModifierCheckpoint(saved) ||
                saved.rooms.Length != Layout.Rooms.Count || !run.Player.CanRestoreCheckpoint(saved.player))
                return false;

            EnsureLayoutIdentity();
            if (saved.layoutSignature != checkpointSignature || saved.boss.templateId != bossTemplateForCheckpoint ||
                !saved.boss.eligibleTemplateIds.SequenceEqual(checkpointBossPool, StringComparer.Ordinal))
                return false;

            var savedById = saved.rooms.ToDictionary(room => room.roomId, StringComparer.Ordinal);
            if (!TryReadEntryId(saved.checkpointAnchorId, out int entryIndex))
                return false;

            FloorRoom destination = null;
            foreach (FloorRoom room in Layout.Rooms)
            {
                if (!savedById.TryGetValue(CheckpointId(room), out RoomSnapshot state))
                    return false;
                if (state.roomId == saved.currentRoomId)
                    destination = room;
                if (room.Kind == RoomKind.Boss &&
                    (state.status == SavedRoomStatus.Cleared) != (saved.boss.status == SavedBossStatus.Defeated))
                    return false;
            }
            if (saved.psyche != psycheState || PsycheRoomPlan.IsPsyche(psycheKind) &&
                savedById[CheckpointId(psychePlan.Host)].status != SavedRoomStatus.Cleared)
                return false;
            if (destination == null || entryIndex < 0 && destination.Kind != RoomKind.Start ||
                entryIndex >= 0 && (destination.Exits & FloorGrid.Direction(entryIndex)) == 0)
                return false;

            if (!PrepareCheckpointActiveOffers(savedById, saved.player))
                return DiscardPreparedCheckpointRooms();

            string tradedAway = Layout.Rooms.Where(room => SpecialKind(room) == ChildhoodIISpecialRoomKind.LostAndFound)
                .SelectMany(room => savedById[CheckpointId(room)].actions ?? Array.Empty<RoomActionSnapshot>())
                .Where(action => action?.flags == RoomActionFlags.Consumed)
                .Select(SpecialTradedId)
                .FirstOrDefault(id => id != null && PlayerCombat.CanRelinquishForSpecialRoom(id));

            // Create only visited rooms. Validate their stable objects before changing health or active scenes.
            foreach (FloorRoom room in Layout.Rooms)
            {
                RoomSnapshot state = savedById[CheckpointId(room)];
                if (state.status == SavedRoomStatus.Unvisited)
                {
                    if (state.actions.Length != 0 || state.rewards.Length != 0 || state.destroyedBreakableIds.Length != 0 ||
                        (state.hazards?.Length ?? 0) != 0)
                        return DiscardPreparedCheckpointRooms();
                    continue;
                }

                string rememberedBossReward = room.Kind == RoomKind.Boss
                    ? state.rewards.FirstOrDefault(reward => reward.slotId == RewardBoss)?.itemId : null;
                RoomInstance instance = instances[room.Id] ?? CreateRoom(room, FirstOpenSide(room), rememberedBossReward);
                if (!ValidateCheckpointContent(room, instance, state, saved.boss, saved.player, tradedAway) ||
                    !ValidateActiveOffer(room, instance, state))
                    return DiscardPreparedCheckpointRooms();
            }

            if (!ValidateRouteEnvelope(savedById, saved.boss, destination, entryIndex))
                return DiscardPreparedCheckpointRooms();

            // A visited secret must have a matching broken entrance in its host room.
            foreach (FloorRoom room in Layout.Rooms)
                if (IsHiddenWing(room) && savedById[CheckpointId(room)].status != SavedRoomStatus.Unvisited &&
                    !CheckpointHasSecretEntrance(room, savedById))
                    return DiscardPreparedCheckpointRooms();

            run.Player.RestoreCheckpoint(saved.player);
            foreach (FloorRoom room in Layout.Rooms)
            {
                RoomSnapshot state = savedById[CheckpointId(room)];
                if (state.status == SavedRoomStatus.Unvisited)
                    continue;

                RoomInstance entry = instances[room.Id];
                entry.Root.SetActive(true); // Let serialized boss/pickup Awake run before applying visual states.
                if (state.status == SavedRoomStatus.Cleared)
                    entry.Combat.RestoreCleared(motor.transform, room.Kind == RoomKind.Boss && saved.boss.rewardClaimed);
                ApplyCheckpointActions(entry, state);
                PresentPsycheRoom(entry, false);
                RestoreHazards(entry, state.hazards);
                RestoreRouteActions(room, entry, state);
                RestoreCheckpointRewards(room, entry, state);
                RestoreActiveOffer(room, entry, state);
                entry.State = state.status == SavedRoomStatus.Cleared ? Visit.Cleared : Visit.Visited;
                if (entry.State == Visit.Cleared) SpawnTacticalClearResource(room, entry);
                entry.Root.SetActive(room.Id == destination.Id);
            }

            Current = destination;
            RefreshRouteFixtures();
            RefreshModifierCombat();
            RoomInstance current = instances[destination.Id];
            current.CheckpointEntry = entryIndex;
            if (entryIndex >= 0)
            {
                Vector3 position = ArrivalPosition(destination, current, entryIndex);
                Vector2Int face = FloorGrid.Offset(FloorGrid.Opposite(FloorGrid.Direction(entryIndex)));
                motor.PlaceInRoom(position, Quaternion.LookRotation(new Vector3(face.x, 0, face.y)));
            }
            enterAfter = Time.time + EntryCooldown;
            resumedRoom = current.Combat;
            Changed?.Invoke();
            return true;
        }

        private bool ValidateCheckpointContent(FloorRoom room, RoomInstance entry, RoomSnapshot state,
            BossSnapshot boss, PlayerSnapshot player, string tradedAway)
        {
            if ((room.Kind == RoomKind.Combat || room.Kind == RoomKind.Boss ||
                SpecialKind(room) == ChildhoodIISpecialRoomKind.WrongDoor && entry.Combat.HasCombat) &&
                state.status != SavedRoomStatus.Cleared)
                return false;
            bool bossHere = room.Kind == RoomKind.Boss;
            if (bossHere && (entry.Combat.Boss == null || entry.Combat.Boss.EncounterId != boss.bossId))
                return false;

            if (!ValidateHazardStates(entry, state.hazards))
                return false;
            var live = entry.Root.GetComponentsInChildren<BreakableTarget>(true)
                .Where(breakable => !IsHazardBreakable(breakable))
                .Select(breakable => StableNodeId(entry, breakable)).ToArray();
            if (live.Distinct(StringComparer.Ordinal).Count() != live.Length ||
                state.destroyedBreakableIds.Any(id => !live.Contains(id, StringComparer.Ordinal)))
                return false;

            foreach (RoomActionSnapshot action in state.actions)
            {
                if (ValidRouteAction(room, state, action) || ValidMemoryLossAction(room, state, action) ||
                    ValidSpecialRoomAction(room, state, action) ||
                    action.actionId == MirrorAction && entry.Mirror != null && action.flags == RoomActionFlags.CostPaid ||
                    action.actionId == QuietAction && entry.QuietProp != null && action.flags == RoomActionFlags.Consumed ||
                    action.actionId == TelephoneAction && entry.Telephone != null && action.flags == RoomActionFlags.Consumed ||
                    action.actionId == WardrobeAction && entry.Stash != null && state.status == SavedRoomStatus.Cleared &&
                        action.flags == RoomActionFlags.Consumed ||
                    action.actionId == ToyChestAction && entry.ToyChest != null && state.status == SavedRoomStatus.Cleared &&
                        (action.flags == RoomActionFlags.Consumed ||
                            action.flags == RoomActionFlags.RewardSpawned && entry.ToyChest.CanRestoreMedicine) ||
                    action.actionId == AlbumAction && entry.Album != null && action.flags == RoomActionFlags.MemoryCollected &&
                        (room.Kind == RoomKind.Treasure || state.status == SavedRoomStatus.Cleared) ||
                    action.actionId == ParanoiaAction && room.Kind == RoomKind.Combat &&
                        state.status == SavedRoomStatus.Cleared && action.flags == RoomActionFlags.Consumed ||
                    action.actionId == ClearResourceAction && TacticalEncounter && room.Kind == RoomKind.Combat &&
                        state.status == SavedRoomStatus.Cleared && action.flags == RoomActionFlags.Consumed &&
                        TacticalClearReward(room) != Difficulty.DifficultyDefinition.ClearReward.None ||
                    action.actionId == CassetteAction && entry.Amplifier != null && state.status == SavedRoomStatus.Cleared &&
                        action.flags == RoomActionFlags.MemoryCollected ||
                    action.flags == RoomActionFlags.SwitchOn && entry.Televisions.Any(tv =>
                        tv != null && TelevisionActionPrefix + StableNodeId(entry, tv) == action.actionId))
                    continue;
                return false;
            }

            // Psyche choices persist as a single consumed action, never as loose pickups.
            if (entry.Psyche != null && state.rewards.Length != 0)
                return false;
            foreach (RoomRewardSnapshot reward in state.rewards)
            {
                if (reward.taken && reward.itemId != tradedAway && !player.itemIds.Contains(reward.itemId, StringComparer.Ordinal))
                    return false;
                if (reward.slotId == RewardBoss)
                {
                    if (!bossHere || reward.itemId != PickupId(entry.Combat.Boss.Reward) ||
                        reward.taken != boss.rewardClaimed || reward.visible == reward.taken)
                        return false;
                }
                else if (reward.slotId == RewardPrimary || reward.slotId == RewardBonus)
                {
                    RunPickup existing = reward.slotId == RewardPrimary ? entry.Reward : entry.Bonus;
                    if (PickupId(existing) != reward.itemId && FindCheckpointPickup(reward.itemId) == null)
                        return false;
                }
                else return false;
            }
            return (!bossHere || state.rewards.Any(reward => reward.slotId == RewardBoss)) &&
                state.grantedRewardIds.OrderBy(id => id, StringComparer.Ordinal)
                    .SequenceEqual(state.rewards.Where(r => r.taken).Select(r => r.slotId)
                        .OrderBy(id => id, StringComparer.Ordinal), StringComparer.Ordinal);
        }

        private bool DiscardPreparedCheckpointRooms()
        {
            rememberedActiveOffers.Clear();
            restoredActiveLocations.Clear();
            PlanActiveOffers();
            foreach (FloorRoom room in Layout.Rooms)
            {
                if (room.Kind == RoomKind.Start || instances[room.Id] is not RoomInstance candidate)
                    continue;
                candidate.Root.SetActive(false);
                Destroy(candidate.Root);
                instances[room.Id] = null;
            }
            return false;
        }

        private void ApplyCheckpointActions(RoomInstance entry, RoomSnapshot state)
        {
            foreach (var tv in entry.Televisions)
                tv?.RestoreCheckpointState(false);
            foreach (RoomActionSnapshot action in state.actions)
            {
                if (MemoryLossRecordedSlot(action) is string memoryLossSlot)
                    entry.MemoryLossSlot = memoryLossSlot;
                else if (action.actionId == SpecialUsedAction || SpecialTradedId(action) != null)
                {
                    entry.SpecialUsed = true;
                    entry.SpecialTradedAway = SpecialTradedId(action);
                }
                else if (action.actionId == MirrorAction)
                    entry.Mirror.RestoreCheckpointPaid();
                else if (action.actionId == ParanoiaAction)
                    entry.ParanoiaSeen = true;
                else if (action.actionId == QuietAction)
                    entry.QuietProp.RestoreCheckpointUsed();
                else if (action.actionId == TelephoneAction)
                    entry.Telephone.RestoreCheckpointUsed();
                else if (action.actionId == WardrobeAction)
                    entry.Stash.RestoreCheckpointUsed();
                else if (action.actionId == ToyChestAction)
                    entry.ToyChest.RestoreOpened(action.flags == RoomActionFlags.Consumed);
                else if (action.actionId == AlbumAction)
                    entry.Album.RestoreRead();
                else if (action.actionId == ClearResourceAction)
                    entry.ClearResourceTaken = true;
                else if (action.actionId == CassetteAction)
                    entry.Amplifier.MarkMemoryHeard();
                else
                    foreach (var tv in entry.Televisions)
                        if (tv != null && TelevisionActionPrefix + StableNodeId(entry, tv) == action.actionId)
                            tv.RestoreCheckpointState(true);
            }
            foreach (var breakable in entry.Root.GetComponentsInChildren<BreakableTarget>(true))
                if (!IsHazardBreakable(breakable) &&
                    state.destroyedBreakableIds.Contains(StableNodeId(entry, breakable), StringComparer.Ordinal))
                    breakable.RestoreCheckpointBroken();
            RestoreOpenedSecretPassages(entry);
        }

        private void RestoreCheckpointRewards(FloorRoom room, RoomInstance instance, RoomSnapshot saved)
        {
            var primary = saved.rewards.FirstOrDefault(e => e.slotId == RewardPrimary);
            var bonus = saved.rewards.FirstOrDefault(e => e.slotId == RewardBonus);
            instance.Reward = RestoreSlot(room, instance, primary, instance.Reward, false);
            instance.Bonus = RestoreSlot(room, instance, bonus, instance.Bonus, true);
            foreach (RoomRewardSnapshot entry in saved.rewards)
                if (entry.taken) instance.TakenCheckpointSlots.Add(entry.slotId);
        }

        private RunPickup RestoreSlot(FloorRoom room, RoomInstance instance, RoomRewardSnapshot saved,
            RunPickup existing, bool bonus)
        {
            if (saved == null)
            {
                RemoveCheckpointPickup(existing);
                return null;
            }

            if (PickupId(existing) != saved.itemId)
            {
                Vector3 position = existing != null ? existing.transform.localPosition :
                    SpecialKind(room) != ChildhoodIISpecialRoomKind.None ? instance.SpecialOfferPoint :
                    RoomPoint(room, CheckpointRewardAnchor(room, bonus));
                RemoveCheckpointPickup(existing);
                existing = Instantiate(FindCheckpointPickup(saved.itemId), instance.Root.transform);
                existing.transform.localPosition = position;
            }
            existing.gameObject.SetActive(saved.visible && !saved.taken);
            return existing;
        }

        private void RemoveCheckpointPickup(RunPickup pickup)
        {
            if (pickup == null) return;
            pickup.gameObject.SetActive(false);
            Destroy(pickup.gameObject);
        }

        private static Vector3 CheckpointRewardAnchor(FloorRoom room, bool bonus) => room.Kind switch
        {
            RoomKind.Choice => new Vector3(bonus ? .96f : -.96f, 0f, .52f),
            RoomKind.Treasure when bonus => room.Template.RewardPoint + new Vector3(1.7f, 0, .32f),
            RoomKind.Combat when bonus => CombatRewardPoint(room.Template),
            _ => room.Template.RewardPoint
        };

        private RunPickup FindCheckpointPickup(string id) =>
            id == "broken_microphone" ? rewardSource : catalog?.Entries().FirstOrDefault(candidate => candidate != null && candidate.ItemId == id);

        private static string PickupId(RunPickup pickup) => pickup switch
        {
            CatalogPickup item => item.ItemId,
            BrokenMicrophone => "broken_microphone",
            SilencedPickup => "silenced",
            _ => null
        };

        private static void AddReward(List<RoomRewardSnapshot> result, RoomInstance room, string slot, RunPickup pickup)
        {
            string id = PickupId(pickup);
            if (id == null) return;
            bool taken = room.TakenCheckpointSlots.Contains(slot);
            result.Add(new RoomRewardSnapshot
            {
                slotId = slot, itemId = id, taken = taken,
                visible = pickup.gameObject.activeSelf && !taken
            });
        }

        private static void RememberCheckpointReward(RoomInstance entry, RunPickup pickup)
        {
            if (entry == null || pickup == null) return;
            if (pickup == entry.Reward) entry.TakenCheckpointSlots.Add(RewardPrimary);
            else if (pickup == entry.Bonus) entry.TakenCheckpointSlots.Add(RewardBonus);
            else if (pickup == entry.Combat.Boss?.Reward) entry.TakenCheckpointSlots.Add(RewardBoss);
        }

        private static void AddAction(List<RoomActionSnapshot> result, string id, RoomActionFlags flags, bool value)
        {
            if (value) result.Add(new RoomActionSnapshot { actionId = id, flags = flags });
        }

        private void AttachCheckpointBreakables(GameObject root)
        {
            foreach (BreakableTarget target in root.GetComponentsInChildren<BreakableTarget>(true))
                if (!IsHazardBreakable(target))
                    target.BrokenForCheckpoint += run.MarkCheckpointDirty;
        }

        private void EnsureLayoutIdentity()
        {
            if (checkpointSignature != null) return;
            bossTemplateForCheckpoint = Layout.Rooms.FirstOrDefault(room => room.Kind == RoomKind.Boss)?.Template.Identifier;
            checkpointSignature = ComputeCheckpointSignature(Layout, CheckpointFloorId);
        }

        internal static string ComputeCheckpointSignature(FloorLayout layout, string floorId) =>
            LayoutSignature.Compute(floorId, layout.Rooms.Select(room => new LayoutRoomIdentity
            {
                roomId = CheckpointId(room), templateId = room.Template.Identifier,
                cellX = room.Cell.x, cellY = room.Cell.y, contentSeed = room.ContentSeed,
                roomKind = (int)room.Kind, exits = (int)room.Exits
            }));

        private static string CheckpointId(FloorRoom room) => room.Id.ToString(CultureInfo.InvariantCulture);
        private static string EntryId(int index) => index < 0 ? "bedroom-start" : "entry-" + index;
        private static bool TryReadEntryId(string key, out int index)
        {
            index = -1;
            return key == "bedroom-start" || key != null && key.Length == 7 &&
                key.StartsWith("entry-", StringComparison.Ordinal) && int.TryParse(key.Substring(6), out index) &&
                index >= 0 && index < 4;
        }

        private static int FirstOpenSide(FloorRoom room)
        {
            for (int i = 0; i < 4; i++)
                if ((room.Exits & FloorGrid.Direction(i)) != 0)
                    return i;
            return 0;
        }

        private static string StableNodeId(RoomInstance instance, Component component)
        {
            var buffer = new StringBuilder(component.GetType().Name);
            Transform root = instance.Root.transform;
            // Do not use sibling indices: replacing a reward or adding a light cannot rename a prop.
            for (Transform node = component.transform; node != null && node != root; node = node.parent)
                buffer.Append('/').Append(node.name.Replace("(Clone)", ""));
            Vector3 local = root.InverseTransformPoint(component.transform.position);
            buffer.Append(':').Append(Mathf.RoundToInt(local.x * 100).ToString(CultureInfo.InvariantCulture))
                .Append(':').Append(Mathf.RoundToInt(local.y * 100).ToString(CultureInfo.InvariantCulture))
                .Append(':').Append(Mathf.RoundToInt(local.z * 100).ToString(CultureInfo.InvariantCulture));
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(buffer.ToString())))
                    .Replace("-", "").ToLowerInvariant();
        }
    }
}

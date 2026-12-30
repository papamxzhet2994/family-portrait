using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private const string SpecialUsedAction = "childhood-ii-special.used";
        private const string SpecialExchangePrefix = "childhood-ii-special.exchange.";
        private int specialRoomVersion;

        internal ChildhoodIISpecialRoomKind SpecialKind(FloorRoom room) => room == null
            ? ChildhoodIISpecialRoomKind.None : room == psychePlan?.Site ? psycheKind : Layout.SpecialRooms.KindFor(room.Id);

        private bool IsHiddenWing(FloorRoom room) => room.Kind == RoomKind.Secret ||
            SpecialKind(room) == ChildhoodIISpecialRoomKind.WrongDoor;

        internal string SpecialProfileId(ChildhoodIISpecialRoomKind kind) => kind switch
        {
            ChildhoodIISpecialRoomKind.LostAndFound => "ii_lost_and_found",
            ChildhoodIISpecialRoomKind.TheBargain => "ii_the_bargain",
            ChildhoodIISpecialRoomKind.WrongDoor => "ii_wrong_door",
            ChildhoodIISpecialRoomKind.TheCollector => "ii_the_collector",
            ChildhoodIISpecialRoomKind.BehindTheWall => "ii_behind_the_wall",
            ChildhoodIISpecialRoomKind.DoubleTrouble => "ii_double_trouble",
            ChildhoodIISpecialRoomKind.SecondChance => "ii_second_chance",
            ChildhoodIISpecialRoomKind.QuietRoom => "ii_quiet_room",
            ChildhoodIISpecialRoomKind.Consolation => "psyche_consolation",
            ChildhoodIISpecialRoomKind.Breakdown => "psyche_breakdown",
            _ => null
        };

        private static bool IsSpecialDuel(ChildhoodIISpecialRoomKind kind) =>
            kind is ChildhoodIISpecialRoomKind.WrongDoor or ChildhoodIISpecialRoomKind.DoubleTrouble;

        private void ConfigureSpecialRoom(FloorRoom room, RoomInstance entry, Transform environment,
            ChildhoodIISpecialRoomKind kind)
        {
            Vector3 authoredOffer = RoomPoint(room, room.Template.RewardPoint);
            entry.SpecialOfferPoint = authoredOffer;
            int side = FirstOpenSide(room);
            entry.SpawnSpace.ChooseSpecialSites(side, authoredOffer, kind,
                out Vector3? station, out Vector3? offer);
            entry.SpecialActionPoint = station;
            if (offer.HasValue)
                entry.SpecialOfferPoint = offer.Value;

            if (PsycheRoomPlan.IsPsyche(kind))
            {
                foreach (var mirror in environment.GetComponentsInChildren<CurseMirror>(true))
                    mirror.gameObject.SetActive(false);
                bool solid = entry.SpawnSpace.TryPsycheApproaches(side, station, offer, out var first, out var second);
                Vector3 fittedFirst=default,fittedSecond=default;
                bool precise=IsSecondFloor&&solid&&entry.SpawnSpace.TryPsychePreciseApproaches(side,station,offer,kind,
                    out fittedFirst,out fittedSecond);
                // Old saves retain their exact stations and choice identities.
                // A tighter room keeps its original two reachable body proxies
                // rather than adding an inaccessible offer.
                if (solid)
                {
                    entry.SpecialActionPoint = precise?fittedFirst:first;
                    entry.SpecialOfferPoint = precise?fittedSecond:second;
                }
                entry.Psyche = PsycheInterior.Build(entry.Root.transform, kind, station, offer, solid, RoomDimensions(room), IsSecondFloor, precise);
                return;
            }

            // Authored and custom layouts can be missing floor space; decorations don't create
            // collision and a failed optional placement never closes a door.
            if (kind == ChildhoodIISpecialRoomKind.DoubleTrouble && !station.HasValue)
                Debug.LogWarning("Double Trouble has no reachable bell position.", entry.Root);
            else if (IsSpecialDuel(kind))
                ConfigureChildhoodIISpecialCombat(room, entry, kind, station ?? authoredOffer, environment);

            if (kind == ChildhoodIISpecialRoomKind.SecondChance && station.HasValue && offer.HasValue)
                PrepareChildhoodIISpecialOffer(room, entry, offer.Value);
            DressChildhoodIISpecial(room, entry, environment, kind, station);
        }

        private sealed partial class EncounterSpace
        {
            internal void ChooseSpecialSites(int side, Vector3 desiredOffer, ChildhoodIISpecialRoomKind kind,
                out Vector3? station, out Vector3? offer)
            {
                var arrival = PlayerEntry(side);
                arrival.y = 0f;
                desiredOffer.y = 0f;
                var reachable = ReachableFrom(arrival);
                var protectedCells = EnemyEntranceCells;
                int stationIndex = -1, offerIndex = -1;
                float stationScore = float.PositiveInfinity, offerScore = float.PositiveInfinity;
                var inward = -arrival.normalized;
                var across = Vector3.Cross(Vector3.up, inward);
                bool psyche = PsycheRoomPlan.IsPsyche(kind);
                if (psyche) desiredOffer = new Vector3(2.15f, 0f, .35f);
                var desiredStation = kind switch
                {
                    ChildhoodIISpecialRoomKind.Consolation or ChildhoodIISpecialRoomKind.Breakdown =>
                        new Vector3(-2.15f, 0f, .35f),
                    ChildhoodIISpecialRoomKind.LostAndFound => across * -2.35f + inward * .82f,
                    ChildhoodIISpecialRoomKind.TheBargain => across * 2.05f + inward * .52f,
                    ChildhoodIISpecialRoomKind.TheCollector => across * -1.75f - inward * 1.22f,
                    ChildhoodIISpecialRoomKind.BehindTheWall => inward * 2.18f,
                    ChildhoodIISpecialRoomKind.SecondChance => across * 2.25f,
                    ChildhoodIISpecialRoomKind.QuietRoom => across * -.65f + inward * 2.07f,
                    _ => new Vector3(desiredOffer.x < 0f ? 1.7f : -1.7f, 0f, .35f)
                };
                for (int i = 0; i < free.Length; i++)
                {
                    if (!Good(i))
                        continue;
                    float score = (Point(i) - desiredStation).sqrMagnitude;
                    if (score < stationScore)
                    {
                        stationIndex = i;
                        stationScore = score;
                    }
                }
                for (int i = 0; stationIndex >= 0 && i < free.Length; i++)
                {
                    if (!Good(i) || (Point(i) - Point(stationIndex)).sqrMagnitude < 3f * 3f)
                        continue;
                    float score = (Point(i) - desiredOffer).sqrMagnitude;
                    if (score < offerScore)
                    {
                        offerIndex = i;
                        offerScore = score;
                    }
                }
                if ((psyche || kind == ChildhoodIISpecialRoomKind.SecondChance) && offerIndex < 0 && stationIndex >= 0)
                {
                    int bestStation = -1;
                    float bestPair = float.PositiveInfinity;
                    for (int i = 0; i < free.Length; i++)
                    {
                        if (!Good(i))
                            continue;
                        Vector3 point = Point(i);
                        for (int j = 0; j < free.Length; j++)
                        {
                            if (!Good(j) || (point - Point(j)).sqrMagnitude < 9f)
                                continue;
                            float score = (point - desiredStation).sqrMagnitude + (Point(j) - desiredOffer).sqrMagnitude;
                            if (score >= bestPair)
                                continue;
                            bestPair = score;
                            bestStation = i;
                            offerIndex = j;
                        }
                    }
                    if (bestStation >= 0)
                        stationIndex = bestStation;
                }
                // A custom narrow room can still use a near-central station after its player steps in.
                if (stationIndex < 0)
                    for (int i = 0; i < free.Length; i++)
                        if (reachable[i] && !InDoorLane(Point(i)) && (Point(i) - arrival).sqrMagnitude > 1.8f * 1.8f)
                        {
                            stationIndex = i;
                            break;
                        }
                station = stationIndex < 0 ? null : Point(stationIndex);
                offer = offerIndex < 0 ? null : Point(offerIndex);

                bool Good(int i) => reachable[i] && !protectedCells[i] && !InDoorLane(Point(i)) &&
                    (Point(i) - arrival).sqrMagnitude >= 2.45f * 2.45f;
            }
        }

        private bool SpecialRoomReach(RoomInstance entry) => entry.Root.activeInHierarchy && run.Player.CanControl &&
            entry.State != Visit.Active && entry.Combat.State != Stage02Room.Progress.Active &&
            !entry.SpecialUsed && entry.SpecialActionPoint is Vector3 station &&
            (entry.Psyche != null ? entry.Psyche.Nearby(run.Player.transform) != null :
                RunPickup.Within(run.Player.transform, entry.Root.transform.TransformPoint(station), 1.38f));

        internal string NearbySpecialRoomAction
        {
            get
            {
                if (Current == null || instances[Current.Id] is not RoomInstance entry)
                    return null;
                if (NearbySpecialEntrance(entry, 1.48f) is { WrongDoor: true })
                    return "Прислушаться";
                var kind = CurrentSpecialRoom;
                if (!SpecialRoomReach(entry))
                    return null;
                if (kind == ChildhoodIISpecialRoomKind.BehindTheWall)
                    return "Проверить подкладку";
                if (IsSpecialDuel(kind))
                    return HasSpecialCombatReserve(entry, kind) ? "Забрать запас" : null;
                return kind != ChildhoodIISpecialRoomKind.None
                    ? ChildhoodIISpecialEconomyPrompt(kind, Current, entry) : null;
            }
        }

        internal bool TrySpecialRoomInteraction(out string response, out bool changed)
        {
            response = null;
            changed = false;
            if (Current == null || instances[Current.Id] is not RoomInstance entry)
                return false;
            if (NearbySpecialEntrance(entry, 1.48f) is { WrongDoor: true } door)
            {
                door.Panel.RestoreCheckpointBroken();
                RevealSecret(door, true);
                return true; // RevealSecret saves the same door marker used by physical breakables.
            }
            var kind = CurrentSpecialRoom;
            if (kind == ChildhoodIISpecialRoomKind.None || !SpecialRoomReach(entry))
                return false;
            string traded = null;
            if (kind == ChildhoodIISpecialRoomKind.BehindTheWall || HasSpecialCombatReserve(entry, kind))
            {
                if (!TryTakeSpecialReserve(kind == ChildhoodIISpecialRoomKind.BehindTheWall, out response))
                    return true; // Can come back after spending a resource; no reward is lost at caps.
            }
            else
            {
                if (IsSpecialDuel(kind) || ChildhoodIISpecialEconomyPrompt(kind, Current, entry) == null)
                    return false;
                if (!TryApplyChildhoodIISpecialEconomy(kind, Current, entry, run.Player.transform.position,
                    out response, out traded))
                    return !string.IsNullOrEmpty(response);
            }
            entry.SpecialUsed = changed = true;
            entry.SpecialTradedAway = traded;
            ProfileProgress.CompletedChildhoodIISpecial(SpecialProfileId(kind));
            Changed?.Invoke();
            return true;
        }

        private void ResolveSpecialCombat(FloorRoom room, RoomInstance entry)
        {
            var kind = SpecialKind(room);
            if (!IsSpecialDuel(kind) || !entry.Combat.HasCombat)
                return;
            ProfileProgress.CompletedChildhoodIISpecial(SpecialProfileId(kind));
            if (entry.Bonus is CatalogPickup offer && run.Player.OwnsItem(offer.ItemId))
            {
                var replace = PickChildhoodIISpecialPrize(room, 0x918E7F39u, true);
                Vector3 point = offer.transform.localPosition;
                RemoveCheckpointPickup(offer);
                entry.Bonus = replace == null ? null : Instantiate(replace, entry.Root.transform);
                if (entry.Bonus != null)
                    entry.Bonus.transform.localPosition = point;
            }
        }

        private static bool HasSpecialCombatReserve(RoomInstance entry, ChildhoodIISpecialRoomKind kind) =>
            IsSpecialDuel(kind) && entry.State == Visit.Cleared && entry.Combat.HasCombat && entry.Bonus == null;

        private bool TryTakeSpecialReserve(bool medicineAndCharge, out string message)
        {
            var hero = run.Player;
            if (medicineAndCharge && hero.RecoverSpecialCacheCharge())
            {
                message = "В подкладке нашёлся запасной заряд";
                return true;
            }
            int added = medicineAndCharge ? 0 : hero.AddCoins(ModifyOptionalCoins(3));
            if (added > 0)
            {
                message = $"+{added} мон.";
                return true;
            }
            float before = hero.Health.Current;
            hero.Health.Heal(medicineAndCharge ? 1f : 1.5f);
            if (hero.Health.Current > before)
            {
                message = $"+{hero.Health.Current - before:0.##} ОЗ";
                return true;
            }
            if (!medicineAndCharge && hero.RecoverSpecialCacheCharge())
            {
                message = "+1 заряд";
                return true;
            }
            if (medicineAndCharge && (added = hero.AddCoins(ModifyOptionalCoins(2))) > 0)
            {
                message = $"+{added} мон.";
                return true;
            }
            message = "Можно оставить на потом";
            return false;
        }

        private static string SpecialTradedId(RoomActionSnapshot action) =>
            action?.actionId?.StartsWith(SpecialExchangePrefix, StringComparison.Ordinal) == true
                ? action.actionId.Substring(SpecialExchangePrefix.Length) : null;

        private bool ValidSpecialRoomAction(FloorRoom room, RoomSnapshot state, RoomActionSnapshot action)
        {
            var kind = SpecialKind(room);
            if (action.flags != RoomActionFlags.Consumed || state.status == SavedRoomStatus.Unvisited)
                return false;
            if (SpecialTradedId(action) is string lost)
                return kind == ChildhoodIISpecialRoomKind.LostAndFound &&
                    Array.FindAll(state.actions, a => SpecialTradedId(a) != null).Length == 1 &&
                    PlayerCombat.CanRelinquishForSpecialRoom(lost);
            if (action.actionId != SpecialUsedAction)
                return false;
            if (IsSpecialDuel(kind))
                return state.status == SavedRoomStatus.Cleared &&
                    !Array.Exists(state.rewards, reward => reward.slotId == RewardBonus);
            if (kind == ChildhoodIISpecialRoomKind.SecondChance)
                return Array.Exists(state.rewards, reward => reward.slotId == RewardPrimary &&
                    FindCheckpointPickup(reward.itemId) is CatalogPickup);
            return PsycheRoomPlan.IsPsyche(kind) || kind is ChildhoodIISpecialRoomKind.TheBargain or ChildhoodIISpecialRoomKind.TheCollector or
                ChildhoodIISpecialRoomKind.BehindTheWall or ChildhoodIISpecialRoomKind.QuietRoom;
        }
    }
}

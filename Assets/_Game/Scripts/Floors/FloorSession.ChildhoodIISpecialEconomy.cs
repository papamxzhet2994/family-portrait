using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using FamilyPortrait.Progression;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private const int SpecialBargainHealthPrice = 1, CollectorCoinPrice = 3;
        private const uint LostSourceSalt = 0xD5F9DA67u, LostRewardSalt = 0x2BB107A1u;
        private const uint BargainSalt = 0x9FE8D6ABu, CollectorSalt = 0x661913E7u;
        private const uint FirstChanceSalt = 0x7484716Fu, SecondChanceSalt = 0x2C49ABD3u;

        private RoomInstance specialPromptRoom;
        private int specialPromptRevision = -1;
        private CatalogPickup specialPromptCurrent;
        private string specialOfferPrompt;

        private string SpecialOfferPrompt(ChildhoodIISpecialRoomKind kind, FloorRoom room, RoomInstance entry, PlayerCombat hero)
        {
            CatalogPickup current = kind == ChildhoodIISpecialRoomKind.SecondChance
                ? CurrentSecondChanceOffer(entry) : null;
            if (specialPromptRoom == entry && specialPromptRevision == hero.SpecialRoomTradeRevision &&
                specialPromptCurrent == current)
                return specialOfferPrompt;

            specialPromptRoom = entry;
            specialPromptRevision = hero.SpecialRoomTradeRevision;
            specialPromptCurrent = current;
            switch (kind)
            {
                case ChildhoodIISpecialRoomKind.LostAndFound:
                    var exchange = SelectChildhoodIIPassive(room, LostSourceSalt, rare: false, ownedTrade: true);
                    specialOfferPrompt = exchange != null &&
                        SelectChildhoodIIPassive(room, LostRewardSalt, catalog.IsRarePassive(exchange)) != null
                            ? $"Отдать «{exchange.ItemName}» за случайный предмет" : null;
                    break;
                case ChildhoodIISpecialRoomKind.TheBargain:
                    specialOfferPrompt = ChildhoodIIBargainPrize(room) != null
                        ? $"Редкий предмет за {SpecialBargainHealthPrice} макс. ОЗ" : null;
                    break;
                case ChildhoodIISpecialRoomKind.TheCollector:
                    specialOfferPrompt = ChildhoodIICollectorPrize(room) != null
                        ? $"Случайный предмет за {CollectorCoinPrice} мон." : null;
                    break;
                case ChildhoodIISpecialRoomKind.SecondChance:
                    specialOfferPrompt = ChildhoodIIRerolledPrize(room, current) != null
                        ? "Сменить предмет на пьедестале" : null;
                    break;
                default:
                    specialOfferPrompt = null;
                    break;
            }
            return specialOfferPrompt;
        }

        // Both actual combat prizes and the service offers use the same campaign item definitions,
        // rarity and level eligibility. Each room uses its own seed salt; the combat RNG is untouched.
        private CatalogPickup PickChildhoodIISpecialPrize(FloorRoom room, uint salt, bool rare) =>
            SelectChildhoodIIPassive(room, salt, rare);

        private CatalogPickup SelectChildhoodIIPassive(FloorRoom room, uint salt, bool rare,
            bool strictRare = false, string except = null, bool excludeHealthBoost = false, bool ownedTrade = false)
        {
            if (catalog == null || Layout == null || room == null || run?.Player == null)
                return null;

            if (UseBuildRecipe && !ownedTrade)
                return DrawBuildPassive(room, salt, room.Kind == RoomKind.Secret ? BuildPool.Secret : BuildPool.Special, rare,
                    id => id != except && (!excludeHealthBoost || (id != RunItemLoadout.LastCookie && id != RunItemLoadout.HappyBirthday)), strictRare);

            CatalogPickup best = null;
            uint bestRank = 0;
            bool bestRarity = false;
            PlayerCombat hero = run.Player;
            int tier = ExpansionRewardTier;
            foreach (CatalogPickup candidate in catalog.Entries())
            {
                if (candidate == null)
                    continue;
                string id = candidate.ItemId;
                if (!RunItemLoadout.IsKnownPassive(id) || id == except ||
                    id is RunItemLoadout.Microphone or RunItemLoadout.Silenced or RunItemLoadout.ChildhoodPhotograph ||
                    !AllowsChallengeItem(id) || !ExpansionItemCatalog.Available(id, tier) ||
                    ownedTrade != hero.OwnsItem(id) ||
                    ownedTrade && !PlayerCombat.CanRelinquishForSpecialRoom(id) ||
                    excludeHealthBoost && (id == RunItemLoadout.LastCookie || id == RunItemLoadout.HappyBirthday))
                    continue;

                bool match = ownedTrade || catalog.IsRarePassive(candidate) == rare;
                if (strictRare && !match)
                    continue;
                uint hash = 2166136261u;
                foreach (char character in id)
                    hash = unchecked((hash ^ character) * 16777619u);
                uint rank = RouteRoll(room, salt ^ hash);
                if (best == null || match && !bestRarity ||
                    match == bestRarity && (rank > bestRank ||
                        rank == bestRank && string.CompareOrdinal(id, best.ItemId) < 0))
                {
                    best = candidate;
                    bestRank = rank;
                    bestRarity = match;
                }
            }
            return best;
        }

        // Call after the art has selected a room-local pedestal away from the interactable dial.
        // Generate once at room creation; the existing reward snapshot records the actual offer.
        private void PrepareChildhoodIISpecialOffer(FloorRoom room, RoomInstance entry, Vector3 localOffer)
        {
            if (entry.Reward != null)
                return;
            CatalogPickup best = SelectChildhoodIIPassive(room, FirstChanceSalt, rare: false);
            if (best == null)
                return;
            entry.Reward = Instantiate(best, entry.Root.transform, false);
            entry.Reward.transform.localPosition = localOffer;
            entry.Reward.gameObject.SetActive(true);
        }

        private CatalogPickup CurrentSecondChanceOffer(RoomInstance entry) =>
            entry.Reward is CatalogPickup passive && passive.isActiveAndEnabled &&
            !entry.TakenCheckpointSlots.Contains(RewardPrimary) ? passive : null;

        private CatalogPickup ChildhoodIIRerolledPrize(FloorRoom room, CatalogPickup original) =>
            original == null ? null : SelectChildhoodIIPassive(room, SecondChanceSalt,
                rare: catalog.IsRarePassive(original), except: original.ItemId);

        private CatalogPickup ChildhoodIIBargainPrize(FloorRoom room) =>
            SelectChildhoodIIPassive(room, BargainSalt, rare: true, strictRare: true, excludeHealthBoost: true);

        private CatalogPickup ChildhoodIICollectorPrize(FloorRoom room)
        {
            bool rare = RouteRoll(room, CollectorSalt ^ 0x40E9D1BFu) % 100u < 40u;
            return SelectChildhoodIIPassive(room, CollectorSalt, rare);
        }

        private string ChildhoodIISpecialEconomyPrompt(ChildhoodIISpecialRoomKind kind, FloorRoom room, RoomInstance entry)
        {
            PlayerCombat hero = run?.Player;
            if (hero == null || !hero.CanControl || !CanCaptureCheckpoint || room != Current)
                return null;

            return kind switch
            {
                ChildhoodIISpecialRoomKind.Consolation or ChildhoodIISpecialRoomKind.Breakdown =>
                    entry.Psyche.Nearby(hero.transform)?.PreviewPrompt(this),
                ChildhoodIISpecialRoomKind.TheBargain when hero.CanPaySpecialMaxHealth(SpecialBargainHealthPrice) =>
                    SpecialOfferPrompt(kind, room, entry, hero),
                ChildhoodIISpecialRoomKind.TheCollector when hero.Coins >= CollectorCoinPrice =>
                    SpecialOfferPrompt(kind, room, entry, hero),
                ChildhoodIISpecialRoomKind.LostAndFound or ChildhoodIISpecialRoomKind.SecondChance =>
                    SpecialOfferPrompt(kind, room, entry, hero),
                ChildhoodIISpecialRoomKind.QuietRoom when hero.CanRecoverInQuietRoom => "Передохнуть · до +1 ОЗ",
                _ => null
            };
        }

        // Caller records and saves the consumed action together with the changed player state.
        // A false return never consumes the action or changes coins, HP, or a displayed reward.
        private bool TryApplyChildhoodIISpecialEconomy(ChildhoodIISpecialRoomKind kind, FloorRoom room,
            RoomInstance entry, Vector3 position, out string message, out string tradedAway)
        {
            message = tradedAway = null;
            PlayerCombat hero = run?.Player;
            if (hero == null || !hero.CanControl || room != Current || !CanCaptureCheckpoint ||
                instances[room.Id] != entry || SpecialKind(room) != kind)
                return false;

            CatalogPickup prize;
            switch (kind)
            {
                case ChildhoodIISpecialRoomKind.Consolation:
                case ChildhoodIISpecialRoomKind.Breakdown:
                    var offer = entry.Psyche.Nearby(hero.transform);
                    if (offer == null)
                        return false;
                    prize = offer.Item;
                    if (!hero.TryClaimSpecialPassive(prize.ItemId, null, offer.Coins, offer.Health))
                    {
                        message = hero.Coins < offer.Coins ? "Не хватает монет" :
                            !hero.CanPaySpecialMaxHealth(offer.Health) ? "Нужно оставить хотя бы 1 макс. ОЗ" :
                            "Этот предмет уже у тебя";
                        return false;
                    }
                    entry.Psyche.Accept(offer);
                    message = kind == ChildhoodIISpecialRoomKind.Consolation ? $"На память · {prize.ItemName}" : offer.Prompt;
                    break;

                case ChildhoodIISpecialRoomKind.LostAndFound:
                    CatalogPickup exchange = SelectChildhoodIIPassive(room, LostSourceSalt, rare: false, ownedTrade: true);
                    if (exchange == null)
                        return false;
                    prize = SelectChildhoodIIPassive(room, LostRewardSalt, catalog.IsRarePassive(exchange));
                    if (prize == null || !hero.TryClaimSpecialPassive(prize.ItemId, exchange.ItemId, 0, 0))
                        return false;
                    tradedAway = exchange.ItemId;
                    message = $"«{exchange.ItemName}» → «{prize.ItemName}»";
                    break;

                case ChildhoodIISpecialRoomKind.TheBargain:
                    prize = ChildhoodIIBargainPrize(room);
                    if (prize == null || !hero.TryClaimSpecialPassive(prize.ItemId, null, 0, SpecialBargainHealthPrice))
                        return false;
                    message = $"«{prize.ItemName}» · −{SpecialBargainHealthPrice} макс. ОЗ";
                    break;

                case ChildhoodIISpecialRoomKind.TheCollector:
                    prize = ChildhoodIICollectorPrize(room);
                    if (prize == null || !hero.TryClaimSpecialPassive(prize.ItemId, null, CollectorCoinPrice, 0))
                        return false;
                    message = $"«{prize.ItemName}» · −{CollectorCoinPrice} мон.";
                    break;

                case ChildhoodIISpecialRoomKind.SecondChance:
                    CatalogPickup previous = CurrentSecondChanceOffer(entry);
                    prize = ChildhoodIIRerolledPrize(room, previous);
                    if (prize == null)
                        return false;
                    var replacement = Instantiate(prize, entry.Root.transform, false);
                    replacement.transform.SetLocalPositionAndRotation(previous.transform.localPosition,
                        previous.transform.localRotation);
                    previous.gameObject.SetActive(false);
                    entry.Reward = replacement;
                    replacement.gameObject.SetActive(true);
                    Destroy(previous.gameObject);
                    Stage02Audio.Active?.PlayCassetteLatch(position);
                    message = $"На пьедестале: «{prize.ItemName}»";
                    return true;

                case ChildhoodIISpecialRoomKind.QuietRoom:
                    float got = hero.RecoverInQuietRoom(1f);
                    if (got <= 0f)
                        return false;
                    Stage02Audio.Active?.PlayUi();
                    message = $"+{got:0.##} ОЗ";
                    return true;

                default:
                    return false;
            }

            Stage02Audio.Active?.PlayPickup(position);
            if (catalog.IsRarePassive(prize))
                RoomInteractionAccent.Emit(entry.Root.transform, position + Vector3.up * .06f,
                    RoomInteractionAccent.Kind.RarePickup);
            if (ExpansionItemCatalog.IsExpansion(prize.ItemId))
                Stage02Audio.Active?.TryPlayItemAccent(ExpansionItemArt.Cue(prize.ItemId), position, .52f);
            ProfileProgress.PickedUp(prize.ItemId);
            if (challenge == null && replayRecipe == null && run.DailyRecipe == null)
                ProfileProgress.DifficultyItemPickedUp(run.Difficulty, prize.ItemId);
            if (kind == ChildhoodIISpecialRoomKind.TheCollector)
                ProfileProgress.ExchangeCompleted();
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using FamilyPortrait.Combat;

namespace FamilyPortrait.Childhood
{
    [CreateAssetMenu(menuName = "Family Portrait/Items/Childhood reward catalog")]
    public sealed class ItemRewardCatalog : ScriptableObject
    {
        public const string ResourcePath = "ChildhoodRewards/ItemRewardCatalog";

        [SerializeField] private CatalogPickup feedback;
        [SerializeField] private CatalogPickup delay;
        [SerializeField] private CatalogPickup chorus;
        [SerializeField] private CatalogPickup secondVoice;
        [SerializeField] private CatalogPickup distortion;
        [SerializeField] private CatalogPickup overdrive;
        [SerializeField] private CatalogPickup sisterGift;
        [SerializeField] private CatalogPickup lastCookie;
        [SerializeField] private CatalogPickup octaver;
        [SerializeField] private CatalogPickup resonance;
        [SerializeField] private CatalogPickup brokenSpeaker;
        [SerializeField] private CatalogPickup mothersSweater;
        [SerializeField] private CatalogPickup oldBackpack;
        [SerializeField] private CatalogPickup looseTooth;
        [SerializeField] private CatalogPickup fuzz;
        [SerializeField] private CatalogPickup mute;
        [SerializeField] private CatalogPickup brokenJaw;
        [SerializeField] private CatalogPickup unstableFrequency;
        [SerializeField] private CatalogPickup unsentMessage;
        [SerializeField] private CatalogPickup notGoodEnough;
        [SerializeField] private CatalogPickup whiteNoise;
        [SerializeField] private CatalogPickup screamingInside;
        [SerializeField] private CatalogPickup tinnitus;
        [SerializeField] private CatalogPickup familyPortrait;
        [SerializeField] private CatalogPickup perfectChild;
        [SerializeField] private CatalogPickup emptyChair;
        [SerializeField] private CatalogPickup brokenGlasses;
        [SerializeField] private CatalogPickup independence;
        [SerializeField] private CatalogPickup happyBirthday;
        [SerializeField] private CatalogPickup childhoodPhotograph;

        [Serializable]
        private struct MixedEntry
        {
            public CatalogPickup pickup;
            [Range(0, 3)] public int group;
            [Range(0, 100)] public int weight;
        }

        [SerializeField] private MixedEntry[] mixedPool = Array.Empty<MixedEntry>();

        [SerializeField] private ActiveItemDefinition[] activeItems = Array.Empty<ActiveItemDefinition>();
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        private ActiveItemDefinition[] combinedActiveItems, combinedSource;
#endif

        internal IReadOnlyList<ActiveItemDefinition> ActiveItems
        {
            get
            {
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
                return activeItems;
#else
                if (combinedActiveItems == null || combinedSource != activeItems)
                {
                    combinedSource = activeItems;
                    combinedActiveItems = new ActiveItemDefinition[activeItems.Length + ExpansionItemCatalog.Actives.Length];
                    Array.Copy(activeItems, combinedActiveItems, activeItems.Length);
                    Array.Copy(ExpansionItemCatalog.Actives, 0, combinedActiveItems, activeItems.Length, ExpansionItemCatalog.Actives.Length);
                }
                return combinedActiveItems;
#endif
            }
        }

        internal ActiveItemDefinition FindActive(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (var item in ActiveItems)
                if (item != null && item.Id == id)
                    return item;
            return null;
        }

        internal ActiveItemDefinition PickActive(int seed, int contentSeed, ActiveItemSource source, HashSet<string> excluded)
            => PickActiveExpansion(seed, contentSeed, source, excluded, 0);

        internal ActiveItemDefinition PickActiveExpansion(int seed, int contentSeed, ActiveItemSource source,
            HashSet<string> excluded, int tier)
        {
            ActiveItemDefinition best = null;
            uint score = 0;
            uint index = 0;
            foreach (var item in tier <= 0 ? activeItems : ActiveItems)
            {
                uint roll = Hash(unchecked((uint)seed ^ (uint)contentSeed ^ (++index * 0x9E3779B9u)));
                if (item == null || string.IsNullOrEmpty(item.Id) || excluded.Contains(item.Id) || !item.AvailableFrom(source) ||
                    !ExpansionItemCatalog.Available(item.Id, tier) || best != null && roll <= score)
                    continue;
                best = item;
                score = roll;
            }
            return best;
        }

        internal IEnumerable<CatalogPickup> Entries()
        {
            foreach (CatalogPickup item in BaseEntries())
                yield return item;
            foreach (CatalogPickup item in ExpansionItemCatalog.Entries())
                yield return item;
        }

        internal IEnumerable<CatalogPickup> BaseEntries()
        {
            yield return feedback;
            yield return delay;
            yield return chorus;
            yield return secondVoice;
            yield return distortion;
            yield return overdrive;
            yield return sisterGift;
            yield return lastCookie;
            yield return octaver;
            yield return resonance;
            yield return brokenSpeaker;
            yield return mothersSweater;
            yield return oldBackpack;
            yield return looseTooth;
            yield return fuzz;
            yield return mute;
            yield return brokenJaw;
            yield return unstableFrequency;
            yield return unsentMessage;
            yield return notGoodEnough;
            yield return whiteNoise;
            yield return screamingInside;
            yield return tinnitus;
            yield return familyPortrait;
            yield return perfectChild;
            yield return emptyChair;
            yield return brokenGlasses;
            yield return independence;
            yield return happyBirthday;
            yield return childhoodPhotograph;
        }

        internal Sprite OldBackpackIcon => oldBackpack != null ? oldBackpack.Icon : null;

        public Sprite SisterGiftIcon => sisterGift != null ? sisterGift.Icon : null;

        public bool Ready => feedback != null && feedback.ItemId == "feedback" &&
            delay != null && delay.ItemId == "delay";

        // Independent of the layout generator and of the order rooms are visited.
        public CatalogPickup Pick(int seed, bool treasure)
        {
            uint mixed = unchecked((uint)seed * 2654435761u);
            bool primaryInTreasure = (mixed & 0x80000000u) != 0;
            if (((uint)seed & 16u) != 0 && TryMixed(seed, out var first, out var second))
                return treasure ? first : second;
            uint kit = (uint)seed % 16u / 4u;
            if (kit == 3u && sisterGift != null && lastCookie != null &&
                sisterGift.ItemId == "sister_gift" && lastCookie.ItemId == "last_cookie")
                return treasure == primaryInTreasure ? sisterGift : lastCookie;
            if (kit == 2u && distortion != null && overdrive != null &&
                distortion.ItemId == "distortion" && overdrive.ItemId == "overdrive")
                return treasure == primaryInTreasure ? distortion : overdrive;
            if (kit == 1u && chorus != null && secondVoice != null &&
                chorus.ItemId == "chorus" && secondVoice.ItemId == "second_voice")
                return treasure == primaryInTreasure ? chorus : secondVoice;
            return treasure == primaryInTreasure ? feedback : delay;
        }

        private const int BaseRareCount = 8;
        private CatalogPickup BaseRareOffer(int index) => index switch
        {
            0 => tinnitus, 1 => perfectChild, 2 => independence, 3 => happyBirthday,
            4 => screamingInside, 5 => childhoodPhotograph, 6 => notGoodEnough, 7 => emptyChair,
            _ => null
        };

        internal bool IsRarePassive(CatalogPickup item)
        {
            if (item == null || string.IsNullOrEmpty(item.ItemId))
                return false;
            for (int i = 0; i < BaseRareCount; i++)
            {
                CatalogPickup rare = BaseRareOffer(i);
                // An authored asset and its instantiated pickup must resolve to the same pool.
                if (rare != null && rare.ItemId == item.ItemId)
                    return true;
            }
            return ExpansionItemCatalog.IsRarePassive(item.ItemId);
        }

        // Deterministic independent draw. Reserve one rare option for each slot even if
        // only one slot rolls rare or they are found in a different order.
        internal CatalogPickup PickRareBonus(int seed, bool treasure, PlayerCombat hero = null)
        {
            var normalTreasure = Pick(seed, true);
            var normalCombat = Pick(seed, false);
            CatalogPickup RareFor(uint salt, CatalogPickup excluded)
            {
                CatalogPickup best = null;
                uint score = 0;
                for (int i = 0; i < BaseRareCount; i++)
                {
                    var item = BaseRareOffer(i);
                    if (item == null || item.ItemId == normalTreasure?.ItemId ||
                        item.ItemId == normalCombat?.ItemId || item.ItemId == excluded?.ItemId ||
                        hero?.OwnsItem(item.ItemId) == true)
                        continue;
                    uint rank = Hash(unchecked((uint)seed ^ salt ^ (uint)(i + 1) * 0x9E3779B9u));
                    if (best == null || rank > score)
                    {
                        best = item;
                        score = rank;
                    }
                }
                return best;
            }
            var treasureRare = RareFor(0x84A8E8A7u, null);
            return treasure ? treasureRare : RareFor(0x29BD579Fu, treasureRare);
        }

        internal CatalogPickup PickAvailableCommon(int seed, int contentSeed, bool treasure, PlayerCombat hero)
        {
            CatalogPickup planned = Pick(seed, treasure);
            if (planned == null || hero == null ||
                (!hero.OwnsItem(planned.ItemId) && !IsRarePassive(planned)))
                return planned;

            string reserved = Pick(seed, !treasure)?.ItemId;
            CatalogPickup best = null;
            uint score = 0;
            foreach (CatalogPickup item in BaseEntries())
            {
                if (item == null || item.ItemId == reserved || IsRarePassive(item) || hero.OwnsItem(item.ItemId))
                    continue;

                uint salt = treasure ? 0x18CD434Du : 0x01E863ABu;
                foreach (char character in item.ItemId)
                    salt = unchecked((salt ^ character) * 16777619u);
                uint rank = ExpansionItemCatalog.Roll(seed, contentSeed, salt);
                if (best == null || rank > score)
                {
                    best = item;
                    score = rank;
                }
            }
            return best;
        }

        internal CatalogPickup PickChallenge(int seed, PlayerCombat hero = null)
        {
            var treasure = Pick(seed, true);
            var combat = Pick(seed, false);
            CatalogPickup chosen = null;
            uint best = 0;
            uint index = 0;
            foreach (var item in BaseEntries())
            {
                uint roll = Hash(unchecked((uint)seed + ++index * 0x9E3779B9u));
                if (item == null || item == octaver || item == resonance || item == brokenSpeaker || item == mothersSweater || item == oldBackpack ||
                    item == looseTooth || item == fuzz || item == mute || item == brokenJaw || item == unstableFrequency || item == unsentMessage || item == notGoodEnough || item == whiteNoise || item == screamingInside ||
                    item == tinnitus || item == familyPortrait || item == perfectChild || item == emptyChair || item == brokenGlasses || item == independence || item == happyBirthday || item == childhoodPhotograph ||
                    item.ItemId == treasure?.ItemId || item.ItemId == combat?.ItemId ||
                    hero?.OwnsItem(item.ItemId) == true || chosen != null && roll <= best)
                    continue;
                best = roll;
                chosen = item;
            }
            return chosen;
        }

        internal CatalogPickup PickBargain(int seed, PlayerCombat hero = null)
        {
            var treasure = Pick(seed, true);
            var combat = Pick(seed, false);
            var trial = PickChallenge(seed);
            bool Available(CatalogPickup item) => item != null &&
                item.ItemId != treasure?.ItemId && item.ItemId != combat?.ItemId && item.ItemId != trial?.ItemId &&
                hero?.OwnsItem(item.ItemId) != true;

            // Prefer a tangible scream upgrade over consumables or leftover support items.
            if (Available(overdrive)) return overdrive;
            if (Available(distortion)) return distortion;
            if (Available(chorus)) return chorus;
            if (Available(feedback)) return feedback;
            if (Available(secondVoice)) return secondVoice;
            if (Available(delay)) return delay;
            return null;
        }

        internal bool TryPickChoice(int seed, PlayerCombat hero, out CatalogPickup first, out CatalogPickup second)
        {
            var treasure = Pick(seed, true);
            var battle = Pick(seed, false);
            var trial = PickChallenge(seed);
            var bargain = PickBargain(seed);
            first = null;
            second = null;
            uint firstRoll = 0, secondRoll = 0, index = 0;
            foreach (var candidate in BaseEntries())
            {
                uint roll = Hash(unchecked((uint)seed ^ (++index * 0xF53C6D13u)));
                if (candidate == null || candidate == octaver || candidate == resonance || candidate == brokenSpeaker ||
                    candidate == mothersSweater || candidate == oldBackpack || candidate == looseTooth || candidate == fuzz || candidate == mute ||
                    candidate == brokenJaw || candidate == unstableFrequency || candidate == unsentMessage || candidate == notGoodEnough || candidate == whiteNoise || candidate == screamingInside ||
                    candidate == tinnitus || candidate == familyPortrait || candidate == perfectChild || candidate == emptyChair || candidate == brokenGlasses || candidate == independence || candidate == happyBirthday || candidate == childhoodPhotograph ||
                    candidate.ItemId == treasure?.ItemId ||
                    candidate.ItemId == battle?.ItemId || candidate.ItemId == trial?.ItemId ||
                    candidate.ItemId == bargain?.ItemId || hero.OwnsItem(candidate.ItemId))
                    continue;
                if (first == null || roll > firstRoll)
                {
                    second = first;
                    secondRoll = firstRoll;
                    first = candidate;
                    firstRoll = roll;
                }
                else if (second == null || roll > secondRoll)
                {
                    second = candidate;
                    secondRoll = roll;
                }
            }
            return first != null && second != null && first.ItemId != second.ItemId;
        }

        private bool TryMixed(int seed, out CatalogPickup first, out CatalogPickup second)
        {
            uint rules = (uint)seed;
            MixedEntry a = Roll(Hash(rules ^ 0x9E3779B9u), default, rules);
            MixedEntry b = a.pickup != null ? Roll(Hash(rules ^ 0x243F6A88u), a, rules) : default;
            first = a.pickup;
            second = b.pickup;
            return first != null && second != null;
        }

        private MixedEntry Roll(uint hash, MixedEntry excluded, uint rules)
        {
            int total = 0;
            foreach (MixedEntry entry in mixedPool)
                if (Eligible(entry, excluded, rules))
                    total += Mathf.Clamp(entry.weight, 0, 100);
            if (total <= 0)
                return default;
            int roll = (int)(hash % (uint)total);
            foreach (MixedEntry entry in mixedPool)
            {
                if (!Eligible(entry, excluded, rules))
                    continue;
                roll -= Mathf.Clamp(entry.weight, 0, 100);
                if (roll < 0)
                    return entry;
            }
            return default;
        }

        private bool Eligible(MixedEntry entry, MixedEntry excluded, uint rules) =>
            entry.pickup != null && entry.weight > 0 &&
            ((rules & 32u) != 0 || entry.pickup != octaver) &&
            ((rules & 64u) != 0 || entry.pickup != resonance) &&
            ((rules & 128u) != 0 || entry.pickup != brokenSpeaker) &&
            ((rules & 512u) != 0 || entry.pickup != mothersSweater) &&
            ((rules & 1024u) != 0 || entry.pickup != oldBackpack) &&
            ((rules & 2048u) != 0 || entry.pickup != looseTooth) &&
            ((rules & 4096u) != 0 || entry.pickup != fuzz) &&
            ((rules & 8192u) != 0 || entry.pickup != mute) &&
            ((rules & 16384u) != 0 || entry.pickup != brokenJaw) &&
            ((rules & 32768u) != 0 || entry.pickup != unstableFrequency) &&
            ((rules & 65536u) != 0 || entry.pickup != unsentMessage) &&
            ((rules & 131072u) != 0 || entry.pickup != notGoodEnough) &&
            ((rules & 262144u) != 0 || entry.pickup != whiteNoise) &&
            ((rules & 524288u) != 0 || entry.pickup != screamingInside) &&
            ((rules & 1048576u) != 0 || entry.pickup != tinnitus) &&
            ((rules & 2097152u) != 0 || entry.pickup != familyPortrait) &&
            ((rules & 4194304u) != 0 || entry.pickup != perfectChild) &&
            ((rules & 8388608u) != 0 || entry.pickup != emptyChair) &&
            ((rules & 16777216u) != 0 || entry.pickup != brokenGlasses) &&
            ((rules & 33554432u) != 0 || entry.pickup != independence) &&
            ((rules & 67108864u) != 0 || entry.pickup != happyBirthday) &&
            ((rules & 134217728u) != 0 || entry.pickup != childhoodPhotograph) &&
            (excluded.pickup == null ||
                entry.group != excluded.group && !string.Equals(entry.pickup.ItemId, excluded.pickup.ItemId,
                    StringComparison.Ordinal));

        private static uint Hash(uint value)
        {
            unchecked
            {
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                return value ^ (value >> 16);
            }
        }
    }
}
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

        [Serializable]
        private struct MixedEntry
        {
            public CatalogPickup pickup;
            [Range(0, 3)] public int group;
            [Range(0, 100)] public int weight;
        }

        [SerializeField] private MixedEntry[] mixedPool = Array.Empty<MixedEntry>();

        internal IEnumerable<CatalogPickup> Entries()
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

        internal CatalogPickup PickChallenge(int seed, PlayerCombat hero = null)
        {
            var treasure = Pick(seed, true);
            var combat = Pick(seed, false);
            CatalogPickup chosen = null;
            uint best = 0;
            uint index = 0;
            foreach (var item in Entries())
            {
                uint roll = Hash(unchecked((uint)seed + ++index * 0x9E3779B9u));
                if (item == null || item == octaver || item == resonance || item == brokenSpeaker || item == mothersSweater || item == oldBackpack ||
                    item == looseTooth ||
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
            foreach (var candidate in Entries())
            {
                uint roll = Hash(unchecked((uint)seed ^ (++index * 0xF53C6D13u)));
                if (candidate == null || candidate == octaver || candidate == resonance || candidate == brokenSpeaker ||
                    candidate == mothersSweater || candidate == oldBackpack || candidate == looseTooth ||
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
            ((rules & 2048u) != 0 || entry.pickup != looseTooth) && (excluded.pickup == null ||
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
using System;
using FamilyPortrait.Floors;
using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Enemies
{
    internal enum EnemyVariant { None, Aggressive, Unstable, Resonant, Armored, Infected, Elite }

    internal static class EnemyVariantRules
    {
        internal static EnemyVariant ForSpawn(FloorLayout floor, FloorRoom room, Stage02Enemy[] roster, int slot)
        {
            if (floor == null || room == null || roster == null || slot < 0 || slot >= roster.Length ||
                room.Id != ChosenRoom(floor))
                return EnemyVariant.None;
            var size = room.Template.RoomSize;
            int budget = Mathf.Clamp(2 + room.Template.Difficulty, 2, size.x * size.y < 150f ? 3 : 4);
            var first = roster[0].EnemyType;
            Kind? second = roster.Length > 1 ? roster[1].EnemyType : null;
            return ForEncounter(unchecked((uint)room.ContentSeed), room.Depth, size.x * size.y,
                budget, first, second, slot);
        }

        private static int ChosenRoom(FloorLayout floor)
        {
            if (floor.UsedFallback || !ShouldRoll(unchecked((uint)floor.Seed)))
                return -1;
            uint score = 0u;
            int selected = -1;
            foreach (var room in floor.Rooms)
            {
                if (room.Kind != RoomKind.Combat || room.Depth < 2)
                    continue;
                var size = room.Template.RoomSize;
                if (size.x < 9f || size.y < 8f || Narrow(room, size) ||
                    room.Template.Difficulty < 1)
                    continue; // Never add a hazard variant in the cramped opening corridors.
                uint candidate = Mix(unchecked((uint)room.ContentSeed) ^ 0x7d000ffd);
                if (selected < 0 || candidate > score || candidate == score && room.Id < selected)
                {
                    score = candidate;
                    selected = room.Id;
                }
            }
            return selected;
        }

        private static bool Narrow(FloorRoom room, Vector2 size)
        {
            string id = room.Template.Identifier;
            return size.x * size.y < 150f || id == "wardrobes" || id.StartsWith("hall-", StringComparison.Ordinal) ||
                id.StartsWith("storage-", StringComparison.Ordinal);
        }

        internal static bool ShouldRoll(uint floorSeed) => Mix(floorSeed ^ 0xccbf1u) % 100u < 69u;

        internal static EnemyVariant ForEncounter(uint seed, int depth, float area, int budget,
            Kind first, Kind? second, int slot)
        {
            if (depth < 2 || area < 124f || slot < 0 || slot > 1 || slot == 1 && !second.HasValue)
                return EnemyVariant.None;
            int spare = budget - Price(first) - (second.HasValue ? Price(second.Value) : 0);
            if (spare < 1)
                return EnemyVariant.None;
            int startSlot = second.HasValue ? (int)(Mix(seed ^ 0xbe97d1u) & 1u) : 0;
            for (int attempt = 0; attempt < (second.HasValue ? 2 : 1); ++attempt)
            {
                int candidateSlot = startSlot ^ attempt;
                Kind kind = candidateSlot == 0 ? first : second.Value;
                uint typeRoll = Mix(seed ^ (0x4ab0261u * (uint)(candidateSlot + 1)));
                for (int offset = 0; offset < 6; offset++)
                {
                    var variant = (EnemyVariant)(1 + (int)((typeRoll + (uint)offset) % 6u));
                    if (!Allowed(variant, kind, depth, area, spare, second.HasValue))
                        continue;
                    return slot == candidateSlot ? variant : EnemyVariant.None;
                }
            }
            return EnemyVariant.None;
        }

        private static bool Allowed(EnemyVariant variant, Kind kind, int depth, float area, int spare, bool pair) => variant switch
        {
            EnemyVariant.Aggressive => kind is Kind.Whisper or Kind.Crawler or Kind.Toy,
            EnemyVariant.Unstable => true,
            EnemyVariant.Resonant => !pair && (kind is Kind.Watcher or Kind.Whisper),
            EnemyVariant.Armored => kind is Kind.Whisper or Kind.Toy or Kind.Tantrum,
            EnemyVariant.Infected => area >= 146f && kind is (Kind.Crawler or Kind.Toy or Kind.Tantrum),
            EnemyVariant.Elite => !pair && spare >= 2 && depth >= 4 && area >= 156f &&
                kind is (Kind.Whisper or Kind.Watcher),
            _ => false
        };

        // Same base prices as EnemyEncounter; a variant spends one remaining point, elite two.
        private static int Price(Kind kind) => kind switch { Kind.Whisper => 1, Kind.Mockery => 3, _ => 2 };

        internal static float ArmorScale(Vector3 forward, Vector3 incoming)
        {
            forward.y = incoming.y = 0f;
            return incoming.sqrMagnitude > .0001f &&
                Vector3.Dot(forward.normalized, -incoming.normalized) >= .53f ? .45f : 1f;
        }

        private static uint Mix(uint value)
        {
            value ^= value >> 16;
            value = unchecked(value * 0x7feb352du);
            value ^= value >> 15;
            value = unchecked(value * 0x846ca68bu);
            return value ^ (value >> 16);
        }
    }
}

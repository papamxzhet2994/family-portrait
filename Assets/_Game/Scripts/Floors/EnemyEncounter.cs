using System;
using FamilyPortrait.Enemies;
using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Floors
{
    internal static class EnemyEncounter
    {
        private readonly struct Group
        {
            public readonly Kind First;
            public readonly Kind? Second;
            public readonly int Cost;

            public Group(Kind first, Kind? second = null)
            {
                First = first;
                Second = second;
                Cost = Price(first) + (second.HasValue ? Price(second.Value) : 0);
            }
        }

        private static readonly Group[] Hall =
        {
            new(Kind.Whisper), new(Kind.Crawler), new(Kind.Tantrum),
            new(Kind.Crawler, Kind.Whisper), new(Kind.Whisper, Kind.Watcher)
        };
        private static readonly Group[] Cluttered =
        {
            new(Kind.Tantrum), new(Kind.Whisper), new(Kind.Toy),
            new(Kind.Whisper, Kind.Toy), new(Kind.Whisper, Kind.Tantrum)
        };
        private static readonly Group[] Toys =
        {
            new(Kind.Toy), new(Kind.Crawler), new(Kind.Tantrum),
            new(Kind.Whisper, Kind.Toy), new(Kind.Toy, Kind.Crawler), new(Kind.Tantrum, Kind.Toy)
        };
        private static readonly Group[] Screens =
        {
            new(Kind.Watcher), new(Kind.Mockery), new(Kind.Tantrum),
            new(Kind.Watcher, Kind.Whisper), new(Kind.Watcher, Kind.Tantrum), new(Kind.Mockery, Kind.Whisper)
        };
        private static readonly Group[] Reception =
        {
            new(Kind.Mockery), new(Kind.Watcher), new(Kind.Toy), new(Kind.Tantrum),
            new(Kind.Mockery, Kind.Whisper), new(Kind.Crawler, Kind.Watcher), new(Kind.Toy, Kind.Watcher),
            new(Kind.Tantrum, Kind.Crawler)
        };

        internal static Stage02Enemy[] Select(FloorRoom room, Stage02Enemy[] roster)
        {
            int spawnCount = room.Template.EnemySpawns.Length;
            if (spawnCount == 0 || roster == null)
                return Array.Empty<Stage02Enemy>();
            Stage02Enemy whisper = Find(roster, Kind.Whisper);
            if (room.Depth == 1 && whisper != null)
                return new[] { whisper };

            string id = room.Template.Identifier;
            bool narrow = id.StartsWith("storage-", StringComparison.Ordinal) ||
                id.StartsWith("hall-", StringComparison.Ordinal) || id == "wardrobes" ||
                room.Template.RoomSize.x * room.Template.RoomSize.y < 150f;
            Group[] groups = id switch
            {
                _ when id.StartsWith("hall-", StringComparison.Ordinal) => Hall,
                _ when id.StartsWith("storage-", StringComparison.Ordinal) || id == "wardrobes" => Cluttered,
                _ when id.StartsWith("playroom-", StringComparison.Ordinal) || id.StartsWith("toys-", StringComparison.Ordinal) => Toys,
                _ when id.StartsWith("televisions-", StringComparison.Ordinal) => Screens,
                _ => Reception
            };
            int budget = Mathf.Clamp(2 + room.Template.Difficulty, 2, narrow ? 3 : 4);
            uint seed = unchecked((uint)room.ContentSeed);
            bool usePair = spawnCount >= 2 && (room.Depth >= 4 || room.Depth == 3 && (Mix(seed) & 3u) != 0u);
            if (usePair && Choose(groups, roster, budget, true, seed) is Group pair)
                return new[] { Find(roster, pair.First), Find(roster, pair.Second.Value) };
            if (Choose(groups, roster, budget, false, seed) is Group solo)
                return new[] { Find(roster, solo.First) };
            Stage02Enemy fallback = null;
            int cheapest = budget + 1;
            foreach (Stage02Enemy enemy in roster)
            {
                if (enemy == null || Price(enemy.EnemyType) >= cheapest)
                    continue;
                fallback = enemy;
                cheapest = Price(enemy.EnemyType);
            }
            return fallback != null ? new[] { fallback } : Array.Empty<Stage02Enemy>();
        }

        private static Group? Choose(Group[] groups, Stage02Enemy[] roster, int budget, bool paired, uint seed)
        {
            Group? choice = null;
            uint best = 0u;
            for (int i = 0; i < groups.Length; i++)
            {
                Group group = groups[i];
                if (group.Second.HasValue != paired || group.Cost > budget || Find(roster, group.First) == null ||
                    group.Second is Kind second && Find(roster, second) == null)
                    continue;
                uint roll = Mix(unchecked(seed + 0x9e3779b9u * (uint)(i + 1)));
                if (!choice.HasValue || roll > best)
                {
                    choice = group;
                    best = roll;
                }
            }
            return choice;
        }

        // Start the opener in view of the entrance's lane and put a partner on another approach.
        // Authored positions still own furniture clearance and spawn height.
        internal static Vector2Int SelectAnchors(FloorRoom room, int entryIndex, int count)
        {
            var spawns = room.Template.EnemySpawns;
            uint seed = Mix(unchecked((uint)room.ContentSeed));
            int first = (int)(seed % (uint)spawns.Length);
            if (count == 1 && room.Depth > 1)
                return new Vector2Int(first, -1);

            Vector3 entry = room.Template.EntryPoints[entryIndex];
            entry.y = 0f;
            float nearest = (spawns[first] - entry).sqrMagnitude;
            uint bestLane = Mix(seed ^ (uint)first);
            for (int i = 0; i < spawns.Length; i++)
            {
                float distance = (spawns[i] - entry).sqrMagnitude;
                uint lane = Mix(seed ^ (uint)i);
                if (distance < nearest || Mathf.Approximately(distance, nearest) && lane > bestLane)
                {
                    nearest = distance;
                    first = i;
                    bestLane = lane;
                }
            }
            if (count == 1)
                return new Vector2Int(first, -1);

            Vector3 sideways = Vector3.Cross(Vector3.up, entry.normalized);
            int partner = -1;
            float widest = -1f;
            for (int i = 0; i < spawns.Length; i++)
            {
                if (i == first)
                    continue;
                Vector3 separation = spawns[i] - spawns[first];
                float spread = separation.sqrMagnitude + Mathf.Abs(Vector3.Dot(separation, sideways)) * 2f;
                if (spread > widest)
                {
                    widest = spread;
                    partner = i;
                }
            }
            return new Vector2Int(first, partner);
        }

        internal static float OpeningDelay(Kind partner) => partner switch
        {
            Kind.Crawler => 1.18f,
            Kind.Whisper => .86f,
            Kind.Tantrum => .74f,
            Kind.Toy => .48f,
            _ => .62f
        };

        private static int Price(Kind kind) => kind switch
        {
            Kind.Whisper => 1,
            Kind.Mockery => 3,
            _ => 2
        };

        private static Stage02Enemy Find(Stage02Enemy[] roster, Kind kind)
        {
            foreach (Stage02Enemy enemy in roster)
                if (enemy != null && enemy.EnemyType == kind)
                    return enemy;
            return null;
        }

        private static uint Mix(uint seed)
        {
            seed ^= seed >> 16;
            seed = unchecked(seed * 0x7feb352du);
            seed ^= seed >> 15;
            return seed;
        }
    }
}

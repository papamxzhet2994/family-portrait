using System;
using FamilyPortrait.Enemies;
using FamilyPortrait.Difficulty;
using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Floors
{
    internal enum EncounterStyle { Group, Waves, Ambush, Elite }

    internal static partial class EnemyEncounter
    {
        internal sealed class Plan
        {
            internal EncounterStyle Style;
            internal int Budget;
            internal Kind[] Roster;
            internal EnemyVariant[] Variants;
            internal int FirstWaveSize;
            internal bool IsMinorPack;
            internal float HealthScale = 1f;
            internal Plan SpaceFallback;

            internal Plan Slice(int start, int count) => new()
            {
                Style = Style, Budget = Budget, HealthScale = HealthScale,
                Roster = Roster.AsSpan(start, count).ToArray(),
                Variants = Variants.AsSpan(start, count).ToArray()
            };
        }

        private readonly struct Group
        {
            public readonly Kind First;
            public readonly Kind? Second;

            public Group(Kind first, Kind? second = null)
            {
                First = first;
                Second = second;
            }

            public int Key => Second.HasValue ?
                16 + Math.Min((int)First, (int)Second.Value) * 8 + Math.Max((int)First, (int)Second.Value) : (int)First;

            public Kind[] ToArray() => Second.HasValue ? new[] { First, Second.Value } : new[] { First };
        }

        private static readonly Group[] Hall =
        {
            new(Kind.Whisper), new(Kind.Crawler), new(Kind.Tantrum),
            new(Kind.Crawler, Kind.Whisper), new(Kind.Whisper, Kind.Watcher), new(Kind.Crawler, Kind.Tantrum)
        };
        private static readonly Group[] Cluttered =
        {
            new(Kind.Tantrum), new(Kind.Whisper), new(Kind.Toy),
            new(Kind.Whisper, Kind.Toy), new(Kind.Whisper, Kind.Tantrum), new(Kind.Crawler, Kind.Toy)
        };
        private static readonly Group[] Toys =
        {
            new(Kind.Toy), new(Kind.Crawler), new(Kind.Tantrum),
            new(Kind.Whisper, Kind.Toy), new(Kind.Toy, Kind.Crawler), new(Kind.Tantrum, Kind.Toy), new(Kind.Crawler, Kind.Whisper)
        };
        private static readonly Group[] Screens =
        {
            new(Kind.Watcher), new(Kind.Mockery), new(Kind.Tantrum),
            new(Kind.Watcher, Kind.Whisper), new(Kind.Watcher, Kind.Tantrum), new(Kind.Mockery, Kind.Whisper), new(Kind.Watcher, Kind.Crawler)
        };
        private static readonly Group[] Reception =
        {
            new(Kind.Mockery), new(Kind.Watcher), new(Kind.Toy), new(Kind.Tantrum),
            new(Kind.Mockery, Kind.Whisper), new(Kind.Crawler, Kind.Watcher), new(Kind.Toy, Kind.Watcher),
            new(Kind.Tantrum, Kind.Crawler), new(Kind.Whisper, Kind.Toy), new(Kind.Crawler, Kind.Whisper)
        };

        internal static Plan[] PlanFloor(FloorLayout floor, Stage02Enemy[] roster, EncounterTuning tuning) =>
            PlanFloorWithModifiers(floor, roster, tuning, FloorModifier.None, 0);

        internal static Plan[] PlanFloorWithModifiers(FloorLayout floor, Stage02Enemy[] roster, EncounterTuning tuning,
            FloorModifier modifiers, int pressure) =>
            PlanFloorForGeometry(floor, roster, tuning, modifiers, pressure, null);

        internal static Plan[] PlanFloorForGeometry(FloorLayout floor, Stage02Enemy[] roster, EncounterTuning tuning,
            FloorModifier modifiers, int pressure, Func<FloorRoom, Vector2> effectiveSize,
            DifficultyDefinition difficulty = null)
        {
            bool mixed = difficulty?.EarlierMixedGroups == true;
            int extraElite = difficulty?.EliteChanceBonus ?? 0;
            int extraSpecial = difficulty?.SpecialChanceBonus ?? 0;
            int eliteRoomLimit = difficulty?.EliteRoomLimit ?? 1;
            bool varied = effectiveSize != null;
            bool strange = (modifiers & FloorModifier.BrokenReality) != 0;
            bool quiet = (modifiers & FloorModifier.QuietDay) != 0;
            if ((modifiers & FloorModifier.FamilyPressure) == 0)
                pressure = 0;
            pressure = Mathf.Clamp(pressure, 0, 2);
            var result = new Plan[floor.Rooms.Count];
            int minimumEnemyCost = int.MaxValue;
            foreach (var prefab in roster)
                if (prefab != null)
                    minimumEnemyCost = Mathf.Min(minimumEnemyCost, tuning.Cost((int)prefab.EnemyType));
            int bossDepth = 4;
            foreach (var room in floor.Rooms)
                if (room.Kind == RoomKind.Boss)
                    bossDepth = room.Depth;
            var ordered = new System.Collections.Generic.List<FloorRoom>();
            foreach (var room in floor.Rooms)
                if (room.Kind == RoomKind.Combat)
                    ordered.Add(room);
            ordered.Sort((a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : a.Id.CompareTo(b.Id));

            var seen = new System.Collections.Generic.Dictionary<int, int>();
            int specials = 0;
            int eliteRooms = 0;
            foreach (var room in ordered)
            {
                string id = room.Template.Identifier;
                Vector2 dimensions = effectiveSize?.Invoke(room) ?? room.Template.RoomSize;
                float area = dimensions.x * dimensions.y;
                float shortSide = Mathf.Min(dimensions.x, dimensions.y);
                bool danger = room.Id == floor.Routes.DangerRoomId;
                bool corridor = varied && shortSide <= 9.3f && Mathf.Max(dimensions.x, dimensions.y) >= shortSide * 1.50f;
                bool screens = id.StartsWith("televisions-", StringComparison.Ordinal);
                bool narrow = id.StartsWith("storage-", StringComparison.Ordinal) ||
                    id.StartsWith("hall-", StringComparison.Ordinal) || id == "wardrobes" || corridor || area < 150f;
                Group[] groups = id switch
                {
                    _ when id.StartsWith("hall-", StringComparison.Ordinal) => Hall,
                    _ when id.StartsWith("storage-", StringComparison.Ordinal) || id == "wardrobes" => Cluttered,
                    _ when id.StartsWith("playroom-", StringComparison.Ordinal) || id.StartsWith("toys-", StringComparison.Ordinal) => Toys,
                    _ when screens => Screens,
                    _ => Reception
                };

                uint seed = Mix(unchecked((uint)floor.Seed) ^ unchecked((uint)room.ContentSeed));
                float depth = Mathf.InverseLerp(2f, Mathf.Max(4, bossDepth), room.Depth);
                int extraBudget = room.Depth >= 3 && !narrow ? pressure + (strange && !screens ? 1 : 0) +
                    (difficulty?.EncounterBudgetBonus ?? 0) : 0;
                if (mixed && !narrow && !screens && room.Depth == 2)
                    extraBudget++;
                int budget = room.Depth == 1 ? tuning.Cost((int)Kind.Whisper) : Mathf.Clamp(
                    Mathf.RoundToInt(Mathf.Lerp(tuning.EarlyBudget, tuning.LateBudget, depth)) +
                    (room.Depth >= 3 && room.Template.Difficulty >= 2 ? 1 : 0) + extraBudget, 2,
                    narrow ? tuning.CrampedBudget : Mathf.Min(8, tuning.LateBudget + extraBudget));
                if (minimumEnemyCost != int.MaxValue && Find(roster, Kind.Whisper) == null)
                    budget = Mathf.Max(budget, minimumEnemyCost);
                if (danger && room.Depth > 1)
                    budget = Mathf.Min(8, budget + (narrow ? 1 : 2));
                var style = EncounterStyle.Group;
                bool special = !quiet && !narrow && !screens && room.Depth >= 3 &&
                    room.Template.EnemySpawns.Length >= 2 &&
                    specials < Mathf.Min(4, tuning.MaxSpecialRooms + (strange ? 1 : 0) + (extraSpecial > 0 ? 1 : 0));
                if (danger && room.Depth > 1 && room.Template.EnemySpawns.Length >= 2)
                    style = EncounterStyle.Waves;
                else if (special && eliteRooms < eliteRoomLimit && room.Depth >= (extraElite > 0 ? 3 : 4) &&
                    Mix(seed ^ 0x7aa31u) % 100 < Mathf.Min(extraElite > 0 ? 74 : 58,
                        tuning.EliteChance + extraElite + (strange ? 17 : 0)))
                    style = EncounterStyle.Elite;
                else if (special && Mix(seed ^ 0x31a62u) % 100 < Mathf.Min(100, tuning.SpecialChance + extraSpecial + (strange ? 32 : 0)))
                    style = room.Template.EnemySpawns.Length >= 3 && (seed & 1u) == 0
                        ? EncounterStyle.Waves : EncounterStyle.Ambush;

                Kind[] kinds;
                if (room.Depth == 1 && Find(roster, Kind.Whisper) != null)
                    kinds = new[] { Kind.Whisper };
                else if (style == EncounterStyle.Elite && ChooseElite(roster, tuning, budget, seed) is Kind elite)
                    kinds = new[] { elite };
                else
                {
                    if (style == EncounterStyle.Elite)
                        style = EncounterStyle.Group;
                    bool pair = room.Template.EnemySpawns.Length >= 2 && budget >= 3 &&
                        (danger && room.Depth > 1 || !quiet && room.Depth >= (mixed && !narrow ? 2 : 3) &&
                         (!screens || room.Depth >= 4) && (!corridor || room.Depth >= 4));
                    Group? candidate = pair ? Choose(groups, roster, tuning, budget, true, seed, seen, varied, mixed) : null;
                    candidate ??= Choose(groups, roster, tuning, budget, false, seed, seen, varied);
                    if (candidate.HasValue)
                        kinds = candidate.Value.ToArray();
                    else
                    {
                        var backup = Cheapest(roster, tuning, budget);
                        kinds = backup != null ? new[] { backup.EnemyType } : Array.Empty<Kind>();
                    }
                    if (style == EncounterStyle.Waves && kinds.Length == 2)
                    {
                        // Only the second wave can add a third enemy, and only if affordable.
                        int spare = budget - Cost(kinds, tuning);
                        var reserve = !quiet && kinds[0] != Kind.Whisper && kinds[1] != Kind.Whisper &&
                            Find(roster, Kind.Whisper) != null && spare >= tuning.Cost((int)Kind.Whisper);
                        if (reserve)
                            kinds = new[] { kinds[0], kinds[1], Kind.Whisper };
                    }
                    if (kinds.Length < 2)
                        style = EncounterStyle.Group;
                }

                if (style != EncounterStyle.Group)
                    specials++;
                if (style == EncounterStyle.Elite)
                    eliteRooms++;
                if (kinds.Length > 0)
                {
                    var key = new Group(kinds[0], kinds.Length > 1 ? (Kind?)kinds[1] : null).Key;
                    seen.TryGetValue(key, out int times);
                    seen[key] = times + 1;
                }
                var variants = new EnemyVariant[kinds.Length];
                if (style == EncounterStyle.Elite)
                    variants[0] = EnemyVariant.Elite;
                else if (!quiet && style == EncounterStyle.Group && !narrow && !screens && room.Depth >= 3 &&
                    kinds.Length > 0 && Mix(seed ^ 0x670adu) % 100 < (strange ? 73 : 34) + extraElite / 2)
                {
                    Kind? second = kinds.Length == 2 ? kinds[1] : null;
                    int scaledBudget = budget - Cost(kinds, tuning) + EnemyVariantRules.BaseCost(kinds[0]) +
                        (second.HasValue ? EnemyVariantRules.BaseCost(second.Value) : 0);
                    for (int i = 0; i < kinds.Length; i++)
                    {
                        var variant = EnemyVariantRules.ForModifiedEncounter(seed, room.Depth, area, scaledBudget,
                            kinds[0], second, i, preferRare: strange);
                        if (variant != EnemyVariant.Elite)
                            variants[i] = variant;
                    }
                }
                result[room.Id] = new Plan { Style = style, Budget = budget, Roster = kinds, Variants = variants };
            }
            return result;
        }

        private static Kind? ChooseElite(Stage02Enemy[] roster, EncounterTuning tuning, int budget, uint seed)
        {
            var preferred = (seed & 1) == 0 ? Kind.Whisper : Kind.Watcher;
            var other = preferred == Kind.Whisper ? Kind.Watcher : Kind.Whisper;
            if (tuning.Cost((int)preferred) + 2 <= budget && Find(roster, preferred) != null)
                return preferred;
            return tuning.Cost((int)other) + 2 <= budget && Find(roster, other) != null ? other : null;
        }

        private static int Cost(Kind[] actors, EncounterTuning tuning)
        {
            int sum = 0;
            foreach (var kind in actors)
                sum += tuning.Cost((int)kind);
            return sum;
        }

        private static Stage02Enemy Cheapest(Stage02Enemy[] roster, EncounterTuning tuning, int budget)
        {
            Stage02Enemy found = null;
            int price = budget + 1;
            foreach (var enemy in roster)
                if (enemy != null && tuning.Cost((int)enemy.EnemyType) < price)
                {
                    price = tuning.Cost((int)enemy.EnemyType);
                    found = enemy;
                }
            return found;
        }

        private static Group? Choose(Group[] groups, Stage02Enemy[] roster, EncounterTuning tuning,
            int budget, bool paired, uint seed, System.Collections.Generic.Dictionary<int, int> seen, bool varied,
            bool preferMixed = false)
        {
            Group? best = null;
            int score = int.MinValue;
            // Keep the original pools and weight/order when continuing a pre-format run.
            int count = varied ? groups.Length : groups == Reception ? groups.Length - 2 : groups.Length - 1;
            for (int i = 0; i < count; i++)
            {
                Group group = groups[i];
                int cost = tuning.Cost((int)group.First) +
                    (group.Second.HasValue ? tuning.Cost((int)group.Second.Value) : 0);
                if (group.Second.HasValue != paired || cost > budget || Find(roster, group.First) == null ||
                    group.Second is Kind second && Find(roster, second) == null)
                    continue;
                seen.TryGetValue(group.Key, out int repeats);
                int roll = (int)(Mix(unchecked(seed + 0x9e3779b9u * (uint)(i + 1))) % 100);
                // On Hard mix a ranged threat with a pursuer, without pairing two ranged enemies.
                int mixedPreference = preferMixed && group.Second.HasValue &&
                    Ranged(group.First) != Ranged(group.Second.Value) ? 78 : 0;
                int value = roll + mixedPreference + cost * (varied ? 7 : 16) - repeats * 130;
                if (value > score)
                {
                    score = value;
                    best = group;
                }
            }
            return best;
        }

        internal static bool Ranged(Kind kind) => kind is Kind.Watcher or Kind.Mockery or Kind.Hollow or Kind.Reflection or Kind.Spitter or Kind.Viewfinder;

        internal static Stage02Enemy Find(Stage02Enemy[] roster, Kind kind)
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

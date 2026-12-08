using System;
using System.Collections.Generic;

namespace FamilyPortrait.Floors
{
    // Bit positions are part of the save format. Append new values; never reuse an old one.
    [Flags]
    public enum FloorModifier
    {
        None = 0,
        LostMemories = 1 << 0,
        Paranoia = 1 << 1,
        BrokenReality = 1 << 2,
        EmptyPockets = 1 << 3,
        UnwantedAttention = 1 << 4,
        Insomnia = 1 << 5,
        FalseHope = 1 << 6,
        FamilyPressure = 1 << 7,
        GoodMemories = 1 << 8,
        LuckyChildhood = 1 << 9,
        QuietDay = 1 << 10,
        StrangeBirthday = 1 << 11
    }

    public enum FloorModifierTone { Curse, Boon, Neutral }

    public sealed class FloorModifierDefinition
    {
        public FloorModifier Id { get; }
        public string Title { get; }
        public string Description { get; }
        public FloorModifierTone Tone { get; }
        public int Weight { get; }
        public FloorModifier IncompatibleWith { get; }
        public bool CanComeFromMirror { get; }

        internal FloorModifierDefinition(FloorModifier id, string title, string description, FloorModifierTone tone,
            int weight, FloorModifier incompatibleWith = FloorModifier.None, bool mirror = true)
        {
            Id = id;
            Title = title;
            Description = description;
            Tone = tone;
            Weight = weight;
            IncompatibleWith = incompatibleWith;
            CanComeFromMirror = mirror && tone == FloorModifierTone.Curse;
        }
    }

    public static class FloorModifierRules
    {
#if UNITY_EDITOR
        public const string PreviewOverrideKey = "FamilyPortrait.FloorPreview.ModifierOverride";
#endif
        private const FloorModifierTone Curse = FloorModifierTone.Curse;
        private const FloorModifierTone Boon = FloorModifierTone.Boon;
        private const FloorModifierTone Neutral = FloorModifierTone.Neutral;

        public static IReadOnlyList<FloorModifierDefinition> Definitions { get; } =
            Array.AsReadOnly(new FloorModifierDefinition[]
            {
                new(FloorModifier.LostMemories, "Потерянные воспоминания", "Карта показывает пройденный путь, но скрывает неизвестные комнаты и часть значков.", Curse, 16),
                new(FloorModifier.Paranoia, "Паранойя", "В некоторых безопасных комнатах мелькают ложные тени. Они не атакуют.", Curse, 14),
                new(FloorModifier.BrokenReality, "Сломанная реальность", "Необычные встречи и редкие вариации врагов попадаются чаще.", Curse, 12, FloorModifier.QuietDay),
                new(FloorModifier.EmptyPockets, "Пустые карманы", "Меньше необязательной мелочи, но выше шанс редких предметов.", Curse, 12, FloorModifier.LuckyChildhood | FloorModifier.QuietDay),
                new(FloorModifier.UnwantedAttention, "Лишнее внимание", "Некоторые противники предупреждают о дополнительном залпе.", Curse, 13),
                new(FloorModifier.Insomnia, "Бессонница", "Враги быстрее действуют, но Адам чаще кричит.", Curse, 12, FloorModifier.QuietDay),
                new(FloorModifier.FalseHope, "Ложная надежда", "Часть находок выдаёт свои свойства только после подбора. Цена остаётся видна.", Curse, 13),
                new(FloorModifier.FamilyPressure, "Семейное давление", "У дальних боёв растёт давление, а за их первую зачистку дают больше.", Curse, 8, FloorModifier.QuietDay),
                new(FloorModifier.GoodMemories, "Хорошие воспоминания", "На этаже чаще попадаются полезные события и комнаты воспоминаний.", Boon, 32),
                new(FloorModifier.LuckyChildhood, "Счастливое детство", "Выше шанс редких находок в обычных фондах наград.", Boon, 30, FloorModifier.EmptyPockets),
                new(FloorModifier.QuietDay, "Тихий день", "В обычных боях меньше врагов, но необязательных ресурсов тоже меньше.", Neutral, 23,
                    FloorModifier.BrokenReality | FloorModifier.EmptyPockets | FloorModifier.Insomnia | FloorModifier.FamilyPressure),
                new(FloorModifier.StrangeBirthday, "Странный день рождения", "Больше необычных ответвлений и случайных событий.", Neutral, 15)
            });

        public static FloorModifierDefinition Find(FloorModifier flag)
        {
            foreach (var definition in Definitions)
                if (definition.Id == flag)
                    return definition;
            return null;
        }

        public static FloorModifier ActiveCurse(FloorModifier flags)
        {
            foreach (var definition in Definitions)
                if (definition.Tone == Curse && (flags & definition.Id) != 0)
                    return definition.Id;
            return FloorModifier.None;
        }

        public static bool IsValid(FloorModifier flags)
        {
            int curses = 0, others = 0;
            FloorModifier known = 0;
            foreach (var definition in Definitions)
            {
                known |= definition.Id;
                if ((flags & definition.Id) == 0)
                    continue;
                if ((flags & definition.IncompatibleWith) != 0)
                    return false;
                if (definition.Tone == Curse) curses++;
                else others++;
            }
            return (flags & ~known) == 0 && curses <= 1 && others <= 1;
        }

        public static bool IsValidCheckpoint(FloorModifier initial, FloorModifier active)
        {
            if (!IsValid(initial) || !IsValid(active))
                return false;
            return (initial & ~ActiveCurse(initial)) == (active & ~ActiveCurse(active));
        }

        public static FloorModifier ForSeed(int seed) => ForSeed(seed, 48);

        public static FloorModifier ForSeed(int seed, int curseChance)
        {
            uint state = Mix(unchecked((uint)seed) ^ 0x6844e9efu);
            FloorModifier result = state % 100u < (uint)Math.Clamp(curseChance, 0, 100)
                ? Pick(Mix(state ^ 0x89e18285u), 0, true, false) : 0;
            if (Mix(state ^ 0xb54cda56u) % 100u < 34u)
                result |= Pick(Mix(state ^ 0xc13fa9a9u), result, false, false);
            return result;
        }

        public static FloorModifier FromMirror(int seed, int contentSeed, FloorModifier active)
        {
            if (ActiveCurse(active) != 0)
                return FloorModifier.None;
            uint state = Mix(unchecked((uint)seed) ^ Mix(unchecked((uint)contentSeed)) ^ 0xba6c83bdu);
            return Pick(state, active, true, true);
        }

        private static FloorModifier Pick(uint roll, FloorModifier active, bool curse, bool mirror)
        {
            int total = 0;
            foreach (var choice in Definitions)
                if (Eligible(choice)) total += choice.Weight;
            if (total == 0)
                return FloorModifier.None;
            int index = (int)(roll % (uint)total);
            foreach (var choice in Definitions)
                if (Eligible(choice) && (index -= choice.Weight) < 0)
                    return choice.Id;
            return FloorModifier.None;

            bool Eligible(FloorModifierDefinition choice) => (choice.Tone == Curse) == curse &&
                (!mirror || choice.CanComeFromMirror) && (active & choice.Id) == 0 && IsValid(active | choice.Id);
        }

        public static bool IsMasked(int contentSeed, string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return false;
            uint hash = unchecked((uint)contentSeed) ^ 2166136261u;
            foreach (char letter in itemId)
                hash = unchecked((hash ^ letter) * 16777619u);
            return Mix(hash) % 100u < 42u;
        }

        internal static uint Mix(uint value)
        {
            unchecked
            {
                value ^= value >> 16;
                value *= 0x7feb352du;
                value ^= value >> 15;
                value *= 0x846ca68bu;
                return value ^ (value >> 16);
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace FamilyPortrait.Saving
{
    /// <summary>Portable calendar key and fixed starting recipe; independent of profile and Unity random state.</summary>
    [Serializable]
    public sealed class DailyRunRecipe
    {
        public int day, seed, revision, modifierIndex;
        public string gameVersion;

        public string[] ItemIds => DailyRunRules.Items(this);
        public string ActiveItemId => DailyRunRules.ActiveItem(this);
        public int StartingCoins => DailyRunRules.Coins(this);
        public float MaximumHealth => DailyRunRules.Health(this);
        public float DamageMultiplier => DailyRunRules.Damage(this);
        public float FireRateMultiplier => DailyRunRules.AttackRate(this);

        // Unity's inline field serializer can materialize an absent object
        // as a default-valued instance on ordinary/legacy checkpoints.
        internal bool IsEmpty => revision == 0 && day == 0 && seed == 0 &&
            modifierIndex == 0 && string.IsNullOrEmpty(gameVersion);
        public bool IsValid() => DailyRunRules.IsValid(this);
        // Older rule revisions stay visible in the archive but cannot run
        // through a different build's floor/loot implementation.
        public bool IsArchiveValid() => IsValid() || revision > 0 && revision < DailyRunRules.Revision &&
            day >= 0 && day <= DailyRunRules.LastDay && seed != 0 &&
            !string.IsNullOrWhiteSpace(gameVersion) && gameVersion.Length <= 80;
        public bool IsCompatible(string currentVersion) =>
            string.Equals(gameVersion, currentVersion, StringComparison.Ordinal) && IsValid();
    }

    /// <summary>The score components can be exported later together with day, version and rules revision.</summary>
    public readonly struct DailyScore
    {
        public readonly int Boss, Rooms, Enemies, Secrets, Trials, DamagePenalty, TimePenalty;

        internal DailyScore(int boss, int rooms, int enemies, int secrets, int trials, int damage, int time)
        {
            Boss = boss;
            Rooms = rooms;
            Enemies = enemies;
            Secrets = secrets;
            Trials = trials;
            DamagePenalty = damage;
            TimePenalty = time;
        }

        public int Total => Math.Max(0, Boss + Rooms + Enemies + Secrets + Trials - DamagePenalty - TimePenalty);
    }

    public static class DailyRunRules
    {
        // Bump when changing this recipe, scoring, or compatible floor/loot generation. For released
        // game versions also set the build version; never reinterpret an archived score under new rules.
        public const int Revision = 1;
        public const string ChallengeId = "daily-run";
        public static readonly int LastDay = (int)(DateTime.MaxValue.Ticks / TimeSpan.TicksPerDay);

        private static readonly string[] Offense =
            { "feedback", "chorus", "distortion", "octaver", "resonance", "loose_tooth", "white_noise", "overdrive" };
        private static readonly string[] Support =
            { "old_backpack", "mothers_sweater", "sister_gift", "family_portrait", "independence", "fuzz" };
        private static readonly string[] Active =
            { "panic-button", "broken-megaphone", "cassette-rewind", "dead-silence",
                "comfort-blanket", "emergency-battery", "old-photograph", "faulty-speaker" };

        public static int Day(DateTime utc) => (int)(ToUtc(utc).Ticks / TimeSpan.TicksPerDay);

        public static DateTime Date(int day)
        {
            if (day < 0 || day > LastDay)
                throw new ArgumentOutOfRangeException(nameof(day));
            return new DateTime((long)day * TimeSpan.TicksPerDay, DateTimeKind.Utc);
        }

        public static int SecondsToReset(DateTime utcNow)
        {
            long remainingTicks = TimeSpan.TicksPerDay - ToUtc(utcNow).TimeOfDay.Ticks;
            return (int)((remainingTicks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond);
        }

        public static DailyRunRecipe RecipeFor(DateTime utcDay, string gameVersion)
        {
            if (!ValidVersion(gameVersion))
                throw new ArgumentException("Expected a non-empty build version up to 80 characters.", nameof(gameVersion));
            var recipe = new DailyRunRecipe { day = Day(utcDay), revision = Revision, gameVersion = gameVersion };
            recipe.seed = SeedFor(recipe);
            recipe.modifierIndex = Slot(recipe, 0x84438eebu, 12);
            return recipe;
        }

        internal static bool IsValid(DailyRunRecipe recipe) => recipe != null &&
            recipe.day >= 0 && recipe.day <= LastDay && ValidVersion(recipe.gameVersion) &&
            recipe.revision == Revision && recipe.seed == SeedFor(recipe) &&
            recipe.modifierIndex == Slot(recipe, 0x84438eebu, 12);

        public static int Score(RunReport report) => ScoreBreakdown(report).Total;

        public static DailyScore ScoreBreakdown(RunReport report)
        {
            if (report == null || report.outcome is not (RunOutcome.Victory or RunOutcome.Defeat))
                return default;
            int visited = Math.Clamp(report.visited, 0, 40);
            int roomPoints = Math.Clamp(report.dailyCombatClears, 0, visited) * 125;
            int enemyPoints = Math.Clamp(report.kills, 0, 120) * 20;
            var secrets = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in report.secretIds ?? Array.Empty<string>())
            {
                if (!string.IsNullOrEmpty(id))
                    secrets.Add(id);
                if (secrets.Count == 12)
                    break;
            }
            int secretPoints = secrets.Count * 175;
            int trialPoints = Math.Clamp(report.routeTrials, 0, 8) * 250;
            bool boss = report.bossDefeated;
            int damagePenalty = RoundUpPenalty(report.damageTaken, 90, 1800);
            int timePenalty = RoundUpPenalty(report.seconds, 1, 900);
            return new DailyScore(boss ? 2500 : 0, roomPoints, enemyPoints, secretPoints,
                trialPoints, damagePenalty, timePenalty);
        }

        internal static string[] Items(DailyRunRecipe recipe) =>
            new[] { Offense[Slot(recipe, 0x825c71c3u, Offense.Length)], Support[Slot(recipe, 0xe51609d3u, Support.Length)] };
        internal static string ActiveItem(DailyRunRecipe recipe) => Active[Slot(recipe, 0x1829bfc1u, Active.Length)];
        internal static int Coins(DailyRunRecipe recipe) => Slot(recipe, 0x72a0e9afu, 6);
        internal static float Health(DailyRunRecipe recipe) => 4.5f + .5f * Slot(recipe, 0x721643d9u, 6);
        internal static float Damage(DailyRunRecipe recipe) => .9f + .075f * Slot(recipe, 0xc13e3e1bu, 6);
        internal static float AttackRate(DailyRunRecipe recipe) => .88f + .06f * Slot(recipe, 0xc01b87b9u, 6);

        private static bool ValidVersion(string version) => !string.IsNullOrWhiteSpace(version) && version.Length <= 80;
        private static DateTime ToUtc(DateTime time) => time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : time;

        private static int RoundUpPenalty(float value, int rate, int cap) =>
            float.IsNaN(value) || float.IsInfinity(value) || value < 0f
                ? cap : (int)Math.Min(cap, Math.Ceiling((double)value * rate));

        private static int SeedFor(DailyRunRecipe recipe)
        {
            var seed = unchecked((int)Mix(VersionHash(recipe) ^ Mix(unchecked((uint)recipe.day))));
            return seed != 0 ? seed : 1;
        }

        // Category banks alternate every day so the loadout genuinely changes at midnight, rather
        // than sometimes rolling an identical item, stat or modifier on consecutive dates.
        private static int Slot(DailyRunRecipe recipe, uint salt, int count)
        {
            uint version = VersionHash(recipe);
            uint day = unchecked((uint)recipe.day);
            uint bank = (day ^ Mix(version ^ salt)) & 1u;
            uint index = Mix(Mix(day) ^ Mix(version ^ salt)) % (uint)(count / 2);
            return (int)(bank + 2u * index);
        }

        private static uint VersionHash(DailyRunRecipe recipe)
        {
            uint hash = unchecked(2166136261u ^ (uint)recipe.revision * 0x9e3779b9u);
            foreach (char symbol in recipe.gameVersion ?? string.Empty)
                hash = unchecked((hash ^ symbol) * 16777619u);
            return hash;
        }

        private static uint Mix(uint value)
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

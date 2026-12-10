using System;
using System.Collections.Generic;
using System.Linq;

namespace FamilyPortrait.Progression
{
    // One fact per discovery; no order, duplicate counts, transient run state, or stat effects.
    public sealed class ProgressBook
    {
        public const int FormatVersion = 1;
        public const string DangerousRouteFact = "dangerous_route_cleared";
        public const string RouteTrialFact = "route_trial_won";
        public const string ChildhoodSecondReached = "childhood_ii_reached";
        public const string ChildhoodSecondCompleted = "childhood_ii_completed";
        public const string SchoolFirstReached = "school_i_reached";
        public const string SchoolFirstCompleted = "school_i_completed";
        public const string RouteEpilogueSecretId = "route_epilogue";
        public const string HardTrophyCategory = "hard_trophy";
        public const string HardClearTrophyId = "hard-clear-badge";

        private const string DifficultyMarkMigration = "difficulty_marks_v1";
        private static readonly string[] ChildhoodBosses = { "big_mouth", "no_signal", "mr_cuddles" };

        private readonly HashSet<string> facts = new(StringComparer.Ordinal);

        public ProgressBook(IEnumerable<string> stored = null)
        {
            if (stored == null)
                return;
            foreach (string value in stored)
            {
                if (value == null)
                    continue;
                int divider = value.IndexOf(':');
                if (divider > 0)
                    Record(value.Substring(0, divider), value.Substring(divider + 1));
            }
        }

        public bool Record(string category, string id)
        {
            if (!Valid(category) || !Valid(id))
                return false;
            bool changed = facts.Add(category + ":" + id);
            if (category == "defeated")
                changed |= facts.Add("enemy:" + id);
            return changed;
        }

        // Before difficulty existed, all campaign facts were earned on Normal.
        // Mark only once; a later Hard kill retains its own mark without backfilling Normal.
        public bool ImportLegacyNormalMarks()
        {
            if (!Record("milestone", DifficultyMarkMigration))
                return false;

            foreach (string bossId in ChildhoodBosses)
                if (Has("defeated", bossId))
                    Record("normal_boss", bossId);

            const string itemPrefix = "item:";
            foreach (string value in facts.Where(fact => fact.StartsWith(itemPrefix, StringComparison.Ordinal)).ToArray())
                Record("normal_item", value.Substring(itemPrefix.Length));

            if (Has("milestone", "floor_completed"))
                Record("normal_clear", "childhood-i");
            if (Has("milestone", "damage_free_floor"))
                Record("normal_clear", "flawless");
            return true;
        }

        public bool Has(string category, string id) => Valid(category) && Valid(id) && facts.Contains(category + ":" + id);

        public bool HasAny(string category) => Count(category) > 0;

        public int Count(string category)
        {
            if (!Valid(category))
                return 0;
            string prefix = category + ":";
            return facts.Count(value => value.StartsWith(prefix, StringComparison.Ordinal));
        }

        public string[] Export()
        {
            string[] result = facts.ToArray();
            Array.Sort(result, StringComparer.Ordinal);
            return result;
        }

        public bool Awarded(string achievement) =>
            achievement switch
            {
                "first_pickup" => HasAny("item"),
                "first_defeat" => HasAny("defeated"),
                "trial" => Has("milestone", "challenge_cleared"),
                "a_price" => Has("milestone", "mirror_accepted"),
                "remembered" => HasAny("memory"),
                "big_mouth" => Has("defeated", "big_mouth"),
                "no_signal" => Has("defeated", "no_signal"),
                "mr_cuddles" => Has("defeated", "mr_cuddles"),
                "puppet_master" => Has("defeated", "puppet_master"),
                "other_me" => Has("defeated", "other_me"),
                "uninvited" => Has("defeated", "uninvited"),
                "childhood_ii_all_bosses" => Has("defeated", "puppet_master") &&
                    Has("defeated", "other_me") && Has("defeated", "uninvited"),
                "childhood_done" => Has("milestone", "floor_completed"),
                ChildhoodSecondReached => Has("milestone", ChildhoodSecondReached) || Has("milestone", ChildhoodSecondCompleted),
                ChildhoodSecondCompleted => Has("milestone", ChildhoodSecondCompleted),
                SchoolFirstReached => Has("milestone", SchoolFirstReached) || Has("milestone", SchoolFirstCompleted),
                SchoolFirstCompleted => Has("milestone", SchoolFirstCompleted),
                "ii_unmarked" => Has("secret", "ii_behind_the_wall") || Has("secret", "ii_wrong_door"),
                "ii_wrong_turn" => Has("childhood_ii_special", "ii_wrong_door"),
                "ii_two_on_one" => Has("childhood_ii_special", "ii_double_trouble"),
                "ii_spare_corner" => new[] { "ii_lost_and_found", "ii_the_bargain", "ii_the_collector",
                    "ii_second_chance", "ii_quiet_room" }.Count(id => Has("childhood_ii_special", id)) >= 3,
                "trinkets" => Count("item") >= 3,
                "collection" => Count("item") >= 6,
                "two_echoes" => Has("item", "feedback") && Has("item", "delay"),
                ExpansionItemProgress.First => ExpansionItemProgress.Ids.Any(id => Has("item", id)),
                ExpansionItemProgress.Six => ExpansionItemProgress.Ids.Count(id => Has("item", id)) >= 6,
                ExpansionItemProgress.Complete => ExpansionItemProgress.Ids.All(id => Has("item", id)),
                "three_faces" => Count("enemy") >= 3,
                "three_defeats" => Count("defeated") >= 3,
                "six_originals" => Has("defeated", "whisper") && Has("defeated", "watcher") &&
                    Has("defeated", "toy") && Has("defeated", "crawler") &&
                    Has("defeated", "mockery") && Has("defeated", "tantrum"),
                "the_choice" => Has("room", "choice"),
                "sonyas_room" => Has("room", "sonya"),
                "still_here" => Has("room", "abandoned"),
                "exchange" => Has("milestone", "exchange_completed"),
                "without_a_scratch" => Has("milestone", "damage_free_floor"),
                "other_way" => Has("milestone", DangerousRouteFact),
                "held_steady" => Has("milestone", RouteTrialFact),
                "unwritten" => Has("secret", RouteEpilogueSecretId),
                "first_challenge_win" => HasAny("challenge"),
                "ten_challenge_wins" => Count("challenge") >= 10,
                "hard_childhood_done" => Has("hard_clear", "childhood-i"),
                "hard_flawless" => Has("hard_clear", "flawless"),
                "hard_low_health" => Has("hard_clear", "low-health"),
                "hard_big_mouth" => Has("hard_boss", "big_mouth"),
                "hard_no_signal" => Has("hard_boss", "no_signal"),
                "hard_mr_cuddles" => Has("hard_boss", "mr_cuddles"),
                "hard_all_bosses" => ChildhoodBosses.All(boss => Has("hard_boss", boss)),
                "first_daily_win" => Has("daily", "first-win"),
                "daily_win_streak" => Has("daily", "three-wins"),
                "daily_score" => Has("daily", "score"),
                "daily_high_score" => Has("daily", "high-score"),
                _ => false
            };

        private static bool Valid(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 80)
                return false;
            foreach (char c in value)
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_' && c != '-')
                    return false;
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using FamilyPortrait.Challenges;

namespace FamilyPortrait.Progression
{
    // Serializes separately from ordinary runs in the same profile document.
    [Serializable]
    internal sealed class ChallengeRunLedger
    {
        private const int MaxEntries = 128;
        private const int MaxCount = 1000000000;
        private const double MaxSeconds = 10000000000d;

        [Serializable]
        private sealed class Row
        {
            public string id;
            public int attempts, deaths, wins;
            public double bestSeconds;

            internal void Normalize()
            {
                attempts = Math.Clamp(attempts, 0, MaxCount);
                wins = Math.Clamp(wins, 0, attempts);
                deaths = Math.Clamp(deaths, 0, attempts - wins);
                bestSeconds = wins > 0 && ValidSeconds(bestSeconds) ? bestSeconds : 0d;
            }
        }

        [UnityEngine.SerializeField] private List<Row> entries = new();

        internal void Normalize()
        {
            var valid = new List<Row>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (entries != null)
                foreach (var row in entries)
                {
                    if (valid.Count == MaxEntries)
                        break;
                    if (row == null || !ValidId(row.id) || !ids.Add(row.id))
                        continue;
                    row.Normalize();
                    valid.Add(row);
                }
            entries = valid;
        }

        internal ChallengeStats Get(string id)
        {
            var row = Find(id);
            return row != null ? new ChallengeStats(row.attempts, row.deaths, row.wins, row.bestSeconds) : default;
        }

        internal bool Start(string id)
        {
            if (!ValidId(id))
                return false;
            var row = Find(id);
            if (row == null)
            {
                if (entries.Count >= MaxEntries)
                    return false;
                entries.Add(row = new Row { id = id });
            }
            if (row.attempts >= MaxCount)
                return false;
            row.attempts++;
            return true;
        }

        internal bool Fail(string id)
        {
            var row = Find(id);
            if (row == null || row.deaths + row.wins >= row.attempts)
                return false;
            row.deaths++;
            return true;
        }

        internal bool Win(string id, double seconds)
        {
            var row = Find(id);
            if (row == null || row.deaths + row.wins >= row.attempts)
                return false;
            row.wins++;
            if (ValidSeconds(seconds) && (row.bestSeconds <= 0d || seconds < row.bestSeconds))
                row.bestSeconds = seconds;
            return true;
        }

        private Row Find(string id)
        {
            foreach (var row in entries)
                if (StringComparer.Ordinal.Equals(row.id, id))
                    return row;
            return null;
        }

        // Same identifier grammar as archive facts.
        private static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 80)
                return false;
            foreach (char c in id)
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_' && c != '-')
                    return false;
            return true;
        }

        private static bool ValidSeconds(double seconds) => seconds > 0d && seconds <= MaxSeconds;
    }
}

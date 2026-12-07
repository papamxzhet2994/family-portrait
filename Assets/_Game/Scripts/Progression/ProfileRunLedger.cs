using System;
using System.Collections.Generic;

namespace FamilyPortrait.Progression
{
    // Lifetime counters, never part of a run checkpoint. Older album documents omit this object.
    [Serializable]
    internal sealed class ProfileRunLedger
    {
        private const int MaxSpecies = 128;
        private const int MaxCount = 1000000000;
        private const double MaxSeconds = 10000000000d;

        [Serializable]
        internal sealed class Creature
        {
            public string id;
            public bool boss;
            public int sightings, wins, losses;
            public double bestSeconds;

            internal void Normalize()
            {
                sightings = Count(sightings);
                wins = Count(wins);
                losses = Count(losses);
                bestSeconds = Seconds(bestSeconds);
            }
        }

        public int started, finished, deaths, enemies, bosses, items;
        public double activeSeconds, bestFloorSeconds;
        public List<Creature> creatures = new();

        internal void Normalize()
        {
            started = Count(started);
            finished = Count(finished);
            deaths = Count(deaths);
            enemies = Count(enemies);
            bosses = Count(bosses);
            items = Count(items);
            activeSeconds = Seconds(activeSeconds);
            bestFloorSeconds = Seconds(bestFloorSeconds);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var valid = new List<Creature>(Math.Min(creatures?.Count ?? 0, MaxSpecies));
            if (creatures != null)
                foreach (var row in creatures)
                {
                    if (valid.Count == MaxSpecies)
                        break;
                    if (row == null || !ValidId(row.id) || !ids.Add(row.id))
                        continue;
                    row.Normalize();
                    valid.Add(row);
                }
            creatures = valid;
        }

        internal Creature Find(string id)
        {
            foreach (var row in creatures)
                if (StringComparer.Ordinal.Equals(row.id, id))
                    return row;
            return null;
        }

        private Creature GetOrAdd(string id, bool boss)
        {
            if (!ValidId(id))
                return null;
            var row = Find(id);
            if (row == null)
            {
                if (creatures.Count == MaxSpecies)
                    return null;
                row = new Creature { id = id };
                creatures.Add(row);
            }
            row.boss |= boss;
            return row;
        }

        internal void Start() => started = Increment(started);
        internal void CollectItem() => items = Increment(items);

        internal void See(string id, bool boss = false)
        {
            var row = GetOrAdd(id, boss);
            if (row != null)
                row.sightings = Increment(row.sightings);
        }

        internal void Win(string id, bool boss = false, double seconds = 0d, bool variant = false)
        {
            var row = GetOrAdd(id, boss);
            if (row == null)
                return;
            row.wins = Increment(row.wins);
            if (variant)
                return; // A variant win must not count as a second enemy death.
            if (boss)
            {
                bosses = Increment(bosses);
                row.bestSeconds = RecordBest(row.bestSeconds, seconds);
            }
            else
                enemies = Increment(enemies);
        }

        internal void Die(string bossId)
        {
            deaths = Increment(deaths);
            var boss = GetOrAdd(bossId, true);
            if (boss != null)
                boss.losses = Increment(boss.losses);
        }

        internal void Finish(double duration)
        {
            finished = Increment(finished);
            bestFloorSeconds = RecordBest(bestFloorSeconds, duration);
        }

        internal void AddTime(double seconds) => activeSeconds = Math.Min(MaxSeconds, activeSeconds + Seconds(seconds));

        private static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 80)
                return false;
            foreach (char c in id)
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_' && c != '-')
                    return false;
            return true;
        }

        private static int Count(int value) => Math.Max(0, Math.Min(MaxCount, value));
        private static int Increment(int value) => value >= MaxCount ? MaxCount : value + 1;
        private static double Seconds(double value) => double.IsNaN(value) || double.IsInfinity(value)
            ? 0d : Math.Max(0d, Math.Min(value, MaxSeconds));
        private static double RecordBest(double old, double sample)
        {
            sample = Seconds(sample);
            return sample > 0d && (old <= 0d || sample < old) ? sample : old;
        }
    }
}

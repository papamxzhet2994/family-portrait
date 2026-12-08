using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Challenges
{
    /// <summary>Register a new challenge by placing its definition under Resources/Challenges.</summary>
    public static class ChallengeCatalog
    {
        private static IReadOnlyList<ChallengeDefinition> definitions;

        public static IReadOnlyList<ChallengeDefinition> All => definitions ??= Load();

        public static ChallengeDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (var definition in All)
                if (string.Equals(definition.Id, id, StringComparison.Ordinal))
                    return definition;
            return null;
        }

        private static IReadOnlyList<ChallengeDefinition> Load()
        {
            var loaded = Resources.LoadAll<ChallengeDefinition>("Challenges");
            var list = new List<ChallengeDefinition>(loaded.Length);
            var unique = new HashSet<string>(StringComparer.Ordinal);
            Array.Sort(loaded, (left, right) =>
            {
                if (left == null || right == null)
                    return left == right ? 0 : left == null ? 1 : -1;
                int byOrder = left.Order.CompareTo(right.Order);
                return byOrder != 0 ? byOrder : string.CompareOrdinal(left.name, right.name);
            });
            foreach (var definition in loaded)
            {
                if (definition == null)
                    continue;
                if (!definition.CanRegister || !unique.Add(definition.Id))
                {
                    Debug.LogWarning("Cannot register challenge definition: " + definition.name, definition);
                    continue;
                }
                list.Add(definition);
            }
            return list.AsReadOnly();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => definitions = null;
    }
}

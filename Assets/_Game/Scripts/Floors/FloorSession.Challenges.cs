using System;
using System.Linq;
using FamilyPortrait.Challenges;
using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private ChallengeDefinition challenge;
        private FloorConfiguration challengeConfiguration;

        private bool PrepareChallengeFloor(ChallengeDefinition definition)
        {
            challenge = definition;
            if (challenge == null)
                return true;
            var permitted = enemyPrefabs.Where(prefab => prefab != null &&
                challenge.AllowsEnemy(prefab.EnemyType.ToString().ToLowerInvariant())).ToArray();
            if (permitted.Length == 0)
                return false;
            // Challenge (including Daily) intentionally keeps the legacy encounter recipe.
            // Refresh the presentation only after filtering the allowed archetypes, retaining
            // their order and the authored base tuning used by that recipe.
            enemyPrefabs = IsChildhoodStart ? RefreshChallengeArt(permitted) : permitted;
            challengeConfiguration = configuration.WithChallengeRules(
                template => challenge.AllowsRoom(template.Identifier), challenge.NoShops, challenge.NoCoinEarnings);
            configuration = challengeConfiguration;
            return true;
        }

        private static Stage02Enemy[] RefreshChallengeArt(Stage02Enemy[] permitted)
        {
            var refreshed = Resources.LoadAll<GameObject>("ChildhoodIClassic")
                .Select(prefab => prefab.GetComponent<Stage02Enemy>()).Where(enemy => enemy != null).ToArray();
            return permitted.Select(prefab => EnemyEncounter.Find(refreshed, prefab.EnemyType) ?? prefab).ToArray();
        }

        private Stage02Enemy ChallengeRosterFallback(int offset) =>
            challenge != null && enemyPrefabs.Length > 0 ? enemyPrefabs[offset % enemyPrefabs.Length] : null;

        private void ScaleChallengeEnemy(Stage02Enemy enemy)
        {
            if (challenge != null)
                enemy.SetChallengeHealthMultiplier(challenge.EnemyHealthMultiplier);
        }

        private bool AllowsChallengeItem(string id) => challenge == null || challenge.AllowsItem(id);

        private CatalogPickup ChallengePickup(FloorRoom room, CatalogPickup offered, uint salt, string exclude = null)
        {
            if (challenge == null || offered != null && offered.ItemId != exclude && AllowsChallengeItem(offered.ItemId))
                return offered;
            CatalogPickup chosen = null;
            uint score = 0, index = 0;
            foreach (var item in catalog.BaseEntries())
            {
                index++;
                if (item == null || item.ItemId == exclude || !AllowsChallengeItem(item.ItemId))
                    continue;
                uint candidate = RouteRoll(room, unchecked(salt + index * 0x9E3779B9u));
                if (chosen == null || candidate > score)
                {
                    chosen = item;
                    score = candidate;
                }
            }
            return chosen;
        }

        private void OnDestroy()
        {
            DiscardEnvironmentWarmup();
            if (challengeConfiguration != null)
                Destroy(challengeConfiguration);
        }
    }
}

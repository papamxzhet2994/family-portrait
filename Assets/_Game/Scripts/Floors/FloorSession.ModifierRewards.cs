using FamilyPortrait.Childhood;
using FamilyPortrait.Difficulty;
using FamilyPortrait.Environment;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        // Unlocks are based on run progress so mid-run profile changes cannot shift a fixed seed.
        private int ExpansionRewardTier =>
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            0;
#else
            challenge != null || (replayRecipe != null && replayRecipe.itemRecipeVersion == 0) || run.DailyRecipe != null || run.IsDemoCampaign ? 0 : (IsSecondFloor || IsThirdFloor ? 2 : 1);
#endif

        private bool UseCampaignRewardPolicy => ExpansionRewardTier > 0 &&
            configuration.CampaignRareRewardChance > 0 && (roomFormatVersion != 0 || IsThirdFloor);

        private CatalogPickup PickModifiedReward(FloorRoom room, bool treasure)
        {
            int modifierBonus = (HasModifier(FloorModifier.EmptyPockets) ? 35 : 0) +
                (HasModifier(FloorModifier.LuckyChildhood) ? 40 : 0) +
                (HasModifier(FloorModifier.FamilyPressure) && room.Depth >= 3 ? 15 : 0);
            int tier = ExpansionRewardTier;
            if (UseBuildRecipe)
            {
                var category = CampaignRewardPolicy.Select(Layout.Seed, room.ContentSeed, treasure, tier,
                    TacticalEncounter ? configuration.ProceduralEncounters.tacticalRareRewardChance : configuration.CampaignRareRewardChance, modifierBonus);
                bool rare = category == CampaignRewardPolicy.Pool.BaseRare || category == CampaignRewardPolicy.Pool.ExpansionRare;
                return DrawBuildPassive(room, 0x419A0F63u, treasure ? BuildPool.Treasure : BuildPool.Combat, rare);
            }
            if (UseCampaignRewardPolicy)
                return PickCampaignReward(room, treasure, tier, modifierBonus);

            // Demo, historical layout recipes and challenges keep the original roll.
            int chance = configuration.RareRewardChance + modifierBonus;
            if (tier > 0)
            {
                uint expansionRoll = ExpansionItemCatalog.Roll(Layout.Seed, room.ContentSeed,
                    treasure ? 0x32AE8645u : 0x61C029ABu);
                bool rareExpansion = expansionRoll % 100u < (uint)Mathf.Clamp(tier * 7 + chance / 3, 0, 29);
                if (rareExpansion && ExpansionItemCatalog.Pick(Layout.Seed, room.ContentSeed, tier, true,
                    treasure, run.Player) is CatalogPickup rareReward)
                    return rareReward;
                if ((expansionRoll >> 9) % 100u < (uint)(treasure ? 46 : 34) &&
                    ExpansionItemCatalog.Pick(Layout.Seed, room.ContentSeed, tier, false, treasure,
                        run.Player) is CatalogPickup expanded)
                    return expanded;
            }
            if (chance > 0)
            {
                uint roll = unchecked((uint)Layout.Seed ^ (uint)room.ContentSeed ^ 0xF9B8B8DDu);
                unchecked
                {
                    roll ^= roll >> 16;
                    roll *= 0x7FEB352Du;
                    roll ^= roll >> 15;
                    roll *= 0x846CA68Bu;
                    roll ^= roll >> 16;
                }
                if (roll % 100u < (uint)Mathf.Min(chance, 65) &&
                    catalog.PickRareBonus(Layout.Seed, treasure) is CatalogPickup rare)
                    return rare;
            }
            return catalog.Pick(Layout.Seed, treasure);
        }

        private CatalogPickup PickCampaignReward(FloorRoom room, bool treasure, int tier, int modifierBonus)
        {
            int seed = Layout.Seed;
            var pool = CampaignRewardPolicy.Select(seed, room.ContentSeed, treasure, tier,
                TacticalEncounter ? configuration.ProceduralEncounters.tacticalRareRewardChance :
                    configuration.CampaignRareRewardChance, modifierBonus);
            CatalogPickup BaseRare() => catalog.PickRareBonus(seed, treasure, run.Player);
            CatalogPickup Expansion(bool rare) => ExpansionItemCatalog.Pick(seed, room.ContentSeed, tier,
                rare, treasure, run.Player);
            CatalogPickup BaseCommon() => catalog.PickAvailableCommon(seed, room.ContentSeed, treasure, run.Player);

            // Exhaust the intended rarity before rolling down. Only spill upwards if every
            // common choice is already owned, so the slot doesn't become a dead reward.
            return pool switch
            {
                CampaignRewardPolicy.Pool.ExpansionRare => Expansion(true) ?? BaseRare() ?? Expansion(false) ?? BaseCommon(),
                CampaignRewardPolicy.Pool.BaseRare => BaseRare() ?? Expansion(true) ?? BaseCommon() ?? Expansion(false),
                CampaignRewardPolicy.Pool.ExpansionCommon => Expansion(false) ?? BaseCommon() ?? BaseRare() ?? Expansion(true),
                _ => BaseCommon() ?? Expansion(false) ?? BaseRare() ?? Expansion(true)
            };
        }

        private int ModifyOptionalCoins(int baseline)
        {
            bool empty = HasModifier(FloorModifier.EmptyPockets), quiet = HasModifier(FloorModifier.QuietDay);
            int reduction = difficulty?.CoinDropReduction ?? 0;
            return UseCampaignRewardPolicy
                ? CampaignRewardPolicy.OptionalCoins(baseline, empty, quiet, reduction)
                : Mathf.Max(0, baseline - (empty ? 1 : 0) - (quiet ? 1 : 0) - reduction);
        }

        // Deterministic independent resource roll for ordinary combat rooms.
        private DifficultyDefinition.ClearReward TacticalClearReward(FloorRoom room)
        {
            if (!TacticalEncounter || room?.Kind != RoomKind.Combat)
                return DifficultyDefinition.ClearReward.None;
            return difficulty.RollClearReward(RouteRoll(room, 0x7DF512B3u));
        }

        // These are the existing coin and healing resources, not new inventory or item slots.
        // Leave unneeded medicine on the floor; a later visit or Continue can collect it once.
        private void SpawnTacticalClearResource(FloorRoom room, RoomInstance entry)
        {
            var reward = TacticalClearReward(room);
            if (entry.ClearResourceTaken || entry.ClearResource != null || reward == DifficultyDefinition.ClearReward.None ||
                entry.SpawnSpace == null) return;
            Vector3 desired = RoomPoint(room, CombatRewardPoint(room.Template)) + new Vector3(1.7f, 0f, .9f);
            Vector3 reserved = new Vector3(1000f, 0f, 1000f);
            Vector3 a = entry.Bonus != null ? entry.Bonus.transform.localPosition : reserved;
            Vector3 b = entry.ActivePickup != null ? entry.Root.transform.InverseTransformPoint(entry.ActivePickup.transform.position) : reserved;
            int side = FirstOpenSide(room);
            Vector3 point = entry.SpawnSpace.ItemLocation(side, desired, a, b) ??
                entry.SpawnSpace.ItemLocation(side, desired, reserved, reserved) ??
                entry.SpawnSpace.PlayerEntry(side);
            var token = new GameObject("Clear resource / " + reward);
            token.transform.SetParent(entry.Root.transform, false);
            token.transform.localPosition = new Vector3(point.x, reward == DifficultyDefinition.ClearReward.Coin ? .06f : .085f, point.z);
            entry.ClearResource = token.transform;
            entry.ClearResourceKind = reward;
            if (reward == DifficultyDefinition.ClearReward.Coin)
            {
                var coin = new GameObject("Brass coin");
                coin.transform.SetParent(token.transform, false);
                coin.transform.localRotation = Quaternion.Euler(0, 24f, 0);
                coin.transform.localScale = Vector3.one * 2.2f;
                PiggyBankCoinBurst.AttachCollectibleCoin(coin);
            }
            else
            {
                int count = reward == DifficultyDefinition.ClearReward.Heart ? 2 : 1;
                for (int i = 0; i < count; i++)
                {
                    var roll = new GameObject("Rolled gauze");
                    roll.transform.SetParent(token.transform, false);
                    roll.transform.localPosition = Vector3.right * (count == 1 ? 0f : (i - .5f) * .34f);
                    roll.transform.localRotation = Quaternion.Euler(0, i * 31 + 16, 0);
                    roll.AddComponent<MeshFilter>().sharedMesh = TacticalGauzeMesh();
                    roll.AddComponent<MeshRenderer>().sharedMaterial = tacticalGauzeMaterial;
                }
            }
        }

        private void TickTacticalClearResource(RoomInstance entry)
        {
            if (!TacticalEncounter || entry.ClearResourceTaken || entry.ClearResource == null ||
                entry.State != Visit.Cleared || !run.Player.CanControl ||
                !RunPickup.Within(run.Player.transform, entry.ClearResource.position, .82f)) return;
            string value;
            if (entry.ClearResourceKind == DifficultyDefinition.ClearReward.Coin)
            {
                int count = run.Player.AddCoins(1);
                if (count <= 0) return;
                value = $"+{count} мон.";
            }
            else
            {
                var hp = run.Player.Health;
                float before = hp.Current;
                hp.Heal(entry.ClearResourceKind == DifficultyDefinition.ClearReward.Heart ? 1f : .5f);
                if (hp.Current <= before) return;
                value = $"+{hp.Current - before:0.#} ОЗ";
            }
            entry.ClearResourceTaken = true;
            entry.ClearResource.gameObject.SetActive(false);
            run.ShowTacticalResourceReward(value);
        }

        private static Mesh tacticalGauze;
        private static Material tacticalGauzeMaterial;
        private static Mesh TacticalGauzeMesh()
        {
            if (tacticalGauze != null) return tacticalGauze;
            // Annular cloth roll, closed bevel cross-section; no gameplay collider or emissive marker.
            const int segments = 36;
            float[] radial = { .062f, .067f, .144f, .165f, .165f, .144f, .067f, .062f };
            float[] altitude = { -.055f, -.079f, -.079f, -.057f, .057f, .079f, .079f, .055f };
            var verts = new List<Vector3>(segments * radial.Length);
            var tris = new List<int>(segments * radial.Length * 6);
            for (int ring = 0; ring < radial.Length; ring++)
                for (int s = 0; s < segments; s++)
                {
                    float angle = 2f * Mathf.PI * s / segments;
                    verts.Add(new Vector3(Mathf.Cos(angle) * radial[ring], altitude[ring], Mathf.Sin(angle) * radial[ring]));
                    int a = ring * segments + s, b = ring * segments + (s + 1) % segments;
                    int c = ((ring + 1) % radial.Length) * segments + s;
                    int d = ((ring + 1) % radial.Length) * segments + (s + 1) % segments;
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                }
            tacticalGauze = new Mesh { name = "Tactical healing / rolled gauze", hideFlags = HideFlags.HideAndDontSave };
            tacticalGauze.SetVertices(verts);
            tacticalGauze.SetTriangles(tris,0);
            tacticalGauze.RecalculateNormals();
            tacticalGauze.RecalculateBounds();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            tacticalGauzeMaterial = new Material(shader) { name = "Worn ivory gauze", hideFlags = HideFlags.HideAndDontSave };
            tacticalGauzeMaterial.color = new Color(.86f,.79f,.64f);
            tacticalGauzeMaterial.SetFloat("_Smoothness",.17f);
            return tacticalGauze;
        }

        internal int GrantPressurePremium()
        {
            if (!HasModifier(FloorModifier.FamilyPressure) || Current?.Kind != RoomKind.Combat ||
                Current.Depth < 3 || ExploredModifierRooms() < 4)
                return 0;
            return run.Player.AddCoins(1);
        }
    }
}

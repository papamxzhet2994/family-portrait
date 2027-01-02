using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private const FloorModifier EncounterModifiers =
            FloorModifier.BrokenReality | FloorModifier.QuietDay | FloorModifier.FamilyPressure;
        private FloorModifier cachedEncounterModifiers;
        private int cachedPressure = -1;
        private int encounterVersion;
        internal bool TacticalEncounter => encounterVersion >= EnemyEncounter.TacticalProceduralVersion;
        private EnemyEncounter.Plan[] modifierEncounterPlans;

        private EnemyEncounter.Plan[] MakeEncounterPlans(FloorModifier modifiers,int pressure)
        {
            var size=roomFormatVersion==0 || roomFormatVersion==RoomFormatPlan.SchoolVersion ||
                IsThirdFloor && roomFormatVersion == RoomFormatPlan.ShapeVersion ? null : (System.Func<FloorRoom, Vector2>)RoomDimensions;
            EnemyEncounter.Plan[] baseline;
            if (!IsSecondFloor)
                baseline = EnemyEncounter.PlanFloorForGeometry(Layout, enemyPrefabs, configuration.Encounters,
                    modifiers, pressure, size, difficulty);
            else if (challenge != null || replayRecipe != null && encounterVersion == 0)
                baseline = EnemyEncounter.PlanSecondFloorLegacyLayout(Layout, configuration.Encounters, modifiers,
                    pressure, size, difficulty, hazardVersion != 0);
            else
                baseline = EnemyEncounter.PlanSecondFloorWithEnvironment(Layout, configuration.Encounters, modifiers,
                pressure, size, difficulty, hazardVersion != 0);
            return encounterVersion == 0 ? baseline : EnemyEncounter.PlanProceduralWithVersion(Layout, baseline,
                configuration.Encounters, configuration.ProceduralEncounters, modifiers, RoomDimensions,
                difficulty, IsSecondFloor, kind => FindEncounterEnemy(kind) != null &&
                    (kind != Enemies.Stage02Enemy.Archetype.Splitter ||
                     FindEncounterEnemy(Enemies.Stage02Enemy.Archetype.SplitterWhelp) != null) &&
                    (kind != Enemies.Stage02Enemy.Archetype.SeamDoll ||
                     FindEncounterEnemy(Enemies.Stage02Enemy.Archetype.SeamScrap) != null), encounterVersion);
        }

        // Only new encounters use new rules. Cleared rooms, recalled checkpoints and staged waves
        // never respawn a roster when a modifier is acquired or removed.
        private EnemyEncounter.Plan PlanModifiedEncounter(FloorRoom room)
        {
            if (room.Kind != RoomKind.Combat)
                return null;
            var flags = FloorModifier.None;
            if (HasModifier(FloorModifier.BrokenReality)) flags |= FloorModifier.BrokenReality;
            if (HasModifier(FloorModifier.QuietDay)) flags |= FloorModifier.QuietDay;
            if (HasModifier(FloorModifier.FamilyPressure)) flags |= FloorModifier.FamilyPressure;
            if ((flags & EncounterModifiers) == 0)
                return encounterPlans[room.Id];

            int pressure = HasModifier(FloorModifier.FamilyPressure) ? Mathf.Min(2, ExploredModifierRooms() / 3) : 0;
            if (modifierEncounterPlans == null || flags != cachedEncounterModifiers || pressure != cachedPressure)
            {
                cachedEncounterModifiers = flags;
                cachedPressure = pressure;
                modifierEncounterPlans = MakeEncounterPlans(flags, pressure);
            }
            return modifierEncounterPlans[room.Id];
        }

        internal int ExploredModifierRooms()
        {
            if (instances == null)
                return 0;
            int visited = 0;
            for (int i = 0; i < instances.Length; i++)
                if (instances[i] is RoomInstance entry && entry.State != Visit.Unvisited && Layout.Rooms[i].Kind != RoomKind.Start)
                    visited++;
            return visited;
        }

        private void RefreshModifierCombat()
        {
            if (run == null || run.Player == null)
                return;
            bool insomnia = HasModifier(FloorModifier.Insomnia);
            int pressure = Current?.Kind == RoomKind.Combat && Current.Depth > 1 &&
                HasModifier(FloorModifier.FamilyPressure) ? Mathf.Min(2, ExploredModifierRooms() / 3) : 0;
            bool unwanted = Current?.Kind == RoomKind.Combat && Current.Depth >= 3 &&
                HasModifier(FloorModifier.UnwantedAttention);
            run.Player.SetFloorCombatModifiers(insomnia, pressure, unwanted);
        }
    }
}

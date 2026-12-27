using System;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public enum RoomFormat { Standard, Great, CorridorEastWest, CorridorNorthSouth }

    public static class RoomFormatPlan
    {
        public const int CurrentVersion = 1;
        // Distinct from apartment geometry: the new School uses individually
        // authored variant interiors, not stretched apartment furnishings.
        public const int SchoolVersion = 2;
        // All three floors opt into individually authored corner-void rooms.
        // Versions 0/1/2 preserve the exact previous geometry.
        public const int ShapeVersion = 3;

        // A run chooses its geometry policy at campaign start. Old campaigns
        // that advance after the update keep the previous release's rectangle
        // policy for the next floor; v3 campaigns keep shapes across handoffs.
        public static int CampaignVersion(bool school, bool challenge, int? previousVersion)
        {
            if (challenge) return CurrentVersion;
            if (previousVersion.HasValue && previousVersion.Value != ShapeVersion)
                return school ? SchoolVersion : CurrentVersion;
            return ShapeVersion;
        }
#if UNITY_EDITOR
        public const string PreviewLegacyKey = "FamilyPortrait.FloorPreview.LegacyGeometry";
#endif

        public static RoomFormat[] Select(FloorLayout floor, int version)
        {
            var result = new RoomFormat[floor.Rooms.Count];
            if (version != CurrentVersion && version != ShapeVersion || floor.UsedFallback)
                return result;

            FloorRoom corridor = null, great = null;
            uint corridorRank = 0, greatRank = 0;
            foreach (var room in floor.Rooms)
            {
                if (!Eligible(room) || version == ShapeVersion && room.Template.HasValidShape)
                    continue;
                uint roll = Roll(floor, room, 0x4C8E102Bu);
                bool axial = HasPair(room.Exits, RoomExits.East | RoomExits.West) ||
                    HasPair(room.Exits, RoomExits.North | RoomExits.South);
                var id = room.Template.Identifier;
                // Prefer an actual apartment hallway with a straight route over a joined arena.
                uint rank = (roll >> 4) + (axial ? 1u << 29 : 0u) +
                    (id.StartsWith("hall-", StringComparison.Ordinal) || id == "photographs-wall" ? 1u << 30 : 0u);
                if (corridor == null || rank > corridorRank)
                    (corridor, corridorRank) = (room, rank);
            }
            foreach (var room in floor.Rooms)
            {
                if (!Eligible(room) || room == corridor || version == ShapeVersion && room.Template.HasValidShape)
                    continue;
                uint roll = Roll(floor, room, 0x18C926EDu);
                var id = room.Template.Identifier;
                uint rank = (roll >> 2) + (id.StartsWith("living-", StringComparison.Ordinal) ||
                    id.StartsWith("playroom-", StringComparison.Ordinal) ? 1u << 30 : 0u);
                if (great == null || rank > greatRank)
                    (great, greatRank) = (room, rank);
            }
            if (great != null)
                result[great.Id] = RoomFormat.Great;
            if (corridor != null)
            {
                var exits = corridor.Exits;
                // Align to the straight pair or the predominant axis. A corner is valid on either axis.
                int eastWest = HasPair(exits, RoomExits.East) ? 1 : 0;
                eastWest += HasPair(exits, RoomExits.West) ? 1 : 0;
                int northSouth = HasPair(exits, RoomExits.North) ? 1 : 0;
                northSouth += HasPair(exits, RoomExits.South) ? 1 : 0;
                bool horizontal = eastWest > northSouth ||
                    eastWest == northSouth && (Roll(floor, corridor, 0x850F207Cu) & 1u) == 0;
                result[corridor.Id] = horizontal ? RoomFormat.CorridorEastWest : RoomFormat.CorridorNorthSouth;
            }
            return result;
        }

        public static Vector2 Size(RoomFormat format, Vector2 authored) => format switch
        {
            RoomFormat.Great => new Vector2(19.8f, 15.2f),
            RoomFormat.CorridorEastWest => new Vector2(16.8f, 7.8f),
            RoomFormat.CorridorNorthSouth => new Vector2(9.2f, 14.2f),
            _ => authored
        };

        private static bool Eligible(FloorRoom room) => room.Kind == RoomKind.Combat && room.Depth > 1 &&
            room.Template.Footprint == Vector2Int.one && room.Template.RoomSize == new Vector2(16f, 12f);

        private static uint Roll(FloorLayout floor, FloorRoom room, uint salt) =>
            FloorModifierRules.Mix(unchecked((uint)floor.Seed ^ (uint)room.ContentSeed * 2654435761u ^ salt));

        private static bool HasPair(RoomExits exits, RoomExits bits) => (exits & bits) == bits;
    }
}

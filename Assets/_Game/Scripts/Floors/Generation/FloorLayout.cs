using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed class FloorLayout
    {
        public int Seed { get; }
        public bool UsedFallback { get; }
        public IReadOnlyList<FloorRoom> Rooms { get; }
        public FloorRoutePlan Routes { get; }
        public ChildhoodIISpecialRoomPlan SpecialRooms { get; }

        private readonly Dictionary<Vector2Int, FloorRoom> byCell;

        internal FloorLayout(int seed, bool usedFallback, FloorRoom[] rooms, FloorRoutePlan routes = null)
        {
            Seed = seed;
            UsedFallback = usedFallback;
            Rooms = Array.AsReadOnly(rooms);
            Routes = routes ?? FloorRoutePlan.Empty;
            SpecialRooms = ChildhoodIISpecialRoomPlan.Empty;
            byCell = new Dictionary<Vector2Int, FloorRoom>(rooms.Length);
            foreach (FloorRoom room in rooms)
                byCell.Add(room.Cell, room);
        }

        private FloorLayout(FloorLayout original, ChildhoodIISpecialRoomPlan specialRooms)
        {
            Seed = original.Seed;
            UsedFallback = original.UsedFallback;
            Rooms = original.Rooms;
            Routes = original.Routes;
            byCell = original.byCell;
            SpecialRooms = specialRooms;
        }

        // Applied after the checkpoint recipe has selected the catalog and built its existing topology.
        public FloorLayout WithChildhoodIISpecialRooms(int version)
        {
            var plan = ChildhoodIISpecialRoomPlan.Build(this, version);
            return ReferenceEquals(plan, SpecialRooms) ? this : new FloorLayout(this, plan);
        }

        public bool TryGetNeighbor(FloorRoom room, RoomExits side, out FloorRoom neighbor)
        {
            if ((room.Exits & side) != 0)
                return byCell.TryGetValue(room.Cell + FloorGrid.Offset(side), out neighbor);

            neighbor = null;
            return false;
        }
    }

    public sealed class FloorRoom
    {
        public int Id { get; }
        public Vector2Int Cell { get; }
        public RoomKind Kind { get; }
        public RoomExits Exits { get; }
        public int Depth { get; }
        public RoomTemplate Template { get; }
        public int ContentSeed { get; }

        internal FloorRoom(int id, Vector2Int cell, RoomKind kind, RoomExits exits, int depth,
            RoomTemplate template, int contentSeed)
        {
            Id = id;
            Cell = cell;
            Kind = kind;
            Exits = exits;
            Depth = depth;
            Template = template;
            ContentSeed = contentSeed;
        }
    }
}

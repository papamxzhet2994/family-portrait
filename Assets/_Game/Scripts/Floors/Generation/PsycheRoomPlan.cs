namespace FamilyPortrait.Floors
{
    // One potential door. Its host must be cleared before this dead end is reachable.
    public sealed class PsycheRoomPlan
    {
        public FloorRoom Site { get; }
        public FloorRoom Host { get; }
        private readonly uint chance;
        private readonly bool second;

        public static bool IsPsyche(ChildhoodIISpecialRoomKind kind) =>
            kind is ChildhoodIISpecialRoomKind.Consolation or ChildhoodIISpecialRoomKind.Breakdown;

        private PsycheRoomPlan(FloorLayout layout, FloorRoom site, FloorRoom host)
        {
            Site = site;
            second = ChildhoodIISpecialRoomPlan.IsFromSecondFloor(site);
            Host = host;
            chance = FloorRoutePlan.RollForRoom(layout.Seed, site.ContentSeed, 0x56DB147Fu) % 100;
        }

        public ChildhoodIISpecialRoomKind Resolve(bool hurt)
        {
            int threshold = hurt ? (second ? 44 : 22) : (second ? 54 : 28);
            if (chance >= threshold)
                return ChildhoodIISpecialRoomKind.None;
            return hurt ? ChildhoodIISpecialRoomKind.Breakdown : ChildhoodIISpecialRoomKind.Consolation;
        }

        public static PsycheRoomPlan Find(FloorLayout layout)
        {
            if (layout.UsedFallback)
                return null;
            var routes = layout.Routes;
            FloorRoom site = null, host = null;
            uint best = 0;
            foreach (var room in layout.Rooms)
            {
                if (room.Depth < 2 || room.Kind is not (RoomKind.Abandoned or RoomKind.Choice or RoomKind.Curse) ||
                    layout.SpecialRooms.KindFor(room.Id) != ChildhoodIISpecialRoomKind.None ||
                    room.Id == routes.GatedRoomId || room.Id == routes.PostBossRoomId ||
                    room.Id == routes.ConditionalRoomId || room.Id == routes.RareEventRoomId)
                    continue;
                int mask = (int)room.Exits;
                if (mask == 0 || (mask & (mask - 1)) != 0 ||
                    !layout.TryGetNeighbor(room, room.Exits, out var neighbor) || neighbor.Kind != RoomKind.Combat ||
                    routes.SecretShortcut?.Includes(room.Id, neighbor.Id) == true)
                    continue;
                uint rank = FloorRoutePlan.RollForRoom(layout.Seed, room.ContentSeed, 0x937CA3B1u);
                if (site != null && rank <= best)
                    continue;
                best = rank;
                site = room;
                host = neighbor;
            }
            return site == null ? null : new PsycheRoomPlan(layout, site, host);
        }
    }
}

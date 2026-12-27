using System;

namespace FamilyPortrait.Floors
{
    public enum ChildhoodIISpecialRoomKind : byte
    {
        None, LostAndFound, TheBargain, WrongDoor, TheCollector, BehindTheWall, DoubleTrouble,
        SecondChance, QuietRoom,
        // Dynamic campaign leaves use the same presentation and interaction hooks.
        Consolation, Breakdown
    }

    /// <summary>
    /// Stable content overlays for optional dead ends on the second floor. Assigning a special
    /// does not change doors, template GUIDs, seeds, or room identities in the underlying layout.
    /// </summary>
    public sealed class ChildhoodIISpecialRoomPlan
    {
        public const int CurrentVersion = 1;
        public static ChildhoodIISpecialRoomPlan Empty { get; } = new(Array.Empty<ChildhoodIISpecialRoomKind>(), 0);
        private readonly ChildhoodIISpecialRoomKind[] byRoom;
        public int Count { get; }

        private ChildhoodIISpecialRoomPlan(ChildhoodIISpecialRoomKind[] byRoom, int count)
        {
            this.byRoom = byRoom;
            Count = count;
        }

        public ChildhoodIISpecialRoomKind KindFor(int roomId) =>
            (uint)roomId < (uint)byRoom.Length ? byRoom[roomId] : ChildhoodIISpecialRoomKind.None;

        public static string Title(ChildhoodIISpecialRoomKind kind) => kind switch
        {
            ChildhoodIISpecialRoomKind.LostAndFound => "Lost & Found",
            ChildhoodIISpecialRoomKind.TheBargain => "The Bargain",
            ChildhoodIISpecialRoomKind.WrongDoor => "Wrong Door",
            ChildhoodIISpecialRoomKind.TheCollector => "The Collector",
            ChildhoodIISpecialRoomKind.BehindTheWall => "Behind the Wall",
            ChildhoodIISpecialRoomKind.DoubleTrouble => "Double Trouble",
            ChildhoodIISpecialRoomKind.SecondChance => "Second Chance",
            ChildhoodIISpecialRoomKind.QuietRoom => "Quiet Room",
            ChildhoodIISpecialRoomKind.Consolation => "Утешение",
            ChildhoodIISpecialRoomKind.Breakdown => "Срыв",
            _ => null
        };

        internal static ChildhoodIISpecialRoomPlan Build(FloorLayout layout, int version)
        {
            if (version != CurrentVersion || layout.UsedFallback || layout.Rooms.Count == 0 ||
                !IsFromSecondFloor(layout.Rooms[0]))
                return Empty;

            var assignments = new ChildhoodIISpecialRoomKind[layout.Rooms.Count];
            int count = 0, serviceCount = 0;
            uint Roll(uint salt) => FloorRoutePlan.RollForRoom(layout.Seed, 0, salt) % 100u;

            bool Place(ChildhoodIISpecialRoomKind kind, RoomKind mask, uint salt, int minimumDepth = 2,
                RoomKind preferred = 0, bool allowPaidLeaf = false)
            {
                int best = -1;
                uint bestRank = 0;
                foreach (var room in layout.Rooms)
                {
                    if ((room.Kind & mask) == 0 || !IsFromSecondFloor(room) || room.Depth < minimumDepth ||
                        assignments[room.Id] != ChildhoodIISpecialRoomKind.None)
                        continue;
                    if (room.Id == layout.Routes.PostBossRoomId ||
                        room.Id == layout.Routes.GatedRoomId && !allowPaidLeaf)
                        continue;

                    // Only repurpose a dead end: any extra locks/conditions are out of the way
                    // of start, treasure and boss. Never put a new entrance on either end of the run.
                    var side = room.Exits;
                    int bits = (int)side;
                    if (bits == 0 || (bits & (bits - 1)) != 0 ||
                        !layout.TryGetNeighbor(room, side, out var host) || host.Kind is RoomKind.Start or RoomKind.Boss)
                        continue;

                    uint rank = FloorRoutePlan.RollForRoom(layout.Seed, room.ContentSeed, salt) >> 1;
                    if ((room.Kind & preferred) != 0)
                        rank |= 1u << 31;
                    if (best < 0 || rank > bestRank)
                    {
                        best = room.Id;
                        bestRank = rank;
                    }
                }
                if (best < 0)
                    return false;
                assignments[best] = kind;
                count++;
                return true;
            }

            // Existing cracks and optional dead ends host the hidden rooms instead of stacking
            // another secret branch atop the existing generation plan.
            bool wrongDoor = Roll(0xB0292DAFu) < 24u && Place(ChildhoodIISpecialRoomKind.WrongDoor,
                RoomKind.Event | RoomKind.Choice | RoomKind.Abandoned, 0x7C76A4D7u, 3,
                preferred: RoomKind.Abandoned);
            if (!wrongDoor && Roll(0xBF815A33u) < 78u)
                Place(ChildhoodIISpecialRoomKind.BehindTheWall, RoomKind.Secret, 0xEBCD51A9u);

            if (Roll(0x63175D23u) < 55u)
                Place(ChildhoodIISpecialRoomKind.DoubleTrouble, RoomKind.Challenge, 0xDA3D8D81u, 3);

            // A cap preserves visits to regular shops, memories and trials. Curated slots receive
            // distinct service mixes on different seeds; harder-to-fit rooms claim a slot first.
            const RoomKind CommonService = RoomKind.Event | RoomKind.Choice | RoomKind.Abandoned;
            if (Roll(0x76562263u) < 17u && Place(ChildhoodIISpecialRoomKind.SecondChance,
                CommonService, 0xE0DA3079u, 3, RoomKind.Choice))
                serviceCount++;
            if (Roll(0x0017D481u) < 49u &&
                (Place(ChildhoodIISpecialRoomKind.TheBargain, RoomKind.Curse, 0xFEEC70D1u, 3) ||
                Roll(0x0319CD49u) < 39u && Place(ChildhoodIISpecialRoomKind.TheBargain,
                    CommonService, 0xFD7D5699u, 3, RoomKind.Event)))
                serviceCount++;

            // Rotate the service priority so the last candidate is not starved by the cap.
            int rotation = (int)(Roll(0xAB870A03u) % 3u);
            for (int i = 0; i < 3 && serviceCount < 2; i++)
            {
                int pick = (i + rotation) % 3;
                bool placed = pick switch
                {
                    0 => Roll(0xD244E815u) < 74u && Place(ChildhoodIISpecialRoomKind.LostAndFound,
                        CommonService, 0xA6B03569u, preferred: RoomKind.Abandoned, allowPaidLeaf: true),
                    1 => Roll(0xD6A9E981u) < 59u && Place(ChildhoodIISpecialRoomKind.TheCollector,
                        CommonService | RoomKind.Shop, 0x240A7F41u, preferred: RoomKind.Abandoned, allowPaidLeaf: true),
                    _ => Roll(0xFCFC6CA1u) < 75u && Place(ChildhoodIISpecialRoomKind.QuietRoom,
                        CommonService, 0x63DFF5F7u, preferred: RoomKind.Event)
                };
                if (placed)
                    serviceCount++;
            }

            return count == 0 ? Empty : new ChildhoodIISpecialRoomPlan(assignments, count);
        }

        internal static bool IsFromSecondFloor(FloorRoom room) =>
            room.Template.Identifier.StartsWith("ch2-", StringComparison.Ordinal);
    }
}

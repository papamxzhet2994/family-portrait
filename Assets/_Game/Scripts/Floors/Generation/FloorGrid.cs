using System;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    [Flags]
    public enum RoomKind
    {
        Start = 1, Combat = 2, Treasure = 4, Shop = 8, Secret = 16, Event = 32, Boss = 64, Challenge = 128, Curse = 256, Choice = 512, Sonya = 1024, Abandoned = 2048
    }

    [Flags]
    public enum RoomExits
    {
        None = 0, North = 1, East = 2, South = 4, West = 8, All = 15
    }

    public static class FloorGrid
    {
        public static RoomExits Direction(int index) => (RoomExits)(1 << index);

        public static Vector2Int Offset(RoomExits side) => side switch
        {
            RoomExits.North => Vector2Int.up,
            RoomExits.East => Vector2Int.right,
            RoomExits.South => Vector2Int.down,
            RoomExits.West => Vector2Int.left,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Expected a cardinal side.")
        };

        public static RoomExits Opposite(RoomExits side) => side switch
        {
            RoomExits.North => RoomExits.South,
            RoomExits.East => RoomExits.West,
            RoomExits.South => RoomExits.North,
            RoomExits.West => RoomExits.East,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Expected a cardinal side.")
        };
    }
}

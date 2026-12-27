using System;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    [CreateAssetMenu(menuName = "Family Portrait/Room Template")]
    public sealed class RoomTemplate : ScriptableObject
    {
        [SerializeField] private string identifier;
        [SerializeField] private string title;
        [SerializeField] private GameObject environment;
        // School format presentation is opt-in. The original prefab and dimensions
        // remain authoritative for legacy checkpoints and logical generation.
        [SerializeField] private GameObject schoolFormatEnvironment;
        [SerializeField] private Vector2 schoolFormatSize;
        [SerializeField] private RoomKind roomKinds;
        [SerializeField] private RoomExits supportedExits;
        [SerializeField] private Vector2 roomSize = new Vector2(16f, 12f);
        [SerializeField] private Vector2Int footprint = Vector2Int.one;
        [SerializeField, Range(0, 3)] private int difficulty;
        [SerializeField, Range(1, 100)] private int weight = 1;
        [SerializeField] private Vector3[] entryPoints;
        [SerializeField] private Vector3[] enemySpawns;
        [SerializeField] private Vector3 rewardPoint;
        [SerializeField] private Color fillColor = Color.white;

        public string Identifier => identifier;
        public string Title => title;
        public GameObject Environment => environment;
        public GameObject SchoolFormatEnvironment => schoolFormatEnvironment;
        public Vector2 SchoolFormatSize => schoolFormatSize;
        public RoomKind RoomKinds => roomKinds;
        public RoomExits SupportedExits => supportedExits;
        public Vector2 RoomSize => roomSize;
        public Vector2Int Footprint => footprint;
        public int Difficulty => difficulty;
        public int Weight => weight;
        public Vector3 RewardPoint => rewardPoint;
        public Color FillColor => fillColor;
        public ReadOnlySpan<Vector3> EntryPoints => entryPoints;
        public ReadOnlySpan<Vector3> EnemySpawns => enemySpawns;

        public bool Supports(RoomKind kind, RoomExits exits) =>
            footprint == Vector2Int.one && weight > 0 && (roomKinds & kind) == kind &&
            (supportedExits & exits) == exits && RoomSize.x > 0f && RoomSize.y > 0f && EntryPoints.Length == 4 &&
            (kind != RoomKind.Combat || EnemySpawns.Length > 0) && (kind != RoomKind.Challenge || EnemySpawns.Length >= 3) && (kind == RoomKind.Start || environment != null);
    }
}

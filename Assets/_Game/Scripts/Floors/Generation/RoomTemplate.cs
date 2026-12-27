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
        // Corner voids use local metres: (minX, minZ, maxX, maxZ).
        // An alternate interior is required so a shape never clips furniture blindly.
        [SerializeField] private GameObject shapeEnvironment;
        [SerializeField] private Vector4[] shapeCutouts;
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
        public GameObject ShapeEnvironment => shapeEnvironment;
        public ReadOnlySpan<Vector4> ShapeCutouts => shapeCutouts;
        public bool HasValidShape
        {
            get
            {
                if (!shapeEnvironment || shapeCutouts == null || shapeCutouts.Length is < 1 or > 4 ||
                    footprint != Vector2Int.one || roomSize != new Vector2(16f, 12f))
                    return false;
                int corners = 0;
                foreach (Vector4 cut in shapeCutouts)
                {
                    bool left = Mathf.Approximately(cut.x, -8f) && cut.z <= -2.1f && cut.z > -8f;
                    bool right = Mathf.Approximately(cut.z, 8f) && cut.x >= 2.1f && cut.x < 8f;
                    bool south = Mathf.Approximately(cut.y, -6f) && cut.w <= -2.1f && cut.w > -6f;
                    bool north = Mathf.Approximately(cut.w, 6f) && cut.y >= 2.1f && cut.y < 6f;
                    if (!(left || right) || !(north || south)) return false;
                    // The shared shell uses two-metre tiles. A fractional Z cut
                    // can shorten a tile, but a fractional X cut would require
                    // splitting one tile into two rectangles. Reject it rather
                    // than leave a floating or collidable piece in the void.
                    float innerX = left ? cut.z : cut.x;
                    if (Mathf.Abs(innerX - Mathf.Round(innerX * .5f) * 2f) > .0001f)
                        return false;
                    int corner = 1 << ((right ? 1 : 0) + (north ? 2 : 0));
                    if ((corners & corner) != 0) return false;
                    corners |= corner;
                }
                return true;
            }
        }

        public static bool IsShapeVoid(Vector3 point, ReadOnlySpan<Vector4> cutouts, float margin = 0f)
        {
            foreach (Vector4 cut in cutouts)
                if (point.x > cut.x - margin && point.x < cut.z + margin &&
                    point.z > cut.y - margin && point.z < cut.w + margin)
                    return true;
            return false;
        }

        public static Vector3 ClampShapePoint(Vector3 point, ReadOnlySpan<Vector4> cutouts, float margin)
        {
            foreach (Vector4 cut in cutouts)
            {
                if (!(point.x > cut.x - margin && point.x < cut.z + margin &&
                    point.z > cut.y - margin && point.z < cut.w + margin))
                    continue;
                float x = cut.x < 0f ? cut.z + margin : cut.x - margin;
                float z = cut.y < 0f ? cut.w + margin : cut.y - margin;
                if (Mathf.Abs(point.x - x) <= Mathf.Abs(point.z - z)) point.x = x;
                else point.z = z;
            }
            return point;
        }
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

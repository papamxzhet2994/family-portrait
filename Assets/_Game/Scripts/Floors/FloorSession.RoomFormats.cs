using System.Collections.Generic;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private RoomFormat[] roomFormats;
        private int roomFormatVersion;

        public Vector2 RoomDimensions(FloorRoom room) => room == null ? Vector2.zero :
            UsesShape(room) ? room.Template.RoomSize :
            IsThirdFloor ? (UsesSchoolFormat(room) ? room.Template.SchoolFormatSize : room.Template.RoomSize) : RoomFormatPlan.Size(roomFormats != null && room.Id >= 0 && room.Id < roomFormats.Length
                ? roomFormats[room.Id] : RoomFormat.Standard, room.Template.RoomSize);

        private readonly Dictionary<RoomTemplate, bool> shapeShellSupport = new();

        private bool UsesShape(FloorRoom room)
        {
            if (room == null || roomFormatVersion != RoomFormatPlan.ShapeVersion ||
                room.Kind != RoomKind.Combat || !room.Template.HasValidShape ||
                Layout != null && SpecialKind(room) != ChildhoodIISpecialRoomKind.None)
                return false;
            if (!shapeShellSupport.TryGetValue(room.Template, out bool valid))
                shapeShellSupport[room.Template] = valid = RoomShapeShell.CanApply(room.Template.ShapeEnvironment.transform);
            return valid;
        }

        public System.ReadOnlySpan<Vector4> RoomCutouts(FloorRoom room) =>
            UsesShape(room) ? room.Template.ShapeCutouts : default;

        private bool UsesSchoolFormat(FloorRoom room) => IsThirdFloor &&
            (roomFormatVersion is RoomFormatPlan.SchoolVersion or RoomFormatPlan.ShapeVersion) && !UsesShape(room) && room.Template.SchoolFormatEnvironment &&
            room.Template.SchoolFormatSize.x >= 10f && room.Template.SchoolFormatSize.x <= 20f &&
            room.Template.SchoolFormatSize.y >= 8.5f && room.Template.SchoolFormatSize.y <= 16f &&
            HasSchoolFormatShell(room.Template.SchoolFormatEnvironment.transform);

        private GameObject EnvironmentFor(FloorRoom room) => UsesShape(room) ? room.Template.ShapeEnvironment : UsesSchoolFormat(room)
            ? room.Template.SchoolFormatEnvironment : room.Template.Environment;

        private Vector3 VariantRoomPoint(FloorRoom room, Vector3 authored) => UsesShape(room) || UsesSchoolFormat(room)
            ? RoomPoint(room, authored) : authored;

        private Vector3 RoomPoint(FloorRoom room, Vector3 authored)
        {
            Vector2 size = RoomDimensions(room);
            Vector2 basis = room.Template.RoomSize;
            var point = new Vector3(authored.x * size.x / basis.x, authored.y, authored.z * size.y / basis.y);
            return UsesShape(room) ? RoomTemplate.ClampShapePoint(point, RoomCutouts(room), .65f) : point;
        }

        private Vector3[] EntryPointsFor(FloorRoom room)
        {
            var points = room.Template.EntryPoints;
            if (RoomDimensions(room) == room.Template.RoomSize)
                return points.ToArray();

            var mapped = new Vector3[points.Length];
            Vector2 shift = (RoomDimensions(room) - room.Template.RoomSize) * .5f;
            for (int i = 0; i < mapped.Length; i++)
            {
                var entry = points[i];
                // Preserve step-in clearance from the threshold rather than stretching it.
                entry.x += Mathf.Sign(entry.x) * (Mathf.Abs(entry.x) > .01f ? shift.x : 0f);
                entry.z += Mathf.Sign(entry.z) * (Mathf.Abs(entry.z) > .01f ? shift.y : 0f);
                mapped[i] = entry;
            }
            return mapped;
        }

        private void ApplyRoomFormat(FloorRoom room, Transform environment)
        {
            if (UsesShape(room))
            {
                RoomShapeShell.Apply(environment, RoomCutouts(room), !IsSecondFloor && !IsThirdFloor);
                if (IsThirdFloor)
                {
                    HardenSchoolShell(environment);
                    DressSchoolDoorVisuals(environment);
                }
                return;
            }
            // School variant interiors already have their final proportions. Only
            // adjust the inherited shell; never stretch furnishings or door hinges.
            if (IsThirdFloor)
            {
                if (UsesSchoolFormat(room))
                    ResizeSchoolShell(environment, room.Template.RoomSize, RoomDimensions(room));
                HardenSchoolShell(environment);
                DressSchoolDoorVisuals(environment);
                return;
            }
            Vector2 authored = room.Template.RoomSize;
            Vector2 size = RoomDimensions(room);
            if (size == authored)
                return;

            Transform shell = environment.Find("Cold apartment shell") ?? environment;
            Transform wallShell = shell.Find("Walls and openings");
            Transform floorShell = null;
            foreach (Transform child in shell)
                if (child.name.StartsWith("Floor ·", System.StringComparison.Ordinal))
                {
                    floorShell = child;
                    break;
                }
            if (wallShell == null || floorShell == null)
            {
                Debug.LogWarning($"CHILDHOOD I: {room.Template.Identifier} does not have a resizable apartment shell.", environment);
                roomFormats[room.Id] = RoomFormat.Standard;
                return;
            }

            var scale = new Vector3(size.x / authored.x, 1f, size.y / authored.y);
            Vector3 oldWall = wallShell.localScale, oldFloor = floorShell.localScale;
            var moved = new List<(Transform node, Vector3 local)>();
            wallShell.localScale = Vector3.Scale(wallShell.localScale, scale);
            floorShell.localScale = Vector3.Scale(floorShell.localScale, scale);
            // Change the position of furnishings, never the size or skeleton of the furniture.
            // Empty organizers are recursed into; an authored prop keeps all of its children together.
            foreach (Transform child in environment)
                if (child == shell)
                {
                    foreach (Transform furnishing in shell)
                        if (furnishing != wallShell && furnishing != floorShell)
                            MoveProp(furnishing);
                }
                else if (child != wallShell && child != floorShell)
                    MoveProp(child);

            // Protect all door approaches before keeping a reshaped floor. A custom placement
            // that closes a lane falls back to its untouched authored room.
            var bounds = new EncounterSpace(environment.parent, room, size, EntryPointsFor(room));
            if (!bounds.HasUsableDoorRoutes())
            {
                foreach (var prop in moved)
                    prop.node.localPosition = prop.local;
                wallShell.localScale = oldWall;
                floorShell.localScale = oldFloor;
                roomFormats[room.Id] = RoomFormat.Standard;
            }

            void MoveProp(Transform node)
            {
                Vector3 p = environment.InverseTransformPoint(node.position);
                Vector3 local = node.localPosition;
                if (Mathf.Abs(local.x) < .001f && Mathf.Abs(local.z) < .001f &&
                    node.GetComponent<Renderer>() == null && node.GetComponent<Collider>() == null &&
                    node.GetComponent<Light>() == null)
                {
                    foreach (Transform child in node)
                        MoveProp(child);
                    return;
                }
                moved.Add((node, local));
                p.x *= scale.x;
                p.z *= scale.z;
                node.position = environment.TransformPoint(p);
            }
        }
        private static bool HasSchoolFormatShell(Transform environment)
        {
            Transform shell = environment.Find("School shell");
            Transform walls = shell ? shell.Find("Walls and openings") : null;
            return walls && shell.Find("Floor · 16 × 12 m") &&
                walls.Find("North") && walls.Find("East") && walls.Find("South") && walls.Find("West");
        }

        internal static void ResizeSchoolShell(Transform environment, Vector2 authored, Vector2 size)
        {
            if (!HasSchoolFormatShell(environment) || authored == size)
                return;
            Transform shell = environment.Find("School shell");
            Transform walls = shell.Find("Walls and openings");
            Transform floor = shell.Find("Floor · 16 × 12 m");
            floor.localScale = Vector3.Scale(floor.localScale,
                new Vector3(size.x / authored.x, 1f, size.y / authored.y));
            ResizeSide(walls.Find("North"), true, 1f);
            ResizeSide(walls.Find("South"), true, -1f);
            ResizeSide(walls.Find("East"), false, 1f);
            ResizeSide(walls.Find("West"), false, -1f);

            // Corner caps belong directly to the wall container, not to the
            // four side modules. Keep their wall-thickness offset and move
            // them with both new edges; otherwise the old posts remain inside
            // wider rooms or outside narrower ones, leaving open shell corners.
            Vector2 cornerShift = (size - authored) * .5f;
            foreach (Transform corner in walls)
            {
                if (corner.name is not ("WallCorner" or "WallCornerCut"))
                    continue;

                Vector3 p = corner.localPosition;
                p.x += Mathf.Sign(p.x) * cornerShift.x;
                p.z += Mathf.Sign(p.z) * cornerShift.y;
                corner.localPosition = p;
            }

            void ResizeSide(Transform side, bool northSouth, float sign)
            {
                // Move the entire doorway and leaf by translation only. Their
                // local width, depth, pivots, trigger and 102-degree swing stay exact.
                Vector3 p = side.localPosition;
                if (northSouth) p.z += sign * (size.y - authored.y) * .5f;
                else p.x += sign * (size.x - authored.x) * .5f;
                side.localPosition = p;
                // The inherited wall modules start at x=±1 in side-local space.
                // Fit them to the new corners around the unchanged two-meter opening.
                float oldHalf = (northSouth ? authored.x : authored.y) * .5f;
                float newHalf = (northSouth ? size.x : size.y) * .5f;
                float factor = (newHalf - 1f) / (oldHalf - 1f);
                foreach (Transform segment in side)
                {
                    if (segment.name is not ("WallStraight" or "WallStraightCut"))
                        continue;
                    Vector3 local = segment.localPosition;
                    local.x = Mathf.Sign(local.x) * (1f + (Mathf.Abs(local.x) - 1f) * factor);
                    segment.localPosition = local;
                    Vector3 scale = segment.localScale;
                    scale.x *= factor;
                    segment.localScale = scale;
                }
            }
        }

        // A cutaway is a camera presentation, not a low physical room boundary.
        // Only this room instance is modified: Childhood I/II shared assets stay
        // untouched, and a real door still rotates, yields and locks normally.
        internal static void HardenSchoolShell(Transform environment)
        {
            Transform shell = environment.Find("School shell");
            if (shell == null)
                return;
            int solid = LayerMask.NameToLayer("EnvironmentSolid");
            foreach (BoxCollider box in shell.GetComponentsInChildren<BoxCollider>(true))
            {
                if (box.gameObject.layer != solid || box.isTrigger)
                    continue;
                if (box.name is "WallStraightCut" or "WallCornerCut" or "WallWithDoorCut"
                    or "DoorRecessCut" or "Wall infill")
                    RaiseCutaway(box, 3f);
            }
            // Restore the physical height of the cutaway door leaf as well,
            // preserving its pivot, thickness, swing and enabled state.
            foreach (RoomOpening opening in shell.GetComponentsInChildren<RoomOpening>(true))
                if (opening.Door != null && opening.Door.Leaf != null)
                    RaiseCutaway(opening.Door.Leaf, 2.506f);

            static void RaiseCutaway(BoxCollider box, float target)
            {
                // The inherited low cutaways are .431/.452m. Ignore unrelated
                // thin floors, sills, upper lintels and already full-height walls.
                Vector3 size = box.size, center = box.center;
                float bottom = center.y - size.y * .5f;
                if (box.isTrigger || size.y < .35f || size.y > .60f || Mathf.Abs(bottom) > .08f)
                    return;
                size.y = target;
                center.y = bottom + target * .5f;
                box.size = size;
                box.center = center;
            }
        }

        // A School-only visual swap: preserve authored hinge, animation, lock,
        // wall/door activation, prefab instance IDs and collision shapes.
        internal static void DressSchoolDoorVisuals(Transform environment)
        {
            Transform shell = environment.Find("School shell");
            if (shell == null)
                return;
            const string path = "SchoolI/Doors/";
            var models = new Dictionary<string, GameObject>();
            foreach (RoomOpening opening in shell.GetComponentsInChildren<RoomOpening>(true))
            foreach (MeshFilter filter in opening.GetComponentsInChildren<MeshFilter>(true))
            {
                string key = filter.name switch
                {
                    "Door Mesh" => "SchoolDoorLeaf",
                    "DoorCut Mesh" => "SchoolDoorLeafCut",
                    "DoorFrame Mesh" => "SchoolDoorFrame",
                    "DoorFrameCut Mesh" => "SchoolDoorFrameCut",
                    "WallPlinth Mesh" when IsInfill(filter.transform, opening.transform) => "SchoolWallInfillPlinth",
                    "WallStraight Mesh" when IsInfill(filter.transform, opening.transform) => "SchoolWallInfillUpper",
                    _ => null
                };
                if (key == null || filter.sharedMesh == null)
                    continue;
                if (!models.TryGetValue(key, out var model))
                    models[key] = model = Resources.Load<GameObject>(path + key);
                if (!model)
                    continue;
                var replacement = model.GetComponentInChildren<MeshFilter>(true);
                var oldRenderer = filter.GetComponent<MeshRenderer>();
                var newRenderer = replacement != null ? replacement.GetComponent<MeshRenderer>() : null;
                if (replacement == null || replacement.sharedMesh == null || oldRenderer == null || newRenderer == null)
                    continue;
                // FBX exporter/importer axes and units are deliberately copied from
                // the predecessor. Refuse an incorrectly imported envelope, instead
                // of changing a transform or letting geometry jump from its hinge.
                Bounds previous = filter.sharedMesh.bounds, next = replacement.sharedMesh.bounds;
                if (Vector3.Distance(previous.center, next.center) > .005f ||
                    Vector3.Distance(previous.size, next.size) > .005f ||
                    newRenderer.sharedMaterials.Length != replacement.sharedMesh.subMeshCount)
                {
                    Debug.LogWarning("School doorway visual bounds mismatch: " + key, filter);
                    continue;
                }
                filter.sharedMesh = replacement.sharedMesh;
                oldRenderer.sharedMaterials = newRenderer.sharedMaterials;
            }

            static bool IsInfill(Transform part, Transform opening)
            {
                for (Transform node = part; node != null && node != opening; node = node.parent)
                    if (node.name == "Wall infill")
                        return true;
                return false;
            }
        }

        private sealed partial class EncounterSpace
        {
            internal bool HasUsableDoorRoutes()
            {
                int first = -1;
                for (int i = 0; i < doorEntries.Length; i++)
                    if ((room.Exits & FloorGrid.Direction(i)) != 0)
                    {
                        first = i;
                        break;
                    }
                if (first < 0)
                    return false;
                Vector3 start = PlayerEntry(first);
                var connected = ReachableFrom(start);
                bool hasClearCombatSpace = false;
                for (int i = 0; i < connected.Length; i++)
                    if (connected[i] && (Point(i) - start).sqrMagnitude >= 16f && !InDoorLane(Point(i)))
                    {
                        hasClearCombatSpace = true;
                        break;
                    }
                if (!hasClearCombatSpace)
                    return false;

                for (int side = 0; side < doorEntries.Length; side++)
                {
                    if ((room.Exits & FloorGrid.Direction(side)) == 0)
                        continue;
                    int index = NearestFree(doorEntries[side]);
                    if (index < 0 || !connected[index] ||
                        (Point(index) - doorEntries[side]).sqrMagnitude > 1.15f * 1.15f)
                        return false;
                }
                return true;
            }
        }
    }
}

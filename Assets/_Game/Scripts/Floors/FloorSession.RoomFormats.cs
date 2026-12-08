using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private RoomFormat[] roomFormats;
        private int roomFormatVersion;

        public Vector2 RoomDimensions(FloorRoom room) => room == null ? Vector2.zero :
            RoomFormatPlan.Size(roomFormats != null && room.Id >= 0 && room.Id < roomFormats.Length
                ? roomFormats[room.Id] : RoomFormat.Standard, room.Template.RoomSize);

        private Vector3 RoomPoint(FloorRoom room, Vector3 authored)
        {
            Vector2 size = RoomDimensions(room);
            Vector2 basis = room.Template.RoomSize;
            return new Vector3(authored.x * size.x / basis.x, authored.y, authored.z * size.y / basis.y);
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

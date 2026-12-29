using System;
using FamilyPortrait.Floors;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    // All coordinates are authored against the same 16 x 12 shell as the room templates.
    public sealed class ChildhoodInterior : ScriptableObject
    {
        [Serializable]
        public sealed class Arrangement
        {
            public string room;
            public GameObject left, right, hanging, textile;
            public Vector2 carpetSize;
            public float angle;
            public Vector2 carpetOffset;
            public Furnishing[] furniture;
        }

        [Serializable]
        public struct Furnishing
        {
            public GameObject prefab;
            public Vector2 position;
            public float yaw;
        }

        public Arrangement[] rooms;
        public GameObject threshold;
        public Texture2D windowBackdrop;

        internal GameObject Dress(Transform parent, FloorRoom room, Vector2 size) =>
            DressShaped(parent, room, size, default);

        internal GameObject DressShaped(Transform parent, FloorRoom room, Vector2 size, ReadOnlySpan<Vector4> cutouts)
        {
            if (rooms == null) return null;
            Arrangement plan = Array.Find(rooms, item => item != null && item.room == room.Template.Identifier);
            if (plan == null) return null;
            var stage = new GameObject("Childhood · interior").transform;
            stage.SetParent(parent, false);
            float span = size.x * .5f - 1.28f;
            float north = size.y * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                var set = side < 0 ? plan.left : plan.right;
                Transform wallSet = Place(set, stage, new Vector3(side*(1.17f+span*.5f), 0, north-.17f),
                    new Vector3(span/6.7f, 1, 1), 0);
                if (KeepDecoration(wallSet, parent, cutouts))
                    ChildhoodWindowView.Install(wallSet, set, plan.room, side, windowBackdrop);
            }
            Transform hanging = Place(plan.hanging, stage, new Vector3(0, 0, north-.59f), new Vector3(size.x/16f, 1, 1), 0);
            if (KeepDecoration(hanging, parent, cutouts))
                ChildhoodFairyLights.Install(hanging, plan.hanging);
            Vector2 factor = new(size.x / 16, size.y / 12);
            Vector2 carpet = Vector2.Scale(plan.carpetSize, factor);
            Vector2 offset = Vector2.Scale(plan.carpetOffset, factor);
            if (plan.textile && carpet.x > 0 && carpet.y > 0)
            {
                // Below RoomLightRig's contact shadows and the footprints left by Adam.
                var rug = Place(plan.textile, stage, new Vector3(offset.x,.004f,offset.y),
                    new Vector3(carpet.x,1,carpet.y), plan.angle);
                if (KeepDecoration(rug, parent, cutouts))
                    parent.GetComponentInChildren<RoomDressing>(true)?.ClearUnderCarpet(rug);
            }
            foreach (RoomOpening entrance in parent.GetComponentsInChildren<RoomOpening>(true))
            {
                // Parent the sill to the actual door frame. Hidden exits remain hidden.
                if (entrance.HasDoor)
                    Place(threshold, entrance.transform, new Vector3(0,.014f,-.41f), Vector3.one, 0);
            }
            if (room.Kind != RoomKind.Combat || plan.furniture == null || plan.furniture.Length == 0) return null;

            // Keep the cross between entrances and split the perimeter into short loops.
            var solids = parent.GetComponentsInChildren<BoxCollider>(true);
            Transform obstacles = null;
            foreach (Furnishing item in plan.furniture)
            {
                if (!item.prefab || !item.prefab.TryGetComponent<BoxCollider>(out var box)) continue;
                Vector2 slot = item.position;
                Vector3 p = new(slot.x, 0, slot.y);
                // Leave a clear cross, including the narrower horizontal corridors.
                if (size.x < 11) p.z *= 1.30f;
                if (size.y < 9) p.x *= .84f;
                if (size.x > 18) p *= 1.22f;
                var rotation = Quaternion.Euler(0, item.yaw, 0);
                Vector3 extent = Abs(rotation * Vector3.right * box.size.x) +
                    Abs(rotation * Vector3.forward * box.size.z) + Vector3.up * box.size.y;
                var area = new Bounds(p + rotation * box.center, extent);
                if (RoomShapeShell.Outside(area, cutouts) || !Available(parent, area, size, room.Template, solids)) continue;
                if (!obstacles)
                {
                    obstacles = new GameObject("Detours").transform;
                    obstacles.SetParent(stage, false);
                }
                Place(item.prefab, obstacles, p, Vector3.one, item.yaw);
            }
            return obstacles ? obstacles.gameObject : null;
        }

        // A shape variant has an individually authored perimeter. Do not retain
        // the optional rectangular cornice/rug when its visual mesh crosses a recess.
        private static bool KeepDecoration(Transform node, Transform root, ReadOnlySpan<Vector4> cutouts)
        {
            if (!node) return false;
            if (cutouts.Length == 0) return true;
            foreach (var filter in node.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                Bounds local = filter.sharedMesh.bounds;
                Matrix4x4 toRoom = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Vector3 e = local.extents;
                Vector3 extent = Abs(toRoom.MultiplyVector(Vector3.right * e.x)) +
                    Abs(toRoom.MultiplyVector(Vector3.up * e.y)) + Abs(toRoom.MultiplyVector(Vector3.forward * e.z));
                if (!RoomShapeShell.Outside(new Bounds(toRoom.MultiplyPoint3x4(local.center), extent * 2f), cutouts)) continue;
                node.gameObject.SetActive(false);
                return false;
            }
            return true;
        }

        private static bool Available(Transform root, Bounds area, Vector2 size, RoomTemplate template,
            BoxCollider[] solids)
        {
            foreach (var point in template.EnemySpawns)
            {
                var scaled = new Vector3(point.x * size.x/16, .3f, point.z * size.y/12);
                if (area.SqrDistance(scaled) < .57f*.57f) return false;
            }
            // Collider.bounds is empty while a room is prewarmed. Project its oriented box instead.
            area.Expand(new Vector3(2.15f,0,2.15f));
            int layer = LayerMask.NameToLayer("EnvironmentSolid");
            foreach (var solid in solids)
            {
                if (!solid.enabled || solid.isTrigger || solid.gameObject.layer != layer) continue;
                Transform part = solid.transform;
                while (part != root && part.gameObject.activeSelf) part = part.parent;
                if (part != root) continue;
                Matrix4x4 m = root.worldToLocalMatrix * solid.transform.localToWorldMatrix;
                Vector3 s = solid.size;
                Vector3 projected = Abs(m.MultiplyVector(Vector3.right*s.x)) +
                    Abs(m.MultiplyVector(Vector3.up*s.y)) + Abs(m.MultiplyVector(Vector3.forward*s.z));
                var other = new Bounds(m.MultiplyPoint3x4(solid.center), projected);
                if (other.max.y > .14f && area.Intersects(other)) return false;
            }
            return true;
        }

        private static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private static Transform Place(GameObject prefab, Transform parent, Vector3 at, Vector3 scale, float yaw)
        {
            if (!prefab) return null;
            Transform part = Instantiate(prefab, parent, false).transform;
            part.SetLocalPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            part.localScale = scale;
            return part;
        }
    }
}

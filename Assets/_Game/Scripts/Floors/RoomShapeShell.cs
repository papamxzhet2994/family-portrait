using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    /// <summary>Clips the inherited 16 x 12 modular shell for an authored corner-cut layout.
    /// Only instantiated rooms are modified. Door frames, triggers and hinges are never scaled.</summary>
    internal static class RoomShapeShell
    {
        private const float HalfX = 8f, HalfZ = 6f, Thickness = .22f;
        private static readonly string[] Sides = { "North", "East", "South", "West" };

        private static Transform Shell(Transform environment) => environment.Find("School shell") ??
            environment.Find("Cold apartment shell") ?? environment.Find("Apartment shell") ?? environment;

        internal static bool CanApply(Transform environment)
        {
            if (!environment) return false;
            var shell = Shell(environment);
            var floor = shell.Find("Floor · 16 × 12 m");
            var walls = shell.Find("Walls and openings");
            if (!floor || !walls || floor.childCount != 48 || !floor.TryGetComponent<BoxCollider>(out var slab) ||
                Mathf.Abs(slab.size.x - 16f) > .001f || Mathf.Abs(slab.size.z - 12f) > .001f ||
                !IdentityContainer(floor) || !IdentityContainer(walls))
                return false;
            var lattice = new HashSet<Vector2Int>();
            foreach (Transform tile in floor)
            {
                Vector3 p = tile.localPosition;
                int x = Mathf.RoundToInt(p.x), z = Mathf.RoundToInt(p.z);
                if (tile.name != "FloorTile" || !tile.TryGetComponent<BoxCollider>(out var box) ||
                    Mathf.Abs(box.size.x - 2f) > .001f || Mathf.Abs(box.size.z - 2f) > .001f ||
                    Vector3.Distance(tile.localScale, Vector3.one) > .001f ||
                    Quaternion.Angle(tile.localRotation, Quaternion.identity) > .001f ||
                    Mathf.Abs(p.x - x) > .001f || Mathf.Abs(p.z - z) > .001f || Mathf.Abs(p.y) > .001f ||
                    Mathf.Abs(x) > 7 || Mathf.Abs(z) > 5 || x % 2 == 0 || z % 2 == 0 || !lattice.Add(new Vector2Int(x, z)))
                    return false;
            }
            foreach (string name in Sides)
            {
                var side = walls.Find(name);
                if (!side || !FindWallModule(side)) return false;
            }
            return true;
        }

        internal static void Apply(Transform environment, ReadOnlySpan<Vector4> cutouts, bool mitreChildhood = false)
        {
            if (cutouts.Length == 0 || !CanApply(environment)) return;
            var shell = Shell(environment);
            var floor = shell.Find("Floor · 16 × 12 m");
            var walls = shell.Find("Walls and openings");
            var cuts = cutouts.ToArray();

            // A corner rectangle cuts at most one axis through an individual tile,
            // because the x boundaries align with the existing two-metre tile edges.
            // Shorten the actual mesh only when a cut crosses a tile, otherwise keep
            // its exact imported mesh, UVs and material. The old catch-all floor
            // collision is replaced with three continuous, gap-free horizontal slabs.
            var slab = floor.GetComponent<BoxCollider>();
            slab.enabled = false;
            foreach (Transform tile in floor)
            {
                Vector3 p = tile.localPosition, scale = tile.localScale;
                float minX = p.x - scale.x, maxX = p.x + scale.x;
                float minZ = p.z - scale.z, maxZ = p.z + scale.z;
                foreach (var cut in cuts)
                {
                    if (Mathf.Min(maxX, cut.z) <= Mathf.Max(minX, cut.x) ||
                        Mathf.Min(maxZ, cut.w) <= Mathf.Max(minZ, cut.y)) continue;
                    if (cut.x <= minX + .001f && cut.z >= maxX - .001f)
                        Trim(ref minZ, ref maxZ, cut.y, cut.w);
                    else if (cut.y <= minZ + .001f && cut.w >= maxZ - .001f)
                        Trim(ref minX, ref maxX, cut.x, cut.z);
                }
                if (maxX - minX < .001f || maxZ - minZ < .001f)
                    tile.gameObject.SetActive(false);
                else
                {
                    tile.localPosition = new Vector3((minX + maxX) * .5f, p.y, (minZ + maxZ) * .5f);
                    tile.localScale = new Vector3((maxX - minX) * .5f, scale.y, (maxZ - minZ) * .5f);
                    tile.GetComponent<BoxCollider>().enabled = false;
                }
            }
            var bands = new List<float> { -HalfZ, HalfZ };
            foreach (var cut in cuts)
            {
                if (cut.y > -HalfZ + .001f && !bands.Contains(cut.y)) bands.Add(cut.y);
                if (cut.w < HalfZ - .001f && !bands.Contains(cut.w)) bands.Add(cut.w);
            }
            bands.Sort();
            var floorShape = new GameObject("Shaped floor collision");
            floorShape.layer = slab.gameObject.layer;
            floorShape.transform.SetParent(floor, false);
            for (int i = 1; i < bands.Count; i++)
            {
                float loZ = bands[i - 1], hiZ = bands[i], z = (loZ + hiZ) * .5f;
                float loX = -HalfX, hiX = HalfX;
                foreach (var cut in cuts)
                    if (z > cut.y && z < cut.w) Trim(ref loX, ref hiX, cut.x, cut.z);
                if (hiX - loX < .001f) continue;
                var col = floorShape.AddComponent<BoxCollider>();
                col.sharedMaterial = slab.sharedMaterial;
                col.center = new Vector3((loX + hiX) * .5f, slab.center.y, z);
                col.size = new Vector3(hiX - loX, slab.size.y, hiZ - loZ);
            }

            // Source module near the central doorway is never removed or shortened.
            // It already has the correct floor-specific material, cornice and cutaway.
            var returns = new GameObject("Recess · shaped boundary").transform;
            returns.SetParent(walls, false);
            foreach (var cut in cuts)
            {
                bool west = cut.x < 0f, north = cut.y > 0f;
                float innerX = west ? cut.z : cut.x;
                float innerZ = north ? cut.y : cut.w;
                AddReturn(north ? "North" : "South", (cut.x + cut.z) * .5f,
                    innerZ + (north ? .5f : -.5f) * Thickness, cut.z - cut.x);
                AddReturn(west ? "West" : "East", innerX + (west ? -.5f : .5f) * Thickness,
                    (cut.y + cut.w) * .5f, cut.w - cut.y);
            }

            // Move/clip only the plain straight modules, never the doorway, infill,
            // recess or pivot. Their tangent extents are derived from real collider bounds.
            foreach (string name in Sides)
            {
                var side = walls.Find(name);
                bool ns = name is "North" or "South";
                float orientation = name is "North" or "West" ? 1f : -1f;
                foreach (Transform strip in side)
                {
                    if (!IsPlainWall(strip) || !strip.TryGetComponent<BoxCollider>(out var box)) continue;
                    Vector3 p = strip.localPosition;
                    float length = strip.localScale.x * box.size.x;
                    float lo = p.x - length * .5f, hi = p.x + length * .5f;
                    foreach (var cut in cuts)
                    {
                        bool touches = name switch
                        {
                            "North" => cut.w >= HalfZ - .001f,
                            "South" => cut.y <= -HalfZ + .001f,
                            "West" => cut.x <= -HalfX + .001f,
                            _ => cut.z >= HalfX - .001f
                        };
                        if (!touches) continue;
                        float a = (ns ? cut.x : cut.y) * orientation, b = (ns ? cut.z : cut.w) * orientation;
                        Trim(ref lo, ref hi, Mathf.Min(a, b), Mathf.Max(a, b));
                    }
                    if (hi - lo < .001f) strip.gameObject.SetActive(false);
                    else
                    {
                        p.x = (lo + hi) * .5f;
                        strip.localPosition = p;
                        Vector3 scale = strip.localScale;
                        scale.x = (hi - lo) / box.size.x;
                        strip.localScale = scale;
                        Raise(box);
                    }
                }
            }
            // Outer corner caps no longer belong to the polygon at removed corners.
            foreach (Transform corner in walls)
            {
                if (corner.name is not ("WallCorner" or "WallCornerCut")) continue;
                Vector3 p = corner.localPosition;
                foreach (var cut in cuts)
                    if (Mathf.Clamp(p.x, -HalfX, HalfX) >= cut.x - .001f &&
                        Mathf.Clamp(p.x, -HalfX, HalfX) <= cut.z + .001f &&
                        Mathf.Clamp(p.z, -HalfZ, HalfZ) >= cut.y - .001f &&
                        Mathf.Clamp(p.z, -HalfZ, HalfZ) <= cut.w + .001f)
                    { corner.gameObject.SetActive(false); break; }
            }
            // Shape edges must remain physical even when the visible wall is cut away.
            foreach (var box in walls.GetComponentsInChildren<BoxCollider>(true))
                if (!box.isTrigger && box.gameObject.layer == LayerMask.NameToLayer("EnvironmentSolid") &&
                    box.name is "WallStraightCut" or "WallCornerCut" or "WallWithDoorCut" or "DoorRecessCut" or "Wall infill")
                    Raise(box);

            if (mitreChildhood) RoomShapeJunctionVisuals.Fit(walls, returns, cuts, HalfX, HalfZ, Thickness);

            void AddReturn(string sideName, float x, float z, float length)
            {
                Transform side = walls.Find(sideName);
                Transform source = FindWallModule(side);
                // Repeated modules rather than one stretched texture; overlap the
                // perpendicular end caps by half a wall thickness to seal the joint.
                float extended = length + Thickness;
                int count = Mathf.CeilToInt(extended / 2f);
                float piece = extended / count;
                bool ns = sideName is "North" or "South";
                for (int i = 0; i < count; ++i)
                {
                    float offset = (i + .5f) * piece - extended * .5f;
                    var copy = UnityEngine.Object.Instantiate(source.gameObject, returns, false).transform;
                    copy.name = source.name;
                    copy.localPosition = new Vector3(x + (ns ? offset : 0f), 0f, z + (ns ? 0f : offset));
                    copy.localRotation = side.localRotation;
                    Vector3 scale = source.localScale;
                    scale.x = piece / copy.GetComponent<BoxCollider>().size.x;
                    copy.localScale = scale;
                    copy.gameObject.SetActive(true);
                    Raise(copy.GetComponent<BoxCollider>());
                }
            }
        }

        private static bool IdentityContainer(Transform node) => node.localPosition.sqrMagnitude < .000001f &&
            Vector3.Distance(node.localScale, Vector3.one) < .001f && Quaternion.Angle(node.localRotation, Quaternion.identity) < .001f;

        private static bool IsPlainWall(Transform node) => node.name is "WallStraight" or "WallStraightCut";
        private static Transform FindWallModule(Transform side)
        {
            foreach (Transform child in side)
                if (IsPlainWall(child) && Mathf.Abs(Mathf.Abs(child.localPosition.x) - 2f) < .001f &&
                    child.GetComponent<BoxCollider>()) return child;
            return null;
        }

        private static void Trim(ref float lo, ref float hi, float cutLo, float cutHi)
        {
            if (cutHi <= lo || cutLo >= hi) return;
            // Corner cutouts can only trim one end of a strip, or cover it entirely.
            if (cutLo <= lo) lo = Mathf.Min(hi, cutHi);
            else if (cutHi >= hi) hi = Mathf.Max(lo, cutLo);
        }

        private static void Raise(BoxCollider box)
        {
            Vector3 size = box.size, center = box.center;
            float bottom = center.y - size.y * .5f;
            if (box.isTrigger || size.y < .35f || size.y > .60f || Mathf.Abs(bottom) > .08f) return;
            size.y = 3f;
            center.y = bottom + 1.5f;
            box.size = size;
            box.center = center;
        }

        internal static bool Outside(Bounds area, ReadOnlySpan<Vector4> cutouts)
        {
            foreach (var cut in cutouts)
                if (Mathf.Min(area.max.x, cut.z) - Mathf.Max(area.min.x, cut.x) > .01f &&
                    Mathf.Min(area.max.z, cut.w) - Mathf.Max(area.min.z, cut.y) > .01f)
                    return true;
            return false;
        }
    }
}

using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Exact known stationary bodies only. Keep the reusable visual/hazard source prefabs untouched;
    // a child collider follows the retained placement's pivot, scale, shape variant, and rotation.
    internal static class ChildhoodIIStaticFootprintAuthor
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/Rooms/";
        private const string SolidChild = "Stationary furniture footprint";
        private readonly struct Spec
        {
            public readonly string Room, Name;
            public readonly Vector3 Position, Center, Size;
            public Spec(string room, string name, Vector3 position, Vector3 center, Vector3 size)
            { Room = room; Name = name; Position = position; Center = center; Size = size; }
        }

        private readonly struct Relocation
        {
            public readonly string Room, Name;
            public readonly Vector3 Old, Position;
            public readonly float OldYaw, Yaw;
            public Relocation(string room, string name, Vector3 old, Vector3 position, float oldYaw, float yaw)
            { Room=room; Name=name; Old=old; Position=position; OldYaw=oldYaw; Yaw=yaw; }
        }

        // Candidate physical locations must be authored as complete models, never
        // a displaced invisible collision. Validate exact previous or new pose.
        private static readonly Relocation[] Relocations =
        {
            new Relocation("ch2-stretched-hall", "Accordion radiator", new Vector3(4.92f, 0f, 2.13f), new Vector3(5.08f, 0f, 3.55f), -84f, 0f),
            new Relocation("ch2-stretched-hall-shape", "Accordion radiator", new Vector3(4.72f, 0f, 1.9f), new Vector3(4.7f, 0f, 2.42f), -84f, 0f),
            new Relocation("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -1.15f), new Vector3(-6.52f, 0.29f, -5.07f), 28f, 28f),
            new Relocation("ch2-crooked-clockwall", "Accordion radiator", new Vector3(-3.48f, 0f, -3.03f), new Vector3(-5.05f, 0f, -5.2f), 23f, 180f),
        };

        // Suspended landing meter and the remaining scenic cloth/panels stay decorative.
        private static readonly Spec[] Placements =
        {
            new Spec("ch2-landing", "Accordion radiator", new Vector3(-5.45f, 0f, 4.82f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            new Spec("ch2-disconnected-room", "Accordion radiator", new Vector3(-4.29f, 0f, 4.55f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            new Spec("ch2-television-tide", "Long tuning receiver", new Vector3(-2.95f, 0f, 4.85f), new Vector3(0.013f, 0.23f, -0.008f), new Vector3(1.24f, 0.4f, 0.52f)),
            new Spec("ch2-unwound-toyroom", "Long tuning receiver", new Vector3(-2.95f, 0f, 4.85f), new Vector3(0.013f, 0.23f, -0.008f), new Vector3(1.24f, 0.4f, 0.52f)),
            new Spec("ch2-unwound-toyroom-shape", "Long tuning receiver", new Vector3(-2.95f, 0f, 4.85f), new Vector3(0.013f, 0.23f, -0.008f), new Vector3(1.24f, 0.4f, 0.52f)),
            new Spec("ch2-stretched-hall", "Hall sequence meter", new Vector3(-5.62f, 0f, 2.94f), new Vector3(0.005f, 0.6f, -0.009f), new Vector3(0.52f, 1.15f, 0.28f)),
            new Spec("ch2-stretched-hall-shape", "Hall sequence meter", new Vector3(-4.65f, 0f, 2.06f), new Vector3(0.005f, 0.6f, -0.009f), new Vector3(0.52f, 1.15f, 0.28f)),
            new Spec("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -4f), new Vector3(0f, -0.025f, 0f), new Vector3(0.86f, 0.9f, 0.84f)),
            new Spec("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -3.05f), new Vector3(0f, -0.025f, 0f), new Vector3(0.86f, 0.9f, 0.84f)),
            new Spec("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -2.1f), new Vector3(0f, -0.025f, 0f), new Vector3(0.86f, 0.9f, 0.84f)),
            new Spec("ch2-disconnected-room", "Unsteady telephone stand", new Vector3(3.7f, 0.28f, 2.65f), new Vector3(0f, 0f, 0f), new Vector3(0.9f, 0.92f, 0.89f)),
            new Spec("ch2-stretched-hall", "Accordion radiator", new Vector3(5.08f, 0f, 3.55f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            new Spec("ch2-stretched-hall-shape", "Accordion radiator", new Vector3(4.7f, 0f, 2.42f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            new Spec("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -5.07f), new Vector3(0f, -0.025f, 0f), new Vector3(0.86f, 0.9f, 0.84f)),
            new Spec("ch2-crooked-clockwall", "Accordion radiator", new Vector3(-5.05f, 0f, -5.2f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            // The four open-leg counter modules have rigid worktops/drawers at Adam's
            // torso height. One measured standing envelope per section follows its yaw
            // and existing scale, not a row-sized wall or arbitrary renderer fit.
            new Spec("ch2-supply-counter", "Damaged counter", new Vector3(-5.87f, .46f, 4.65f), new Vector3(0f, .03333f, .07934f), new Vector3(1.1455f, 1.09f, 1.419f)),
            new Spec("ch2-supply-counter", "Damaged counter", new Vector3(-4.83f, .46f, 4.65f), new Vector3(0f, .03333f, .07608f), new Vector3(1.134f, 1.09f, 1.388f)),
            new Spec("ch2-supply-counter", "Damaged counter", new Vector3(-3.79f, .46f, 4.65f), new Vector3(0f, .03333f, .09189f), new Vector3(1.1225f, 1.09f, 1.394f)),
            new Spec("ch2-supply-counter", "Damaged counter", new Vector3(-2.75f, .46f, 4.65f), new Vector3(0f, .03333f, .06371f), new Vector3(1.157f, 1.09f, 1.412f)),
        };

        // Standalone, idempotent authoring entry point; no runtime scanning / prefab source changes.
        // Can be run after rebuilding shape environments or authored, detailed props.
        public static void Build()
        {
            foreach (string id in Placements.Select(x => x.Room).Distinct())
            {
                string path = Root + id + ".prefab";
                var room = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (Configure(room, id, true))
                        PrefabUtility.SaveAsPrefabAsset(room, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(room); }
            }
            AssetDatabase.SaveAssets();
        }

        internal static bool Configure(GameObject room, string id, bool requireAll = false)
        {
            bool changed = false;
            int layer = LayerMask.NameToLayer("EnvironmentSolid");
            if (layer < 0) throw new InvalidOperationException("EnvironmentSolid layer is missing");
            var nodes = room.GetComponentsInChildren<Transform>(true);
            foreach (Relocation move in Relocations.Where(x => x.Room == id))
            {
                var old = nodes.Where(n => n.name == move.Name && (n.localPosition - move.Old).sqrMagnitude < .0001f).ToArray();
                var current = nodes.Where(n => n.name == move.Name && (n.localPosition - move.Position).sqrMagnitude < .0001f).ToArray();
                if (old.Length + current.Length == 0 && !requireAll) continue;
                if (old.Length + current.Length != 1)
                    throw new InvalidOperationException($"Unexpected relocated body count in {id}: {move.Name}");
                Transform body = old.Length == 1 ? old[0] : current[0];
                Quaternion expected = Quaternion.Euler(0,old.Length == 1 ? move.OldYaw : move.Yaw,0);
                if (Quaternion.Angle(body.localRotation,expected) > .15f)
                    throw new InvalidOperationException($"Unexpected relocated body orientation in {id}: {move.Name}");
                if (old.Length == 1)
                {
                    if (body.GetComponentInChildren<Collider>(true) != null)
                        throw new InvalidOperationException($"Unexpected original physical body in {id}: {move.Name}");
                    body.SetLocalPositionAndRotation(move.Position,Quaternion.Euler(0,move.Yaw,0));
                    changed = true;
                }
            }
            foreach (Spec spec in Placements.Where(x => x.Room == id))
            {
                var matches = nodes.Where(n => n.name == spec.Name &&
                    (n.localPosition - spec.Position).sqrMagnitude < .0001f).ToArray();
                if (matches.Length == 0 && !requireAll) continue;
                if (matches.Length != 1)
                    throw new InvalidOperationException($"Unexpected static body count in {id}: {spec.Name} at {spec.Position}");
                Transform body = matches[0];
                if (body.GetComponentInChildren<MeshRenderer>(true) == null)
                    throw new InvalidOperationException($"Static body lost its art in {id}: {spec.Name}");
                Transform solid = body.Find(SolidChild);
                Collider[] existing = body.GetComponentsInChildren<Collider>(true);
                if (existing.Any(x => solid == null || x.transform != solid))
                    throw new InvalidOperationException($"Unexpected existing collider in {id}: {spec.Name}");
                if (solid == null)
                {
                    solid = new GameObject(SolidChild).transform;
                    solid.SetParent(body, false);
                    changed = true;
                }
                if (solid.GetComponents<Component>().Any(x => x is not Transform && x is not BoxCollider) ||
                    solid.GetComponents<BoxCollider>().Length > 1 || solid.childCount != 0)
                    throw new InvalidOperationException($"Unexpected footprint child contents in {id}: {spec.Name}");
                var box = solid.GetComponent<BoxCollider>();
                if (!box) { box = solid.gameObject.AddComponent<BoxCollider>(); changed = true; }
                if (solid.gameObject.layer != layer || !solid.gameObject.activeSelf || solid.localPosition != Vector3.zero ||
                    solid.localRotation != Quaternion.identity || solid.localScale != Vector3.one || !box.enabled ||
                    box.isTrigger || box.center != spec.Center || box.size != spec.Size)
                {
                    solid.gameObject.layer = layer;
                    solid.gameObject.SetActive(true);
                    solid.localPosition = Vector3.zero;
                    solid.localRotation = Quaternion.identity;
                    solid.localScale = Vector3.one;
                    box.enabled = true;
                    box.isTrigger = false;
                    box.center = spec.Center;
                    box.size = spec.Size;
                    changed = true;
                }
            }
            return changed;
        }
    }
}

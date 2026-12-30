using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    // Tests the exact authored boxes and real room/route/hazard implementation, not a second nav model.
    public sealed class ChildhoodIIStaticFootprintTests
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/";
        private const string Footprint = "Stationary furniture footprint";
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static Type Session => Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
        private static Type Opening => Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
        private static Type Dressing => Type.GetType("FamilyPortrait.Environment.RoomDressing, Assembly-CSharp", true);
        private static Type RoomInstance => Session.GetNestedType("RoomInstance", BindingFlags.NonPublic);
        private static readonly (string room, string name, Vector3 position, Vector3 center, Vector3 size)[] Expected =
        {
            ("ch2-landing", "Accordion radiator", new Vector3(-5.45f, 0f, 4.82f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            ("ch2-disconnected-room", "Accordion radiator", new Vector3(-4.29f, 0f, 4.55f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            ("ch2-television-tide", "Long tuning receiver", new Vector3(-2.95f, 0f, 4.85f), new Vector3(0.013f, 0.23f, -0.008f), new Vector3(1.24f, 0.4f, 0.52f)),
            ("ch2-unwound-toyroom", "Long tuning receiver", new Vector3(-2.95f, 0f, 4.85f), new Vector3(0.013f, 0.23f, -0.008f), new Vector3(1.24f, 0.4f, 0.52f)),
            ("ch2-unwound-toyroom-shape", "Long tuning receiver", new Vector3(-2.95f, 0f, 4.85f), new Vector3(0.013f, 0.23f, -0.008f), new Vector3(1.24f, 0.4f, 0.52f)),
            ("ch2-stretched-hall", "Hall sequence meter", new Vector3(-5.62f, 0f, 2.94f), new Vector3(0.005f, 0.6f, -0.009f), new Vector3(0.52f, 1.15f, 0.28f)),
            ("ch2-stretched-hall-shape", "Hall sequence meter", new Vector3(-4.65f, 0f, 2.06f), new Vector3(0.005f, 0.6f, -0.009f), new Vector3(0.52f, 1.15f, 0.28f)),
            ("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -4f), new Vector3(0f, -0.025f, 0f), new Vector3(0.86f, 0.9f, 0.84f)),
            ("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -3.05f), new Vector3(0f, -0.025f, 0f), new Vector3(0.86f, 0.9f, 0.84f)),
            ("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -2.1f), new Vector3(0f, -0.025f, 0f), new Vector3(0.86f, 0.9f, 0.84f)),
            ("ch2-disconnected-room", "Unsteady telephone stand", new Vector3(3.7f, 0.28f, 2.65f), new Vector3(0f, 0f, 0f), new Vector3(0.9f, 0.92f, 0.89f)),
            ("ch2-stretched-hall", "Accordion radiator", new Vector3(5.08f, 0f, 3.55f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            ("ch2-stretched-hall-shape", "Accordion radiator", new Vector3(4.7f, 0f, 2.42f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            ("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -5.07f), new Vector3(0f, -0.025f, 0f), new Vector3(0.86f, 0.9f, 0.84f)),
            ("ch2-crooked-clockwall", "Accordion radiator", new Vector3(-5.05f, 0f, -5.2f), new Vector3(0.014f, 0.49f, -0.001f), new Vector3(1.05f, 0.86f, 0.17f)),
            ("ch2-supply-counter", "Damaged counter", new Vector3(-5.87f, .46f, 4.65f), new Vector3(0f, .03333f, .07934f), new Vector3(1.1455f, 1.09f, 1.419f)),
            ("ch2-supply-counter", "Damaged counter", new Vector3(-4.83f, .46f, 4.65f), new Vector3(0f, .03333f, .07608f), new Vector3(1.134f, 1.09f, 1.388f)),
            ("ch2-supply-counter", "Damaged counter", new Vector3(-3.79f, .46f, 4.65f), new Vector3(0f, .03333f, .09189f), new Vector3(1.1225f, 1.09f, 1.394f)),
            ("ch2-supply-counter", "Damaged counter", new Vector3(-2.75f, .46f, 4.65f), new Vector3(0f, .03333f, .06371f), new Vector3(1.157f, 1.09f, 1.412f)),
        };
        private static readonly (string room,string name,Vector3 old,Vector3 position,float oldYaw,float yaw)[] Relocated =
        {
            ("ch2-stretched-hall", "Accordion radiator", new Vector3(4.92f, 0f, 2.13f), new Vector3(5.08f, 0f, 3.55f), -84f, 0f),
            ("ch2-stretched-hall-shape", "Accordion radiator", new Vector3(4.72f, 0f, 1.9f), new Vector3(4.7f, 0f, 2.42f), -84f, 0f),
            ("ch2-empty-stage", "Collapsed row of benches", new Vector3(-6.52f, 0.29f, -1.15f), new Vector3(-6.52f, 0.29f, -5.07f), 28f, 28f),
            ("ch2-crooked-clockwall", "Accordion radiator", new Vector3(-3.48f, 0f, -3.03f), new Vector3(-5.05f, 0f, -5.2f), 23f, 180f),
        };
        private static GameObject Load(string id) => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Rooms/" + id + ".prefab");
        private static RoomTemplate Template(string id) => AssetDatabase.LoadAssetAtPath<RoomTemplate>(Root + "Layout/" +
            id.Replace("-shape", "") + ".asset");
        private static object Call(Component session, string name, params object[] args) =>
            Session.GetMethod(name, Instance).Invoke(session, args);
        private static object GridCall(object grid, string name, params object[] args) =>
            grid.GetType().GetMethod(name, Instance).Invoke(grid, args);
        private static FloorRoom Room(RoomTemplate template, RoomExits exits, RoomKind kind, int seed) =>
            (FloorRoom)typeof(FloorRoom).GetConstructors(Instance).Single().Invoke(new object[] {
                0, Vector2Int.zero, kind, exits, 3, template, seed });
        private static RoomKind Kind(RoomTemplate template) =>
            (template.RoomKinds & RoomKind.Combat) != 0 ? RoomKind.Combat : template.RoomKinds;
        private static BoxCollider[] Footprints(GameObject room) =>
            room.GetComponentsInChildren<BoxCollider>(true).Where(x => x.name == Footprint).ToArray();

        [Test]
        public void ExactStaticBodiesHaveOneSolidChildAndNoColliderOnDecorativeOrHazardSource()
        {
            foreach (var group in Expected.GroupBy(x => x.room))
            {
                var stage = Object.Instantiate(Load(group.Key));
                try
                {
                    Assert.That(Footprints(stage).Length, Is.EqualTo(group.Count()), group.Key);
                    foreach (var spec in group)
                    {
                        var body = stage.GetComponentsInChildren<Transform>(true).Single(x => x.name == spec.name &&
                            (x.localPosition - spec.position).sqrMagnitude < .0001f);
                        var child = body.Find(Footprint);
                        Assert.That(child, Is.Not.Null, spec.room + "/" + spec.name);
                        var box = child.GetComponent<BoxCollider>();
                        Assert.That(box.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                        Assert.That(box.enabled && !box.isTrigger && box.gameObject.activeInHierarchy, Is.True);
                        Assert.That(box.center, Is.EqualTo(spec.center));
                        Assert.That(box.size, Is.EqualTo(spec.size));
                        Assert.That(child.localPosition, Is.EqualTo(Vector3.zero));
                        Assert.That(child.localRotation, Is.EqualTo(Quaternion.identity));
                        Assert.That(child.localScale, Is.EqualTo(Vector3.one));
                        Assert.That(child.GetComponentsInChildren<Renderer>(true), Is.Empty);
                        Assert.That(body.GetComponentsInChildren<Collider>(true), Is.EqualTo(new Collider[] { box }));
                        Assert.That(body.GetComponentInChildren<MeshRenderer>(true), Is.Not.Null);
                        Physics.SyncTransforms();
                        Bounds bounds = box.bounds;
                        Vector3 target = bounds.center;
                        Assert.That(box.Raycast(new Ray(target + Vector3.right * (bounds.extents.x + 1f),
                            Vector3.left), out _, bounds.extents.x * 2f + 2f), Is.True, spec.room + "/" + spec.name);
                        // A physical, horizontal player-sized sweep at shin height must hit the body.
                        float y = Mathf.Max(bounds.min.y + .12f, .22f);
                        Vector3 from = new Vector3(bounds.max.x + .7f, y, target.z);
                        Assert.That(Physics.CapsuleCastAll(from, from + Vector3.up * .45f, .14f,
                            Vector3.left, bounds.size.x + 1.4f, 1 << box.gameObject.layer,
                            QueryTriggerInteraction.Ignore).Any(hit => hit.collider == box), Is.True,
                            spec.room + "/" + spec.name + " player sweep");
                    }
                }
                finally { Object.DestroyImmediate(stage); }
            }
            foreach (string model in new[] { "Accordion radiator", "Long tuning receiver", "Hall sequence meter" })
                Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "InteriorKitRooms/" + model + ".prefab")
                    .GetComponentsInChildren<Collider>(true), Is.Empty, model + " reusable art source");
            // A live hazard may clone art from a now-solid room instance. It must not clone the
            // stationary footprint; its own damage, movement and collider remain independently owned.
            var buildHazardArt = Session.GetMethod("BuildHazardArt", Static);
            foreach (var sample in new[] { ("ch2-television-tide", "Long tuning receiver"),
                ("ch2-stretched-hall", "Hall sequence meter") })
            {
                var stage = Object.Instantiate(Load(sample.Item1));
                var host = new GameObject("Hazard clone QA");
                try
                {
                    var source = stage.GetComponentsInChildren<Transform>(true).Single(x => x.name == sample.Item2);
                    Assert.That(source.Find(Footprint), Is.Not.Null);
                    object explosive = Enum.Parse(buildHazardArt.GetParameters()[2].ParameterType, "Explosive");
                    var clone = (Transform)buildHazardArt.Invoke(null, new object[] { source, host.transform, explosive });
                    Assert.That(clone, Is.Not.Null);
                    Assert.That(clone.GetComponentsInChildren<Collider>(true), Is.Empty);
                    Assert.That(clone.GetComponentsInChildren<MeshRenderer>(true).Length, Is.GreaterThan(0));
                }
                finally { Object.DestroyImmediate(stage); Object.DestroyImmediate(host); }
            }
            // The four candidate poses are real authored model moves, not a
            // disconnected collider. The 11 previously approved positions above stay unchanged.
            foreach (var m in Relocated)
            {
                var nodes=Load(m.room).GetComponentsInChildren<Transform>(true);
                Assert.That(nodes.Any(n=>n.name==m.name&&(n.localPosition-m.old).sqrMagnitude<.0001f),Is.False,m.room+" stale old art");
                var body=nodes.Single(n=>n.name==m.name&&(n.localPosition-m.position).sqrMagnitude<.0001f);
                Assert.That(Quaternion.Angle(body.localRotation,Quaternion.Euler(0,m.yaw,0)),Is.LessThan(.1f));
                Assert.That(body.Find(Footprint),Is.Not.Null);
            }
            var suspended=Load("ch2-landing").GetComponentsInChildren<Transform>(true).Single(n=>
                n.name=="Hall sequence meter"&&(n.localPosition-new Vector3(2.7f,.95f,5.1f)).sqrMagnitude<.0001f);
            Assert.That(suspended.Find(Footprint),Is.Null,"Suspended meter remains decorative.");
            Assert.That(Load("ch2-disconnected-room").GetComponentsInChildren<Transform>(true).Single(x =>
                x.name == "RotaryTelephone").GetComponentsInChildren<Collider>(true), Is.Empty);
        }

        private static Component CreateOwner(GameObject owner, FloorConfiguration floor)
        {
            owner.SetActive(false);
            Component session = owner.AddComponent(Session);
            Session.GetProperty("IsSecondFloor", Instance).GetSetMethod(true).Invoke(session, new object[] { true });
            Session.GetField("configuration", Instance).SetValue(session, floor);
            return session;
        }

        // Real selector and real resize, including fallback. A fallback caused only by the new
        // collider is itself a regression (it silently changes a previously saved room format).
        private static (GameObject env, object instance, object grid, Vector2 dimensions) Probe(
            Component session, GameObject stage, FloorRoom room, string id, RoomFormat format, bool enabled, bool onlyRelocated=false)
        {
            bool shape = id.EndsWith("-shape", StringComparison.Ordinal);
            Session.GetField("roomFormatVersion", Instance).SetValue(session,
                shape ? RoomFormatPlan.ShapeVersion : RoomFormatPlan.CurrentVersion);
            Session.GetField("roomFormats", Instance).SetValue(session, new[] { format });
            var asset = (GameObject)Call(session, "EnvironmentFor", room);
            Assert.That(asset, Is.SameAs(Load(id)));
            var env = Object.Instantiate(asset, stage.transform);
            var dressing = env.GetComponentInChildren(Dressing, true);
            if (dressing != null)
                Dressing.GetMethod("Apply", Instance).Invoke(dressing, new object[] {
                    room.ContentSeed, room.Kind == RoomKind.Sonya ? "RotaryTelephone" : null });
            foreach (var box in Footprints(env))
                if(!onlyRelocated||IsRelocated(id,box))box.enabled = enabled;
            Call(session, "ApplyRoomFormat", room, env.transform);
            object instance = Activator.CreateInstance(RoomInstance, true);
            RoomInstance.GetField("Root", Instance).SetValue(instance, stage);
            var slots = (Array)RoomInstance.GetField("Openings", Instance).GetValue(instance);
            foreach (Component opening in env.GetComponentsInChildren(Opening, true))
            {
                if (!Enum.TryParse(opening.name, out RoomExits side)) continue;
                bool open = (room.Exits & side) != 0;
                Opening.GetMethod("SetDoorEnabled", Instance).Invoke(opening, new object[] { open });
                var door = (Component)Opening.GetProperty("Door", Instance).GetValue(opening);
                door.GetType().GetMethod("SetPose", Instance).Invoke(door, new object[] { open ? 102f : 0f });
                for (int i = 0; i < 4; i++)
                    if (FloorGrid.Direction(i) == side) slots.SetValue(opening, i);
            }
            Physics.SyncTransforms();
            var grid = Call(session, "BuildSpawnSpace", room, instance);
            RoomInstance.GetField("SpawnSpace", Instance).SetValue(instance, grid);
            return (env, instance, grid, (Vector2)Call(session, "RoomDimensions", room));
        }

        private static float DistanceToReachable(object grid, RoomExits exits, Vector3 target)
        {
            int side = Enumerable.Range(0, 4).First(i => (exits & FloorGrid.Direction(i)) != 0);
            Vector3 start = (Vector3)GridCall(grid, "PlayerEntry", side);
            bool[] reachable = (bool[])GridCall(grid, "ReachableFrom", start);
            float best = float.PositiveInfinity;
            target.y = 0f;
            for (int i = 0; i < reachable.Length; i++)
                if (reachable[i]) best = Mathf.Min(best, Vector3.Distance(target, (Vector3)GridCall(grid, "Point", i)));
            return best;
        }

        [TestCase("ch2-landing", false)]
        [TestCase("ch2-disconnected-room", false)]
        [TestCase("ch2-disconnected-room", true)]
        [TestCase("ch2-crooked-clockwall", false)]
        [TestCase("ch2-television-tide", false)]
        [TestCase("ch2-unwound-toyroom", false)]
        [TestCase("ch2-unwound-toyroom-shape", false)]
        [TestCase("ch2-stretched-hall", false)]
        [TestCase("ch2-stretched-hall-shape", false)]
        [TestCase("ch2-empty-stage", false)]
        [TestCase("ch2-supply-counter", false)]
        public void NewSolidBodiesPreserveRoutesRewardsAndPhoneForEverySupportedExitMask(string id, bool phoneRoom)
        {
            RoomTemplate template = Template(id);
            RoomKind kind = phoneRoom ? RoomKind.Sonya : Kind(template);
            RoomFormat[] formats = kind == RoomKind.Combat && !id.EndsWith("-shape", StringComparison.Ordinal)
                ? (RoomFormat[])Enum.GetValues(typeof(RoomFormat)) : new[] { RoomFormat.Standard };
            var owner = new GameObject("Stationary footprint QA");
            try
            {
                Component session = CreateOwner(owner, Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor"));
                foreach (RoomFormat format in formats)
                foreach (int seed in new[] { 754, 17, -47 })
                for (int mask = 1; mask <= 15; mask++)
                {
                    RoomExits exits = (RoomExits)mask;
                    if ((template.SupportedExits & exits) != exits || seed != 754 && exits != template.SupportedExits) continue;
                    FloorRoom room = Room(template, exits, kind, seed);
                    string context = id + "/" + format + "/" + exits + "/" + seed + "/" + kind;
                    var stage = new GameObject(context);
                    try
                    {
                        bool changedRoom=Relocated.Any(m=>m.room==id);
                        var baseline = Probe(session, stage, room, id, format, false,onlyRelocated:changedRoom);
                        Assert.That(GridCall(baseline.grid, "HasUsableDoorRoutes"), Is.True, context + " baseline");
                        Vector3 reward = (Vector3)Call(session, "RoomPoint", room, template.RewardPoint);
                        var bonusPoint = (Vector3)Session.GetMethod("CombatRewardPoint", Static).Invoke(null, new object[] { template });
                        Vector3 bonus = (Vector3)Call(session, "RoomPoint", room, bonusPoint);
                        float oldReward = DistanceToReachable(baseline.grid, exits, reward);
                        float oldBonus = DistanceToReachable(baseline.grid, exits, bonus);
                        Vector3? oldActive = Relocated.Any(m=>m.room==id)?ActiveSite(baseline.grid,exits,reward,bonus):null;
                        var oldTrial = id=="ch2-empty-stage"?TrialSites(baseline.grid,exits,reward):default;
                        Object.DestroyImmediate(baseline.env);
                        var actual = Probe(session, stage, room, id, format, true,onlyRelocated:changedRoom);
                        Assert.That(actual.dimensions, Is.EqualTo(baseline.dimensions), context + " changed format");
                        Assert.That(GridCall(actual.grid, "HasUsableDoorRoutes"), Is.True, context);
                        Assert.That(DistanceToReachable(actual.grid, exits, reward),
                            Is.LessThanOrEqualTo(Mathf.Max(1.15f, oldReward + .10f)), context + " reward");
                        Assert.That(DistanceToReachable(actual.grid, exits, bonus),
                            Is.LessThanOrEqualTo(Mathf.Max(1.15f, oldBonus + .10f)), context + " bonus");
                        if(Relocated.Any(m=>m.room==id))
                        {
                            AssertPickupAndTrialAccess(oldActive,oldTrial,actual.grid,exits,reward,bonus,id,actual.env.transform,stage.transform,context);
                            AssertCandidateClearance(id,actual.env,stage.transform,context);
                        }
                        foreach (var box in Footprints(actual.env))
                        {
                            Assert.That(box.gameObject.activeInHierarchy && box.enabled, Is.True, context + " lost blocker");
                            if (id.EndsWith("-shape", StringComparison.Ordinal))
                            {
                                Bounds b = box.bounds;
                                foreach (Vector4 cut in template.ShapeCutouts)
                                    Assert.That(b.max.x > cut.x + .01f && b.min.x < cut.z - .01f &&
                                        b.max.z > cut.y + .01f && b.min.z < cut.w - .01f, Is.False,
                                        context + "/" + box.transform.parent.name + " intersects room cutout");
                            }
                        }
                        if (phoneRoom)
                        {
                            var phone = actual.env.GetComponentsInChildren<Transform>(true).Single(x => x.name == "RotaryTelephone");
                            Assert.That(phone.gameObject.activeInHierarchy, Is.True, context + " telephone anchor active");
                            Assert.That(DistanceToReachable(actual.grid, exits, stage.transform.InverseTransformPoint(phone.position)),
                                Is.LessThan(1.65f), context + " telephone interaction distance");
                        }
                    }
                    finally { Object.DestroyImmediate(stage); }
                }
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TestCase("ch2-crooked-clockwall")]
        [TestCase("ch2-disconnected-room")]
        [TestCase("ch2-stretched-hall")]
        [TestCase("ch2-stretched-hall-shape")]
        [TestCase("ch2-television-tide")]
        [TestCase("ch2-unwound-toyroom")]
        [TestCase("ch2-unwound-toyroom-shape")]
        public void ExistingCheckpointHazardKindIdsRemainStableAcrossNewFootprints(string id)
        {
            var template = Template(id);
            var owner = new GameObject("Hazard checkpoint identity QA");
            var stage = new GameObject("Hazard sites QA");
            try
            {
                Component session = CreateOwner(owner, Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor"));
                bool shape = id.EndsWith("-shape", StringComparison.Ordinal);
                RoomFormat[] formats = shape ? new[] { RoomFormat.Standard } : new[] {
                    RoomFormat.Standard, RoomFormat.CorridorEastWest, RoomFormat.CorridorNorthSouth };
                foreach (RoomFormat format in formats)
                foreach (int seed in new[] { 1, 17, -47, 754, 941, 6011, 578367908, 8723 })
                {
                    var room = Room(template, template.SupportedExits, RoomKind.Combat, seed);
                    var actual = Probe(session, stage, room, id, format, true);
                    var boxes = Footprints(actual.env);
                    // Route tests above separately verify the format does not change. Here only the
                    // new blocker enable flags differ; compare stable hazard kind/order on identical geometry.
                    foreach (var box in boxes) box.enabled = false;
                    var baseline = Call(session, "BuildSpawnSpace", room, actual.instance);
                    var baselineField = RoomInstance.GetField("SpawnSpace", Instance);
                    foreach (var pair in new[] { (false, false), (true, false), (false, true) })
                    {
                        foreach (var box in boxes) box.enabled = false;
                        baselineField.SetValue(actual.instance, baseline);
                        string[] prior = HazardKinds(session, room, actual.instance, actual.env.transform, pair.Item1, pair.Item2);
                        // Regression: the old centre-side clockwall collider previously made this saved Wire vanish.
                        if (id == "ch2-crooked-clockwall" && format == RoomFormat.CorridorEastWest &&
                            seed == 1 && !pair.Item1 && pair.Item2)
                            Assert.That(prior, Is.EqualTo(new[] { "MovingObstacle", "Wire" }), "Legacy clockwall hazard IDs");
                        foreach (var box in boxes) box.enabled = true;
                        baselineField.SetValue(actual.instance, actual.grid);
                        string[] next = HazardKinds(session, room, actual.instance, actual.env.transform, pair.Item1, pair.Item2);
                        Assert.That(next, Is.EqualTo(prior), $"{id}/{format}/{seed}/{pair}: saved hazard ID changed");
                    }
                    Object.DestroyImmediate(actual.env);
                }
            }
            finally { Object.DestroyImmediate(stage); Object.DestroyImmediate(owner); }
        }

        // Repeat the affected art/layout check against the already approved eleven
        // blockers, not only an all-colliders-disabled comparison. This is the
        // release gate for the four candidate relocations and older saved hazard IDs.
        [TestCase("ch2-crooked-clockwall")]
        [TestCase("ch2-stretched-hall")]
        [TestCase("ch2-stretched-hall-shape")]
        public void RelocatedRadiatorsPreserveApprovedLayoutAndSavedHazardIdsFor32Seeds(string id)
        {
            var template = Template(id);
            var owner = new GameObject("Candidate hazard identity QA");
            var stage = new GameObject("Candidate hazard sites QA");
            try
            {
                Component session = CreateOwner(owner, Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor"));
                bool shape = id.EndsWith("-shape", StringComparison.Ordinal);
                RoomFormat[] formats = shape ? new[] { RoomFormat.Standard } : (RoomFormat[])Enum.GetValues(typeof(RoomFormat));
                int[] seeds = new[] { 1, 17, -47, 754, 941, 6011, 578367908, 8723 }.Concat(
                    Enumerable.Range(1,24).Select(n=>unchecked((int)(0x9E3779B9u*(uint)n ^ 0xA7C38F1Du)))).ToArray();
                Assert.That(seeds.Distinct().Count(),Is.EqualTo(32));
                foreach (RoomFormat format in formats)
                for(int index=0;index<seeds.Length;index++)
                {
                    int seed=seeds[index];
                    // The first eight include the actual failure recipe with all
                    // exits. The remaining seeds cycle through every exit mask.
                    RoomExits exits=index<8?template.SupportedExits:(RoomExits)((index-8)%15+1)&template.SupportedExits;
                    if(exits==RoomExits.None)exits=template.SupportedExits;
                    var room = Room(template, exits, RoomKind.Combat, seed);
                    string context=$"{id}/{format}/{seed}/{exits}";
                    var baseline = Probe(session, stage, room, id, format, false, onlyRelocated:true);
                    Assert.That(GridCall(baseline.grid,"HasUsableDoorRoutes"),Is.True,context+" baseline routes");
                    var modes=new[]{(false,false),(true,false),(false,true)};
                    var prior=modes.Select(pair=>HazardKinds(session,room,baseline.instance,baseline.env.transform,pair.Item1,pair.Item2)).ToArray();
                    Object.DestroyImmediate(baseline.env);
                    var actual = Probe(session, stage, room, id, format, true, onlyRelocated:true);
                    Assert.That(actual.dimensions,Is.EqualTo(baseline.dimensions),context+" candidate changed room format");
                    Assert.That(GridCall(actual.grid,"HasUsableDoorRoutes"),Is.True,context+" actual routes");
                    for(int mode=0;mode<modes.Length;mode++)
                    {
                        var pair=modes[mode];
                        if(id=="ch2-crooked-clockwall"&&format==RoomFormat.CorridorEastWest&&seed==1&&mode==2)
                            Assert.That(prior[mode],Is.EqualTo(new[]{"MovingObstacle","Wire"}),"Archived failure reproduced with approved base");
                        string[] next=HazardKinds(session,room,actual.instance,actual.env.transform,pair.Item1,pair.Item2);
                        Assert.That(next,Is.EqualTo(prior[mode]),context+"/"+pair+" old hazard kind/index changed");
                    }
                    Object.DestroyImmediate(actual.env);
                }
            }
            finally { Object.DestroyImmediate(stage); Object.DestroyImmediate(owner); }
        }

        [Test]
        public void ExchangeCounterFourStandingFootprintsMatchActualRigidMeshes()
        {
            var stage=Object.Instantiate(Load("ch2-supply-counter"));
            try
            {
                var set=stage.transform.Find("Authored set");
                var drawerGroup=stage.transform.Find("Stall with weighted drawers");
                var counters=set.Cast<Transform>().Where(x=>x.name=="Damaged counter").OrderBy(x=>x.localPosition.x).ToArray();
                var tops=set.Cast<Transform>().Where(x=>x.name=="Loose counter top").OrderBy(x=>x.localPosition.x).ToArray();
                var drawers=drawerGroup.Cast<Transform>().Where(x=>x.name.StartsWith("Sliding drawer ",StringComparison.Ordinal)).OrderByDescending(x=>x.localPosition.x).ToArray();
                Assert.That(counters.Length,Is.EqualTo(4));Assert.That(tops.Length,Is.EqualTo(4));Assert.That(drawers.Length,Is.EqualTo(4));
                float[] yaw={174f,184f,174f,184f};
                for(int i=0;i<4;i++)
                {
                    var body=counters[i];var box=body.Find(Footprint).GetComponent<BoxCollider>();
                    Assert.That(Quaternion.Angle(body.localRotation,Quaternion.Euler(0,yaw[i],0)),Is.LessThan(.1f));
                    Assert.That(body.localScale,Is.EqualTo(new Vector3(.98f,.90f,.68f)));
                    var bounds=new Bounds(box.center,box.size);
                    Bounds actual=default;bool found=false;
                    foreach(var part in new[]{body,tops[i],drawers[i]})
                    {
                        var mesh=part.GetComponent<MeshFilter>();
                        using var data=MeshUtility.AcquireReadOnlyMeshData(mesh.sharedMesh);
                        using var vertices=new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount,Unity.Collections.Allocator.Temp);
                        data[0].GetVertices(vertices);
                        foreach(var p in vertices)
                        {
                            Vector3 v=body.InverseTransformPoint(part.TransformPoint(p));
                            if(!found){actual=new Bounds(v,Vector3.zero);found=true;}else actual.Encapsulate(v);
                            Assert.That(v.x,Is.InRange(bounds.min.x-.005f,bounds.max.x+.005f),body.name+" rigid mesh X");
                            Assert.That(v.y,Is.InRange(bounds.min.y-.005f,bounds.max.y+.005f),body.name+" rigid mesh Y");
                            Assert.That(v.z,Is.InRange(bounds.min.z-.005f,bounds.max.z+.005f),body.name+" rigid mesh Z");
                        }
                    }
                    // A standing player cannot fit under the 94cm worktop. Bound
                    // the measured body/rigid top/drawer projection, but do not
                    // invent collision around the separate tiny pull or shelf props.
                    Vector3 overhang=Vector3.Max(bounds.max-actual.max,actual.min-bounds.min);
                    Assert.That(overhang.x,Is.LessThan(.085f));Assert.That(overhang.y,Is.LessThan(.015f));
                    Assert.That(overhang.z,Is.LessThan(.085f));
                }
                Assert.That(Footprints(stage).Length,Is.EqualTo(4));
            }
            finally{Object.DestroyImmediate(stage);}
        }

        [Test]
        public void ExchangeCounterPreservesShopTableCollectorSitesAndHazardIdentity()
        {
            const string id="ch2-supply-counter";
            var template=Template(id);
            var owner=new GameObject("Exchange footprint owner QA");
            var stage=new GameObject("Exchange footprint room QA");
            try
            {
                Component session=CreateOwner(owner,Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor"));
                foreach(int seed in new[]{1,17,-47,754,941,6011,578367908,8723})
                for(int mask=1;mask<=15;mask++)
                {
                    RoomExits exits=(RoomExits)mask;
                    if((template.SupportedExits&exits)!=exits)continue;
                    var room=Room(template,exits,RoomKind.Shop,seed);
                    var baseline=Probe(session,stage,room,id,RoomFormat.Standard,false);
                    Assert.That(GridCall(baseline.grid,"HasUsableDoorRoutes"),Is.True);
                    var reward=(Vector3)Call(session,"RoomPoint",room,template.RewardPoint);
                    var modes=new[]{(false,false),(true,false),(false,true)};
                    var prior=modes.Select(pair=>HazardKinds(session,room,baseline.instance,baseline.env.transform,pair.Item1,pair.Item2)).ToArray();
                    var oldSites=CollectorSites(baseline.grid,exits,reward);
                    Object.DestroyImmediate(baseline.env);
                    var actual=Probe(session,stage,room,id,RoomFormat.Standard,true);
                    string context=$"{id}/{seed}/{exits}";
                    Assert.That(actual.dimensions,Is.EqualTo(baseline.dimensions),context+" format");
                    Assert.That(GridCall(actual.grid,"HasUsableDoorRoutes"),Is.True,context);
                    var table=actual.env.GetComponentsInChildren<Transform>(true).Single(x=>x.name=="KitchenRoundTable");
                    Assert.That(DistanceToReachable(actual.grid,exits,stage.transform.InverseTransformPoint(table.position)),
                        Is.LessThan(1.80f),context+" real bandage interaction");
                    Assert.That(CollectorSites(actual.grid,exits,reward),Is.EqualTo(oldSites),
                        context+" collector station/offer changed");
                    foreach(var pair in modes.Select((mode,index)=>(mode,index)))
                        Assert.That(HazardKinds(session,room,actual.instance,actual.env.transform,pair.mode.Item1,pair.mode.Item2),
                            Is.EqualTo(prior[pair.index]),context+" saved hazard ID/order");
                    foreach(var box in Footprints(actual.env))
                        Assert.That(box.bounds.max.x,Is.LessThanOrEqualTo(-2.01f),context+" North doorway 1.55m lane + nav margin");
                    Object.DestroyImmediate(actual.env);
                }
            }
            finally{Object.DestroyImmediate(stage);Object.DestroyImmediate(owner);}

            static (Vector3? station,Vector3? offer) CollectorSites(object grid,RoomExits exits,Vector3 reward)
            {
                int side=Enumerable.Range(0,4).First(i=>(exits&FloorGrid.Direction(i))!=0);
                object[] args={side,reward,ChildhoodIISpecialRoomKind.TheCollector,null,null};
                GridCall(grid,"ChooseSpecialSites",args);
                return ((Vector3?)args[3],(Vector3?)args[4]);
            }
        }

        private static bool IsRelocated(string id, BoxCollider box)
        {
            var body=box.transform.parent;
            return Relocated.Any(m=>m.room==id&&body.name==m.name&&
                (body.localPosition-m.position).sqrMagnitude<.0001f);
        }

        private static (Vector3? station,Vector3? offer) TrialSites(object grid,RoomExits exits,Vector3 reward)
        {
            int side=Enumerable.Range(0,4).First(i=>(exits&FloorGrid.Direction(i))!=0);
            object[] args={side,reward,ChildhoodIISpecialRoomKind.DoubleTrouble,null,null};
            GridCall(grid,"ChooseSpecialSites",args);
            return ((Vector3?)args[3],(Vector3?)args[4]);
        }

        private static Vector3? ActiveSite(object grid,RoomExits exits,Vector3 reward,Vector3 bonus)
        {
            int side=Enumerable.Range(0,4).First(i=>(exits&FloorGrid.Direction(i))!=0);
            return (Vector3?)GridCall(grid,"ItemLocation",side,reward+new Vector3(-1.6f,0f,-.55f),reward,bonus);
        }

        private static void AssertPickupAndTrialAccess(Vector3? oldActive,(Vector3? station,Vector3? offer) oldTrial,
            object grid,RoomExits exits,Vector3 reward,Vector3 bonus,string id,Transform environment,Transform roomRoot,string context)
        {
            Vector3? active=ActiveSite(grid,exits,reward,bonus);
            if(oldActive.HasValue)
            {
                Assert.That(active.HasValue,Is.True,context+" lost active offer");
                Assert.That(DistanceToReachable(grid,exits,active.Value),Is.LessThan(1.15f),context+" active offer reachable");
            }
            if(id!="ch2-empty-stage")return;
            var bell=environment.GetComponentsInChildren<Transform>(true).Single(x=>x.name=="Rehearsal drum");
            Assert.That(DistanceToReachable(grid,exits,roomRoot.InverseTransformPoint(bell.position)),
                Is.LessThan(1.65f),context+" actual rehearsal drum");
            var trial=TrialSites(grid,exits,reward);
            // The new bench cannot occupy or move the real dynamic Double Trouble bell or prize.
            Assert.That(trial.station,Is.EqualTo(oldTrial.station),context+" moved Double Trouble station");
            Assert.That(trial.offer,Is.EqualTo(oldTrial.offer),context+" moved Double Trouble reward");
            if(oldTrial.station.HasValue)
            {
                Assert.That(trial.station.HasValue,Is.True,context+" lost Double Trouble station");
                Assert.That(DistanceToReachable(grid,exits,trial.station.Value),Is.LessThan(1.65f));
            }
            if(oldTrial.offer.HasValue)
            {
                Assert.That(DistanceToReachable(grid,exits,trial.offer.Value),Is.LessThan(1.15f));
            }
        }

        private static void AssertCandidateClearance(string id,GameObject env,Transform roomRoot,string context)
        {
            if(!Relocated.Any(x=>x.room==id))return;
            var candidate=Footprints(env).Where(b=>b.transform.parent.name==(id=="ch2-empty-stage"?"Collapsed row of benches":"Accordion radiator"))
                .Where(b=>id!="ch2-empty-stage"||b.transform.parent.localPosition.z < -5.0f).Single();
            Physics.SyncTransforms();
            Bounds b=candidate.bounds; // actual post-resize physical world box, root is at zero in this probe
            float laneEdge=id switch
            {
                "ch2-empty-stage"=>-b.max.z,
                "ch2-crooked-clockwall"=>-b.max.x,
                "ch2-stretched-hall-shape"=>b.min.z,
                _=>Mathf.Min(b.min.x,b.min.z)
            };
            Assert.That(laneEdge,Is.GreaterThanOrEqualTo(2.01f),context+" 1.55m lane plus .46m nav padding");
        }

        [Test]
        public void PsychePreciseRigidBodiesKeepBothReachableOrRetainOldPairAcrossSeededSites()
        {
            var owner=new GameObject("Psyche rigid footprint QA owner");
            var stage=new GameObject("Psyche rigid footprint QA room");
            int warm=0,cold=0,warmFallback=0,coldFallback=0,legacyDecoration=0,eligible=0;
            var floor=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            try
            {
                Component session=CreateOwner(owner,floor);
                var psycheType=Type.GetType("FamilyPortrait.Floors.PsycheInterior, Assembly-CSharp",true);
                var blocked=psycheType.GetMethod("PreciseBodyBlocks",Static);
                foreach(int seed in Enumerable.Range(1,128))
                {
                    var plan=FloorGenerator.Generate(floor,seed,t=>t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",
                        FloorModifier.None,true).WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
                    var branch=PsycheRoomPlan.Find(plan);
                    if(branch==null)continue;
                    foreach(bool hurt in new[]{false,true})
                    {
                        var kind=branch.Resolve(hurt);
                        if(!PsycheRoomPlan.IsPsyche(kind))continue;
                        eligible++;
                        var site=branch.Site;
                        string id=site.Template.Identifier;
                        var room=Room(site.Template,site.Exits,site.Kind,site.ContentSeed);
                        var actual=Probe(session,stage,room,id,RoomFormat.Standard,true);
                        try
                        {
                            string context=$"seed={seed}/{id}/{kind}";
                            var grid=actual.grid;
                            Assert.That(GridCall(grid,"HasUsableDoorRoutes"),Is.True,context);
                            var freeField=grid.GetType().GetField("free",Instance);
                            var original=(bool[])((bool[])freeField.GetValue(grid)).Clone();
                            int side=Enumerable.Range(0,4).First(i=>(site.Exits&FloorGrid.Direction(i))!=0);
                            var authored=(Vector3)Call(session,"RoomPoint",room,site.Template.RewardPoint);
                            object[] sites={side,authored,kind,null,null};
                            GridCall(grid,"ChooseSpecialSites",sites);
                            var a=(Vector3?)sites[3];var b=(Vector3?)sites[4];
                            object[] legacy={side,a,b,default(Vector3),default(Vector3)};
                            bool oldSolid=(bool)GridCall(grid,"TryPsycheApproaches",legacy);
                            if(!oldSolid){legacyDecoration++;continue;}
                            object[] next={side,a,b,kind,default(Vector3),default(Vector3)};
                            bool precise=(bool)GridCall(grid,"TryPsychePreciseApproaches",next);
                            CollectionAssert.AreEqual(original,(bool[])freeField.GetValue(grid),context+" grid leaked");
                            Assert.That(GridCall(grid,"HasUsableDoorRoutes"),Is.True,context+" original routes");
                            if(!precise)
                            {
                                if(hurt)coldFallback++;else warmFallback++;
                                // Runtime deliberately keeps the old already reachable pair with its old proxies.
                                Assert.That(Vector3.Distance((Vector3)legacy[3],a.Value),Is.LessThanOrEqualTo(1.48f+.001f));
                                Assert.That(Vector3.Distance((Vector3)legacy[4],b.Value),Is.LessThanOrEqualTo(1.48f+.001f));
                                continue;
                            }
                            if(hurt)cold++;else warm++;
                            var first=(Vector3)next[4];var second=(Vector3)next[5];
                            Assert.That(Vector3.Distance(first,a.Value),Is.LessThanOrEqualTo(1.48f+.001f),context+" first interaction");
                            Assert.That(Vector3.Distance(second,b.Value),Is.LessThanOrEqualTo(1.48f+.001f),context+" second interaction");
                            foreach(var point in new[]{first,second})
                                Assert.That((bool)blocked.Invoke(null,new object[]{point-a.Value,0,kind})||
                                    (bool)blocked.Invoke(null,new object[]{point-b.Value,1,kind}),Is.False,context+" precise body overlaps approach");
                            Assert.That(first,Is.Not.EqualTo(second),context+" distinct approaches");
                        }
                        finally{Object.DestroyImmediate(actual.env);}
                    }
                }
                Assert.That(eligible,Is.GreaterThan(20),"Actual generated eligible Psyche outcomes");
                Assert.That(warm,Is.Positive,"Generated Consolation supports safely installed.");
                Assert.That(cold,Is.Positive,"Generated Breakdown deck bodies safely installed.");
                Debug.Log($"FP_CH2_PSYCHE_FOOTPRINTS cases={eligible} preciseWarm={warm} preciseCold={cold} fallbackWarm={warmFallback} fallbackCold={coldFallback} legacyDecoration={legacyDecoration}");
            }
            finally{Object.DestroyImmediate(stage);Object.DestroyImmediate(owner);}
        }

        private static string[] HazardKinds(Component session, FloorRoom room, object instance, Transform env,
            bool trigger, bool shifting) =>
            ((IEnumerable)Call(session, "BuildHazardSites", room, instance, env, trigger, shifting)).Cast<object>()
                .Select(x => x.GetType().GetField("Kind", Instance).GetValue(x).ToString()).ToArray();
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    // Test the same variant selector, shell build and navigation grid used by
    // FloorSession on campaign entry, not a separately mocked polygon.
    public sealed class RoomShapeTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static Type SessionType => Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
        private static Type OpeningType => Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
        private static readonly string[] Floors = { "ChildhoodI", "ChildhoodII", "SchoolI" };
        private static IEnumerable<RoomTemplate> Templates(string floor) => AssetDatabase
            .FindAssets("t:RoomTemplate", new[] { "Assets/_Game/Floors/" + floor + "/Layout" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<RoomTemplate>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(t => t != null && t.ShapeEnvironment != null);
        private static FloorRoom Room(RoomTemplate template, RoomExits exits, RoomKind kind = RoomKind.Combat) =>
            (FloorRoom)typeof(FloorRoom).GetConstructors(Instance).Single().Invoke(new object[] {
                0, Vector2Int.zero, kind, exits, 3, template, 754 });
        private static object Call(Component session, string name, params object[] args) =>
            SessionType.GetMethod(name, Instance).Invoke(session, args);

        private static void Configure(Component session, string floor, int version)
        {
            SessionType.GetProperty("IsSecondFloor", Instance).GetSetMethod(true).Invoke(session, new object[] { floor == "ChildhoodII" });
            SessionType.GetProperty("IsThirdFloor", Instance).GetSetMethod(true).Invoke(session, new object[] { floor == "SchoolI" });
            SessionType.GetField("roomFormatVersion", Instance).SetValue(session, version);
        }

        [Test]
        public void MalformedDescriptorsCannotSelectAnIncompletePolygon()
        {
            var template = ScriptableObject.CreateInstance<RoomTemplate>();
            var alternate = new GameObject("Shape descriptor QA");
            try
            {
                var fields = new SerializedObject(template);
                fields.FindProperty("shapeEnvironment").objectReferenceValue = alternate;
                void Cuts(params Vector4[] values)
                {
                    var array = fields.FindProperty("shapeCutouts");
                    array.arraySize = values.Length;
                    for (int i = 0; i < values.Length; i++)
                        array.GetArrayElementAtIndex(i).vector4Value = values[i];
                    fields.ApplyModifiedPropertiesWithoutUndo();
                }
                // X must follow the actual two-metre tile edges; arbitrary
                // fractional Z cuts are supported by clipping one tile axis.
                Cuts(new Vector4(-8f, 2.75f, -4f, 6f));
                Assert.That(template.HasValidShape, Is.True);
                Cuts(new Vector4(-8f, 3.13f, -6f, 6f), new Vector4(4f, -6f, 8f, -2.6f));
                Assert.That(template.HasValidShape, Is.True);
                Cuts(new Vector4(-8f, 2.75f, -3.4f, 6f));
                Assert.That(template.HasValidShape, Is.False, "fractional X boundary");
                Cuts(new Vector4(-7f, 2.75f, -4f, 6f));
                Assert.That(template.HasValidShape, Is.False, "interior-only cut");
                Cuts(new Vector4(-8f, 1f, -4f, 6f));
                Assert.That(template.HasValidShape, Is.False, "door lane intrusion");
                Cuts(new Vector4(-8f, 2.75f, -4f, 6f), new Vector4(-8f, 3f, -6f, 6f));
                Assert.That(template.HasValidShape, Is.False, "duplicate corner");
                Cuts();
                Assert.That(template.HasValidShape, Is.False, "empty polygon descriptor");
                Cuts(new Vector4(-8f, 2.75f, -4f, 6f));
                fields.FindProperty("shapeEnvironment").objectReferenceValue = null;
                fields.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(template.HasValidShape, Is.False, "missing alternate environment");
            }
            finally { Object.DestroyImmediate(alternate); Object.DestroyImmediate(template); }
        }

        [Test]
        public void CampaignHandoffsKeepTheGeometryPolicyChosenAtRunStart()
        {
            Assert.That(RoomFormatPlan.CampaignVersion(false, false, null), Is.EqualTo(RoomFormatPlan.ShapeVersion));
            Assert.That(RoomFormatPlan.CampaignVersion(false, true, null), Is.EqualTo(RoomFormatPlan.CurrentVersion));
            foreach (int previous in new[] { 0, RoomFormatPlan.CurrentVersion, RoomFormatPlan.SchoolVersion })
            {
                Assert.That(RoomFormatPlan.CampaignVersion(false, false, previous), Is.EqualTo(RoomFormatPlan.CurrentVersion));
                Assert.That(RoomFormatPlan.CampaignVersion(true, false, previous), Is.EqualTo(RoomFormatPlan.SchoolVersion));
            }
            Assert.That(RoomFormatPlan.CampaignVersion(false, false, RoomFormatPlan.ShapeVersion), Is.EqualTo(RoomFormatPlan.ShapeVersion));
            Assert.That(RoomFormatPlan.CampaignVersion(true, false, RoomFormatPlan.ShapeVersion), Is.EqualTo(RoomFormatPlan.ShapeVersion));
        }

        [Test]
        public void NewShapeRecipesRemainOptInAndDoNotChangeLegacyOrSpecialRooms()
        {
            var owner = new GameObject("Room shape recipe QA");
            owner.SetActive(false);
            try
            {
                var session = owner.AddComponent(SessionType);
                var signatures = new HashSet<int>();
                foreach (string floor in Floors)
                {
                    var shapes = Templates(floor).ToArray();
                    Assert.That(shapes.Length, Is.GreaterThanOrEqualTo(2), floor);
                    foreach (var template in shapes)
                    {
                        Assert.That(template.HasValidShape, Is.True, template.Identifier);
                        Assert.That(template.ShapeEnvironment, Is.Not.SameAs(template.Environment));
                        Assert.That(template.Footprint, Is.EqualTo(Vector2Int.one));
                        Assert.That(template.RoomSize, Is.EqualTo(new Vector2(16f, 12f)));
                        signatures.Add(template.ShapeCutouts.Length);
                        var room = Room(template, template.SupportedExits);
                        foreach (int version in new[] { 0, 1, RoomFormatPlan.SchoolVersion, RoomFormatPlan.ShapeVersion })
                        {
                            Configure(session, floor, version);
                            var expected = version == RoomFormatPlan.ShapeVersion ? template.ShapeEnvironment :
                                floor == "SchoolI" && version == RoomFormatPlan.SchoolVersion && template.SchoolFormatEnvironment != null
                                    ? template.SchoolFormatEnvironment : template.Environment;
                            Assert.That(Call(session, "EnvironmentFor", room), Is.SameAs(expected), template.Identifier);
                            if (version == RoomFormatPlan.ShapeVersion)
                            {
                                Assert.That(Call(session, "RoomDimensions", room), Is.EqualTo(template.RoomSize));
                                Assert.That((Vector3[])Call(session, "EntryPointsFor", room), Is.EqualTo(template.EntryPoints.ToArray()));
                                Assert.That(Call(session, "EnvironmentFor", Room(template, template.SupportedExits, RoomKind.Boss)),
                                    Is.Not.SameAs(template.ShapeEnvironment));
                            }
                        }
                    }
                }
                Assert.That(signatures.Count, Is.GreaterThanOrEqualTo(2));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void RealShellHasNoFloorInVoidsAndEveryCardinalRouteIsUsable()
        {
            var owner = new GameObject("Room shape navigation QA");
            owner.SetActive(false);
            try
            {
                var session = owner.AddComponent(SessionType);
                foreach (string floor in Floors)
                foreach (RoomTemplate template in Templates(floor))
                {
                    Configure(session, floor, RoomFormatPlan.ShapeVersion);
                    var stage = new GameObject(template.Identifier + " shape runtime");
                    try
                    {
                        var room = Room(template, template.SupportedExits);
                        var env = Object.Instantiate((GameObject)Call(session, "EnvironmentFor", room), stage.transform);
                        Call(session, "ApplyRoomFormat", room, env.transform);
                        var openings = env.GetComponentsInChildren(OpeningType, true).Cast<Component>().ToArray();
                        Assert.That(openings.Length, Is.EqualTo(4), template.Identifier);
                        Physics.SyncTransforms();
                        bool HasFloor(Vector3 location)
                        {
                            var ray = new Ray(stage.transform.TransformPoint(location + Vector3.up * .15f), Vector3.down);
                            return env.GetComponentsInChildren<Collider>(false).Any(c => c.enabled && !c.isTrigger &&
                                c.Raycast(ray, out _, 1.65f));
                        }

                        Assert.That(HasFloor(Vector3.zero), Is.True, template.Identifier + " center floor");
                        foreach (Vector4 cut in template.ShapeCutouts)
                        {
                            Vector3 midpoint = new((cut.x + cut.z) * .5f, 0f, (cut.y + cut.w) * .5f);
                            Assert.That(HasFloor(midpoint), Is.False, template.Identifier + " void floor");
                            Assert.That(RoomTemplate.IsShapeVoid(midpoint, template.ShapeCutouts), Is.True);
                            Assert.That(RoomTemplate.IsShapeVoid(RoomTemplate.ClampShapePoint(midpoint, template.ShapeCutouts, .65f),
                                template.ShapeCutouts, .64f), Is.False);
                        }
                        var instanceType = SessionType.GetNestedType("RoomInstance", BindingFlags.NonPublic);
                        var probeInstance = Activator.CreateInstance(instanceType, true);
                        instanceType.GetField("Root", Instance).SetValue(probeInstance, stage);
                        var slots = (Array)instanceType.GetField("Openings", Instance).GetValue(probeInstance);
                        foreach (var opening in openings)
                        {
                            var side = Enum.Parse<RoomExits>(opening.name);
                            for (int i = 0; i < 4; i++)
                                if (FloorGrid.Direction(i) == side) slots.SetValue(opening, i);
                        }
                        for (int mask = 1; mask <= 15; mask++)
                        {
                            var exits = (RoomExits)mask;
                            if ((template.SupportedExits & exits) != exits) continue;
                            foreach (var opening in openings)
                            {
                                bool open = (exits & Enum.Parse<RoomExits>(opening.name)) != 0;
                                OpeningType.GetMethod("SetDoorEnabled", Instance).Invoke(opening, new object[] { open });
                                var door = (Component)OpeningType.GetProperty("Door", Instance).GetValue(opening);
                                door.GetType().GetMethod("SetPose", Instance).Invoke(door, new object[] { open ? 102f : 0f });
                            }
                            object grid = Call(session, "BuildSpawnSpace", Room(template, exits), probeInstance);
                            var type = grid.GetType();
                            Assert.That(type.GetMethod("HasUsableDoorRoutes", Instance).Invoke(grid, null), Is.True,
                                template.Identifier + "/" + exits);
                            var free = (bool[])type.GetField("free", Instance).GetValue(grid);
                            var point = type.GetMethod("Point", Instance);
                            for (int i = 0; i < free.Length; i++)
                                if (free[i])
                                    Assert.That(RoomTemplate.IsShapeVoid((Vector3)point.Invoke(grid, new object[] { i }),
                                        template.ShapeCutouts, .46f), Is.False, template.Identifier + " spawn in void");
                        }
                    }
                    finally { Object.DestroyImmediate(stage); }
                }
            }
            finally { Object.DestroyImmediate(owner); }
        }
    }
}

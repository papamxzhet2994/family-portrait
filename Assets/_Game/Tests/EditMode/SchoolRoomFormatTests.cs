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
    public sealed class SchoolRoomFormatTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type SessionType => Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
        private static Type OpeningType => Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
        private static readonly Dictionary<string, Vector2> Sizes = new()
        {
            ["school1-long-corridor"] = new(20f, 8.5f),
            ["school1-glass-corridor"] = new(20f, 8.5f),
            ["school1-returning-corridor"] = new(10f, 16f),
            ["school1-back-stairs"] = new(10f, 16f),
            ["school1-gym"] = new(20f, 15.2f),
            ["school1-assembly-hall"] = new(20f, 15.2f),
            ["school1-service-closet"] = new(12f, 10f),
            ["school1-supply-trunk"] = new(12f, 10f)
        };

        private static RoomTemplate GetTemplate(string id) => Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor")
            .Templates.Single(t => t.Identifier == id);

        private static FloorRoom Room(RoomTemplate template, RoomExits exits) => (FloorRoom)typeof(FloorRoom)
            .GetConstructors(Instance).Single().Invoke(new object[] { 0, Vector2Int.zero,
                (template.RoomKinds & RoomKind.Combat) != 0 ? RoomKind.Combat :
                (template.RoomKinds & RoomKind.Boss) != 0 ? RoomKind.Boss : RoomKind.Secret,
                exits, 3, template, 754 });

        private static object Call(Component session, string name, params object[] args) =>
            SessionType.GetMethod(name, Instance).Invoke(session, args);

        [Test]
        public void CatalogHasEightDistinctVariantsAndLegacySourceGeometryRemainsAvailable()
        {
            var templates = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor").Templates;
            Assert.That(templates.Count(t => t.SchoolFormatEnvironment != null), Is.EqualTo(Sizes.Count));
            var owner = new GameObject("School runtime format selection QA");
            owner.SetActive(false);
            try
            {
                var session = owner.AddComponent(SessionType);
                var school = SessionType.GetProperty("IsThirdFloor", Instance);
                school.GetSetMethod(true).Invoke(session, new object[] { true });
                var version = SessionType.GetField("roomFormatVersion", Instance);
                foreach (var template in templates)
                {
                    Assert.That(template.RoomSize, Is.EqualTo(new Vector2(16f, 12f)), template.Identifier);
                    Assert.That(template.Footprint, Is.EqualTo(Vector2Int.one), template.Identifier);
                    var room = Room(template, template.SupportedExits);
                    var variant = Sizes.TryGetValue(template.Identifier, out Vector2 size);
                    if (variant)
                    {
                        Assert.That(template.SchoolFormatEnvironment, Is.Not.Null, template.Identifier);
                        Assert.That(template.SchoolFormatEnvironment, Is.Not.SameAs(template.Environment));
                        Assert.That(template.SchoolFormatSize, Is.EqualTo(size));
                        Assert.That(AssetDatabase.GetAssetPath(template.SchoolFormatEnvironment),
                            Does.EndWith(template.Identifier + "-format.prefab"));
                    }
                    else size = template.RoomSize;
                    foreach (int recipe in new[] { 0, 1, RoomFormatPlan.SchoolVersion, RoomFormatPlan.ShapeVersion })
                    {
                        version.SetValue(session, recipe);
                        bool useShape = template.HasValidShape && room.Kind == RoomKind.Combat && recipe == RoomFormatPlan.ShapeVersion;
                        bool useVariant = variant && !useShape && (recipe is RoomFormatPlan.SchoolVersion or RoomFormatPlan.ShapeVersion);
                        Vector2 effective = useVariant ? size : template.RoomSize;
                        Assert.That(Call(session, "RoomDimensions", room), Is.EqualTo(effective), template.Identifier);
                        Assert.That(Call(session, "EnvironmentFor", room), Is.SameAs(useShape ? template.ShapeEnvironment : useVariant ?
                            template.SchoolFormatEnvironment : template.Environment));
                        var points = (Vector3[])Call(session, "EntryPointsFor", room);
                        for (int i = 0; i < 4; ++i)
                        {
                            Vector3 original = template.EntryPoints[i];
                            Vector2 shift = (effective - template.RoomSize) * .5f;
                            Assert.That(points[i].x, Is.EqualTo(original.x + (Mathf.Abs(original.x) > .01f ? Mathf.Sign(original.x) * shift.x : 0f)).Within(.0001f));
                            Assert.That(points[i].z, Is.EqualTo(original.z + (Mathf.Abs(original.z) > .01f ? Mathf.Sign(original.z) * shift.y : 0f)).Within(.0001f));
                            Assert.That(points[i].y, Is.EqualTo(original.y));
                        }
                    }
                }
                foreach (var folder in new[] { "ChildhoodI", "ChildhoodII" })
                foreach (string guid in AssetDatabase.FindAssets("t:RoomTemplate", new[] { "Assets/_Game/Floors/" + folder + "/Layout" }))
                {
                    var t = AssetDatabase.LoadAssetAtPath<RoomTemplate>(AssetDatabase.GUIDToAssetPath(guid));
                    Assert.That(t.SchoolFormatEnvironment, Is.Null, t.Identifier);
                }
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TestCaseSource(nameof(VariantIds))]
        public void ResizedShellKeepsDoorWidthSwingAndEverySupportedRoute(string id)
        {
            var template = GetTemplate(id);
            Vector2 size = Sizes[id];
            var stage = new GameObject("School resized shell QA");
            try
            {
                var env = Object.Instantiate(template.SchoolFormatEnvironment, stage.transform);
                var shell = env.transform.Find("School shell");
                var openings = shell.GetComponentsInChildren(OpeningType, true).Cast<Component>().ToArray();
                Assert.That(openings.Length, Is.EqualTo(4));
                var doorProperty = OpeningType.GetProperty("Door", Instance);
                var setDoor = OpeningType.GetMethod("SetDoorEnabled", Instance);
                BoxCollider Leaf(Component opening)
                {
                    var door = (Component)doorProperty.GetValue(opening);
                    return (BoxCollider)door.GetType().GetProperty("Leaf", Instance).GetValue(door);
                }
                var original = openings.ToDictionary(o => o, o => (position: o.transform.localPosition,
                    worldPosition: o.transform.position, scale: o.transform.lossyScale,
                    leafScale: Leaf(o).transform.lossyScale, leafSize: Leaf(o).size, leafCenter: Leaf(o).center));
                SessionType.GetMethod("ResizeSchoolShell", Static).Invoke(null, new object[] { env.transform, template.RoomSize, size });
                SessionType.GetMethod("HardenSchoolShell", Static).Invoke(null, new object[] { env.transform });
                foreach (var opening in openings)
                {
                    var side = Enum.Parse<RoomExits>(opening.name);
                    Vector2Int offset = FloorGrid.Offset(side);
                    Vector2 shift = (size - template.RoomSize) * .5f;
                    var old = original[opening];
                    var leaf = Leaf(opening);
                    Assert.That(Vector3.Distance(opening.transform.position, old.worldPosition + new Vector3(offset.x * shift.x, 0, offset.y * shift.y)), Is.LessThan(.001f));
                    Assert.That(Vector3.Distance(opening.transform.lossyScale, old.scale), Is.LessThan(.001f));
                    Assert.That(Vector3.Distance(leaf.transform.lossyScale, old.leafScale), Is.LessThan(.001f));
                    Assert.That(leaf.size.x, Is.EqualTo(old.leafSize.x));
                    Assert.That(leaf.size.z, Is.EqualTo(old.leafSize.z));
                    Assert.That(leaf.size.y, Is.GreaterThan(2.4f));
                    Assert.That(leaf.center.y - leaf.size.y * .5f, Is.EqualTo(old.leafCenter.y - old.leafSize.y * .5f).Within(.0001f));
                    var door = (Component)doorProperty.GetValue(opening);
                    var pose = door.GetType().GetMethod("SetPose", Instance);
                    setDoor.Invoke(opening, new object[] { true });
                    pose.Invoke(door, new object[] { 0f });
                    Physics.SyncTransforms();
                    var ray = new Ray(opening.transform.TransformPoint(new Vector3(0, 1.2f, -1f)), opening.transform.forward);
                    Assert.That(leaf.Raycast(ray, out _, 2f), Is.True, id + "/" + opening.name + " closed");
                    pose.Invoke(door, new object[] { 102f });
                    Physics.SyncTransforms();
                    Assert.That(leaf.Raycast(ray, out _, 2f), Is.False, id + "/" + opening.name + " open");
                    setDoor.Invoke(opening, new object[] { false });
                    Physics.SyncTransforms();
                    var wall = (GameObject)new SerializedObject(opening).FindProperty("wall").objectReferenceValue;
                    Assert.That(wall.GetComponentsInChildren<BoxCollider>(true).Any(box => box.Raycast(ray, out _, 2f)), Is.True);
                    // Adjacent wall strips are physically tall, on both sides of the unscaled door.
                    foreach (float x in new[] { -2.6f, 2.6f })
                    {
                        var wallRay = new Ray(opening.transform.TransformPoint(new Vector3(x, 1.2f, -1f)), opening.transform.forward);
                        Assert.That(opening.transform.GetComponentsInChildren<BoxCollider>(true).Any(box => box.enabled && box.gameObject.activeInHierarchy && box.Raycast(wallRay, out _, 2f)), Is.True,
                            id + "/" + opening.name + " wall strip " + x);
                    }
                }
                var spaceType = SessionType.GetNestedType("EncounterSpace", BindingFlags.NonPublic);
                var ctor = spaceType.GetConstructors(Instance).Single();
                var canWalk = spaceType.GetMethod("HasUsableDoorRoutes", Instance);
                Vector2 delta = (size - template.RoomSize) * .5f;
                var points = template.EntryPoints.ToArray();
                for (int i = 0; i < points.Length; i++)
                {
                    var offset = FloorGrid.Offset(FloorGrid.Direction(i));
                    points[i] += new Vector3(offset.x * delta.x, 0, offset.y * delta.y);
                }
                for (int mask = 1; mask <= 15; mask++)
                {
                    var exits = (RoomExits)mask;
                    if ((exits & template.SupportedExits) != exits) continue;
                    foreach (var opening in openings)
                    {
                        bool open = (exits & Enum.Parse<RoomExits>(opening.name)) != 0;
                        setDoor.Invoke(opening, new object[] { open });
                        var door = (Component)doorProperty.GetValue(opening);
                        door.GetType().GetMethod("SetPose", Instance).Invoke(door, new object[] { open ? 102f : 0f });
                    }
                    var probe = ctor.Invoke(new object[] { stage.transform, Room(template, exits), size, points, false });
                    Assert.That(canWalk.Invoke(probe, null), Is.True, id + "/" + exits);
                }
            }
            finally { Object.DestroyImmediate(stage); }
        }

        private static IEnumerable<string> VariantIds => Sizes.Keys;

        [TestCaseSource(nameof(VariantIds))]
        public void ResizedShellMovesCornerCapsWithBothEdgesWithoutScaling(string id)
        {
            var template = GetTemplate(id);
            var stage = new GameObject("School corner geometry QA");
            try
            {
                var env = Object.Instantiate(template.SchoolFormatEnvironment, stage.transform);
                Transform walls = env.transform.Find("School shell/Walls and openings");
                Assert.That(walls, Is.Not.Null);
                var corners = walls.Cast<Transform>()
                    .Where(node => node.name is "WallCorner" or "WallCornerCut").ToArray();
                Assert.That(corners.Length, Is.EqualTo(4), id);
                Physics.SyncTransforms();
                var original = corners.ToDictionary(node => node, node => (
                    position: node.localPosition, rotation: node.localRotation, scale: node.localScale,
                    collider: node.GetComponent<BoxCollider>(), bounds: node.GetComponent<BoxCollider>().bounds));

                Vector2 shift = (Sizes[id] - template.RoomSize) * .5f;
                SessionType.GetMethod("ResizeSchoolShell", Static).Invoke(null,
                    new object[] { env.transform, template.RoomSize, Sizes[id] });
                Physics.SyncTransforms();

                foreach (var corner in corners)
                {
                    var before = original[corner];
                    var delta = new Vector3(Mathf.Sign(before.position.x) * shift.x, 0,
                        Mathf.Sign(before.position.z) * shift.y);
                    Assert.That(Vector3.Distance(corner.localPosition, before.position + delta), Is.LessThan(.001f),
                        id + "/" + corner.name + " cap must follow both resized edges");
                    Assert.That(Mathf.Abs(corner.localPosition.x), Is.EqualTo(Sizes[id].x * .5f + .11f).Within(.001f));
                    Assert.That(Mathf.Abs(corner.localPosition.z), Is.EqualTo(Sizes[id].y * .5f + .11f).Within(.001f));
                    Assert.That(Quaternion.Angle(corner.localRotation, before.rotation), Is.LessThan(.001f));
                    Assert.That(corner.localScale, Is.EqualTo(before.scale));
                    Assert.That(Vector3.Distance(before.collider.bounds.center, before.bounds.center + delta), Is.LessThan(.001f));
                    Assert.That(Vector3.Distance(before.collider.bounds.size, before.bounds.size), Is.LessThan(.001f));
                }
            }
            finally { Object.DestroyImmediate(stage); }
        }

        [TestCaseSource(nameof(VariantIds))]
        public void GeneratedRoomAndGameplayCameraUseActualFormatBounds(string id)
        {
            Vector2 size = Sizes[id];
            var roomType = Type.GetType("FamilyPortrait.Childhood.Stage02Room, Assembly-CSharp", true);
            var frameType = Type.GetType("FamilyPortrait.Environment.RoomCameraFrame, Assembly-CSharp", true);
            var owner = new GameObject("School room camera QA");
            owner.SetActive(false);
            var cameraObject = new GameObject("School gameplay camera", typeof(Camera));
            var follow = new GameObject("Adam camera anchor");
            try
            {
                var room = owner.AddComponent(roomType);
                var configure = roomType.GetMethod("ConfigureFloorRoom", Instance);
                var parameters = configure.GetParameters();
                configure.Invoke(room, new object[] { id, size,
                    Array.CreateInstance(parameters[2].ParameterType.GetElementType(), 0),
                    Array.CreateInstance(parameters[3].ParameterType.GetElementType(), 0), null, null, 754 });
                var bounds = (Bounds)roomType.GetProperty("GameplayCameraBounds", Instance).GetValue(room);
                Assert.That(bounds.size, Is.EqualTo(new Vector3(size.x, 3f, size.y)));
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                var frame = cameraObject.AddComponent(frameType);
                frameType.GetField("follow", Instance).SetValue(frame, follow.transform);
                foreach (float aspect in new[] { 4f / 3f, 16f / 9f, 21f / 9f })
                {
                    camera.aspect = aspect;
                    frameType.GetMethod("FrameGameplayRoom").Invoke(frame, new object[] { bounds, .45f, true });
                    Assert.That((bool)frameType.GetField("trackInRoom", Instance).GetValue(frame), Is.True);
                    Assert.That(Quaternion.Angle((Quaternion)frameType.GetField("orientation", Instance).GetValue(frame), Quaternion.Euler(48f, 0f, 0f)), Is.LessThan(.001f));
                    float zoom = (float)frameType.GetProperty("MovingZoom", Instance).GetValue(frame);
                    Assert.That(zoom, Is.GreaterThan(0f).And.LessThan(float.PositiveInfinity));
                }
            }
            finally { Object.DestroyImmediate(owner); Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(follow); }
        }
    }
}

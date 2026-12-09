#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIHazardPlacementTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type Session = Game("FamilyPortrait.Floors.FloorSession");
        private static readonly Type Space = Session.GetNestedType("EncounterSpace", Members);
        private static readonly Type Kind = Game("FamilyPortrait.Environment.ChildhoodIIHazardKind");
        private static readonly Type Runtime = Game("FamilyPortrait.Environment.ChildhoodIIHazard");
        private static readonly Type Opening = Game("FamilyPortrait.Environment.RoomOpening");

        [Test]
        public void AllEightHazardsCanFindASeededSiteWithoutUsingDoorOrRewardLanes()
        {
            using var fixture = new TestRoom(new Vector2(16f, 12f), RoomExits.All);
            var positions = new HashSet<Vector3>();
            var reward = new Vector3(.2f, 0f, .35f);
            var reserved = new List<Vector3> { reward };
            foreach (object kind in Enum.GetValues(Kind))
                for (uint seed = 0; seed < 24; seed++)
                {
                    Assert.That(TrySite(fixture.Space, kind, seed, reserved, out var a), Is.True, kind.ToString());
                    Assert.That(TrySite(fixture.Space, kind, seed, reserved, out var b), Is.True);
                    Vector3 p = Point(a, "Position"), forward = Point(a, "Forward");
                    Assert.That(p, Is.EqualTo(Point(b, "Position")));
                    Assert.That(forward, Is.EqualTo(Point(b, "Forward")));
                    Assert.That(forward.magnitude, Is.EqualTo(1f).Within(.0001f));
                    positions.Add(p);
                    float reach = Metric("ReachFor", kind);
                    float width = Mathf.Max(Metric("RadiusFor", kind), Metric("HalfWidthFor", kind));
                    Vector3 end = p + forward * reach;
                    foreach (Vector3 entrance in fixture.Entries)
                        Assert.That(SegmentDistance(entrance, p, end), Is.GreaterThan(width + 1.35f), kind.ToString());
                    Assert.That(SegmentDistance(reward, p, end), Is.GreaterThan(width + .66f), kind.ToString());
                    Assert.That(Mathf.Max(Mathf.Abs(p.z), Mathf.Abs(end.z)) + width, Is.LessThan(6f));
                    Assert.That(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(end.x)) + width, Is.LessThan(8f));
                }
            Assert.That(positions.Count, Is.GreaterThan(9), "Hazard locations should vary with their room seed.");
        }

        [Test]
        public void MovingBlockerDoesNotOccupyAnOnlyRouteOrAnExistingSolid()
        {
            using var fixture = new TestRoom(new Vector2(13.2f, 7.6f), RoomExits.East | RoomExits.West, true);
            object mover = Enum.Parse(Kind, "MovingObstacle");
            Assert.That(TrySite(fixture.Space, mover, 543u, new List<Vector3>(), out _), Is.False);
        }

        [Test]
        public void EachPropHazardUsesAnExistingMeshFromTheSecondFloorCatalog()
        {
            var configuration = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(configuration, Is.Not.Null);
            var owner = new GameObject("Inactive placement lookup");
            owner.SetActive(false);
            try
            {
                var session = owner.AddComponent(Session);
                Session.GetField("configuration", Members).SetValue(session, configuration);
                foreach (object kind in Enum.GetValues(Kind))
                {
                    var model = (Transform)Session.GetMethod("HazardModel", Members)
                        .Invoke(session, new object[] { kind, owner.transform });
                    if (kind.ToString() == "Floor")
                        Assert.That(model, Is.Null, "The unstable area is drawn on the floor, not modelled twice.");
                    else
                    {
                        Assert.That(model, Is.Not.Null, kind.ToString());
                        Assert.That(model.GetComponentInChildren<MeshFilter>(true).sharedMesh, Is.Not.Null);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        private sealed class TestRoom : IDisposable
        {
            internal readonly GameObject Root;
            private readonly RoomTemplate template;
            internal readonly object Space;
            internal readonly Vector3[] Entries;

            internal TestRoom(Vector2 size, RoomExits exits, bool narrowChannel = false)
            {
                Root = new GameObject("Synthetic hazard placement room");
                Root.SetActive(false);
                Root.transform.position = new Vector3(130f, 0f, 340f);
                template = ScriptableObject.CreateInstance<RoomTemplate>();
                typeof(RoomTemplate).GetField("roomSize", Members).SetValue(template, size);
                Entries = new Vector3[]
                {
                    new(0f, 0f, size.y * .5f - 1.35f), new(size.x * .5f - 1.35f, 0f, 0f),
                    new(0f, 0f, -size.y * .5f + 1.35f), new(-size.x * .5f + 1.35f, 0f, 0f)
                };
                typeof(RoomTemplate).GetField("entryPoints", Members).SetValue(template, Entries);
                if (narrowChannel)
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        var wall = new GameObject("Fixture volume");
                        wall.transform.SetParent(Root.transform, false);
                        wall.transform.localPosition = new Vector3(0f, .55f, sign * 2.44f);
                        wall.layer = LayerMask.NameToLayer("EnvironmentSolid");
                        wall.AddComponent<BoxCollider>().size = new Vector3(size.x, 1.1f, 3.2f);
                    }
                var room = typeof(FloorRoom).GetConstructors(Members)[0]
                    .Invoke(new object[] { 1, Vector2Int.zero, RoomKind.Combat, exits, 3, template, 1749 });
                Space = ChildhoodIIHazardPlacementTests.Space.GetConstructors(Members)[0]
                    .Invoke(new object[] { Root.transform, room, size, Entries, true });
            }

            public void Dispose()
            {
                Object.DestroyImmediate(Root);
                Object.DestroyImmediate(template);
            }
        }

        private static float SegmentDistance(Vector3 point, Vector3 start, Vector3 end)
        {
            Vector3 direction = end - start;
            if (direction.sqrMagnitude < .000001f)
                return (point - start).magnitude;
            float fraction = Mathf.Clamp01(Vector3.Dot(point - start, direction) / direction.sqrMagnitude);
            return (point - (start + direction * fraction)).magnitude;
        }

        private static bool TrySite(object space, object kind, uint key, List<Vector3> reserved, out object site)
        {
            var args = new object[] { kind, null, Array.CreateInstance(Opening, 4), reserved, key, null, null };
            bool yes = (bool)Space.GetMethod("TryHazardSite", Members).Invoke(space, args);
            site = args[6];
            return yes;
        }

        private static Vector3 Point(object site, string field) => (Vector3)site.GetType().GetField(field, Members).GetValue(site);
        private static float Metric(string method, object kind) => (float)Runtime.GetMethod(method, Members).Invoke(null, new[] { kind });
        private static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    }
}
#endif

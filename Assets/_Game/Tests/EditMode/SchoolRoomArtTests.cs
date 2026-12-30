using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    // Tests the actual imported prefabs, not just the offline authoring source.
    public sealed class SchoolRoomArtTests
    {
        private const string SchoolRoot = "Assets/_Game/Floors/SchoolI/";
        private const string CatalogPath = "SchoolI/SchoolIFloor";

        [Test]
        public void CatalogUses25To30DistinctSchoolEnvironmentsAndNoApartmentRooms()
        {
            var rooms = LoadCatalog().Templates;
            Assert.That(rooms.Count, Is.InRange(25, 30));
            Assert.That(rooms, Has.All.Not.Null);
            Assert.That(rooms.Select(room => room.Identifier), Is.Unique);
            Assert.That(rooms.Select(room => room.Environment), Is.Unique);
            foreach (RoomKind kind in Enum.GetValues(typeof(RoomKind)))
                if (kind != RoomKind.Sonya)
                    Assert.That(rooms.Any(room => (room.RoomKinds & kind) != 0), Is.True, kind.ToString());
            foreach (RoomTemplate room in rooms)
            {
                Assert.That(room.Identifier, Does.StartWith("school1-"));
                Assert.That(room.Environment, Is.Not.Null, room.Identifier);
                string prefab = AssetDatabase.GetAssetPath(room.Environment);
                Assert.That(prefab, Does.StartWith(SchoolRoot + "Rooms/"), room.Identifier);
                foreach (string dependency in AssetDatabase.GetDependencies(prefab, true))
                {
                    if (!dependency.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ||
                        !dependency.StartsWith("Assets/_Game/Floors/Childhood", StringComparison.Ordinal))
                        continue;
                    Assert.That(dependency, Does.Not.Contain("/Rooms/"), $"{room.Identifier} inherits an apartment room");
                    Assert.That(dependency, Does.Not.Match("/(?:InteriorKitRooms|Tableaux|Props|Furniture)/"),
                        $"{room.Identifier} inherits an apartment prop");
                }
            }
        }

        [Test]
        public void SchoolModelLibraryContains60To80EditablePrefabsWithUniqueMeshes()
        {
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { SchoolRoot + "Library/Prefabs" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(paths.Length, Is.InRange(60, 80));
            var meshes = new HashSet<Mesh>();
            foreach (string path in paths)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(model, Is.Not.Null, path);
                var filter = model.GetComponentInChildren<MeshFilter>(true);
                Assert.That(filter, Is.Not.Null, path);
                Assert.That(filter.sharedMesh, Is.Not.Null, path);
                Assert.That(AssetDatabase.GetAssetPath(filter.sharedMesh),
                    Does.StartWith(SchoolRoot + "Library/Meshes/"), path);
                Assert.That(meshes.Add(filter.sharedMesh), Is.True, path + " aliases another prop's mesh");
            }
        }

        [Test]
        public void ExpandedCatalogVariesAcrossSeedsAndNeverRequiresAnOptionalGate()
        {
            var active = LoadCatalog();
            var legacy = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloorBeforeArt");
            Assert.That(legacy, Is.Not.Null);
            var originalIds = new HashSet<string>(legacy.Templates.Select(room => room.Identifier));
            var observed = new HashSet<string>();
            var signatures = new HashSet<string>();
            var thirdSeed = Type.GetType("FamilyPortrait.Floors.ChildhoodCampaign, Assembly-CSharp", true)
                .GetMethod("ThirdSeed", BindingFlags.Public | BindingFlags.Static);
            foreach (int root in Enumerable.Range(1, 512).Append(int.MinValue).Append(int.MaxValue))
            {
                int seed = (int)thirdSeed.Invoke(null, new object[] { root });
                var modifiers = FloorModifierRules.ForSeed(root);
                var layout = Generate(seed, modifiers);
                string fingerprint = Fingerprint(layout);
                Assert.That(Fingerprint(Generate(seed, modifiers)), Is.EqualTo(fingerprint), $"seed {root}");
                Assert.That(layout.UsedFallback, Is.False, $"seed {root}");
                signatures.Add(fingerprint);
                foreach (var room in layout.Rooms) observed.Add(room.Template.Identifier);

                var visited = new HashSet<int> { 0 };
                var queue = new Queue<FloorRoom>();
                queue.Enqueue(layout.Rooms[0]);
                while (queue.Count > 0)
                {
                    var room = queue.Dequeue();
                    for (int d = 0; d < 4; ++d)
                    {
                        if (!layout.TryGetNeighbor(room, FloorGrid.Direction(d), out var next))
                            continue;
                        if (next.Kind == RoomKind.Secret || next.Id == layout.Routes.GatedRoomId ||
                            next.Id == layout.Routes.ConditionalRoomId || next.Id == layout.Routes.PostBossRoomId ||
                            layout.Routes.SecretShortcut?.Includes(room.Id, next.Id) == true)
                            continue;
                        if (visited.Add(next.Id)) queue.Enqueue(next);
                    }
                }
                Assert.That(visited, Does.Contain(layout.Rooms.Single(room => room.Kind == RoomKind.Boss).Id),
                    $"seed {root} requires an optional gate");
            }
            Assert.That(signatures.Count, Is.GreaterThanOrEqualTo(480));
            // Probability-weighted generation need not visit every template in a finite sample,
            // but a pool extension invisible in actual play would fail this check.
            Assert.That(observed.Except(originalIds).Count(), Is.GreaterThanOrEqualTo(10));
            TestContext.WriteLine($"School seed authored coverage {observed.Count}/{active.Templates.Count}; {signatures.Count} distinct layouts.");
            FloorLayout Generate(int seed, FloorModifier modifiers) => FloorGenerator.Generate(active, seed,
                t => t.Identifier == "school1-assembly-hall", modifiers, true);
            static string Fingerprint(FloorLayout floor) => string.Join("/", floor.Rooms.Select(room =>
                $"{room.Id},{room.Cell.x},{room.Cell.y},{room.Kind},{room.Exits},{room.Template.Identifier},{room.ContentSeed}"));
        }

        [Test]
        public void ImportedSchoolGeometryStaysWithinRoomBudgetsAndHasCoolLighting()
        {
            var backgrounds = new HashSet<Color>();
            var materials = new HashSet<Material>();
            var meshes = new HashSet<Mesh>();
            int peakTriangles = 0, peakSlots = 0;
            foreach (RoomTemplate room in LoadCatalog().Templates)
            {
                Assert.That(room.Environment, Is.Not.Null, room.Identifier);
                int triangles = 0, draws = 0, meshesInRoom = 0;
                foreach (var filter in room.Environment.GetComponentsInChildren<MeshFilter>(true))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    Mesh mesh = filter.sharedMesh;
                    // Count School-specific visible geometry, not the common door or temporary encounter.
                    if (mesh == null || renderer == null ||
                        !AssetDatabase.GetAssetPath(mesh).StartsWith(SchoolRoot, StringComparison.Ordinal))
                        continue;
                    meshes.Add(mesh);
                    meshesInRoom++;
                    var slots = renderer.sharedMaterials;
                    Assert.That(slots.Length, Is.EqualTo(mesh.subMeshCount), room.Identifier + "/" + filter.name);
                    draws += slots.Length;
                    for (int i = 0; i < mesh.subMeshCount; ++i)
                    {
                        Assert.That(mesh.GetTopology(i), Is.EqualTo(MeshTopology.Triangles), room.Identifier);
                        triangles += (int)mesh.GetIndexCount(i) / 3;
                        Material mat = slots[i];
                        Assert.That(mat != null && mat.shader != null, Is.True, room.Identifier + "/" + filter.name);
                        Assert.That(mat.shader.name, Does.Not.Contain("InternalErrorShader"), room.Identifier);
                        materials.Add(mat);
                    }
                }
                Assert.That(meshesInRoom, Is.GreaterThanOrEqualTo(1), $"{room.Identifier} is not using authored art");
                Assert.That(triangles, Is.InRange(120, 45000), room.Identifier);
                Assert.That(draws, Is.LessThanOrEqualTo(36), room.Identifier);
                peakTriangles = Mathf.Max(peakTriangles, triangles);
                peakSlots = Mathf.Max(peakSlots, draws);
                backgrounds.Add(room.FillColor);
                Assert.That(Mathf.Max(room.FillColor.g, room.FillColor.b), Is.GreaterThan(room.FillColor.r), room.Identifier);

                var lights = room.Environment.GetComponentsInChildren<Light>(true)
                    .Where(light => light.enabled && !FromSharedShellOrTemporaryEncounter(light, room.Environment.transform))
                    .ToArray();
                Assert.That(lights.Length, Is.InRange(1, 3), room.Identifier);
                foreach (Light light in lights)
                {
                    Assert.That(light.shadows, Is.EqualTo(LightShadows.None), room.Identifier);
                    Assert.That(light.range, Is.InRange(1f, 9f), room.Identifier);
                    Assert.That(light.intensity, Is.InRange(.1f, 4f), room.Identifier);
                    Assert.That(Mathf.Max(light.color.g, light.color.b), Is.GreaterThan(light.color.r), room.Identifier);
                }
            }
            TestContext.WriteLine($"School prefab room art peak: {peakTriangles} triangles, {peakSlots} material slots (excludes encounter).");
            Assert.That(backgrounds.Count, Is.GreaterThanOrEqualTo(3), "The whole floor must not use a single room palette.");
            Assert.That(materials.Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(meshes.Count, Is.GreaterThanOrEqualTo(25), "Do not ship the same interior mesh under new template IDs.");
        }

        [TestCase("computer-lab", "labTile", "stageRunner")]
        [TestCase("canteen", "mealTile", "labTile")]
        [TestCase("medical", "floorTile", "mealTile")]
        [TestCase("reading-room", "stageWood", "gym")]
        [TestCase("gym", "courtPaint", "stageRunner")]
        [TestCase("assembly-hall", "stageRunner", "courtPaint")]
        public void RoomFamiliesHaveDistinctFinishesOnTheirBakedMesh(string id, string expected, string unrelated)
        {
            var prefab = LoadCatalog().Templates.Single(t => t.Identifier == "school1-" + id).Environment;
            var baked = prefab.transform.Find("School architecture and furniture").GetComponent<MeshRenderer>();
            var names = baked.sharedMaterials.Select(material => material.name).ToArray();
            Assert.That(names, Does.Contain(expected), id);
            Assert.That(names, Does.Not.Contain(unrelated), id);
            var mesh = baked.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.GetSubMesh(Array.IndexOf(names, expected)).bounds.size.y,
                Is.GreaterThan(.006f), id + " has a flat finish that can disappear in the game camera");
            var spill = prefab.GetComponentsInChildren<Light>(true)
                .Where(light => light.name == "Fluorescent spill").ToArray();
            Assert.That(spill, Has.Length.EqualTo(2), id);
            Assert.That(spill[0].color, Is.Not.EqualTo(spill[1].color), id);
        }

        [Test]
        public void SolidFurnitureKeepsDoorAndEntryPathsClearAndAvoidsMeshColliders()
        {
            int solids = 0;
            foreach (RoomTemplate room in LoadCatalog().Templates)
            {
                var approaches = room.EntryPoints;
                Assert.That(approaches.Length, Is.EqualTo(4), room.Identifier);
                var all = room.Environment.GetComponentsInChildren<Collider>(true);
                Assert.That(all.Length, Is.GreaterThan(0), room.Identifier + " has lost the usual floor/door collision shell");
                var solidFurniture = all.Where(c => c.enabled && !c.isTrigger &&
                    !FromSharedShellOrTemporaryEncounter(c, room.Environment.transform)).ToArray();
                solids += solidFurniture.Length;
                foreach (var collider in solidFurniture)
                    Assert.That(collider, Is.TypeOf<BoxCollider>(), room.Identifier + "/" + collider.name);
                for (int i = 0; i < 4; ++i)
                {
                    var direction = FloorGrid.Direction(i);
                    if ((room.SupportedExits & direction) == 0)
                        continue;
                    var entry = approaches[i];
                    var doorway = new Bounds(entry + Vector3.up * .86f,
                        i % 2 == 0 ? new Vector3(1.8f, 1.6f, 2.2f) : new Vector3(2.2f, 1.6f, 1.8f));
                    // Two metres' worth of central lane, not the full depth of every room.
                    var lane = new Bounds(entry * .78f + Vector3.up * .8f,
                        i % 2 == 0 ? new Vector3(1.4f, 1.50f, 2.45f) : new Vector3(3.35f, 1.50f, 1.4f));
                    foreach (BoxCollider box in solidFurniture)
                    {
                        Bounds bounds = InRoomSpace(box, room.Environment.transform);
                        Assert.That(bounds.Intersects(doorway), Is.False,
                            $"{room.Identifier}/{box.name} obstructs the {direction} doorway: {bounds}");
                        Assert.That(bounds.Intersects(lane), Is.False,
                            $"{room.Identifier}/{box.name} obstructs the {direction} initial path: {bounds}");
                    }
                }
            }
            Assert.That(solids, Is.GreaterThanOrEqualTo(10), "Furniture should not all be ghosted to pass the route check.");
        }

        [Test]
        public void FixedFalseDoorsAndInteriorPartitionsHaveBodiesButAreNotTransitions()
        {
            var fixedBodies = LoadCatalog().Templates.SelectMany(room =>
                room.Environment.GetComponentsInChildren<BoxCollider>(true))
                .Where(box => box.name.StartsWith("Fixed ", StringComparison.Ordinal)).ToArray();
            Assert.That(fixedBodies.Count(box => box.name == "Fixed false door panel"), Is.EqualTo(24));
            Assert.That(fixedBodies.Count(box => box.name == "Fixed toilet partition"), Is.EqualTo(4));
            Assert.That(fixedBodies.Count(box => box.name == "Fixed archive grille"), Is.EqualTo(2));
            Assert.That(fixedBodies.Count(box => box.name == "Fixed mirror back"), Is.EqualTo(1));
            var openingType = Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
            foreach (BoxCollider box in fixedBodies)
            {
                Assert.That(box.enabled && !box.isTrigger, Is.True, box.name);
                Assert.That(box.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")), box.name);
                Assert.That(box.GetComponent(openingType), Is.Null, box.name);
                Assert.That(box.size.y, Is.GreaterThan(1.7f), box.name);
            }
        }

        [Test]
        public void SchoolCutawayCollisionIsFullHeightAndRealDoorsKeepTheirSwingAndInfill()
        {
            const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
            var runtime = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            var openingType = Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
            var resource = LoadCatalog().Templates.Single(t => t.Identifier == "school1-classroom").Environment;
            var env = UnityEngine.Object.Instantiate(resource);
            try
            {
                var shell = env.transform.Find("School shell");
                Assert.That(shell, Is.Not.Null);
                var walls = shell.GetComponentsInChildren<BoxCollider>(true).Where(box =>
                    box.gameObject.layer == LayerMask.NameToLayer("EnvironmentSolid") &&
                    (box.name is "WallStraightCut" or "WallCornerCut" or "WallWithDoorCut" or "DoorRecessCut" or "Wall infill"))
                    .ToArray();
                // The apartment shell now ships with 2.8 m collision overrides.
                // Exercise legacy cutaways too, on this test instance only.
                var legacy = walls.First(box => box.name == "WallStraightCut");
                Assert.That(legacy.size.y, Is.GreaterThanOrEqualTo(2.8f));
                legacy.center += Vector3.up * ((.431f - legacy.size.y) * .5f);
                legacy.size = new Vector3(legacy.size.x, .431f, legacy.size.z);
                var low = walls.Where(box => box.size.y >= .35f && box.size.y <= .60f)
                    .Select(box => (box, size:box.size, center:box.center)).ToArray();
                Assert.That(low.Length, Is.GreaterThan(0));
                runtime.GetMethod("HardenSchoolShell", Static).Invoke(null, new object[] { env.transform });
                Assert.That(walls.All(box => box.size.y >= 2.8f), Is.True);
                foreach (var (box, size, center) in low)
                {
                    Assert.That(box.size.y, Is.EqualTo(3f), box.name);
                    Assert.That(box.size.x, Is.EqualTo(size.x), box.name);
                    Assert.That(box.size.z, Is.EqualTo(size.z), box.name);
                    Assert.That(box.center.x, Is.EqualTo(center.x), box.name);
                    Assert.That(box.center.z, Is.EqualTo(center.z), box.name);
                    Assert.That(box.center.y-box.size.y*.5f, Is.EqualTo(center.y-size.y*.5f).Within(.00001f), box.name);
                }
                var openings = shell.GetComponentsInChildren(openingType,true);
                Assert.That(openings.Length, Is.EqualTo(4));
                foreach (Component opening in openings)
                {
                    var setEnabled = openingType.GetMethod("SetDoorEnabled", Instance);
                    var door = (Component)openingType.GetProperty("Door", Instance).GetValue(opening);
                    var leaf = (BoxCollider)door.GetType().GetProperty("Leaf", Instance).GetValue(door);
                    var pose = door.GetType().GetMethod("SetPose", Instance);
                    setEnabled.Invoke(opening, new object[] { true });
                    pose.Invoke(door, new object[] { 0f });
                    Physics.SyncTransforms();
                    var ray = new Ray(opening.transform.TransformPoint(new Vector3(0,1.2f,-1f)),opening.transform.forward);
                    Assert.That(leaf.size.y, Is.GreaterThan(2.4f), opening.name);
                    Assert.That(leaf.Raycast(ray,out _,2f), Is.True, opening.name+" closed leaf");
                    pose.Invoke(door, new object[] { 102f });
                    Physics.SyncTransforms();
                    Assert.That(leaf.Raycast(ray,out _,2f), Is.False, opening.name+" swung leaf");
                    setEnabled.Invoke(opening, new object[] { false });
                    Physics.SyncTransforms();
                    var infill = (GameObject)new SerializedObject(opening).FindProperty("wall").objectReferenceValue;
                    Assert.That(infill.activeSelf, Is.True, opening.name);
                    Assert.That(infill.GetComponentsInChildren<BoxCollider>(true).Any(box=>box.Raycast(ray,out _,2f)),
                        Is.True, opening.name+" closed wall infill");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(env); }
        }

        [Test]
        public void EverySchoolTemplateCanReachEverySupportedOpenDoorAfterCollisionHardening()
        {
            const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var controller = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            var space = controller.GetNestedType("EncounterSpace",BindingFlags.NonPublic);
            var canWalk = space.GetMethod("HasUsableDoorRoutes",Instance);
            var harden = controller.GetMethod("HardenSchoolShell",BindingFlags.Static|BindingFlags.NonPublic);
            var roomType = typeof(FloorRoom).GetConstructors(Instance).Single();
            var spaceType = space.GetConstructors(Instance).Single();
            var openingType = Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
            var setDoor = openingType.GetMethod("SetDoorEnabled",Instance);
            foreach (var template in LoadCatalog().Templates)
            {
                var stage = new GameObject("School clearance QA");
                try
                {
                    var env = UnityEngine.Object.Instantiate(template.Environment,stage.transform);
                    harden.Invoke(null,new object[]{env.transform});
                    var openings=env.GetComponentsInChildren(openingType,true).Cast<Component>()
                        .Where(x=>Enum.TryParse<RoomExits>(x.name,out _)).ToArray();
                    Assert.That(openings.Length,Is.EqualTo(4),template.Identifier);
                    RoomKind kind=(template.RoomKinds&RoomKind.Combat)!=0?RoomKind.Combat:template.RoomKinds;
                    for(int mask=1;mask<=15;++mask)
                    {
                        var exits=(RoomExits)mask;
                        if((exits&template.SupportedExits)!=exits)continue;
                        foreach(var opening in openings)
                        {
                            var side=(RoomExits)Enum.Parse(typeof(RoomExits),opening.name);
                            bool open=(exits&side)!=0;
                            setDoor.Invoke(opening,new object[]{open});
                            var door=(Component)openingType.GetProperty("Door",Instance).GetValue(opening);
                            door.GetType().GetMethod("SetPose",Instance).Invoke(door,new object[]{open?102f:0f});
                        }
                        var room=roomType.Invoke(new object[]{0,Vector2Int.zero,kind,exits,3,template,754});
                        var probe=spaceType.Invoke(new object[]{stage.transform,room,template.RoomSize,null,false});
                        Assert.That(canWalk.Invoke(probe,null),Is.True,template.Identifier+" / "+exits);
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(stage); }
            }
        }

        [Test]
        public void RealSchoolWallInfillsPreserveLocalEnvelopesWithoutReskinningDoors()
        {
            var controller=Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp",true);
            var dress=controller.GetMethod("DressSchoolWallInfills",BindingFlags.Static|BindingFlags.NonPublic);
            var resource=LoadCatalog().Templates.Single(t=>t.Identifier=="school1-classroom").Environment;
            var env=UnityEngine.Object.Instantiate(resource);
            try
            {
                var shell=env.transform.Find("School shell");
                var all=shell.GetComponentsInChildren<MeshFilter>(true);
                var old=all.ToDictionary(filter=>filter,filter=>filter.sharedMesh);
                var oldTransforms=shell.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>
                    (position:t.localPosition,rotation:t.localRotation,scale:t.localScale,active:t.gameObject.activeSelf));
                var oldColliders=shell.GetComponentsInChildren<BoxCollider>(true).ToDictionary(box=>box,box=>
                    (center:box.center,size:box.size,enabled:box.enabled,isTrigger:box.isTrigger));
                dress.Invoke(null,new object[]{env.transform});
                var changed=all.Where(f=>f.sharedMesh!=old[f]).ToArray();
                Assert.That(changed.Length,Is.EqualTo(6),"Four wall plinths and two full wall infills.");
                Assert.That(changed.All(x=>x.name is "WallPlinth Mesh" or "WallStraight Mesh"),Is.True,
                    "The actual door skins are shared across floors and are selected later by graph edge.");
                foreach(var filter in changed)
                {
                    var original=old[filter].bounds;var replacement=filter.sharedMesh.bounds;
                    Assert.That(Vector3.Distance(original.center,replacement.center),Is.LessThan(.005f),filter.name);
                    Assert.That(Vector3.Distance(original.size,replacement.size),Is.LessThan(.005f),filter.name);
                    Assert.That(AssetDatabase.GetAssetPath(filter.sharedMesh),Does.StartWith(SchoolRoot+"Resources/SchoolI/Doors/"));
                    var renderer=filter.GetComponent<MeshRenderer>();
                    Assert.That(renderer.sharedMaterials.Length,Is.EqualTo(filter.sharedMesh.subMeshCount));
                    Assert.That(renderer.sharedMaterials.All(m=>m!=null&&AssetDatabase.GetAssetPath(m).StartsWith(SchoolRoot+"Materials/",StringComparison.Ordinal)),Is.True);
                }
                foreach(var pair in oldTransforms)
                {
                    Assert.That(pair.Key.localPosition,Is.EqualTo(pair.Value.position));
                    Assert.That(pair.Key.localRotation,Is.EqualTo(pair.Value.rotation));
                    Assert.That(pair.Key.localScale,Is.EqualTo(pair.Value.scale));
                    Assert.That(pair.Key.gameObject.activeSelf,Is.EqualTo(pair.Value.active));
                }
                foreach(var pair in oldColliders)
                {
                    Assert.That(pair.Key.center,Is.EqualTo(pair.Value.center));
                    Assert.That(pair.Key.size,Is.EqualTo(pair.Value.size));
                    Assert.That(pair.Key.enabled,Is.EqualTo(pair.Value.enabled));
                    Assert.That(pair.Key.isTrigger,Is.EqualTo(pair.Value.isTrigger));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(env); }
        }

        private static bool FromSharedShellOrTemporaryEncounter(Component component, Transform root)
        {
            // Door blockers and wall fillers occupy the threshold by design; room-specific furniture must not.
            for (var node = component.transform; node != null && node != root; node = node.parent)
            {
                string source = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(node.gameObject);
                if (source == SchoolRoot + "Art/School shell.prefab" || node.name == "School shell" ||
                    node.GetComponents<MonoBehaviour>().Any(m => m != null && m.GetType().Name == "BigMouthEncounter"))
                    return true;
            }
            return false;
        }

        private static Bounds InRoomSpace(BoxCollider box, Transform root)
        {
            var bounds = new Bounds(root.InverseTransformPoint(box.transform.TransformPoint(box.center)), Vector3.zero);
            Vector3 half = box.size * .5f;
            for (int corner = 0; corner < 8; ++corner)
            {
                var point = box.center + Vector3.Scale(half, new Vector3(
                    (corner & 1) != 0 ? 1f : -1f, (corner & 2) != 0 ? 1f : -1f, (corner & 4) != 0 ? 1f : -1f));
                bounds.Encapsulate(root.InverseTransformPoint(box.transform.TransformPoint(point)));
            }
            return bounds;
        }

        private static FloorConfiguration LoadCatalog()
        {
            var config = Resources.Load<FloorConfiguration>(CatalogPath);
            Assert.That(config, Is.Not.Null, CatalogPath);
            return config;
        }
    }
}

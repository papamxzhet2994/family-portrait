using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIFurnitureArtTests
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/";
        private const string Kit = Root + "InteriorKitRooms/";
        [TestCase("Wonky armoire", 2, 1, "Furniture")]
        [TestCase("Collapsed sideboard", 3, 1, "Furniture")]
        [TestCase("Narrow sprung cot", 1, 1, "Furniture")]
        [TestCase("Tall pendulum cabinet", 2, 2, "Furniture")]
        [TestCase("Inverted table", 1, 1, "Furniture")]
        [TestCase("Inverted armchair", 1, 1, "Furniture")]
        [TestCase("Accordion radiator", 4, 1, "BathMedia")]
        [TestCase("Crooked basin", 1, 1, "BathMedia")]
        [TestCase("Glass medicine shelf", 3, 2, "BathMedia")]
        [TestCase("Scuffed marble shelf", 3, 1, "BathMedia")]
        [TestCase("Rounded CRT with mute dial", 2, 2, "BathMedia")]
        [TestCase("Long tuning receiver", 2, 1, "BathMedia")]
        [TestCase("Splintered triple frame", 7, 4, "Story")]
        [TestCase("Swollen photograph frame", 4, 3, "Story")]
        [TestCase("Pinboard of erasures", 4, 8, "Story")]
        [TestCase("Heavy rug with turned edge", 4, 1, "Story")]
        [TestCase("Door frame that stretches", 4, 1, "Story")]
        [TestCase("Chair without back", 3, 1, "Story")]
        [TestCase("Clock with no numbers", 3, 1, "Fragments")]
        [TestCase("Wall mirror splinter", 3, 1, "Fragments")]
        [TestCase("Soft toy loop", 3, 1, "Fragments")]
        [TestCase("Small toy chest lid", 2, 1, "Fragments")]
        [TestCase("Hollow nightstand", 2, 1, "Fragments")]
        [TestCase("Buckled curtain", 1, 1, "Fragments")]
        [TestCase("Drain plate", 1, 1, "Furniture")]
        [TestCase("Hall sequence meter", 2, 1, "Furniture")]
        [TestCase("Looped water pipe", 1, 1, "Furniture")]
        [TestCase("Misshapen headboard", 1, 1, "Furniture")]
        [TestCase("Railway ramp segments", 2, 1, "Furniture")]
        [TestCase("Stack of school notebooks", 2, 1, "Furniture")]
        [TestCase("Toy wind-up snail", 1, 1, "Furniture")]
        public void RefinedPropRetainsAuthoredEnvelopeAndAppearsInExistingRooms(string name, int count,
            int rendererCount, string materialName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + name + ".prefab");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Kit + "Detailed/" + name + ".asset");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Kit + "Detailed/" + materialName + ".mat");
            Assert.That(prefab, Is.Not.Null, name);
            Assert.That(mesh, Is.Not.Null, name);
            Assert.That(mat, Is.Not.Null);
            var form = prefab.transform.Find("Authored mesh arrangement");
            Assert.That(form, Is.Not.Null, name);
            var refined = form.GetComponent<MeshRenderer>();
            Assert.That(refined, Is.Not.Null, name);
            Assert.That(refined.enabled, Is.True, name);
            Assert.That(form.GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(mesh));
            Assert.That(refined.sharedMaterial, Is.EqualTo(mat));
            Assert.That(mat.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(mat.GetTexture("_MetallicGlossMap"), Is.Not.Null);
            Assert.That(form.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.enabled), Is.EqualTo(rendererCount));
            Assert.That(form.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(mesh.subMeshCount, Is.EqualTo(1));
            Assert.That(mesh.GetIndexCount(0), Is.InRange(3000u, 60000u));

            // Historical parts keep their IDs and transform matrices, invisible,
            // because nested room prefab overrides reference them. Compare their
            // actual vertex envelope to the union of rendered detailed meshes.
            // Auxiliary moving parts and glass have a second enabled renderer.
            var expectedMin = Vector3.one * float.PositiveInfinity;
            var expectedMax = Vector3.one * float.NegativeInfinity;
            var actualMin = Vector3.one * float.PositiveInfinity;
            var actualMax = Vector3.one * float.NegativeInfinity;
            foreach (var filter in form.GetComponentsInChildren<MeshFilter>(true))
            {
                var t = form.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                bool enabled = filter.GetComponent<MeshRenderer>().enabled;
                bool detailed = AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith(Kit + "Detailed/");
                if (detailed) Assert.That(enabled, Is.True);
                foreach (var v in filter.sharedMesh.vertices)
                {
                    var p = t.MultiplyPoint3x4(v);
                    if (enabled)
                    {
                        actualMin = Vector3.Min(actualMin, p);
                        actualMax = Vector3.Max(actualMax, p);
                    }
                    // Historical meshes still establish the authored envelope.
                    if (!detailed)
                    {
                        expectedMin = Vector3.Min(expectedMin, p);
                        expectedMax = Vector3.Max(expectedMax, p);
                    }
                }
                if (AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith(Kit + "Detailed/StoryPaper/"))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    int profile = filter.name == "Print missing its centre" ? 1 :
                        filter.name == "Folded drawing" && renderer.sharedMaterial.name == "Rust under paint" ? 0 : 2;
                    var historical = AssetDatabase.LoadAssetAtPath<Mesh>(Kit + "Inexact profile " + profile + ".asset");
                    foreach (var v in historical.vertices)
                    {
                        var p = t.MultiplyPoint3x4(v);
                        expectedMin = Vector3.Min(expectedMin,p);
                        expectedMax = Vector3.Max(expectedMax,p);
                    }
                }
            }
            Assert.That(Vector3.Distance(actualMin, expectedMin), Is.LessThan(.00002f), name);
            Assert.That(Vector3.Distance(actualMax, expectedMax), Is.LessThan(.00002f), name);

            // Actual room templates still instantiate this mesh without any
            // separate editor construction step or room-catalog edit.
            var placements = CheckRoomPlacements(name, count,
                room => room.GetComponentsInChildren<MeshFilter>(true)
                    .Where(f => f.sharedMesh == mesh).ToArray());
            Assert.That(placements.All(f => f.GetComponent<MeshRenderer>().enabled), Is.True, name);
        }

        [TestCase("Crooked basin", 1)]
        [TestCase("Glass medicine shelf", 3)]
        [TestCase("Wonky armoire", 2)]
        [TestCase("Narrow sprung cot", 1)]
        [TestCase("Hollow nightstand", 2)]
        [TestCase("Inverted table", 1)]
        [TestCase("Inverted armchair", 1)]
        [TestCase("Chair without back", 3)]
        [TestCase("Collapsed sideboard", 3)]
        [TestCase("Tall pendulum cabinet", 2)]
        [TestCase("Rounded CRT with mute dial", 2)]
        [TestCase("Small toy chest lid", 2)]
        [TestCase("Scuffed marble shelf", 3)]
        public void LargeFurnitureHasAConservativeRootLocalCollisionFootprint(string name, int count)
        {
            var placements = CheckRoomPlacements(name, count,
                room => room.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == name && t.Find("Authored mesh arrangement") != null).ToArray());
            foreach(var prop in placements)
            {
                var boxes=prop.GetComponents<BoxCollider>();
                if(prop.localPosition.y>.12f)
                {
                    Assert.That(boxes,Is.Empty,"Elevated TV relies on the cabinet, not a floating blocker.");
                    continue;
                }
                Assert.That(boxes.Length,Is.EqualTo(1),name);
                var box=boxes[0];
                Assert.That(box.enabled && !box.isTrigger,Is.True,name);
                Assert.That(prop.gameObject.layer,Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")),name);
                var form=prop.Find("Authored mesh arrangement");
                var model=form.GetComponent<MeshFilter>().sharedMesh.bounds;
                var toProp=prop.worldToLocalMatrix*form.localToWorldMatrix;
                var visual=new Bounds(toProp.MultiplyPoint3x4(model.center),Vector3.zero);
                for(int i=0;i<8;i++)
                {
                    var corner=model.center+Vector3.Scale(model.extents,new Vector3(
                        (i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    visual.Encapsulate(toProp.MultiplyPoint3x4(corner));
                }
                // Furniture may have protruding trim, but the body should not be walk-through.
                Assert.That(box.size.x/visual.size.x,Is.InRange(.75f,1.05f),name+" X footprint");
                Assert.That(box.size.z/visual.size.z,Is.InRange(.75f,1.05f),name+" Z footprint");
                Assert.That(Mathf.Abs(box.center.x-visual.center.x),Is.LessThan(.10f),name);
                Assert.That(Mathf.Abs(box.center.z-visual.center.z),Is.LessThan(.10f),name);
                Assert.That(box.center.y-box.size.y*.5f,Is.LessThan(.18f),name);
            }
        }

        // The corner-cut layouts are separately authored prefabs, not extra
        // placements in the original rooms. Keep the original inventory contract
        // and independently pin both variants, then test every actual placement.
        private static T[] CheckRoomPlacements<T>(string name, int originalCount,
            System.Func<GameObject, T[]> select) where T : Component
        {
            var rooms = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "Rooms" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .ToDictionary(path => System.IO.Path.GetFileNameWithoutExtension(path),
                    path => select(AssetDatabase.LoadAssetAtPath<GameObject>(path)));
            const string hall = "ch2-stretched-hall";
            const string toyroom = "ch2-unwound-toyroom";
            int hallCount = name == "Door frame that stretches" ? 3 :
                new[] { "Accordion radiator", "Heavy rug with turned edge", "Soft toy loop", "Hall sequence meter" }
                    .Contains(name) ? 1 : 0;
            int toyroomCount =
                new[] { "Chair without back", "Rounded CRT with mute dial", "Small toy chest lid",
                    "Long tuning receiver", "Soft toy loop", "Railway ramp segments", "Toy wind-up snail" }
                    .Contains(name) ? 1 : 0;
            foreach (var variant in new[] { (hall, hallCount), (toyroom, toyroomCount) })
            {
                Assert.That(rooms.ContainsKey(variant.Item1), Is.True, variant.Item1);
                Assert.That(rooms.ContainsKey(variant.Item1 + "-shape"), Is.True, variant.Item1);
                Assert.That(rooms[variant.Item1].Length, Is.EqualTo(variant.Item2), name + " / " + variant.Item1);
                Assert.That(rooms[variant.Item1 + "-shape"].Length, Is.EqualTo(variant.Item2),
                    name + " / " + variant.Item1 + "-shape");
            }
            Assert.That(rooms.Where(room => room.Key != hall + "-shape" && room.Key != toyroom + "-shape")
                .Sum(room => room.Value.Length), Is.EqualTo(originalCount), name + " / original rooms");
            return rooms.SelectMany(room => room.Value).ToArray();
        }

        [TestCase("double-bedroom", "Amber memory parquet", "Faded blue nursery paper")]
        [TestCase("television-tide", "Nicotine radio linoleum", "Petrol radio paper")]
        [TestCase("missing-water", "Deep petrol mosaic", "Ivory bath enamel tile")]
        [TestCase("overgrown-frames", "Walnut gallery parquet", "Tobacco gallery plaster")]
        [TestCase("unwound-toyroom", "Amber memory parquet", "Dusty rose toy paper")]
        [TestCase("turning-table", "Warm living parquet", "Olive living paper")]
        [TestCase("drawing-wall", "Drawing desk linoleum", "Olive living paper")]
        public void MemoryRoomUsesItsOwnContrastingPbrShellFinish(string id, string floorName, string wallName)
        {
            var floorCatalog=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(floorCatalog,Is.Not.Null);
            var room=floorCatalog.Templates.Single(t=>t.Identifier=="ch2-"+id).Environment;
            var shell=room.transform.Find("Cold apartment shell");
            Assert.That(shell,Is.Not.Null);
            var materials=shell.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
            var floor=AssetDatabase.LoadAssetAtPath<Material>(Root+"RoomSurfaces/"+floorName+".mat");
            var wall=AssetDatabase.LoadAssetAtPath<Material>(Root+"RoomSurfaces/"+wallName+".mat");
            Assert.That(floor,Is.Not.Null);Assert.That(wall,Is.Not.Null);
            // Every original nested tile and full-height wall surface in this shell
            // is assigned the room-local palette, even when its door infill is inactive.
            Assert.That(materials.Count(m=>m==floor),Is.EqualTo(48));
            Assert.That(materials.Count(m=>m==wall),Is.EqualTo(18));
            foreach(var finish in new[]{floor,wall})
            {
                Assert.That(finish.GetTexture("_BaseMap"),Is.Not.Null);
                Assert.That(finish.GetTexture("_BumpMap"),Is.Not.Null);
                Assert.That(finish.GetTexture("_MetallicGlossMap"),Is.Not.Null);
            }
        }

        [Test]
        public void BedroomMemoriesBelongToCotAndDrawingBoardsShareAQuietWall()
        {
            var bedroom=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Rooms/ch2-double-bedroom.prefab");
            Transform Find(GameObject room,string name)=>room.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
            var cot=Find(bedroom,"Narrow sprung cot");var toy=Find(bedroom,"Soft toy loop");var rug=Find(bedroom,"Heavy rug with turned edge");
            Assert.That(Mathf.Abs(cot.position.x-toy.position.x),Is.LessThan(.05f));
            Assert.That(toy.position.y,Is.InRange(.95f,1.10f));
            Assert.That(cot.position.z-toy.position.z,Is.InRange(.50f,1f));
            Assert.That(Mathf.Abs(cot.position.x-rug.position.x),Is.LessThan(.6f));
            Assert.That(rug.GetComponentsInChildren<Collider>(true),Is.Empty);
            Assert.That(toy.GetComponentsInChildren<Collider>(true),Is.Empty);
            var drawings=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Rooms/ch2-drawing-wall.prefab");
            var boards=drawings.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Pinboard of erasures").ToArray();
            Assert.That(boards.Length,Is.EqualTo(2));
            Assert.That(boards.All(t=>t.position.x<-2.5f&&t.position.z>4.5f),Is.True);
        }

        [TestCase("ch2-crooked-clockwall", "Pendulum", "Tall pendulum cabinet", 6f)]
        [TestCase("ch2-television-tide", "Mute dial", "Rounded CRT with mute dial", 8f)]
        public void ExistingRoomCueStillMovesItsNewVisibleDetail(string roomName, string targetName,
            string propName, float swing)
        {
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Rooms/" + roomName + ".prefab");
            // Instantiate only in the temporary Edit Mode scene; never mutate the prefab asset.
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(room);
            try
            {
                // This named test assembly cannot reference the predefined Assembly-CSharp directly.
                var cueType = System.Type.GetType("FamilyPortrait.Environment.ChildhoodIIRoomMotion, Assembly-CSharp", true);
                var cue = instance.GetComponentsInChildren(cueType, true).Single();
                var target = new SerializedObject(cue).FindProperty("movingDetail").objectReferenceValue as Transform;
                Assert.That(target, Is.Not.Null);
                Assert.That(target.name, Is.EqualTo(targetName));
                var detail = target.Find("Refined " + targetName);
                Assert.That(detail, Is.Not.Null);
                Assert.That(target.GetComponent<MeshRenderer>().enabled, Is.False);
                var draw = detail.GetComponent<MeshRenderer>();
                Assert.That(draw.enabled, Is.True);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Kit + "Detailed/" + propName + " - moving " + targetName + ".asset");
                Assert.That(detail.GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(mesh));
                var rest = target.localRotation;
                target.localRotation = rest * Quaternion.Euler(0, 0, -swing);
                var first = detail.TransformPoint(mesh.bounds.center);
                target.localRotation = rest * Quaternion.Euler(0, 0, swing);
                Assert.That(Vector3.Distance(first, detail.TransformPoint(mesh.bounds.center)), Is.GreaterThan(.0001f));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void CabinetPanesAreClearAndSeparateFromTheOpaqueBottlesAndFrame()
        {
            var cabinet = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "Glass medicine shelf.prefab");
            var pane = cabinet.transform.Find("Authored mesh arrangement/Clear cabinet panes");
            Assert.That(pane, Is.Not.Null);
            var draw = pane.GetComponent<MeshRenderer>();
            Assert.That(draw.enabled, Is.True);
            Assert.That(draw.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(draw.sharedMaterial.renderQueue, Is.EqualTo(3000));
            Assert.That(draw.sharedMaterial.GetFloat("_ZWrite"), Is.EqualTo(0f));
            Assert.That(draw.sharedMaterial.GetColor("_BaseColor").a, Is.LessThanOrEqualTo(.1f));
        }

        [Test]
        public void BothOriginalFamilyPhotographsRemainVisibleWithRoomOverrides()
        {
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Rooms/ch2-overgrown-frames.prefab");
            var pictures = room.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.name == "Print missing its centre").ToArray();
            Assert.That(pictures.Length, Is.EqualTo(2));
            Assert.That(pictures.All(r => r.enabled), Is.True);
            Assert.That(pictures.Select(r => r.sharedMaterial.name),
                Is.EquivalentTo(new[] { "Family Photograph A", "Family Photograph B" }));
            foreach (var r in pictures)
            {
                Assert.That(r.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(AssetDatabase.GetAssetPath(mesh), Does.StartWith(Kit + "Detailed/StoryPaper/StoryPaper_Photo.asset"));
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                var uv = mesh.uv; var triangles = mesh.GetIndices(0);
                Assert.That(uv.All(p => p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1), Is.True);
                float area = 0;
                for (int i=0;i<triangles.Length;i+=3)
                {
                    var a=uv[triangles[i+1]]-uv[triangles[i]];
                    var b=uv[triangles[i+2]]-uv[triangles[i]];
                    area+=Mathf.Abs(a.x*b.y-a.y*b.x)*.5f;
                }
                Assert.That(area, Is.EqualTo(1f).Within(.0001f));
            }
        }

        [Test]
        public void ExistingDrawingPaperAndCorkboardMaterialOverridesRemainVisible()
        {
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Rooms/ch2-drawing-wall.prefab");
            var paper = room.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.name == "Folded drawing").ToArray();
            Assert.That(paper.Length, Is.EqualTo(14));
            Assert.That(paper.All(r => r.enabled), Is.True);
            Assert.That(paper.Count(r => r.sharedMaterial.name == "School paper and chalk"), Is.EqualTo(8));
            Assert.That(paper.All(r => AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh)
                .StartsWith(Kit + "Detailed/StoryPaper/StoryPaper_Note")), Is.True);
        }

        [Test]
        public void RugHasBroadContactWithFloorAndOnlyLocalRaisedEdges()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Kit + "Detailed/Heavy rug with turned edge.asset");
            var normal = mesh.normals;
            var bottom = mesh.vertices.Where((v, i) => Mathf.Abs(v.x) < .55f && Mathf.Abs(v.z) < .30f
                && normal[i].y < -.5f).ToArray();
            Assert.That(bottom.Length, Is.GreaterThan(500));
            Assert.That(bottom.Min(v => v.y), Is.LessThan(.001f));
            Assert.That(bottom.Max(v => v.y), Is.LessThan(.006f));
        }
    }
}

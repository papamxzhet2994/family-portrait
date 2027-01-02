#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIFadedProjectorTests
    {
        private const string Id="ch2-faded-projection", Visual="Upright faded projector visual", Beam="Faded projector optical air";
        private const BindingFlags Members=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        private static Type Runtime(string s)=>Type.GetType(s+", Assembly-CSharp",true);
        private static Type Art=>Runtime("FamilyPortrait.Environment.ChildhoodIIFadedProjectorArt");
        private static bool Install(Transform env,string id)=> (bool)Art.GetMethod("Install",Members).Invoke(null,new object[]{env,id});
        private static RoomTemplate Template=>Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor").Templates.Single(t=>t.Identifier==Id);
        private static Transform Named(GameObject root,string name)=>root.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);

        [Test]
        public void ActualNativeCartIsUprightAndLensAlignsWithExistingWallPatch()
        {
            var room=Object.Instantiate(Template.Environment);
            try
            {
                var cart=Named(room,"SlideProjectorCart");var screen=Named(room,"Blank projection patch");
                var previous=cart.GetComponent<MeshRenderer>();var box=cart.GetComponent<BoxCollider>();
                var pos=cart.localPosition;var rot=cart.localRotation;var scale=cart.localScale;
                var screenMesh=screen.GetComponent<MeshFilter>().sharedMesh;var screenMat=screen.GetComponent<MeshRenderer>().sharedMaterial;
                var sPos=screen.localPosition;var sRot=screen.localRotation;var sScale=screen.localScale;
                var boxes=room.GetComponentsInChildren<BoxCollider>(true).ToDictionary(b=>b,b=>(b.center,b.size,b.enabled,b.isTrigger,b.transform.localPosition,b.transform.localRotation,b.transform.localScale,b.sharedMaterial));
                var lights=room.GetComponentsInChildren<Light>(true).ToDictionary(l=>l,l=>(l.enabled,l.color,l.intensity,l.range,l.type,l.shadows,l.transform.localPosition,l.transform.localRotation));
                Assert.That(box.size,Is.EqualTo(new Vector3(.69f,.533f,1.0053467f)));Assert.That(Vector3.Distance(box.center,new Vector3(0f,-.0115f,.50332665f)),Is.LessThan(.000001f),"Original authored YAML differs by 1e-9 m only.");
                Vector3 oldTail=cart.TransformPoint(new Vector3(0f,.20f,.75f));Physics.SyncTransforms();
                Assert.That(Vector3.Distance(box.ClosestPoint(oldTail),oldTail),Is.LessThan(.001f));
                Assert.That(Install(room.transform,"photo-event"),Is.False,"Unrelated room identity must not invoke this correction.");
                Assert.That(cart.Find(Visual),Is.Null);
                Assert.That(Install(room.transform,Id),Is.True);
                var visual=cart.Find(Visual);var optical=visual.Find("OpticalHead");var basePart=visual.Find("Cart");var lip=visual.Find("Optical lens lip");
                Assert.That(visual,Is.Not.Null);Assert.That(previous.enabled,Is.False);
                Assert.That(cart.localPosition,Is.EqualTo(pos));Assert.That(cart.localRotation,Is.EqualTo(rot));Assert.That(cart.localScale,Is.EqualTo(scale));
                Assert.That(screen.localPosition,Is.EqualTo(sPos));Assert.That(screen.localRotation,Is.EqualTo(sRot));Assert.That(screen.localScale,Is.EqualTo(sScale));
                Assert.That(screen.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(screenMesh));Assert.That(screen.GetComponent<MeshRenderer>().sharedMaterial,Is.SameAs(screenMat));
                Assert.That(visual.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(visual.GetComponentsInChildren<Light>(true),Is.Empty);
                CollectionAssert.AreEquivalent(boxes.Keys,room.GetComponentsInChildren<BoxCollider>(true));
                foreach(var pair in boxes) if(pair.Key!=box)
                {
                    var b=pair.Key;Assert.That((b.center,b.size,b.enabled,b.isTrigger,b.transform.localPosition,b.transform.localRotation,b.transform.localScale,b.sharedMaterial),Is.EqualTo(pair.Value));
                }
                Assert.That(box.enabled,Is.EqualTo(boxes[box].Item3));Assert.That(box.isTrigger,Is.EqualTo(boxes[box].Item4));Assert.That(box.sharedMaterial,Is.SameAs(boxes[box].Item8));
                Assert.That(box.size,Is.EqualTo(new Vector3(.69f,1.0053467f,.533f)));Assert.That(box.center,Is.EqualTo(new Vector3(0f,.50332665f,.0115f)));
                Assert.That(box.size.x*box.size.z,Is.LessThan(boxes[box].Item2.x*boxes[box].Item2.z*.55f));
                CollectionAssert.AreEquivalent(lights.Keys,room.GetComponentsInChildren<Light>(true));
                foreach(var pair in lights){var l=pair.Key;Assert.That((l.enabled,l.color,l.intensity,l.range,l.type,l.shadows,l.transform.localPosition,l.transform.localRotation),Is.EqualTo(pair.Value));}
                var baseMesh=basePart.GetComponent<MeshFilter>().sharedMesh;var head=optical.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(baseMesh,Is.SameAs(Resources.Load<Mesh>("ChildhoodIIFadedProjector/CartNative")));
                Assert.That(head,Is.SameAs(Resources.Load<Mesh>("ChildhoodIIFadedProjector/OpticalHeadNative")));
                Assert.That(baseMesh.GetIndexCount(0),Is.EqualTo(6128*3));Assert.That(head.GetIndexCount(0),Is.EqualTo(11408*3));
                var bnd=baseMesh.bounds;bnd.Encapsulate(head.bounds);
                Assert.That(bnd.min.y,Is.InRange(0f,.002f));Assert.That(bnd.max.y,Is.InRange(1.004f,1.008f));
                var colliderBounds=new Bounds(box.center,box.size);colliderBounds.Expand(.0002f);Assert.That(colliderBounds.Contains(bnd.min)&&colliderBounds.Contains(bnd.max),Is.True,"Upright wheels and housing within corrected physical envelope.");
                Assert.That(head.bounds.min.y-baseMesh.bounds.max.y,Is.InRange(-.006f,.002f),"Rubber feet rest on original shelf.");
                var target=screen.TransformPoint(new Vector3(0f,0f,-.5f));
                Assert.That(Vector3.Angle(lip.forward,target-lip.position),Is.LessThan(.5f));
                var node=room.transform.Find(Beam);Assert.That(node,Is.Not.Null);
                Assert.That(node.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(node.GetComponentsInChildren<Light>(true),Is.Empty);
                var beam=node.GetComponent<MeshFilter>().sharedMesh;var renderer=node.GetComponent<MeshRenderer>();
                Assert.That(beam.vertexCount,Is.EqualTo(16));Assert.That(renderer.enabled,Is.True);
                Assert.That(renderer.sharedMaterial,Is.SameAs(Resources.Load<Material>("MemoryExit/MemoryExitBeam")));
                Assert.That(renderer.shadowCastingMode,Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
                var near=Vector3.zero;var far=Vector3.zero;var v=beam.vertices;
                for(int k=0;k<4;k++){near+=node.TransformPoint(v[k])*.25f;far+=node.TransformPoint(v[k+4])*.25f;}
                Assert.That(Vector3.Distance(near,lip.position),Is.LessThan(.012f));Assert.That(Vector3.Distance(far,target),Is.LessThan(.001f));
                var rack=Named(room,"Drying negatives");
                Assert.That(rack.localPosition,Is.EqualTo(new Vector3(6.15f,0f,2.25f)));
                var rackRenderers=rack.GetComponentsInChildren<MeshRenderer>(true);
                Assert.That(rackRenderers.Length,Is.EqualTo(3));
                var rackBounds=rackRenderers[0].bounds;
                foreach(var r in rackRenderers)rackBounds.Encapsulate(r.bounds);
                var lightBounds=new Bounds(node.TransformPoint(v[0]),Vector3.zero);
                for(int k=1;k<8;k++)lightBounds.Encapsulate(node.TransformPoint(v[k]));
                Assert.That(rackBounds.Intersects(lightBounds),Is.False,"The complete drying rack, including the photographs and cord, is physically outside the light frustum.");
                Assert.That(rackBounds.max.x,Is.LessThan(7.5f),"Keep rack within the room wall.");
                Assert.That(rackBounds.min.z,Is.GreaterThan(1.75f),"Keep the east doorway approach clear.");
                var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);Assert.That(block.GetFloat("_Intensity"),Is.EqualTo(.73f));
                for(int k=0;k<4;k++)
                {
                    Vector3 corner=screen.InverseTransformPoint(node.TransformPoint(v[k+4]));
                    Assert.That(Mathf.Abs(corner.x),Is.EqualTo(.5f).Within(.001f));Assert.That(Mathf.Abs(corner.y),Is.EqualTo(.5f).Within(.001f));Assert.That(corner.z,Is.EqualTo(-.5f).Within(.001f));
                }
                Physics.SyncTransforms();
                Assert.That(Vector3.Distance(box.ClosestPoint(oldTail),oldTail),Is.GreaterThan(.40f),"No invisible long sideways obstacle remains.");
                foreach(var from in new[]{Vector3.right,Vector3.forward})
                {
                    Vector3 direction=cart.TransformDirection(from);Vector3 start=cart.TransformPoint(new Vector3(0f,.35f,0f))+direction*1.1f;
                    Assert.That(box.Raycast(new Ray(start,-direction),out _,2.3f),Is.True,"Actual solid side/front of upright cart.");
                }
                // A temporary test-only mesh collider proves the authored optic is
                // at the measured lip. It is not part of gameplay or saved assets.
                var probe=optical.gameObject.AddComponent<MeshCollider>();probe.sharedMesh=head;Physics.SyncTransforms();
                Assert.That(probe.Raycast(new Ray(lip.position+lip.forward*.09f,-lip.forward),out RaycastHit hit,.14f),Is.True);
                Assert.That(Vector3.Distance(hit.point,lip.position),Is.LessThan(.022f),"Ray strikes real recessed glass/rim, not model center.");Object.DestroyImmediate(probe);
                Assert.That(Install(room.transform,Id),Is.True);Assert.That(cart.GetComponentsInChildren<Transform>(true).Count(t=>t.name==Visual),Is.EqualTo(1));
                Assert.That(room.GetComponentsInChildren<Transform>(true).Count(t=>t.name==Beam),Is.EqualTo(1));
            }
            finally {Object.DestroyImmediate(room);}
        }

        [Test]
        public void SpecialRoomCartStandsOnWheelsWithoutEventProjection()
        {
            var room = Object.Instantiate(Template.Environment);
            try
            {
                var fit = Art.GetMethod("InstallUnlit", Members);
                for (int i = 0; i < 2; i++)
                    Assert.That(fit.Invoke(null, new object[] {room.transform, Id}), Is.True);
                var cart = Named(room, "SlideProjectorCart");
                Assert.That(cart.GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(cart.Find(Visual + "/Cart").GetComponent<MeshRenderer>().bounds.min.y, Is.EqualTo(0).Within(.002f));
                Assert.That(cart.GetComponent<BoxCollider>().size.y, Is.EqualTo(1.0053467f).Within(.001f));
                Assert.That(room.transform.Find(Beam), Is.Null);
            }
            finally {Object.DestroyImmediate(room);}
        }

        [Test]
        public void EveryEventDoorMaskRetainsRealRouteAndRewardAccessAfterColliderCorrection()
        {
            var template=Template;
            var session=Runtime("FamilyPortrait.Floors.FloorSession");var space=session.GetNestedType("EncounterSpace",BindingFlags.NonPublic);
            var opening=Runtime("FamilyPortrait.Environment.RoomOpening");var dressing=Runtime("FamilyPortrait.Environment.RoomDressing");
            for(int mask=1;mask<=15;mask++)
            foreach(int seed in new[]{754,17,-47})
            {
                RoomExits exits=(RoomExits)mask;if((template.SupportedExits&exits)!=exits)continue;
                var room=(FloorRoom)typeof(FloorRoom).GetConstructors(Members).Single().Invoke(new object[]{0,Vector2Int.zero,template.RoomKinds,exits,3,template,seed});
                var root=Object.Instantiate(template.Environment);
                try
                {
                    var dressed=root.GetComponentInChildren(dressing,true);if(dressed)dressing.GetMethod("Apply",Members).Invoke(dressed,new object[]{seed,null});
                    foreach(Component socket in root.GetComponentsInChildren(opening,true))
                    {
                        if(!Enum.TryParse(socket.name,out RoomExits side))continue;bool open=(exits&side)!=0;
                        opening.GetMethod("SetDoorEnabled",Members).Invoke(socket,new object[]{open});
                        var door=(Component)opening.GetProperty("Door",Members).GetValue(socket);door.GetType().GetMethod("SetPose",Members).Invoke(door,new object[]{open?102f:0f});
                    }
                    object Make()=>space.GetConstructors(Members).Single().Invoke(new object[]{root.transform,room,template.RoomSize,template.EntryPoints.ToArray(),true});
                    object Call(object g,string name,params object[] args)=>space.GetMethod(name,Members).Invoke(g,args);
                    float RewardDistance(object g)
                    {
                        int side=Enumerable.Range(0,4).First(i=>(exits&FloorGrid.Direction(i))!=0);
                        var entry=(Vector3)Call(g,"PlayerEntry",side);var reachable=(bool[])Call(g,"ReachableFrom",entry);
                        return Enumerable.Range(0,reachable.Length).Where(i=>reachable[i]).Min(i=>Vector3.Distance(template.RewardPoint,(Vector3)Call(g,"Point",i)));
                    }
                    var before=Make();Assert.That(Call(before,"HasUsableDoorRoutes"),Is.EqualTo(true),$"baseline {mask}/{seed}");float old=RewardDistance(before);
                    Assert.That(Install(root.transform,Id),Is.True,$"candidate {mask}/{seed}");var after=Make();
                    Assert.That(Call(after,"HasUsableDoorRoutes"),Is.EqualTo(true),$"route {mask}/{seed}");
                    Assert.That(RewardDistance(after),Is.LessThanOrEqualTo(Mathf.Max(1.15f,old+.10f)),$"reward {mask}/{seed}");
                }
                finally {Object.DestroyImmediate(root);}
            }
        }
    }
}
#endif

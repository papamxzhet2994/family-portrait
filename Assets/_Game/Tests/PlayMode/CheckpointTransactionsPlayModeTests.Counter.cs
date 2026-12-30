#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections;
using System.IO;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed partial class CheckpointTransactionsPlayModeTests
    {
        [UnityTest, Timeout(180000)]
        public IEnumerator ChildhoodIIExchangeCounterBodiesBlockActualAdamAndKeepShopContinue()
        {
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            int seed=Enumerable.Range(1,800).First(i=>
            {
                var layout=PreviewSecondFloor(config,i);
                return layout.Rooms.Any(r=>r.Template.Identifier=="ch2-supply-counter"&&
                    layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
            });
            yield return StartRun(RoomKind.Combat,fixedSeed:seed,modern:true);
            yield return AdvanceToSecondFloor();
            Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl"));
            var layout=Prop<FloorLayout>(floor,"Layout");
            var room=layout.Rooms.Single(r=>r.Template.Identifier=="ch2-supply-counter"&&
                layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
            var arrival=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(s=>
                layout.TryGetNeighbor(room,s,out var other)&&other.Kind!=RoomKind.Secret);
            Call(floor,"Enter",room,FloorGrid.Opposite(arrival));
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl"));
            Assert.That(Current,Is.SameAs(room));
            var current=Prop<Component>(run,"CurrentRoom");
            var boxes=current.GetComponentsInChildren<BoxCollider>(true)
                .Where(b=>b.name=="Stationary furniture footprint"&&b.transform.parent.name=="Damaged counter")
                .OrderBy(b=>b.transform.parent.localPosition.x).ToArray();
            Assert.That(boxes.Length,Is.EqualTo(4));
            Camera cam=null;
            // CanControl returns before the room camera has completed its
            // normal eased pan. Wait for the real camera, without changing it.
            yield return WaitUntil(()=>
            {
                cam=Camera.main;
                return cam&&Mathf.Abs(Mathf.DeltaAngle(cam.transform.eulerAngles.x,52f))<=.1f&&
                    Mathf.Abs(cam.fieldOfView-30f)<=.1f;
            },8f);
            Assert.That(cam.transform.eulerAngles.x,Is.EqualTo(52f).Within(.1f));
            Assert.That(cam.fieldOfView,Is.EqualTo(30f).Within(.1f));
            string capture=System.Environment.GetEnvironmentVariable("FP_CH2_COUNTER_COLLISION_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(capture))Directory.CreateDirectory(capture);
            var body=player.GetComponent<CharacterController>();
            Vector2 dimensions=(Vector2)Call(floor,"RoomDimensions",Current);
            int solid=LayerMask.GetMask("EnvironmentSolid");
            var playerScale=body.transform.lossyScale;
            float scale=Mathf.Max(Mathf.Abs(playerScale.x),Mathf.Abs(playerScale.z));
            float radius=body.radius*scale,height=body.height*Mathf.Abs(playerScale.y);
            float axis=Mathf.Max(0,height*.5f-radius);
            float core=radius-body.skinWidth*scale-.012f;
            float y=player.transform.position.y;
            foreach(var box in boxes)
            {
                Assert.That(box.enabled&&!box.isTrigger,Is.True);
                Vector3 center=box.transform.TransformPoint(box.center);
                Vector3 inward=Vector3.ProjectOnPlane(current.transform.position-center,Vector3.up).normalized;
                var boxScale=box.transform.lossyScale;
                float hx=Mathf.Abs(box.size.x*boxScale.x)*.5f,hz=Mathf.Abs(box.size.z*boxScale.z)*.5f;
                Vector3 x=box.transform.right,z=box.transform.forward;
                var faces=new[]{(normal:x,extent:hx,across:hz),(normal:-x,extent:hx,across:hz),
                    (normal:z,extent:hz,across:hx),(normal:-z,extent:hz,across:hx)}
                    .OrderByDescending(face=>Vector3.Dot(face.normal,inward));
                bool proved=false;
                foreach(var face in faces)
                {
                    Vector3 normal=face.normal,tangent=Vector3.Cross(Vector3.up,normal).normalized;
                    foreach(var approach in new[]{0f,.20f,-.20f,.40f,-.40f}.SelectMany(offset=>
                        new[]{.7f,.5f,.28f,.1f}.Select(margin=>(offset:offset*face.across,margin))))
                    {
                        Vector3 offset=body.transform.TransformVector(body.center);
                        Vector3 start=center+normal*(face.extent+radius+approach.margin)+tangent*approach.offset-offset;
                        start.y=y;
                        if(!Free(start))continue;
                        Vector3 mid=start+offset;
                        var hits=Physics.CapsuleCastAll(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.95f,
                            -normal,approach.margin+radius+2*face.extent+.55f,solid,QueryTriggerInteraction.Ignore)
                            .OrderBy(h=>h.distance).ToArray();
                        if(hits.Length==0||hits[0].collider!=box||Vector3.Dot(hits[0].normal,normal)<.90f)continue;
                        Place(start);Physics.SyncTransforms();
                        bool centered=true;int contacts=0;float closest=float.PositiveInfinity,maxDrift=0f;
                        for(int step=0;step<40;step++)
                        {
                            var flags=body.Move(-normal*.055f);
                            Physics.SyncTransforms();
                            Vector3 pos=body.transform.TransformPoint(body.center);
                            float gap=Vector3.Dot(pos-center,normal)-face.extent;
                            float drift=Mathf.Abs(Vector3.Dot(pos-center,tangent)-approach.offset);
                            closest=Mathf.Min(closest,gap);maxDrift=Mathf.Max(maxDrift,drift);
                            Assert.That(Physics.OverlapCapsule(pos+Vector3.up*axis,pos-Vector3.up*axis,core,
                                solid,QueryTriggerInteraction.Ignore).Any(hit=>hit==box),Is.False,
                                "Adam penetrated the measured standing counter footprint.");
                            if(drift>Mathf.Min(.08f,(face.across-Mathf.Abs(approach.offset))*.45f)){centered=false;break;}
                            Assert.That(gap,Is.GreaterThanOrEqualTo(core-.012f),"Adam crossed the centered counter face.");
                            if((flags&CollisionFlags.Sides)!=0&&gap<=radius+.09f)contacts++;
                            if(contacts>=9)break;
                        }
                        if(!centered||contacts<9)continue;
                        Debug.Log($"FP_CH2_COUNTER_BODY {box.transform.parent.localPosition.x:F2} face={normal} contacts={contacts} gap={closest:F3} core={core:F3} drift={maxDrift:F3}");
                        proved=true;break;
                    }
                    if(proved)break;
                }
                Assert.That(proved,Is.True,"No actual centered controller block at counter "+box.transform.parent.localPosition.x);
                yield return new WaitForSecondsRealtime(.42f);
                if(!string.IsNullOrEmpty(capture))SchoolRoomPresentationPlayModeTests.Capture(cam,
                    Path.Combine(capture,"counter-body-"+Array.IndexOf(boxes,box)+".png"));
            }

            // The authored shop table/offer must still be physically approachable,
            // consume its price once, and restore exactly through Continue.
            Call(player,"AddCoins",8);
            float maximum=Prop<float>(Health,"Max");
            if(Prop<float>(Health,"Current")>=maximum-.05f)
                Assert.That(Call(Health,"ApplyDamage",1f,Vector3.zero,null),Is.True);
            Assert.That(Prop<bool>(player,"CanBuyBandage"),Is.True);
            Assert.That(PlaceAtTable(),Is.True,"Reachable shop bandage station");
            int money=Prop<int>(player,"Coins"),price=Prop<int>(player,"BandagePrice");
            float before=Prop<float>(Health,"Current");
            yield return Tap();
            var purchased=ReadSlot().player;
            Assert.That(purchased.coins,Is.EqualTo(money-price));
            Assert.That(purchased.health,Is.EqualTo(Mathf.Min(maximum,before+2f)));
            yield return ContinueThroughMainMenu();
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl"));
            Assert.That(Current.Id,Is.EqualTo(room.Id));
            Assert.That(Prop<int>(player,"Coins"),Is.EqualTo(purchased.coins));
            Assert.That(Prop<float>(Health,"Current"),Is.EqualTo(purchased.health));
            Assert.That(PlaceAtTable(false),Is.True);
            Assert.That(Prop<string>(floor,"NearbyQuietAction"),Is.Null,"Spent table remains spent");
            yield return Tap();
            Assert.That(Prop<int>(player,"Coins"),Is.EqualTo(purchased.coins));

            bool Free(Vector3 point)
            {
                Vector3 local=current.transform.InverseTransformPoint(point);
                if(Mathf.Abs(local.x)>dimensions.x*.5f-radius-.04f||Mathf.Abs(local.z)>dimensions.y*.5f-radius-.04f)return false;
                Vector3 mid=point+body.transform.TransformVector(body.center);
                return !Physics.CheckCapsule(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.98f,solid,QueryTriggerInteraction.Ignore);
            }

            bool PlaceAtTable(bool expectOffer=true)
            {
                current=Prop<Component>(run,"CurrentRoom");
                body=player.GetComponent<CharacterController>();
                var table=current.GetComponentsInChildren<Transform>().Single(x=>x.name=="KitchenRoundTable");
                foreach(float distance in new[]{.8f,1.05f,1.30f,1.55f})
                for(int angle=0;angle<360;angle+=45)
                {
                    Vector3 point=table.position+Quaternion.Euler(0,angle,0)*Vector3.forward*distance;
                    point.y=player.transform.position.y;
                    if(!Free(point))continue;
                    Place(point);Physics.SyncTransforms();
                    if(!expectOffer||Prop<string>(floor,"NearbyQuietAction")!=null)return true;
                }
                return false;
            }
        }
    }
}
#endif

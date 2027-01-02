#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIPlacementTests
    {
        private const BindingFlags Flags=BindingFlags.Static|BindingFlags.NonPublic;
        private static readonly Type Layout=Type.GetType("FamilyPortrait.Floors.ChildhoodIIPlacement, Assembly-CSharp",true);
        private static int Place(Transform root,Vector2 size,Vector4[] cuts=null,Func<bool> routes=null,string room="ch2-placement-test") =>
            (int)Layout.GetMethod("Apply",Flags).Invoke(null,new object[]{root,room,size,cuts??Array.Empty<Vector4>(),
                Array.Empty<Vector3>(),routes??(()=>true)});
        private static Transform Group(Transform root,string name="Furnishings")
        {
            var t=new GameObject(name).transform;t.SetParent(root,false);return t;
        }
        private static Transform Prop(Transform group,string name,Vector3 position,Vector3 scale)
        {
            var t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;t.name=name;t.SetParent(group,false);
            t.localPosition=position;t.localScale=scale;return t;
        }
        private static Bounds Box(Transform root,Transform item)
        {
            object[] a={root,new[]{item},null};
            Assert.That((bool)Layout.GetMethod("GetBounds",Flags).Invoke(null,a),Is.True);
            return (Bounds)a[2];
        }

        [Test]
        public void FrameMovesFromOpenSpaceToActualWallOfNarrowRoom()
        {
            var root=new GameObject("QA");
            try
            {
                var frame=Prop(Group(root.transform),"Pinboard of erasures",new(2.4f,1.3f,1.2f),new(1.3f,1.1f,.10f));
                var size=new Vector2(9.2f,14.2f);
                Assert.That(Place(root.transform,size),Is.EqualTo(1));
                var b=Box(root.transform,frame);
                float gap=Mathf.Min(size.x*.5f-Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x)),
                    size.y*.5f-Mathf.Max(Mathf.Abs(b.min.z),Mathf.Abs(b.max.z)));
                Assert.That(gap,Is.EqualTo(.153f).Within(.006f));
                Assert.That(b.min.y,Is.GreaterThanOrEqualTo(.69f));
                // No move into central doorway approach.
                Assert.That(Mathf.Abs(b.center.z)-b.extents.z,Is.GreaterThan(1.29f));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void ShapeCutoutUsesInnerReturnNotAnAbsentOuterWall()
        {
            var root=new GameObject("QA");
            try
            {
                var frame=Prop(Group(root.transform),"Swollen photograph frame",new(6f,1.4f,3.2f),new(1.1f,1.1f,.10f));
                var cut=new Vector4(4,3,8,6);
                Assert.That(Place(root.transform,new(16,12),new[]{cut}),Is.EqualTo(1));
                Bounds b=Box(root.transform,frame);
                Assert.That(b.max.z,Is.LessThanOrEqualTo(3f-.14f));
                Assert.That(b.center.x,Is.GreaterThan(4f));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void TelevisionAndStandMoveTogetherAndRestOnGround()
        {
            var root=new GameObject("QA");
            try
            {
                Transform group=Group(root.transform,"Authoring - Distorted furnishings");
                var stand=Prop(group,"Shelf under a swollen television",new(-4,.65f,2),new(2,.8f,1));
                var tv=Prop(group,"Tall CRT",new(-4,1.50f,2),new(1,.9f,.7f));
                var delta=tv.position-stand.position;
                Assert.That(Place(root.transform,new(16,12)),Is.EqualTo(2));
                Assert.That(Vector3.Distance(tv.position-stand.position,delta),Is.LessThan(.0001f));
                Assert.That(Box(root.transform,stand).min.y,Is.EqualTo(.006f).Within(.006f));
                Assert.That(Box(root.transform,tv).min.y,Is.EqualTo(Box(root.transform,stand).max.y).Within(.006f));
            }
            finally{Object.DestroyImmediate(root);}
        }


        [Test]
        public void ActualPlasterFaceIsTheMountingReferenceAndTableauNamesMatch()
        {
            var root=new GameObject("QA");
            try
            {
                var shell=Group(root.transform,"Cold apartment shell");
                var walls=Group(shell,"Walls and openings");
                var plaster=Prop(walls,"WallStraight Mesh",new(4.0f,1.5f,6.03f),new(6f,3f,.20f));
                var group=Group(root.transform,"Childhood II – traces of use");
                var rack=Prop(group,"Service shutters",new(3.5f,.85f,2),new(1.7f,1.7f,.40f));
                var frame=Prop(Group(root.transform),"Pinboard of erasures",new(5.2f,1.3f,4.7f),new(1.1f,.8f,.08f));
                Assert.That(Place(root.transform,new(16,12),room:"ch2-landing"),Is.EqualTo(2));
                Assert.That(Box(root.transform,plaster).min.z-Box(root.transform,frame).max.z,Is.EqualTo(.012f).Within(.006f));
                Assert.That(Box(root.transform,rack).min.y,Is.EqualTo(.006f).Within(.006f));
                Assert.That(Box(root.transform,plaster).min.z-Box(root.transform,rack).max.z,Is.EqualTo(.065f).Within(.006f));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void SearchesAnotherSafeAdjacentPlacementWhenFirstRouteRejects()
        {
            var root=new GameObject("QA");
            try
            {
                var frame=Prop(Group(root.transform),"Pinboard of erasures",new(3.8f,1.3f,2.7f),new(1.2f,.8f,.1f));
                int calls=0;
                Assert.That(Place(root.transform,new(16,12),routes:()=>++calls>=2),Is.EqualTo(1));
                Assert.That(calls,Is.EqualTo(2));
                Assert.That(Box(root.transform,frame).min.y,Is.GreaterThan(.3f));
            }
            finally{Object.DestroyImmediate(root);}
        }


        [Test]
        public void ClockDoesNotIntersectActualSeededDecorativeRecess()
        {
            var root=new GameObject("QA");
            try
            {
                const string id="ch2-crooked-clockwall";
                var size=new Vector2(16,12);
                var relief=Type.GetType("FamilyPortrait.Environment.RoomRelief, Assembly-CSharp",true);
                var keepouts=(Bounds[])relief.GetMethod("SecondFloorWallArtKeepouts",Flags)
                    .Invoke(null,new object[]{id,size,Array.Empty<Vector4>()});
                Assert.That(keepouts.Length,Is.GreaterThanOrEqualTo(2));
                var recess=Array.Find(keepouts,b=>b.center.x>0&&b.size.x>1f);
                Assert.That(recess.size.x,Is.GreaterThan(1f));
                var clock=Prop(Group(root.transform),"Clock with no numbers",
                    new(recess.center.x,recess.center.y,5.55f),new(.68f,.78f,.15f));
                Assert.That(Place(root.transform,size,room:id),Is.EqualTo(1));
                var fit=Box(root.transform,clock);
                foreach(var b in keepouts)Assert.That(fit.Intersects(b),Is.False);
                Assert.That(Mathf.Min(8f-Mathf.Max(Mathf.Abs(fit.min.x),Mathf.Abs(fit.max.x)),
                    6f-Mathf.Max(Mathf.Abs(fit.min.z),Mathf.Abs(fit.max.z))),Is.LessThan(.22f));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void ProjectorRackTurnsAlongEastWallWithoutMovingOpticsOrCrossingBeam()
        {
            var root=new GameObject("QA");
            try
            {
                var projector=Prop(Group(root.transform,"Authored set"),"SlideProjectorCart",new(2,.5f,2),new(.8f,1,.8f));
                var rack=Prop(Group(root.transform,"Childhood II – traces of use"),"Drying negatives",new(6.15f,.7f,2.25f),new(2.4f,1.4f,.42f));
                var before=projector.position;
                Assert.That(Place(root.transform,new(16,12),room:"ch2-faded-projection"),Is.EqualTo(1));
                Assert.That(Quaternion.Angle(rack.rotation,Quaternion.Euler(0,90,0)),Is.LessThan(1f));
                Assert.That(Box(root.transform,rack).min.x,Is.GreaterThan(6.8f));
                Assert.That(projector.position,Is.EqualTo(before));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void RejectedRoutesNeverMoveColliderOrSceneryAndProjectorRemainsUntouched()
        {
            var root=new GameObject("QA");
            try
            {
                var group=Group(root.transform,"Authored set");
                var frame=Prop(group,"Torn family photograph",new(4,1.4f,2),new(1,.8f,.1f));
                var projector=Prop(group,"SlideProjectorCart",new(2,.4f,2),new(.8f,.8f,.8f));
                var shelf=Prop(group,"Scuffed marble shelf",new(-4,.5f,-3),new(1,1,.6f));
                var a=frame.position;var b=projector.position;var c=shelf.position;
                Assert.That(Place(root.transform,new(16,12),routes:()=>false,room:"ch2-faded-projection"),Is.Zero);
                Assert.That(frame.position,Is.EqualTo(a));
                Assert.That(projector.position,Is.EqualTo(b));
                Assert.That(shelf.position,Is.EqualTo(c));
                Assert.That(Place(root.transform,new(16,12),room:"ch2-faded-projection"),Is.EqualTo(1));
                Assert.That(projector.position,Is.EqualTo(b));Assert.That(shelf.position,Is.EqualTo(c));
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test]
        public void TelephoneTableMovesWithReceiverAndStaysAtPerimeter()
        {
            var root=new GameObject("QA");
            try
            {
                var group=Group(root.transform,"Authored set");
                var table=Prop(group,"Unsteady telephone stand",new(3.7f,.28f,2.65f),new(.9f,.56f,.9f));
                var phone=Prop(group,"RotaryTelephone",new(3.7f,.66f,2.65f),new(.25f,.2f,.25f));
                var relative=phone.position-table.position;
                Assert.That(Place(root.transform,new(16,12),room:"ch2-disconnected-room"),Is.EqualTo(2));
                Assert.That(Vector3.Distance(phone.position-table.position,relative),Is.LessThan(.0001f));
                Assert.That(Box(root.transform,table).min.y,Is.EqualTo(.006f).Within(.006f));
                Assert.That(Box(root.transform,phone).min.y,Is.EqualTo(Box(root.transform,table).max.y).Within(.006f));
                var b=Box(root.transform,table);
                Assert.That(Mathf.Min(8f-Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x)),
                    6f-Mathf.Max(Mathf.Abs(b.min.z),Mathf.Abs(b.max.z))),Is.LessThan(.25f));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void LoosePanelsAreStoredAtPerimeterInsteadOfAcrossTheFloor()
        {
            var root=new GameObject("QA");
            try
            {
                var g=Group(root.transform,"Childhood II - traces of use");
                var panel=Prop(g,"Loose cabinet fronts",new(3.0f,.105f,-2.5f),new(2.2f,.21f,.9f));
                Assert.That(Place(root.transform,new(16,12)),Is.EqualTo(1));
                var b=Box(root.transform,panel);
                Assert.That(b.min.y,Is.EqualTo(.006f).Within(.006f));
                Assert.That(Mathf.Min(8f-Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x)),
                    6f-Mathf.Max(Mathf.Abs(b.min.z),Mathf.Abs(b.max.z))),Is.LessThan(.25f));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void TelevisionAndStandBothFaceIntoRoomWhenSideWallIsClosest()
        {
            var root=new GameObject("QA");
            try
            {
                var group=Group(root.transform,"Authoring - Distorted furnishings");
                var stand=Prop(group,"Shelf under a swollen television",new(6,.4f,2.7f),new(1.7f,.8f,.9f));
                var tv=Prop(group,"Tall CRT",new(6.2f,1.25f,2.7f),new(1,.9f,.7f));
                tv.rotation=Quaternion.Euler(0,180,0);
                Assert.That(Place(root.transform,new(16,12)),Is.EqualTo(2));
                Assert.That(Vector3.Dot(stand.forward,Vector3.right),Is.GreaterThan(.999f));
                Assert.That(Vector3.Dot(tv.forward,Vector3.right),Is.GreaterThan(.999f));
                Assert.That(Vector3.Distance(tv.position-stand.position,new Vector3(0,.85f,-.2f)),Is.LessThan(.006f));
                Assert.That(Box(root.transform,tv).min.y,Is.EqualTo(Box(root.transform,stand).max.y).Within(.006f));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void CabinetDoorAndHandleRotateWithCarcassTowardInterior()
        {
            var root=new GameObject("QA");
            try
            {
                var g=Group(root.transform,"Authoring - Distorted furnishings");
                var body=Prop(g,"Warped cabinet carcass",new(6,1,2.8f),new(1,2,.6f));
                var door=Prop(g,"Loose enamel door",new(6,1,2.46f),new(.9f,1.8f,.08f));
                var handle=Prop(g,"Pull handle",new(6.3f,1,2.4f),new(.04f,.2f,.04f));
                Assert.That(Place(root.transform,new(16,12)),Is.EqualTo(3));
                Assert.That(Vector3.Dot(body.forward,Vector3.right),Is.GreaterThan(.999f));
                Assert.That(Vector3.Distance(door.position-body.position,new Vector3(-.34f,0,0)),Is.LessThan(.006f));
                Assert.That(Vector3.Distance(handle.position-door.position,new Vector3(-.06f,0,-.3f)),Is.LessThan(.006f));
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void SideChairStandsUprightAndFacesTowardRoomNotWall()
        {
            var root=new GameObject("QA");
            try
            {
                var chair=Prop(Group(root.transform),"Over-tall side chair",new(6,.5f,-3.3f),new(.6f,1,.6f));
                chair.rotation=Quaternion.Euler(13,43,9);
                Assert.That(Place(root.transform,new(16,12)),Is.EqualTo(1));
                Assert.That(Vector3.Dot(chair.up,Vector3.up),Is.GreaterThan(.999f));
                Assert.That(Vector3.Dot(chair.forward,Vector3.right),Is.GreaterThan(.999f));
                Assert.That(Box(root.transform,chair).min.y,Is.EqualTo(.006f).Within(.006f));
            }
            finally{Object.DestroyImmediate(root);}
        }

    }
}
#endif

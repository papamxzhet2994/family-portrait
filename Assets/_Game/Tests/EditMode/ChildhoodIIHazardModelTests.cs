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
    public sealed class ChildhoodIIHazardModelTests
    {
        private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        private static Type Art=>Type.GetType("FamilyPortrait.Environment.ChildhoodIIHazardArt, Assembly-CSharp",true);
        private static Type Kind=>Type.GetType("FamilyPortrait.Environment.ChildhoodIIHazardKind, Assembly-CSharp",true);
        private static Type Session=>Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp",true);
        private static Bounds Measure(Transform root,MeshRenderer[] renderers)
        {
            Bounds b=default;bool found=false;
            foreach(var r in renderers)
            {
                var f=r.GetComponent<MeshFilter>();if(!f||!f.sharedMesh)continue;
                Matrix4x4 map=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var mesh=f.sharedMesh.bounds;
                for(int i=0;i<8;i++)
                {
                    var e=mesh.extents;var point=map.MultiplyPoint3x4(mesh.center+new Vector3((i&1)==0?-e.x:e.x,(i&2)==0?-e.y:e.y,(i&4)==0?-e.z:e.z));
                    if(found)b.Encapsulate(point);else{b=new Bounds(point,Vector3.zero);found=true;}
                }
            }
            Assert.That(found,Is.True);return b;
        }
        private static bool Active(Transform root,Transform t)
        {
            for(;t!=root;t=t.parent)if(!t.gameObject.activeSelf)return false;
            return true;
        }
        [TestCase("Signal bundle","WireJunction","Wire",null)]
        [TestCase("Rounded CRT with mute dial","FaultCRT","Television","Convex cold glass")]
        [TestCase("Wonky armoire","FallingArmoire","Furniture",null)]
        [TestCase("Tall pendulum cabinet","PendulumCabinet","Furniture",null)]
        [TestCase("Wall mirror splinter","FracturedMirror","Mirror","Mirror sliver")]
        [TestCase("Toy wind-up snail","WindupSnail","Toy","Spiral")]
        [TestCase("Soft toy loop","SplitToy","Toy","Split seam")]
        [TestCase("Chair without back","SlidingChair","MovingObstacle",null)]
        [TestCase("Hollow nightstand","SlidingNightstand","MovingObstacle",null)]
        [TestCase("Long tuning receiver","FaultReceiver","Explosive",null)]
        [TestCase("Hall sequence meter","SequenceMeter","Explosive",null)]
        public void DetailedSourceExactlyMatchesOriginalFittedVisualBounds(string source,string id,string kind,string anchor)
        {
            var cfg=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var matches=cfg.Templates.SelectMany(t=>new[]{t.Environment,t.ShapeEnvironment}).Where(x=>x!=null)
                .SelectMany(root=>root.GetComponentsInChildren<Transform>(true)).Where(x=>x.name==source)
                .Distinct().ToArray();
            Assert.That(matches.Length,Is.Positive,source+" exists in authored rooms");
            var prefab=Resources.Load<GameObject>("ChildhoodIIHazardModels/"+id);
            Assert.That(prefab,Is.Not.Null);
            int checkedCount=0;
            foreach(var original in matches)
            {
                var sourceRenderers=original.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled&&Active(original,r.transform)&&r.GetComponent<MeshFilter>()).ToArray();
                if(sourceRenderers.Length==0)continue;
                checkedCount++;
                Bounds raw=Measure(original,sourceRenderers);
                var room=new GameObject("Hazard test room");room.transform.SetPositionAndRotation(new Vector3(3,0,-12),Quaternion.Euler(0,37,0));
                try
                {
                    var art=(Transform)Session.GetMethod("BuildHazardArt",Flags).Invoke(null,new object[]{original,room.transform,Enum.Parse(Kind,kind)});
                    Assert.That(art,Is.Not.Null);
                    Assert.That(art.name,Is.EqualTo("Authored prop"));
                    var sizing=art.Find("Prop geometry");var detail=sizing.Find("Hazard model authored detail");
                    Assert.That(detail,Is.Not.Null,id+" new actual art installed");
                    Assert.That(art.GetComponentsInChildren<Collider>(true),Is.Empty);
                    Assert.That(art.GetComponentsInChildren<Rigidbody>(true),Is.Empty);
                    Assert.That(art.GetComponentsInChildren<Light>(true),Is.Empty);
                    Assert.That(art.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty);
                    var enabled=art.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled).ToArray();
                    Assert.That(enabled.Length,Is.EqualTo(anchor==null?1:2));
                    Assert.That(enabled.All(r=>r.transform.IsChildOf(detail)),Is.True);
                    Assert.That(enabled.All(r=>r.sharedMaterials.All(m=>m.shader.name=="Universal Render Pipeline/Lit"&&
                        m.GetTexture("_BaseMap")&&m.GetTexture("_BumpMap")&&!ShaderUtil.ShaderHasError(m.shader))),Is.True);
                    if(anchor!=null)Assert.That(enabled.Count(r=>r.name==anchor),Is.EqualTo(1));
                    Bounds fitted=Measure(sizing,enabled);
                    Assert.That(Vector3.Distance(fitted.min,raw.min),Is.LessThan(.0001f));
                    Assert.That(Vector3.Distance(fitted.max,raw.max),Is.LessThan(.0001f));
                    float scale=Mathf.Min((kind=="Wire"?.83f:kind=="Television"?1.03f:kind=="Furniture"?1.08f:kind=="Mirror"?.86f:kind=="Toy"?.65f:kind=="MovingObstacle"?.91f:.63f)/Mathf.Max(.005f,raw.size.x),
                        Mathf.Min((kind=="Wire"?.52f:kind=="Television"?.89f:kind=="Furniture"?1.65f:kind=="Mirror"?1.12f:kind=="Toy"?.70f:kind=="MovingObstacle"?1.22f:.73f)/Mathf.Max(.005f,raw.size.y),
                        (kind=="Wire"?.76f:kind=="Television"?.83f:kind=="Furniture"?.79f:kind=="Mirror"?.52f:kind=="Toy"?.64f:kind=="MovingObstacle"?.72f:.60f)/Mathf.Max(.005f,raw.size.z)));
                    Assert.That(Vector3.Distance(sizing.localScale,Vector3.one*scale),Is.LessThan(.00001f));
                    Assert.That(Quaternion.Angle(sizing.localRotation,kind=="Television"?Quaternion.Euler(0,180,0):Quaternion.identity),Is.LessThan(.01f));
                    Bounds final=Measure(art,enabled);
                    Assert.That(final.min.y,Is.EqualTo(0f).Within(.0001f));Assert.That(Vector3.Distance(final.size,raw.size*scale),Is.LessThan(.0001f));
                    Debug.Log($"FP_HAZARD_ART_BOUNDS {source} {id} fitted={final} parts={enabled.Length}");
                }
                finally{Object.DestroyImmediate(room);}
            }
            Assert.That(checkedCount,Is.Positive,source);
        }

        [Test]
        public void UnknownSourceLeavesOriginalUnchanged()
        {
            var root=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try{var r=root.GetComponent<MeshRenderer>();var count=root.transform.childCount;
                Assert.That(Art.GetMethod("TryReplace",Flags).Invoke(null,new object[]{"Unknown",root.transform,new Bounds(Vector3.zero,Vector3.one)}),Is.EqualTo(false));
                Assert.That(r.enabled,Is.True);Assert.That(root.transform.childCount,Is.EqualTo(count));
            }finally{Object.DestroyImmediate(root);}
        }
    }
}
#endif

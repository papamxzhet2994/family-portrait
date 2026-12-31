#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIBossSummonNativeTests
    {
        private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        private const string Resource="ChildhoodIIBossSummons/";
        private static Type Art=>Type.GetType("FamilyPortrait.Childhood.Stage04BossMinionArt, Assembly-CSharp",true);
        private static Type Loader=>Type.GetType("FamilyPortrait.Childhood.Stage04BossSummonModel, Assembly-CSharp",true);
        private static object Call(Component c,string name,params object[] args)=>c.GetType().GetMethod(name,Flags).Invoke(c,args);
        private static string[] Names(int variant)=>variant==0
            ? new[]{"New_Doll_SpoolCoat","New_Doll_WoodenMask","New_Doll_ShoulderL","New_Doll_ShoulderR","New_Doll_HipHinge"}
            : new[]{"New_Hand_PalmCuff","New_Hand_Digit0","New_Hand_Digit1","New_Hand_Digit2","New_Hand_Digit3"};

        [TestCase(0,13172)]
        [TestCase(1,5008)]
        public void ApprovedNativePartsUseExactPivotsMaterialsAndLegacyReveal(int variant,int triangles)
        {
            var parent=new GameObject("Summon fixture");
            parent.transform.position=new Vector3(3f,1f,5f);
            try
            {
                var art=(Component)Art.GetMethod("Build",Flags).Invoke(null,new object[]{parent.transform,variant});
                Assert.That(art.gameObject.activeSelf,Is.False);
                var models=art.GetComponentsInChildren<MeshFilter>(true);
                Assert.That(models.Length,Is.EqualTo(5));
                var pivots=variant==0
                    ? new[]{Vector3.zero,new Vector3(0,.77f,.003f),new Vector3(-.13f,.61f,.014f),new Vector3(.13f,.61f,.014f),new Vector3(0,.3f,0)}
                    : new[]{Vector3.zero,new Vector3(-.068f,.012f,.095f),new Vector3(-.003f,.012f,.117f),new Vector3(.062f,.012f,.095f),new Vector3(-.117f,.012f,-.017f)};
                var names=Names(variant);
                long total=0;
                for(int i=0;i<5;i++)
                {
                    var model=models.Single(m=>m.sharedMesh.name==names[i]);var mesh=model.sharedMesh;
                    Assert.That(mesh,Is.SameAs(Resources.Load<Mesh>(Resource+names[i])));
                    Assert.That(Vector3.Distance(model.transform==art.transform?Vector3.zero:model.transform.localPosition,pivots[i]),Is.LessThan(.000001f));
                    Assert.That(mesh.HasVertexAttribute(VertexAttribute.Normal)&&mesh.HasVertexAttribute(VertexAttribute.Tangent)&&mesh.HasVertexAttribute(VertexAttribute.TexCoord0),Is.True);
                    total+=Enumerable.Range(0,mesh.subMeshCount).Sum(s=>(long)mesh.GetIndexCount(s)/3);
                    var renderer=model.GetComponent<MeshRenderer>();
                    Assert.That(renderer.sharedMaterials.Length,Is.EqualTo(mesh.subMeshCount));
                    Assert.That(renderer.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));
                    Assert.That(renderer.receiveShadows,Is.True);
                    foreach(var material in renderer.sharedMaterials)
                    {
                        Assert.That(material.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));
                        Assert.That(material.shader.isSupported&&!ShaderUtil.ShaderHasError(material.shader),Is.True);
                        Assert.That(material.GetFloat("_Surface"),Is.Zero);
                        Assert.That(material.GetFloat("_ZWrite"),Is.EqualTo(1));
                        Assert.That(material.GetTexture("_BaseMap"),Is.Not.Null);
                        Assert.That(material.GetTexture("_BumpMap"),Is.Not.Null);
                        Assert.That(material.IsKeywordEnabled("_NORMALMAP"),Is.True);
                    }
                }
                Assert.That(total,Is.EqualTo(triangles));
                Assert.That(art.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(art.GetComponentsInChildren<Rigidbody>(true),Is.Empty);
                Assert.That(art.GetComponentsInChildren<Light>(true),Is.Empty);
                Assert.That(art.GetComponentsInChildren(Type.GetType("FamilyPortrait.Combat.Health, Assembly-CSharp"),true),Is.Empty);
                Vector3 p=new(2f,0f,-1f),heading=Vector3.forward;float age=.42f,charge=.67f;
                Call(art,"Pose",p,heading,age,charge,0f);
                Assert.That(art.gameObject.activeSelf,Is.True);
                Assert.That(art.transform.localScale,Is.EqualTo(Vector3.one));
                float beat=Mathf.Sin(age*(variant==0?12.2f:8.6f)),flutter=Mathf.Sin(age*21f)*charge;
                var expectedRoot=variant==0
                    ?p+Vector3.up*(.055f+.035f*beat+.10f*charge)
                    :p+Vector3.up*(.105f+.075f*charge+.024f*beat);
                Assert.That(Vector3.Distance(art.transform.position,expectedRoot),Is.LessThan(.00001f));
                for(int i=0;i<4;i++)
                {
                    float wave=Mathf.Sin(age*10f-i*.88f);
                    Quaternion expected=variant==1?Quaternion.Euler(-30f*charge+13f*wave,(i-1.5f)*(4f+5f*charge),wave*5f)
                        :i==0?Quaternion.Euler(13f*charge-7f*beat,10f*beat,-6f*beat)
                        :i==1?Quaternion.Euler(-28f*charge+23f*beat,0f,-12f-flutter*2f)
                        :i==2?Quaternion.Euler(-28f*charge-23f*beat,0f,12f+flutter*2f)
                        :Quaternion.Euler(12f*beat,3f*flutter,3f*beat);
                    var joint=models.Single(m=>m.sharedMesh.name==names[i+1]).transform;
                    Assert.That(Quaternion.Angle(expected,joint.localRotation),Is.LessThan(.1f));
                }
                Call(art,"Pose",p,heading,age+.1f,charge,.5f);
                Assert.That(art.transform.localScale.x,Is.EqualTo(.81f).Within(.00001f));
                foreach(var renderer in art.GetComponentsInChildren<MeshRenderer>())
                {
                    Assert.That(renderer.sharedMaterials.All(m=>m.name.EndsWith("_Fade")&&m.GetFloat("_Surface")==1&&m.GetFloat("_ZWrite")==0),Is.True);
                    var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
                    Assert.That(block.GetColor("_BaseColor").a,Is.EqualTo(.5f).Within(.00001f));
                }
                Call(art,"Pose",p,heading,age,charge,1f);
                Assert.That(art.gameObject.activeSelf,Is.False);
                Call(art,"Pose",p,heading,age,charge,0f);
                Assert.That(art.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterials.All(m=>m.GetFloat("_Surface")==0)),Is.True);
                Assert.That(art.GetComponentsInChildren<MeshFilter>().All(m=>Resources.Load<Mesh>(Resource+m.sharedMesh.name)==m.sharedMesh),Is.True);
            }
            finally{Object.DestroyImmediate(parent);}
            // Native shared assets are never destroyed by pooled actors.
            Assert.That(Names(variant).All(n=>Resources.Load<Mesh>(Resource+n)),Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void MissingBundleNeverPartiallyAllocatesAnAttack(int variant)
        {
            object[] args={"MissingSummonBundle/",variant,null};
            Assert.That(Loader.GetMethod("TryLoadAt",Flags).Invoke(null,args),Is.EqualTo(false));
            Assert.That(args[2],Is.Null);
        }
    }
}
#endif

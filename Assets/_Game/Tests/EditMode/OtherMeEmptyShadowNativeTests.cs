#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class OtherMeEmptyShadowNativeTests
    {
        [Test]
        public void NativeMeshHasAllOriginalAnchorsAndWeightedFractures()
        {
            var m=Resources.Load<Mesh>("OtherMeEmptyShadow/NativeSkin");
            Assert.That(m,Is.Not.Null);Assert.That(m.isReadable,Is.True);
            var type=Type.GetType("FamilyPortrait.Childhood.Stage04OtherMeArt, Assembly-CSharp",true);
            var flags=BindingFlags.NonPublic|BindingFlags.Static;
            var joint=type.GetNestedType("Joint",BindingFlags.NonPublic);
            var names=Enum.GetNames(joint).Where(n=>n!="Count").ToArray();
            Assert.That(names,Has.Length.EqualTo(37));Assert.That(m.bindposes,Has.Length.EqualTo(names.Length));
            Assert.That(m.boneWeights,Has.Length.EqualTo(m.vertexCount));
            Assert.That(m.subMeshCount,Is.EqualTo(9));
            Assert.That(m.bounds.size.y,Is.InRange(2.45f,2.70f));
            Assert.That(m.bounds.min.y,Is.GreaterThanOrEqualTo(-.02f));
            Assert.That(m.bounds.size.x,Is.LessThanOrEqualTo(1.55f));
            for(int i=0;i<8;i++) Assert.That(m.GetIndexCount(i),Is.GreaterThan(0u));
            foreach(var w in m.boneWeights)
            {
                Assert.That(w.weight0+w.weight1+w.weight2+w.weight3,Is.EqualTo(1f).Within(.0002f));
                foreach(int index in new[]{w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3})Assert.That(index,Is.InRange(0,36));
            }
            var fracture=new[]{"CrownSplinter","LeftSplinter","RightSplinter","BackSplinter","RibFan","SplitSeam"};
            var vertices=m.GetIndices(6).Distinct().ToArray();var weights=m.boneWeights;
            foreach(var bone in fracture)
            {
                int j=Array.IndexOf(names,bone);
                Assert.That(vertices.Any(i=>weights[i].boneIndex0==j&&weights[i].weight0>.99f),Is.True,bone+" must remain actual weighted geometry");
            }
            var warm=Resources.Load<Material>("OtherMeEmptyShadow/Real_07Headphones");
            var cold=Resources.Load<Material>("OtherMeEmptyShadow/Echo_07Headphones");
            Assert.That(warm,Is.Not.Null);Assert.That(cold,Is.Not.Null);Assert.That(warm,Is.Not.SameAs(cold));
            var coldAtlas=cold.GetTexture("_BaseMap") as Texture2D;
            Assert.That(coldAtlas,Is.Not.Null);Assert.That(coldAtlas,Is.Not.SameAs(warm.GetTexture("_BaseMap")));
            Assert.That(coldAtlas.width,Is.EqualTo(512));Assert.That(coldAtlas.height,Is.EqualTo(512));
            Assert.That(coldAtlas.GetPixels32().All(c=>c.r==c.g&&c.g==c.b),Is.True,"Cold headphones are actually desaturated, not red with a blue multiply.");
            Assert.That(cold.GetColor("_BaseColor").b,Is.GreaterThan(cold.GetColor("_BaseColor").r));
            foreach(string slot in new[]{"00Cloth","05Sleeve"})
            {
                var realCloth=Resources.Load<Material>("OtherMeEmptyShadow/Real_"+slot);
                var echoCloth=Resources.Load<Material>("OtherMeEmptyShadow/Echo_"+slot);
                Assert.That(realCloth.IsKeywordEnabled("_EMISSION"),Is.False);
                Assert.That(echoCloth.IsKeywordEnabled("_EMISSION"),Is.True);
                AssertColor(echoCloth.GetColor("_EmissionColor"),new Color(.020f,.045f,.075f,1f));
                Assert.That(echoCloth.globalIlluminationFlags,Is.EqualTo(MaterialGlobalIlluminationFlags.BakedEmissive),"No realtime GI from dynamic reflection.");
            }
            var realVoid=Resources.Load<Material>("OtherMeEmptyShadow/Real_01Void");
            var echoVoid=Resources.Load<Material>("OtherMeEmptyShadow/Echo_01Void");
            AssertColor(realVoid.GetColor("_RimColor"),new Color(.014f,.026f,.042f,1f));
            AssertColor(echoVoid.GetColor("_RimColor"),new Color(.055f,.125f,.19f,1f));
            Assert.That(echoVoid.GetFloat("_RimPower"),Is.EqualTo(2.2f).Within(.0001f));
            void AssertColor(Color actual,Color expected){for(int channel=0;channel<4;channel++)Assert.That(actual[channel],Is.EqualTo(expected[channel]).Within(.00001f));}
            var holder=new GameObject("OtherMe rest audit");
            try
            {
                var bones=(Transform[])type.GetMethod("Skeleton",flags).Invoke(null,new object[]{holder.transform});
                for(int i=0;i<bones.Length;i++)
                {
                    Assert.That(bones[i].name,Is.EqualTo(names[i]));
                    Matrix4x4 expected=bones[i].worldToLocalMatrix*holder.transform.localToWorldMatrix;
                    for(int j=0;j<16;j++)Assert.That(m.bindposes[i][j],Is.EqualTo(expected[j]).Within(.0003f),names[i]+"/"+j);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(holder); }
        }
    }
}
#endif
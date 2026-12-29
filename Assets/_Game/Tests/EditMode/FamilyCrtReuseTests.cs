using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class FamilyCrtReuseTests
    {
        private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type Art => Type.GetType("FamilyPortrait.Environment.ChildhoodIFurnitureArt, Assembly-CSharp", true);
        private static Type Tv => Type.GetType("FamilyPortrait.Environment.ChildhoodTelevision, Assembly-CSharp", true);

        [Test]
        public void ResourceReferencesExactlyTheExistingIntroMeshesAndMaterials()
        {
            var intro = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Environment/VintageCRT/FamilyCRT.prefab");
            var resource = Resources.Load<GameObject>("ChildhoodIFurniture/FamilyCRT/Model");
            Assert.That(intro, Is.Not.Null);
            Assert.That(resource, Is.Not.Null);
            foreach (string name in new[] { "Cabinet", "ScreenGlass" })
            {
                var a = intro.transform.Find(name);
                var b = resource.transform.Find(name);
                Assert.That(a, Is.Not.Null);
                Assert.That(b, Is.Not.Null);
                Assert.That(b.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(a.GetComponent<MeshFilter>().sharedMesh));
                CollectionAssert.AreEqual(a.GetComponent<MeshRenderer>().sharedMaterials,
                    b.GetComponent<MeshRenderer>().sharedMaterials);
            }
            Assert.That(resource.GetComponentsInChildren<Collider>(true), Is.Empty);
            foreach (string legacy in new[] { "WoodTelevision", "SaggingTelevision" })
                Assert.That(Art.GetMethod("ModelPath", Hidden).Invoke(null, new object[] { legacy }),
                    Is.EqualTo("ChildhoodIFurniture/FamilyCRT/Model"));
        }

        [TestCase(.830f, .640f, .980635f, 0f)]
        [TestCase(.9137915f, .624f, .7808977f, .041f)]
        public void FitsUniformlyInsideLegacyFootprintWithSameFrontAndBase(float w,float d,float h,float baseY)
        {
            var source = new Bounds(new Vector3(0f,.0133f,.22825f),new Vector3(.569f,.4974f,.4565f));
            var target = new Bounds(new Vector3(0f,.020f,baseY+h*.5f),new Vector3(w,d,h));
            var args = new object[] { source,target,null,null };
            Assert.That(Art.GetMethod("TryFitTelevision", Hidden).Invoke(null,args), Is.True);
            Vector3 scale=(Vector3)args[2], position=(Vector3)args[3];
            Assert.That(scale.x, Is.EqualTo(scale.y).Within(.00001f));
            Assert.That(scale.x, Is.EqualTo(scale.z).Within(.00001f));
            Vector3 fittedMin=Vector3.Scale(source.min,scale)+position;
            Vector3 fittedMax=Vector3.Scale(source.max,scale)+position;
            Assert.That(fittedMin.z, Is.EqualTo(target.min.z).Within(.00001f));
            Assert.That(fittedMax.y, Is.EqualTo(target.max.y).Within(.00001f));
            for(int i=0;i<3;i++)
            {
                Assert.That(fittedMin[i], Is.GreaterThanOrEqualTo(target.min[i]-.00001f));
                Assert.That(fittedMax[i], Is.LessThanOrEqualTo(target.max[i]+.00001f));
            }
        }

        [Test]
        public void ExistingPictureGetsTheCurvedGlassWithoutChangingItsShaderOrToggle()
        {
            var owner = new GameObject("CRT interaction test");
            try
            {
                var tv=owner.AddComponent(Tv);
                var asset=Resources.Load<GameObject>("ChildhoodIFurniture/FamilyCRT/Model");
                var visual=Object.Instantiate(asset,owner.transform,false);
                visual.transform.localScale=Vector3.one*1.28669f;
                var glass=visual.transform.Find("ScreenGlass").GetComponent<MeshRenderer>();
                var picture=GameObject.CreatePrimitive(PrimitiveType.Quad);
                picture.transform.SetParent(owner.transform,false);
                Object.DestroyImmediate(picture.GetComponent<Collider>());
                var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/Stage04/ChildhoodCrt.mat");
                picture.GetComponent<MeshRenderer>().sharedMaterial=material;
                picture.SetActive(false);
                var spill=new GameObject("CRT spill").AddComponent<Light>();
                spill.transform.SetParent(owner.transform,false); spill.enabled=false;
                Tv.GetField("picture",Instance).SetValue(tv,picture);
                Tv.GetField("spill",Instance).SetValue(tv,spill);
                Assert.That(Tv.GetMethod("TryConfigurePictureGlass",Instance).Invoke(tv,new object[]{glass}), Is.True);
                Assert.That(picture.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(glass.GetComponent<MeshFilter>().sharedMesh));
                Assert.That(picture.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
                Assert.That(picture.activeSelf, Is.False);
                Assert.That(spill.enabled, Is.False);
                Assert.That(picture.transform.parent, Is.SameAs(glass.transform.parent));
                Assert.That((picture.transform.localPosition-glass.transform.localPosition).z,
                    Is.EqualTo(glass.GetComponent<MeshFilter>().sharedMesh.bounds.center.z >
                        visual.transform.Find("Cabinet").GetComponent<MeshFilter>().sharedMesh.bounds.center.z ? .0015f : -.0015f).Within(.00001f));
                Tv.GetMethod("RestoreCheckpointState",Instance).Invoke(tv,new object[]{true});
                Assert.That(picture.activeSelf, Is.True); Assert.That(spill.enabled, Is.True);
                Tv.GetMethod("RestoreCheckpointState",Instance).Invoke(tv,new object[]{false});
                Assert.That(picture.activeSelf, Is.False); Assert.That(spill.enabled, Is.False);
            }
            finally { Object.DestroyImmediate(owner); }
        }
    }
}

#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIRewardTrayTests
    {
        private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        private const string Root="Assets/_Game/Art/Models/ChildhoodRewards/";
        private const string Installed="Childhood II worn reward tray";
        private static Type FindType(string n)=>AppDomain.CurrentDomain.GetAssemblies()
            .Select(a=>a.GetType(n,false)).FirstOrDefault(t=>t!=null);
        private static readonly string[] Names={"BrokenGlasses","BrokenJaw","BrokenSpeaker","ChildhoodPhotograph",
            "Chorus","Delay","Distortion","EmptyChair","FamilyPortrait","Feedback","Fuzz","HappyBirthday","Independence",
            "LastCookie","LooseTooth","MothersSweater","Mute","NotGoodEnough","Octaver","OldBackpack","Overdrive",
            "PerfectChild","Resonance","ScreamingInside","SecondVoice","SisterGift","Tinnitus","UnsentMessage","UnstableFrequency","WhiteNoise"};
        private static bool Install(Component pickup) => (bool)FindType("FamilyPortrait.Floors.ChildhoodIIRewardTrayArt")
            .GetMethod("Install",Flags).Invoke(null,new object[]{pickup});

        [Test]
        public void AuthoredTrayUsesActualThreeTexturedMaterialsAndBoundedGeometry()
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Resources/ChildhoodII/RewardTray/RewardTray.fbx");
            Assert.That(model,Is.Not.Null);
            var view=model.GetComponentsInChildren<MeshRenderer>().Single();
            var mesh=view.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.subMeshCount,Is.EqualTo(3));
            Assert.That(view.sharedMaterials.Select(m=>m.name),Is.EquivalentTo(new[]{"FP_TrayWood","FP_TrayLinen","FP_TrayBrass"}));
            Assert.That(view.sharedMaterials.All(m=>m.GetTexture("_BaseMap") is Texture2D t&&t.width==1024),Is.True);
            Assert.That(mesh.uv.Length,Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.uv.All(v=>v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1),Is.True);
            Bounds b=default; bool first=true;
            foreach(var v in mesh.vertices)
            {
                var point=model.transform.InverseTransformPoint(view.transform.TransformPoint(v));
                if(first){b=new Bounds(point,Vector3.zero);first=false;}else b.Encapsulate(point);
            }
            Assert.That(b.size.x,Is.EqualTo(.84f).Within(.018f),b.ToString());
            Assert.That(b.size.y,Is.EqualTo(.64f).Within(.018f),b.ToString());
            Assert.That(b.max.z,Is.EqualTo(0f).Within(.012f));
            Assert.That(-b.min.z,Is.InRange(.075f,.125f));
            Assert.That(mesh.triangles.Length/3,Is.InRange(500,18000));
            Assert.That(model.GetComponentsInChildren<Collider>(true),Is.Empty);
        }

        [TestCaseSource(nameof(Names))]
        public void LegacyPickupArtIsOnlyReplacedInChildhoodII(string name)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+name+".prefab");
            Assert.That(prefab,Is.Not.Null,name);
            var root=new GameObject("Test floor");root.SetActive(false);
            try
            {
                var floor=root.AddComponent(FindType("FamilyPortrait.Floors.FloorSession"));
                var pickup=Object.Instantiate(prefab,root.transform,false);
                var catalog=pickup.GetComponent(FindType("FamilyPortrait.Childhood.CatalogPickup"));
                var original=pickup.GetComponentsInChildren<Renderer>(true).ToArray();
                var colliders=pickup.GetComponentsInChildren<Collider>(true).Select(c=>new {c,c.enabled,c.isTrigger}).ToArray();
                var originalTransforms=pickup.GetComponentsInChildren<Transform>(true).Select(t=>new {t,t.localPosition,t.localScale,t.localRotation}).ToArray();
                Assert.That(Install(catalog),Is.False,"First or school floor untouched");
                Assert.That(pickup.transform.Find(Installed),Is.Null);
                Assert.That(original.All(v=>v.enabled),Is.True);
                floor.GetType().GetProperty("IsSecondFloor",Flags).SetValue(floor,true);
                Assert.That(Install(catalog),Is.True,name);
                Assert.That(Install(catalog),Is.True,"Idempotent");
                Assert.That(Enumerable.Range(0,pickup.transform.childCount).Count(i=>pickup.transform.GetChild(i).name==Installed),Is.EqualTo(1));
                var tray=pickup.transform.Find(Installed);
                var glow=pickup.GetComponentsInChildren<Light>(true).Single(l=>l.name=="Reward tray soft glow");
                Assert.That(glow.transform.parent,Is.EqualTo(pickup.transform));
                Assert.That(glow.type,Is.EqualTo(LightType.Point));
                Assert.That(glow.color,Is.EqualTo(new Color(1f,.82f,.59f)));
                Assert.That(glow.range,Is.EqualTo(1.15f).Within(.0001f));
                Assert.That(glow.intensity,Is.EqualTo(.22f).Within(.0001f));
                Assert.That(glow.shadows,Is.EqualTo(LightShadows.None));
                Assert.That(glow.transform.localPosition.y,Is.EqualTo(.43f).Within(.0001f));
                Assert.That(prefab.GetComponentsInChildren<Light>(true).Any(l=>l.name=="Reward tray soft glow"),Is.False);
                Assert.That(tray.GetComponentsInChildren<MeshRenderer>(true).All(r=>r.sharedMaterials.All(m=>m.mainTexture)),Is.True);
                Assert.That(original.Count(v=>!v.enabled),Is.EqualTo(2),name);
                Assert.That(original.Where(v=>!v.enabled).All(v=>v.transform.parent==pickup.transform),Is.True);
                Assert.That(colliders.All(c=>c.c.enabled==c.enabled&&c.c.isTrigger==c.isTrigger),Is.True);
                Assert.That(tray.GetComponentsInChildren<Collider>(true).All(c=>!c.enabled),Is.True);
                // Verify actual transformed mesh in the gameplay pickup's local coordinates,
                // not the Blender-native orientation of the source FBX.
                var view=tray.GetComponentsInChildren<MeshRenderer>(true).Single();
                var vertices=view.GetComponent<MeshFilter>().sharedMesh.vertices;
                var b=new Bounds(pickup.transform.InverseTransformPoint(view.transform.TransformPoint(vertices[0])),Vector3.zero);
                foreach(var v in vertices)b.Encapsulate(pickup.transform.InverseTransformPoint(view.transform.TransformPoint(v)));
                Assert.That(b.min.y,Is.EqualTo(0f).Within(.012f),name+" ground contact");
                Assert.That(b.max.y,Is.InRange(.075f,.125f),name+" upright height");
                Assert.That(b.size.x,Is.InRange(.83f,.88f),name+" footprint");
                Assert.That(b.size.z,Is.InRange(.63f,.67f),name+" footprint");
                Assert.That(originalTransforms.All(t=>t.t.localPosition.Equals(t.localPosition)&&t.t.localRotation.Equals(t.localRotation)&&t.t.localScale.Equals(t.localScale)),Is.True);
                Assert.That(prefab.transform.Find(Installed),Is.Null);
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodWindowViewTests
    {
        private const string Root="Assets/_Game/Art/Environment/ChildhoodRooms/";
        private const BindingFlags Members=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        private static Type TypeOf=>Type.GetType("FamilyPortrait.Environment.ChildhoodWindowView, Assembly-CSharp",true);

        [TestCase("Port velvet")]
        [TestCase("Teal velvet")]
        public void PaneFitsExistingFrameAndAddsOneLocalLight(string name)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+name+".prefab");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var oldMesh=instance.GetComponent<MeshFilter>().sharedMesh;
                var method=TypeOf.GetMethod("Install",Members);
                method.Invoke(null,new object[]{instance.transform,prefab,"living-after",-1,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Environment/IntroNight/Night street.png")});
                method.Invoke(null,new object[]{instance.transform,prefab,"living-after",-1,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Environment/IntroNight/Night street.png")});
                var pane=instance.transform.Find("Window courtyard glass");
                Assert.That(pane,Is.Not.Null);
                var mesh=pane.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.vertexCount,Is.EqualTo(4));
                Assert.That(mesh.bounds.size.x,Is.EqualTo(4.46f).Within(.001f));
                Assert.That(mesh.bounds.size.y,Is.EqualTo(2.25f).Within(.001f));
                Assert.That(mesh.bounds.center.z,Is.EqualTo(-.196f).Within(.001f));
                Assert.That(instance.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(oldMesh));
                var material=pane.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(ShaderUtil.ShaderHasError(material.shader),Is.False);
                var lights=instance.GetComponentsInChildren<Light>(true);
                Assert.That(lights.Length,Is.EqualTo(1));
                Assert.That(lights[0].intensity,Is.GreaterThan(0));
                Assert.That(lights[0].shadows,Is.EqualTo(LightShadows.None));
                Assert.That(instance.GetComponentsInChildren<Collider>(true),Is.Empty);
            }
            finally{Object.DestroyImmediate(instance);}
        }

        [Test]
        public void ActualApartmentHasSeventeenGlazedOpeningsAcrossFourteenTemplates()
        {
            var library=AssetDatabase.LoadAssetAtPath<ScriptableObject>(Root+"Apartment.asset");
            Assert.That(library.GetType().GetField("windowBackdrop").GetValue(library),Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Environment/IntroNight/Night street.png")));
            var rooms=(Array)library.GetType().GetField("rooms").GetValue(library);
            int templates=0, windows=0;
            foreach(var room in rooms)
            {
                int count=0;
                foreach(string side in new[]{"left","right"})
                {
                    var prefab=(GameObject)room.GetType().GetField(side).GetValue(room);
                    if((bool)TypeOf.GetMethod("Supports",Members).Invoke(null,new object[]{prefab})) count++;
                }
                if(count>0) templates++;
                windows+=count;
            }
            Assert.That(templates,Is.GreaterThanOrEqualTo(14));
            Assert.That(windows,Is.GreaterThanOrEqualTo(17));
        }

        [Test]
        public void CabinetsAreNotWindows()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"High library.prefab");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                TypeOf.GetMethod("Install",Members).Invoke(null,new object[]{instance.transform,prefab,"living-set",1,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Environment/IntroNight/Night street.png")});
                Assert.That(instance.transform.Find("Window courtyard glass"),Is.Null);
                Assert.That(instance.GetComponentsInChildren<Light>(),Is.Empty);
            }
            finally{Object.DestroyImmediate(instance);}
        }
    }
}
#endif

using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class FamilyFoeRigTests
    {
        private const string Floors = "Assets/_Game/Floors/";

        [TestCase("Puppet")]
        [TestCase("Hollow")]
        [TestCase("Twins")]
        [TestCase("Grudge")]
        [TestCase("Reflection")]
        public void BodyTakesHaveContinuousTangents(string actor)
        {
            foreach (string state in new[] {"Idle","Chase","Reposition","Spawn","Telegraph","Attack","Recovery","Hurt","Death"})
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    Floors+"ChildhoodII/EnemyActors/Motion/"+actor+" "+state+".anim");
                Assert.That(clip,Is.Not.Null);
                var tracks = AnimationUtility.GetCurveBindings(clip).Where(b =>
                    b.propertyName.StartsWith("localEulerAnglesRaw") || b.propertyName.StartsWith("m_LocalPosition"));
                Assert.That(tracks.Any(),Is.True,state);
                foreach (var binding in tracks)
                {
                    var keys = AnimationUtility.GetEditorCurve(clip,binding).keys;
                    for (int i=0; i<keys.Length-1; i++)
                        Assert.That(float.IsInfinity(keys[i].outTangent),Is.False,state+" "+binding.path);
                }
            }
        }

        [Test]
        public void FragmentSurfaceUsesAnOpaqueUrpPass()
        {
            var surface = Resources.Load<Material>("FamilyAttack");
            Assert.That(surface.shader.name,Is.EqualTo("FamilyPortrait/Attack fragments"));
            Assert.That(ShaderUtil.ShaderHasError(surface.shader),Is.False);
            Assert.That(surface.renderQueue,Is.LessThan(2500));
        }

        [TestCase("Puppet","Puppet")]
        [TestCase("Hollow","Hollow")]
        [TestCase("Twins","TwinMelee")]
        [TestCase("Twins","TwinRanged")]
        [TestCase("Grudge","Grudge")]
        [TestCase("Reflection","Reflection")]
        public void ForearmBendsTheImportedSkinWithoutMovingTheActor(string actor,string skin)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Floors+"ChildhoodII/EnemyActors/"+actor+".prefab");
            var instance = Object.Instantiate(prefab);
            var mesh = new Mesh();
            try
            {
                var body = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Single(m=>m.sharedMesh.name==skin+"Skin");
                body.rootBone.gameObject.SetActive(true);
                CheckSkin(body);
                Transform elbow = body.rootBone.GetComponentsInChildren<Transform>().Single(x=>x.name=="ElbowL");
                Vector3 start = instance.transform.position;
                body.BakeMesh(mesh);
                var before = mesh.vertices;
                elbow.localRotation *= Quaternion.Euler(-45,0,0);
                body.BakeMesh(mesh);
                Assert.That(mesh.vertices.Zip(before,(a,b)=>(a-b).magnitude).Count(x=>x>.04f),Is.GreaterThan(30));
                Assert.That(instance.transform.position,Is.EqualTo(start));
            }
            finally
            {
                Object.DestroyImmediate(instance);
                Object.DestroyImmediate(mesh);
            }
        }

        [TestCase("ChildhoodI/Rooms/no-signal-arena","NoSignalBoss","NoSignal")]
        [TestCase("ChildhoodI/Rooms/mr-cuddles-arena","MrCuddlesBoss","MrCuddles")]
        [TestCase("ChildhoodII/Rooms/ch2-static-archive","NoSignalBoss","NoSignal")]
        [TestCase("ChildhoodII/Rooms/ch2-nursery-stage","MrCuddlesBoss","MrCuddles")]
        [TestCase("ChildhoodII/Rooms/ch2-uninvited","Stage04BossEncounter","Uninvited")]
        public void ArenaBindsAnEditableBossSkin(string path,string component,string name)
        {
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(Floors+path+".prefab");
            var boss = room.GetComponentsInChildren<MonoBehaviour>(true).Single(x=>x && x.GetType().Name==component);
            var model = (GameObject)new SerializedObject(boss)
                .FindProperty(name=="Uninvited"?"uninvitedModel":"model").objectReferenceValue;
            var body = model.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(body.sharedMesh.name,Is.EqualTo(name+"Skin"));
            Assert.That(model.GetComponentsInChildren<Collider>(),Is.Empty);
            CheckSkin(body, name == "NoSignal");
            if (name=="NoSignal")
            {
                Assert.That(body.sharedMaterials.Length,Is.EqualTo(2));
                Assert.That(body.sharedMaterials[1].shader.name, Is.EqualTo("FamilyPortrait/Receiver glass"));
                Assert.That(model.transform.Find("Cabinet/Port").localPosition.z,Is.GreaterThan(.5f));
                // Check a real imported chassis bone moves the rendered skin and
                // its emission-port frame, without translating the actor root.
                var instance = Object.Instantiate(model);
                var mesh = new Mesh();
                try
                {
                    instance.SetActive(true);
                    var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    var cabinet = instance.transform.Find("Cabinet");
                    var port = cabinet.Find("Port");
                    var beforePort = port.position;
                    var start = instance.transform.position;
                    skin.BakeMesh(mesh);
                    var before = mesh.vertices;
                    cabinet.localRotation *= Quaternion.Euler(15, 25, 0);
                    skin.BakeMesh(mesh);
                    Assert.That(mesh.vertices.Zip(before, (a,b) => (a-b).magnitude).Count(x => x > .04f),
                        Is.GreaterThan(30));
                    Assert.That(Vector3.Distance(beforePort, port.position), Is.GreaterThan(.04f));
                    Assert.That(instance.transform.position, Is.EqualTo(start));
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                    Object.DestroyImmediate(mesh);
                }
            }
        }

        private static void CheckSkin(SkinnedMeshRenderer body, bool receiver = false)
        {
            Assert.That(body.bones.Length,Is.GreaterThanOrEqualTo(15));
            Assert.That(body.bones.All(t=>t),Is.True);
            Assert.That(body.sharedMaterials.Length,Is.EqualTo(body.sharedMesh.subMeshCount));
            foreach (var m in body.sharedMaterials)
            {
                Assert.That(m, Is.Not.Null);
                if (receiver && m == body.sharedMaterials[1])
                {
                    // The custom CRT phosphor pass is unconditionally emissive;
                    // combat drives it through a property block, not URP keywords.
                    Assert.That(m.name, Is.EqualTo("NoSignalGlass"));
                    Assert.That(m.shader.name, Is.EqualTo("FamilyPortrait/Receiver glass"));
                    Assert.That(ShaderUtil.ShaderHasError(m.shader), Is.False);
                    Assert.That(m.FindPass("Phosphor"), Is.GreaterThanOrEqualTo(0));
                    Assert.That(m.renderQueue, Is.LessThan(2500));
                    Assert.That(m.GetTexture("_BaseMap"), Is.Not.Null);
                    foreach (string key in new[] { "_EmissionColor", "_ScreenOrigin", "_ScreenRight", "_ScreenUp", "_Tuning" })
                        Assert.That(m.HasProperty(key), Is.True, key);
                    Assert.That(m.GetColor("_EmissionColor").maxColorComponent, Is.GreaterThan(0f));
                    continue;
                }
                Assert.That(m.IsKeywordEnabled("_EMISSION"), Is.True, m.name);
                Assert.That(m.globalIlluminationFlags & MaterialGlobalIlluminationFlags.AnyEmissive,
                    Is.Not.EqualTo(MaterialGlobalIlluminationFlags.None), m.name);
                foreach (string key in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_EmissionMap"})
                    Assert.That(m.GetTexture(key),Is.Not.Null,key);
            }
        }

        [Test]
        public void HugOnlyReachesWhatTheBearSwept()
        {
            var timing = Type.GetType("FamilyPortrait.Enemies.CuddlesTiming, Assembly-CSharp",true);
            var hug = timing.GetMethod("InHug",BindingFlags.NonPublic|BindingFlags.Static);
            bool Hit(float x,float z) => (bool)hug.Invoke(null,new object[]{
                Vector2.zero,Vector2.up*.65f,Vector2.up,new Vector2(x,z),1.03f});
            Assert.That(Hit(0,4.7f),Is.False);
            Assert.That(Hit(.7f,1.12f),Is.True);
            Assert.That(Hit(1.25f,.2f),Is.False);
            Assert.That(Hit(0,-.25f),Is.False);
        }
    }
}

#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIMinorEnemyPlayModeTests
    {
        private const BindingFlags Members=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        private static readonly Type Enemy=Game("Enemies.Stage02Enemy"), Health=Game("Combat.Health");
        private GameObject world, adam;
        private Component health;

        private int capturedTime;
        [SetUp]
        public void StepPhysicsAtSixty()
        {
            capturedTime=Time.captureFramerate;
            Time.captureFramerate=60;
        }

        [TearDown]
        public void Clear()
        {
            Time.captureFramerate=capturedTime;
            if(world!=null)Object.DestroyImmediate(world);
        }

        [Test]
        public void AllFourHaveNativeModelsTextureMapsFoleyAnimationAndBestiaryPages()
        {
            var entries = (Array)Game("Progression.ProfileAlbumEntries").GetField("Enemies",Members).GetValue(null);
            foreach(string name in new[]{"Mite","Fly","Dustling","WindUp"})
            {
                var prefab=Load(name);
                var actor=prefab.GetComponent(Enemy);
                Assert.That(actor,Is.Not.Null);
                var id=(string)Prop(actor,"BaseBestiaryId");
                var entry=entries.Cast<object>().Single(e=>(string)e.GetType().GetField("Id",Members).GetValue(e)==id);
                var image=(string)entry.GetType().GetField("ImageResource",Members).GetValue(entry);
                Assert.That(Resources.Load<Texture2D>(image),Is.Not.Null);
                var rig=prefab.GetComponentInChildren<Animation>();
                foreach(string state in new[] {"Chase","Telegraph","Attack","Hurt","Death"})
                    Assert.That(rig.GetClip(state).length,Is.GreaterThan(.1f));
                var surfaces=prefab.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
                Assert.That(surfaces.Length,Is.GreaterThanOrEqualTo(4));
                Assert.That(surfaces.All(mat=>mat.HasProperty("_BaseMap")&&mat.GetTexture("_BaseMap")!=null),Is.True);
                var rigRoot=prefab.transform.Find("Visual/ActingRoot/Art");
                var bounds=prefab.GetComponentsInChildren<MeshRenderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
                TestContext.WriteLine($"{name}: art rotation {rigRoot.localRotation.eulerAngles}; bounds {bounds.center}, {bounds.size}, min {bounds.min.y:F3}.");
                Assert.That(bounds.max.y,Is.InRange(.33f,1.08f),name+" must stand upright in the camera");
                Assert.That(bounds.min.y,Is.GreaterThan(-.10f),name+" must not sink into the floor");
                if(name=="WindUp")
                {
                    var all=rigRoot.GetComponentsInChildren<Transform>();
                    var key=all.Single(t=>t.name=="Key");
                    var eye=all.First(t=>t.name.StartsWith("Glass button",StringComparison.Ordinal));
                    TestContext.WriteLine($"Wind-up key and eye Unity coordinates: {key.position}, {eye.position}");
                    Assert.That(key.position.y,Is.GreaterThan(.49f));
                    Assert.That(eye.position.z,Is.GreaterThan(.24f));
                }
                int verts=prefab.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.vertexCount);
                Assert.That(verts,Is.InRange(500,35000));
                var sound=Enemy.GetField("sound",Members).GetValue(actor);
                var clips=new[]{"spawn","movement","tell","strike","hurt","death"}.Select(field=>
                    (AudioClip)sound.GetType().GetField(field,Members).GetValue(sound)).ToArray();
                Assert.That(clips.All(clip=>clip!=null&&clip.length>=.14f),Is.True);
                Assert.That(clips.Distinct().Count(),Is.EqualTo(6));
            }
        }

        [UnityTest]
        public IEnumerator FlyClearsALowBlockerAndReturnsToScreamHeight()
        {
            Create(new Vector3(3.35f,0f,0f));
            Solid("Low side table",new Vector3(0f,.26f,0f),new Vector3(.68f,.52f,2.4f));
            var actor=Spawn("Fly",new Vector3(-1.23f,0f,0f));
            var body=Enemy.GetField("body",Members).GetValue(actor);
            float probe=(float)body.GetType().GetMethod("DashClearance",Members).Invoke(body,new object[]{Vector3.right,1.28f});
            bool route=(bool)body.GetType().GetMethod("FindFlyCrossing",Members).Invoke(body,new object[]{Vector3.right,2.42f,.90f});
            bool ground=(bool)body.GetType().GetMethod("HasGround",Members).Invoke(body,new object[]{new Vector3(1.19f,0f,0f)});
            float raised=(float)body.GetType().GetMethod("Clearance",Members)
                .Invoke(body,new object[]{new Vector3(-1.23f,.90f,0f),Vector3.right,2.42f,.20f,true});
            TestContext.WriteLine($"Fly initial probe={probe:F2}, raised route={route}, raised={raised:F2}, floor={ground}.");
            yield return Until(()=>(bool)Prop(actor,"IsFlyingOverFurniture"),
                ()=> $"Fly did not launch: {actor.transform.position} in {Prop(actor,"CurrentState")}, probe={probe:F2}, route={route}");
            float maxY=0f;
            while((bool)Prop(actor,"IsFlyingOverFurniture"))
            {
                maxY=Mathf.Max(maxY,actor.transform.position.y);
                Assert.That(Prop(actor,"CurrentState").ToString(),Is.Not.EqualTo("Attack"));
                yield return null;
            }
            Assert.That(maxY,Is.GreaterThan(.67f));
            Assert.That(actor.transform.position.x,Is.GreaterThan(.55f));
            yield return Until(()=>actor.transform.position.y<.16f);
            Assert.That((float)Prop(health,"Current"),Is.EqualTo(30f));
        }

        [UnityTest]
        public IEnumerator FlyCannotClearATallWall()
        {
            Create(new Vector3(3.45f,0,0));
            Solid("Full height wall",new Vector3(0f,1.3f,0f),new Vector3(.54f,2.6f,12f));
            var actor=Spawn("Fly",new Vector3(-1.32f,0f,0f));
            float end=Time.time+2.35f;
            while(Time.time<end)
            {
                Assert.That((bool)Prop(actor,"IsFlyingOverFurniture"),Is.False);
                Assert.That(actor.transform.position.x,Is.LessThan(-.25f));
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator DustlingHurtsAtContactButNotDuringItsApproach()
        {
            Create(Vector3.zero);
            var actor=Spawn("Dustling",new Vector3(-1.6f,0,0));
            bool close=false;
            float closest=100f;
            var trace=new System.Collections.Generic.HashSet<string>();
            yield return Until(()=>
            {
                if((float)Prop(health,"Current")<30f)return true;
                closest=Mathf.Min(closest,Vector3.Distance(adam.transform.position,actor.transform.position));
                close |= closest<.78f;
                trace.Add(Prop(actor,"CurrentState").ToString());
                return false;
            },()=> $"Dustling did not deal contact damage (closest {closest:F3}; {actor.transform.position}; states {string.Join(",",trace)}).");
            Assert.That(close,Is.True);
            Assert.That((float)Prop(health,"Current"),Is.EqualTo(29f));
            var position=actor.transform.position;
            Assert.That(Mathf.Abs(position.x),Is.LessThan(.72f));
        }

        [UnityTest]
        public IEnumerator WindUpTelegraphsThenMovesStraightWhenAdamDodges()
        {
            Create(Vector3.zero);
            var actor=Spawn("WindUp",new Vector3(-3.3f,0,0));
            yield return Until(()=>Prop(actor,"CurrentState").ToString()=="Telegraph");
            Vector3 from=actor.transform.position;
            Vector3 aim=(Vector3)Enemy.GetField("lockedAim",Members).GetValue(actor);
            adam.transform.position=new Vector3(0f,0f,2.4f);
            Physics.SyncTransforms();
            yield return Until(()=>Prop(actor,"CurrentState").ToString()=="Attack");
            yield return Until(()=>Prop(actor,"CurrentState").ToString()=="Recovery");
            Vector3 moved=actor.transform.position-from;moved.y=0f;
            Assert.That(Vector3.Dot(moved,aim),Is.GreaterThan(2.5f));
            Assert.That(Vector3.ProjectOnPlane(moved,aim).magnitude,Is.LessThan(.20f));
            Assert.That((float)Prop(health,"Current"),Is.EqualTo(30f));
        }

        private void Create(Vector3 target)
        {
            world=new GameObject("Small enemy playback fixture");
            Solid("Walkable floor",new Vector3(0f,-.11f,0f),new Vector3(18f,.20f,14f));
            adam=new GameObject("Adam test target");
            adam.transform.SetParent(world.transform);
            adam.transform.position=target;
            var capsule=adam.AddComponent<CharacterController>();capsule.height=1.5f;capsule.radius=.30f;
            capsule.center=Vector3.up*.75f;
            health=adam.AddComponent(Health);
            Health.GetMethod("Configure",Members).Invoke(health,new object[]{30f,0f});
        }

        private void Solid(string name,Vector3 position,Vector3 size)
        {
            var block=new GameObject(name){layer=LayerMask.NameToLayer("EnvironmentSolid")};
            block.transform.SetParent(world.transform);
            block.transform.position=position;
            block.AddComponent<BoxCollider>().size=size;
        }

        private Component Spawn(string name,Vector3 at)
        {
            var actor=Object.Instantiate(Load(name),at,Quaternion.identity,world.transform).GetComponent(Enemy);
            Physics.SyncTransforms();
            Enemy.GetMethod("Activate",Members).Invoke(actor,new object[]{adam.transform});
            return actor;
        }

        private static IEnumerator Until(Func<bool> done, Func<string> error=null)
        {
            float end=Time.realtimeSinceStartup+9f;
            while(!done()&&Time.realtimeSinceStartup<end)yield return null;
            Assert.That(done(),Is.True,error?.Invoke() ?? "Expected enemy mechanic did not start or finish.");
        }

        private static GameObject Load(string name)
        {
            var asset=Resources.Load<GameObject>("ChildhoodIMinor/Actors/"+name);
            Assert.That(asset,Is.Not.Null,name);
            return asset;
        }
        private static object Prop(object o,string name)=>o.GetType().GetProperty(name,Members).GetValue(o);
        private static Type Game(string name)=>Type.GetType("FamilyPortrait."+name+", Assembly-CSharp",true);
    }
}
#endif

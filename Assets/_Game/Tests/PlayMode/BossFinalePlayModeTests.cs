#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class BossFinalePlayModeTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly string[] Rooms =
        {
            "ChildhoodII/Rooms/ch2-nursery-stage", "ChildhoodII/Rooms/ch2-static-archive",
            "ChildhoodII/Rooms/ch2-puppet-master", "ChildhoodII/Rooms/ch2-other-me", "ChildhoodII/Rooms/ch2-uninvited"
        };
        private GameObject court;
        private Component encounter, boss, player, hp, pool;
        private float timeScale;

        [SetUp]
        public void SetUp()
        {
            timeScale = Time.timeScale;
            Time.timeScale = 2f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = timeScale;
            if (court) Object.Destroy(court);
            yield return null;
        }

        private static Type Game(string name) => Type.GetType("FamilyPortrait.Combat."+name+", Assembly-CSharp",true);
        private static object Call(Component obj,string name,params object[] args) =>
            obj.GetType().GetMethod(name,Flags).Invoke(obj,args);
        private static object Field(object obj,string name) => obj.GetType().GetField(name,Flags).GetValue(obj);
        private static void Set(Component obj,string name,object value) => obj.GetType().GetField(name,Flags).SetValue(obj,value);
        private static object Read(Component obj,string name) => obj.GetType().GetProperty(name,Flags).GetValue(obj);
        private static IEnumerator Until(Func<bool> done)
        {
            float deadline = Time.realtimeSinceStartup+6;
            while (!done() && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.IsTrue(done(),"Encounter did not reach the expected beat");
        }

        private void Begin(int kind, bool capsule=false, string arenaOverride=null)
        {
            court = new GameObject("Boss finale test");
            if (!Object.FindFirstObjectByType<AudioListener>()) court.AddComponent<AudioListener>();
            var room = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/"+(arenaOverride ?? Rooms[kind])+".prefab"),court.transform);
            string type = kind==0 ? "MrCuddlesEncounter" : kind==1 ? "NoSignalEncounter" : "Stage04BossEncounter";
            encounter = room.GetComponentsInChildren<MonoBehaviour>(true).Single(x=>x && x.GetType().Name==type);
            boss = kind<2 ? (Component)Field(encounter,"boss") : encounter;
            hp = (Component)Read(encounter,"Health");
            player = new GameObject("Test player").AddComponent(Game("Health"));
            player.transform.SetParent(court.transform);
            player.transform.position = new Vector3(0,.04f,-3.5f);
            Call(player,"Configure",100f,0f);
            if (capsule)
            {
                var physical = player.gameObject.AddComponent<CapsuleCollider>();
                physical.radius=.28f;
                physical.height=1.7f;
                physical.center=Vector3.up*.86f;
                Physics.SyncTransforms();
            }
            pool = new GameObject("Pool").AddComponent(Game("ProjectilePool"));
            pool.transform.SetParent(court.transform);
            Call(encounter,"Begin",player.transform,pool,new Bounds(Vector3.zero,new Vector3(16,6,12)),3);
            Set(encounter,kind<2 ? "fightAt" : "introEnd",Time.time-1);
            Assert.IsTrue((bool)Call(encounter,"FinishIntro"));
            if (kind<2) Set(boss,kind==0 ? "<Phase>k__BackingField" : "<Channel>k__BackingField",2);
            else
            {
                Set(boss,"phase",1);
                Set(boss,"offset",kind==4 ? 3 : 2);
            }
        }

        [UnityTest]
        public IEnumerator BossLabOpensAllSixRealArenasAndPlaysChosenThirdPhaseAttack()
        {
            const string scenePath = "Assets/_Game/Scenes/Development/BossAttackLab.unity";
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath), Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == scenePath && s.enabled), Is.False);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            var labType = Type.GetType("FamilyPortrait.Childhood.BossAttackLab, Assembly-CSharp", true);
            var lab = (Component)Object.FindFirstObjectByType(labType);
            Assert.That(lab, Is.Not.Null);
            var runType = Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true);
            Assert.That(Object.FindFirstObjectByType(runType), Is.Null, "The laboratory is not a campaign run.");
            int[] attacks = { 7, 4, 3, 1, 1, 2 }; // inhale, raster, stitch, thread, mirror fan, waves
            for (int kind = 0; kind < attacks.Length; kind++)
            {
                Call(lab, "SelectBoss", kind, 3);
                Time.timeScale = 4f;
                yield return Until(() => (bool)Read(lab, "Ready"));
                Assert.That(Read(lab, "CurrentPhase"), Is.EqualTo(3), "Actual boss phase");
                Assert.That((bool)Call(lab, "PlayAttack", attacks[kind]), Is.True, "Manual attack " + kind);
                Assert.That((bool)Read(lab, "Ready"), Is.False);
                yield return Until(() => (bool)Read(lab, "Ready"));
                // The normal attack cycle must not start another move by itself.
                yield return new WaitForSeconds(1.3f);
                Assert.That((bool)Read(lab, "Ready"), Is.True);
            }
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator CrossStitchesAndRetraceAreLockedDodgeableAndDoNotStack()
        {
            for (int kind=0; kind<2; kind++)
            for (int dodge=0; dodge<2; dodge++)
            {
                Begin(kind);
                yield return Until(()=>Field(boss,"state").ToString()=="Warn");
                Assert.AreEqual(kind==0 ? "Stitch" : "Scan",Field(boss,kind==0 ? "move" : "mode").ToString());
                Assert.AreEqual(100f,Read(player,"Current"));
                if (dodge==1) player.transform.position = new Vector3(5.5f,.03f,-3.5f);
                yield return Until(()=>Field(boss,"state").ToString()==(kind==0 ? "Rest" : "Recover"));
                Assert.AreEqual(99f+dodge,Read(player,"Current"),Rooms[kind]);
                Object.Destroy(court);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator BearGrabsAtCapsuleContactAndDoesNotSkipItsCollapse()
        {
            Begin(0,capsule:true);
            Set(boss,"seedOffset",2);
            yield return Until(()=>Field(boss,"state").ToString()=="Rest");
            Assert.AreEqual("Hug",Field(boss,"move").ToString());
            Assert.AreEqual(99f,Read(player,"Current"));
            // Simulate a lethal hit between the movement and presentation callbacks.
            Set(boss,"poseAge",1.3f);
            Assert.IsTrue((bool)Call(hp,"ApplyDamage",2000f,Vector3.zero,player.gameObject));
            Call(boss,"LateUpdate");
            Assert.IsTrue(((Transform)Field(boss,"visual")).gameObject.activeSelf);
            yield return Until(()=>(bool)Read(encounter,"Cleared"));
            Assert.IsFalse(((Transform)Field(boss,"visual")).gameObject.activeSelf);
            Assert.AreEqual(99f,Read(player,"Current"));
        }

        [UnityTest]
        public IEnumerator AllBearAttacksTurnTowardsTheirLockedDirection()
        {
            Begin(0);
            Time.timeScale=3f;
            Set(boss,"<PreviewLabHold>k__BackingField",true);
            Set(boss,"<Phase>k__BackingField",3);
            var head = boss.GetComponentsInChildren<Transform>().Single(x=>x.name=="Head");
            foreach (var move in Enum.GetValues(Field(boss,"move").GetType()))
            {
                yield return Until(()=>(bool)Read(boss,"PreviewLabReady"));
                player.transform.position = boss.transform.position-boss.transform.forward*3.1f;
                Assert.IsTrue((bool)Call(boss,"PreviewLabAttack",move));
                yield return Until(()=>Field(boss,"state").ToString()=="Attack");
                var heading = (Vector3)Field(boss,"aim");
                Assert.That(Vector3.Dot(boss.transform.forward,heading),Is.GreaterThan(.999f),move.ToString());
                yield return null;
                Assert.That(Vector3.Dot(head.forward,heading),Is.GreaterThan(.45f),move.ToString());
            }
        }

        [UnityTest]
        public IEnumerator BearTurnsItsBodyBeforeTakeoffAndFacesTheClampedRebound()
        {
            Begin(0);
            Set(boss,"<PreviewLabHold>k__BackingField",true);
            Set(boss,"<HardPatterns>k__BackingField",true);
            yield return Until(()=>(bool)Read(boss,"PreviewLabReady"));
            var head = boss.GetComponentsInChildren<Transform>().Single(x=>x.name=="Head");
            var chest = boss.GetComponentsInChildren<Transform>().Single(x=>x.name=="Torso");
            Vector3 behind = -boss.transform.forward;
            player.transform.position = boss.transform.position+behind*3.5f;
            var leap=Enum.Parse(Field(boss,"move").GetType(),"Leap");
            Assert.IsTrue((bool)Call(boss,"PreviewLabAttack",leap));
            for (int jump=0;jump<2;jump++)
            {
                yield return Until(()=>Field(boss,"state").ToString()=="Attack");
                var heading = Vector3.ProjectOnPlane((Vector3)Field(boss,"locked")-
                    (Vector3)Field(boss,"origin"),Vector3.up).normalized;
                Assert.That(Vector3.Dot(boss.transform.forward,heading),Is.GreaterThan(.999f));
                if (jump==0)
                {
                    Assert.That(Vector3.Dot(behind,heading),Is.GreaterThan(.999f));
                    // Move off axis during flight. The second landing is clipped by a wall.
                    player.transform.position=new Vector3(3.6f,.03f,5.9f);
                }
                yield return Until(()=>(float)Field(boss,"poseAge")>.23f);
                Assert.That(Vector3.Dot(head.forward,heading),Is.GreaterThan(.7f));
                Assert.That(Vector3.Dot(chest.forward,heading),Is.GreaterThan(.7f));
                yield return Until(()=>Field(boss,"state").ToString()=="Rest");
            }
        }

        [UnityTest]
        public IEnumerator YarnAndCarouselHaveGapsAndNeverStackHits()
        {
            for (int move=4;move<=5;move++)
            for (int dodge=0;dodge<=1;dodge++)
            {
                Begin(0);
                Set(boss,"index",move-3); // seed 3, phase II
                yield return Until(()=>Field(boss,"state").ToString()=="Warn");
                Assert.AreEqual(move==4 ? "Carousel" : "Yarn",Field(boss,"move").ToString());
                var start=(Vector3)Field(boss,"origin");
                var aim=(Vector3)Field(boss,"aim");
                if (dodge==1)
                    player.transform.position=start+(move==4 ? aim*1.72f :
                        Quaternion.AngleAxis(16,Vector3.up)*aim*4.6f);
                yield return Until(()=>Field(boss,"state").ToString()=="Attack");
                Assert.AreEqual(100f,Read(player,"Current"));
                yield return Until(()=>Field(boss,"state").ToString()=="Rest");
                Assert.AreEqual(99f+dodge,Read(player,"Current"),"Pattern "+move+", dodge "+dodge);
                Object.Destroy(court);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator FinalPhaseButtonCanHitOnEitherPassButOnlyOnce()
        {
            for (int attempt=0;attempt<3;attempt++)
            {
                Begin(0);
                Assert.IsTrue((bool)Call(hp,"ApplyDamage",(float)Read(hp,"Max")*.81f,Vector3.zero,player.gameObject));
                yield return Until(()=>Field(boss,"state").ToString()=="Warn");
                Assert.AreEqual("Button",Field(boss,"move").ToString());
                Assert.AreEqual(3,Read(boss,"Phase"));
                Vector3 spot=player.transform.position;
                if (attempt!=0) player.transform.position=spot+Vector3.right*3;
                yield return Until(()=>(bool)Field(boss,"second"));
                Assert.AreEqual(attempt==0 ? 99f : 100f,Read(player,"Current"));
                if (attempt==1) player.transform.position=spot;
                yield return Until(()=>Field(boss,"state").ToString()=="Rest");
                Assert.AreEqual(attempt==2 ? 100f : 99f,Read(player,"Current"));
                Object.Destroy(court);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SecondFloorRepliesUseTheLockedAttackAndFinishBeforeRecovery()
        {
            for (int kind=2; kind<5; kind++)
            {
                Begin(kind);
                // Open directly on the phase-II reply move in all three actual wheels.
                // Puppet's offset 2 is Pendulum, a preceding attack that can already hit Adam.
                var attackFor = boss.GetType().GetMethod("AttackFor", Flags | BindingFlags.Static);
                int opener = Enumerable.Range(0, 5).First(index =>
                    (int)attackFor.Invoke(null, new object[] { kind-2, 1, index }) == 0);
                Set(boss,"offset",opener);
                yield return Until(()=>(int)Field(boss,"attack")>=0);
                Assert.AreEqual(0,Field(boss,"attack"),Rooms[kind]);
                Assert.IsTrue((bool)Field(boss,"hasFollow"),Rooms[kind]);
                Assert.AreEqual(100f,Read(player,"Current"),"No earlier attack damaged Adam: "+Rooms[kind]);
                // Capture every locked lane, not just the first one; the physical
                // heel drop extends beyond the guest's rush endpoint.
                var lanes = (Array)Field(boss,"lanes");
                var locked = lanes.Cast<object>().Take((int)Field(boss,"laneCount")).ToArray();
                var start = (Vector3)Field(locked[0],"From");
                var promised = (Vector3)Field(locked[0],"To");
                var originalTarget = player.transform.position;
                var heading = (Vector3)Field(boss,"facing");
                var heel = promised + heading*.46f;
                float FlatDistance(Vector3 a, Vector3 b) =>
                    Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
                float LaneDistance(Vector3 p, object lane)
                {
                    Vector3 a = (Vector3)Field(lane,"From"), b = (Vector3)Field(lane,"To");
                    Vector3 d = Vector3.ProjectOnPlane(b-a,Vector3.up);
                    float u = Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.000001f,d.sqrMagnitude));
                    return FlatDistance(p,a+d*u);
                }
                bool OutsideLockedContact(Vector3 p) =>
                    locked.All(lane => LaneDistance(p,lane) > (float)Field(lane,"Width")*.5f+.45f) &&
                    (kind != 4 || FlatDistance(p,heel)>1.65f);
                var dodge = new[] { new Vector3(5.5f,.03f,0f), new Vector3(-5.5f,.03f,0f),
                    new Vector3(3f,.03f,2.5f), new Vector3(-3f,.03f,2.5f),
                    new Vector3(0f,.03f,3.8f) }.First(OutsideLockedContact);
                Assert.That(FlatDistance(dodge,originalTarget),Is.GreaterThan(2f));
                player.transform.position = dodge;
                yield return Until(()=>(bool)Field(boss,"followReleased"));
                Assert.AreEqual(0,Field(boss,"attack"),Rooms[kind]);
                // Compare serialized lane values after the second beat to the original lock.
                Assert.That((int)Field(boss,"laneCount"),Is.EqualTo(locked.Length));
                Assert.That(lanes.Cast<object>().Take(locked.Length),Is.EqualTo(locked));
                if (kind==2)
                {
                    Assert.IsTrue((bool)Field(boss,"threadLive"));
                    Assert.That(Field(boss,"threadLane"),
                        Is.EqualTo(locked.Single(lane=>(bool)Field(lane,"Follow"))));
                }
                else if (kind==3)
                {
                    var shots = pool.GetComponentsInChildren(Game("CombatProjectile"),false);
                    var reply = locked.Where(lane => (bool)Field(lane,"Follow")).ToArray();
                    Assert.That(reply.Length,Is.EqualTo(2));
                    Assert.GreaterOrEqual(shots.Length,2);
                    foreach(var lane in reply)
                    {
                        Vector3 fired = Vector3.ProjectOnPlane((Vector3)Field(lane,"To")-
                            (Vector3)Field(lane,"From"),Vector3.up).normalized;
                        Assert.That(shots.Any(shot=>Vector3.Dot((Vector3)Field(shot,"forward"),fired)>.999f),
                            Is.True,"Both mirror reply projectiles follow their original independent axes.");
                    }
                }
                else
                {
                    // The Uninvited's second beat is now a physical heel/hand drop,
                    // not the old volley. Its mark must originate at the locked rush end.
                    Vector3 direction = Vector3.ProjectOnPlane(originalTarget-start,Vector3.up).normalized;
                    Assert.That(Vector3.Distance(promised,start+direction*4.15f),Is.LessThan(.001f));
                    Assert.That(Vector3.Distance(hp.transform.position,promised),Is.LessThan(.001f));
                    var marks = ((Array)Field(boss,"impactMarks")).Cast<object>();
                    Assert.That(marks.Any(mark => Field(mark,"Kind").ToString()=="Summon" &&
                        (float)Field(mark,"Length") > 0f &&
                        Vector3.Distance((Vector3)Field(mark,"Position"),heel)<.001f),Is.True);
                }
                yield return Until(()=>(int)Field(boss,"attack")==-1);
                Assert.IsFalse((bool)Field(boss,"threadLive"));
                Assert.AreEqual(100f,Read(player,"Current"),"Original locked attack is dodgeable: "+Rooms[kind]);
                Object.Destroy(court);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator FirstFloorFatalHitLeavesOnlyNonBlockingRemains()
        {
            // Exercise the first-floor arena prefabs directly, not their reused
            // Chapter II counterparts. Their common boss models still must shatter.
            yield return CheckFatalHit(0, 2, true);
        }

        [UnityTest]
        public IEnumerator FatalHitCancelsTheReturnAndLeavesOnlyNonBlockingRemains()
        {
            // Preserve coverage of all five arenas, but the Puppet Master has
            // physically detached carved parts rather than a temporary fracture skin.
            yield return CheckFatalHit(0, Rooms.Length, false);
        }

        private IEnumerator CheckFatalHit(int first, int end, bool firstFloor)
        {
            // This test checks the full-detail presentation contract. Actual
            // gameplay cleanup remains mandatory even at reduced effects density.
            var effects = Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp",true)
                .GetProperty("EffectsIntensity", BindingFlags.Public | BindingFlags.Static);
            float previousEffects = (float)effects.GetValue(null);
            effects.SetValue(null,1f);
            try
            {
                for (int kind=first; kind<end; kind++)
                {
                    string arena = firstFloor
                        ? kind==0 ? "ChildhoodI/Rooms/mr-cuddles-arena" : "ChildhoodI/Rooms/no-signal-arena"
                        : Rooms[kind];
                    Begin(kind, arenaOverride:arena);
                    Debug.Log("[Finale diagnostic] "+arena);
                    if (kind<2)
                        yield return Until(()=>Field(boss,"state").ToString()=="Attack");
                    else
                    {
                        yield return Until(()=>(bool)Field(boss,"impact"));
                        Assert.AreEqual(0,Field(boss,"attack"),arena);
                        Assert.IsTrue((bool)Field(boss,"hasFollow"),arena);
                    }
                    float before = (float)Read(player,"Current");
                    Time.timeScale = 1;
                    Assert.IsTrue((bool)Call(hp,"ApplyDamage",2000f,Vector3.zero,player.gameObject),arena);
                    Assert.IsFalse((bool)Read(hp,"DamageEnabled"),arena);
                    Assert.IsFalse(hp.GetComponent<Collider>().enabled,arena);
                    var reward = (Component)Read(encounter,"Reward");
                    var exit = (GameObject)Field(encounter,"exit");
                    var finale = Field(boss,"finale");
                    var body = (Transform)Field(finale,"body");
                    Assert.IsNotNull(body,arena);
                    // Capture the exact authored rigid carvings before the Puppet
                    // Master moves them beneath individual released pivots.
                    var carvings = kind==2 ? body.GetComponentsInChildren<MeshFilter>()
                        .Where(x=>x.name.StartsWith("Skin_")).ToArray() : Array.Empty<MeshFilter>();
                    var carvingMeshes = carvings.Select(x=>x.sharedMesh).ToArray();
                    yield return Until(()=>(bool)Field(finale,"broken"));
                    Assert.IsFalse(reward.gameObject.activeSelf || exit.activeSelf,arena);
                    Assert.IsFalse(body.gameObject.activeSelf,arena);
                    var root = (Transform)Field(finale,"root");
                    var shards = root.GetComponentInChildren<SkinnedMeshRenderer>();
                    Transform[] joints;
                    if (kind==2)
                    {
                        Assert.IsNull(shards,arena+" deliberately uses rigid carved fragments");
                        Assert.That(carvings.Length,Is.GreaterThan(0),arena);
                        Assert.That(carvings.Sum(x=>x.sharedMesh.vertexCount),Is.GreaterThan(100),arena);
                        foreach (var carving in carvings)
                        {
                            Assert.IsTrue(carving.gameObject.activeInHierarchy,arena);
                            Assert.IsTrue(carving.transform.parent.name.StartsWith("Released "),arena);
                            Assert.AreSame(root,carving.transform.parent.parent,arena);
                        }
                        joints=carvings.Select(x=>x.transform.parent).ToArray();
                        CollectionAssert.AreEqual(carvingMeshes,carvings.Select(x=>x.sharedMesh).ToArray(),arena);
                    }
                    else
                    {
                        Assert.IsNotNull(shards,arena);
                        Assert.Greater(shards.sharedMesh.vertexCount,100,arena);
                        Assert.IsNotEmpty(shards.bones,arena);
                        joints=shards.bones;
                    }
                    var pose=joints.Select(x=>x.localPosition).ToArray();
                    var rotations=joints.Select(x=>x.localRotation).ToArray();
                    Time.timeScale = 0;
                    yield return null;
                    yield return null;
                    CollectionAssert.AreEqual(pose,joints.Select(x=>x.localPosition).ToArray(),arena);
                    CollectionAssert.AreEqual(rotations,joints.Select(x=>x.localRotation).ToArray(),arena);
                    Time.timeScale = 2;
                    yield return Until(()=>(bool)Read(encounter,"Cleared"));
                    yield return null;
                    Assert.IsTrue(reward.gameObject.activeSelf && exit.activeSelf,arena);
                    if (kind==2)
                    {
                        // The released authored pieces are the final scenery,
                        // not transient characters waiting to be destroyed.
                        Assert.IsTrue(carvings.All(x=>x && x.gameObject.activeInHierarchy),arena);
                        CollectionAssert.AreEqual(carvingMeshes,carvings.Select(x=>x.sharedMesh).ToArray(),arena);
                    }
                    else Assert.IsFalse(shards,arena);
                    Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true),arena);
                    Assert.Greater(root.GetComponent<MeshFilter>().sharedMesh.vertexCount,0,arena);
                    Assert.IsEmpty(pool.GetComponentsInChildren(Game("CombatProjectile"),false),arena);
                    Assert.AreEqual(before,Read(player,"Current"),arena);
                    Debug.Log("[Finale diagnostic] PASS "+arena);
                    Object.Destroy(court);
                    yield return null;
                }
            }
            finally { effects.SetValue(null,previousEffects); }
        }

    }
}
#endif

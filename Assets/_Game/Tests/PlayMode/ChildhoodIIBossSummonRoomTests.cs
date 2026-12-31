#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIBossSummonRoomTests
    {
        private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        private const string Resource="ChildhoodIIBossSummons/";
        private static Type Art=>Type.GetType("FamilyPortrait.Childhood.Stage04BossMinionArt, Assembly-CSharp",true);
        private static T Prop<T>(object target,string name)=>(T)target.GetType().GetProperty(name,Flags).GetValue(target);
        private static object Call(Component target,string name,params object[] args)=>target.GetType().GetMethod(name,Flags).Invoke(target,args);
        private Gamepad pad;
        private InputSettings.BackgroundBehavior prior;

        [SetUp]
        public void RouteInput()
        {
            prior=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator Leave()
        {
            SessionState.EraseBool("FamilyPortrait.FloorPreview.HasSeed");
            SessionState.EraseInt("FamilyPortrait.FloorPreview.CampaignFloor");
            SessionState.EraseBool("FamilyPortrait.TestSingleFloor");
            SessionState.EraseInt("FamilyPortrait.FloorPreview.EncounterVersion");
            SessionState.EraseInt(ChildhoodBossPool.PreviewOverrideKey);
            InputSystem.settings.backgroundBehavior=prior;
            if(pad!=null)InputSystem.RemoveDevice(pad);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        private static bool OpensWithSummon(int seed,int variant)
        {
            uint entropy=unchecked((uint)seed^(0xDA9554BFu+(uint)variant*0x9E3779B9u));
            entropy^=entropy>>16;entropy=unchecked(entropy*0x7FEB352Du);
            return entropy%20u%4u==3u;
        }

        [UnityTest,Timeout(180000)]
        public IEnumerator ApprovedModelsAppearDuringRealBossSummonsThenClearOnVictory()
        {
            var ids=new[]{"ch2-puppet-master","ch2-other-me","ch2-uninvited"};
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var output=System.Environment.GetEnvironmentVariable("FP_CH2_SUMMON_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(output))System.IO.Directory.CreateDirectory(output);
            for(int kind=0;kind<=2;kind+=2)
            {
                var bossId=ids[kind];int seed=Enumerable.Range(1,512).First(value=>
                {
                    var room=FloorGenerator.Generate(config,value,t=>ids.Contains(t.Identifier),FloorModifier.None,true).Rooms.Single(r=>r.Kind==RoomKind.Boss);
                    return room.Template.Identifier==bossId&&OpensWithSummon(room.ContentSeed,kind);
                });
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                SessionState.SetInt("FamilyPortrait.FloorPreview.Seed",seed);
                SessionState.SetInt("FamilyPortrait.FloorPreview.EncounterVersion",-1);
                SessionState.SetInt(FloorModifierRules.PreviewOverrideKey,0);
                SessionState.SetBool(RoomFormatPlan.PreviewLegacyKey,false);
                SessionState.SetBool("FamilyPortrait.FloorPreview.HasSeed",true);
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity",new LoadSceneParameters(LoadSceneMode.Single));
                pad=InputSystem.AddDevice<Gamepad>();yield return null;
                var run=(Component)Object.FindFirstObjectByType(Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp",true));
                var session=Prop<Component>(run,"Floor");var player=Prop<Component>(run,"Player");
                var layout=Prop<FloorLayout>(session,"Layout");var room=layout.Rooms.Single(r=>r.Kind==RoomKind.Boss);
                Assert.That(room.Template.Identifier,Is.EqualTo(bossId));
                Assert.That(Call(session,"PreviewEnterBoss",false),Is.EqualTo(true));
                var current=Prop<Component>(run,"CurrentRoom");
                var boss=Prop<Component>(current,"Boss");
                var playerHp=player.GetComponent(Type.GetType("FamilyPortrait.Combat.Health, Assembly-CSharp",true));
                // Test-only survival allowance: does not modify the boss clock, targeting or attack wheel.
                playerHp.GetType().GetProperty("DamageEnabled").SetValue(playerHp,false);
                float until=Time.realtimeSinceStartup+30f;
                Component[] models=Array.Empty<Component>();
                while(Time.realtimeSinceStartup<until)
                {
                    models=boss.GetComponentsInChildren(Art,false);
                    if(models.Length==2&&Mathf.Abs(Camera.main.transform.eulerAngles.x-52f)<.1f&&
                        models.All(m=>m.GetComponentsInChildren<MeshRenderer>().Any(r=>r.sharedMaterials.All(mat=>mat.GetFloat("_Surface")==0))))
                        break;
                    yield return null;
                }
                Assert.That(models.Length,Is.EqualTo(2),bossId+" two real deployed attacks");
                Assert.That(Camera.main.transform.eulerAngles.x,Is.EqualTo(52f).Within(.1f));
                foreach(var model in models)
                {
                    var filters=model.GetComponentsInChildren<MeshFilter>();
                    Assert.That(filters.Length,Is.EqualTo(5));
                    Assert.That(filters.All(m=>Resources.Load<Mesh>(Resource+m.sharedMesh.name)==m.sharedMesh),Is.True);
                    Assert.That(filters.Sum(m=>Enumerable.Range(0,m.sharedMesh.subMeshCount).Sum(i=>(long)m.sharedMesh.GetIndexCount(i)/3)),Is.EqualTo(kind==0?13172:5008));
                    Assert.That(model.GetComponentsInChildren<Collider>(),Is.Empty);
                    Assert.That(model.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterials.All(m=>m.shader.name=="Universal Render Pipeline/Lit"&&!ShaderUtil.ShaderHasError(m.shader))),Is.True);
                }
                if(!string.IsNullOrEmpty(output))
                {
                    // Capture the active gameplay camera unchanged, as the real attack evolves.
                    int frames=0;
                    while(frames<3&&models.All(x=>x.gameObject.activeInHierarchy))
                    {
                        SchoolRoomPresentationPlayModeTests.Capture(Camera.main,System.IO.Path.Combine(output,bossId+"-live-"+frames+".png"));
                        frames++;yield return new WaitForSecondsRealtime(.06f);
                    }
                    Assert.That(frames,Is.Positive);
                }
                Debug.Log($"FP_SUMMON_LIVE {bossId} seed={seed} contentSeed={room.ContentSeed} cam={Camera.main.transform.eulerAngles.x} two models={models.Length}");
                var hp=Prop<Component>(boss,"Health");
                Assert.That(Call(hp,"ApplyDamage",1000f,Vector3.zero,player.gameObject),Is.EqualTo(true));
                Assert.That(models.All(m=>!m.gameObject.activeSelf),Is.True);
                until=Time.realtimeSinceStartup+25f;
                while(!Prop<bool>(boss,"Cleared")&&Time.realtimeSinceStartup<until)yield return null;
                Assert.That(Prop<bool>(boss,"Cleared"),Is.True);
                Assert.That(models.All(m=>!m.gameObject.activeSelf),Is.True);
                playerHp.GetType().GetProperty("DamageEnabled").SetValue(playerHp,true);
                InputSystem.RemoveDevice(pad);pad=null;
            }
        }
    }
}
#endif

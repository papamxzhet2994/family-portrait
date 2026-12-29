using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class MainRunRewardsPlayModeTests
    {
        private Gamepad pad;
        private const string TestRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private string testDirectory, previousRoot;
        private InputSettings.BackgroundBehavior background;

        [SetUp]
        public void SetUp()
        {
            previousRoot = System.Environment.GetEnvironmentVariable(TestRoot);
            testDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FP-Rewards-" + Guid.NewGuid().ToString("N"));
            System.Environment.SetEnvironmentVariable(TestRoot, testDirectory);
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static Component Find(string name) => (Component)UnityEngine.Object.FindFirstObjectByType(GameType(name));
        private static object Read(object obj, string name) => obj.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(obj);
        private static object Field(object obj, string name) => obj.GetType().GetField(name,Hidden).GetValue(obj);
        private static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name).Invoke(obj,args);

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (pad != null && pad.added)
                InputSystem.RemoveDevice(pad);
            pad = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable(TestRoot, previousRoot);
            InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseInt(FloorModifierRules.PreviewOverrideKey);
            UnityEditor.SessionState.EraseBool(RoomFormatPlan.PreviewLegacyKey);
            UnityEditor.SessionState.EraseBool("FamilyPortrait.FloorPreview.HasSeed");
            UnityEditor.SessionState.EraseInt("FamilyPortrait.FloorPreview.Seed");
#endif
            if (System.IO.Directory.Exists(testDirectory))
                System.IO.Directory.Delete(testDirectory, recursive: true);
        }

        private static string ExpectedReward(Component floor, FloorRoom room, bool treasure)
        {
            object reward = floor.GetType().GetMethod("PickModifiedReward", Hidden)
                .Invoke(floor, new object[] { room, treasure });
            Assert.That(reward, Is.Not.Null);
            return (string)Read(reward, "ItemId");
        }

        [UnityTest]
        public IEnumerator NewGameThroughRealDoorTriggersAwardsItemsAndShowsThemInPause()
        {
            Component run = null;
            yield return StartRun(16,value=>run=value);
            var floor = (Component)Read(run,"Floor");
            var player = (Component)Read(run,"Player");
            var layout = (FloorLayout)Read(floor,"Layout");
            var combat = layout.Rooms.Where(room=>room.Kind==RoomKind.Combat)
                .OrderBy(room=>room.Depth).ThenBy(room=>room.Id).First();
            var treasure = layout.Rooms.Single(room=>room.Kind==RoomKind.Treasure);
            Assert.That(((FloorRoom)Read(floor,"Current")).Kind,Is.EqualTo(RoomKind.Start));
            string expectedCombat = ExpectedReward(floor, combat, false);
            yield return Go(run,floor,player,layout,combat);

            Assert.That(Call(floor,"HasUnclaimedReward",combat),Is.EqualTo(false));
            yield return Clear(run);
            Assert.That(Call(floor,"HasUnclaimedReward",combat),Is.EqualTo(true));
            string combatItem=null;
            yield return Take(run,floor,player,false,id=>combatItem=id);
            Assert.That(Call(floor,"HasUnclaimedReward",combat),Is.EqualTo(false),"The amber marker clears after pickup.");

            string expectedTreasure = ExpectedReward(floor, treasure, true);
            yield return Go(run,floor,player,layout,treasure);
            Assert.That(Call(floor,"HasUnclaimedReward",treasure),Is.EqualTo(true));
            string treasureItem=null;
            yield return Take(run,floor,player,true,id=>treasureItem=id);
            Assert.That(Call(floor,"HasUnclaimedReward",treasure),Is.EqualTo(true),"The original microphone is still in the room.");
            Assert.That(combatItem, Is.EqualTo(expectedCombat));
            Assert.That(treasureItem, Is.EqualTo(expectedTreasure));
            Assert.That(combatItem,Is.Not.Null.And.Not.EqualTo(treasureItem));
            Queue(GamepadButton.Start);
            yield return Until(() => (bool)Read(run,"Paused"),"Start opens the normal pause menu.");
            yield return null;
            var page=GameObject.Find("Run items");
            Assert.That(page,Is.Not.Null);
            Assert.That(page.transform.Find("Run item viewport/Run item rows/"+combatItem),Is.Not.Null);
            Assert.That(page.transform.Find("Run item viewport/Run item rows/"+treasureItem),Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator RegularRunBreaksCardboardAndRetainsSwitchedTelevisionOnReturn()
        {
#if UNITY_EDITOR
            var config=UnityEditor.AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int seed=Enumerable.Range(1,256).First(value=>
            {
                var layout=FloorGenerator.Generate(config,value);
                return layout.Rooms.Any(room=>room.Template.Identifier.StartsWith("storage-",StringComparison.Ordinal)) &&
                    layout.Rooms.Any(room=>room.Template.Identifier.StartsWith("televisions-",StringComparison.Ordinal));
            });
            Debug.Log("Childhood props navigation seed: "+seed);
            Component run=null;
            yield return StartRun(seed,value=>run=value);
            var floor=(Component)Read(run,"Floor");
            var player=(Component)Read(run,"Player");
            var layout=(FloorLayout)Read(floor,"Layout");
            var storage=layout.Rooms.First(room=>room.Template.Identifier.StartsWith("storage-",StringComparison.Ordinal));
            var tvRoom=layout.Rooms.First(room=>room.Template.Identifier.StartsWith("televisions-",StringComparison.Ordinal));

            yield return Go(run,floor,player,layout,storage);
            yield return Clear(run);
            var roomInstance=(Component)Read(run,"CurrentRoom");
            var cardboard=roomInstance.GetComponentsInChildren(GameType("FamilyPortrait.Combat.BreakableTarget"),true)
                .Single(box=>box.name.Contains("KenneyClosedBox"));
            var intact=(GameObject)Field(cardboard,"intact");
            var debris=(GameObject)Field(cardboard,"broken");
            var obstruction=(Collider)Field(cardboard,"obstruction");
            var hp=cardboard.GetComponent(GameType("FamilyPortrait.Combat.Health"));
            Assert.That(intact.activeSelf && obstruction.enabled && !debris.activeSelf,Is.True);
            var authoredBox=intact.transform.Find("Authored storage and paper visual");
            Assert.That(authoredBox,Is.Not.Null,"The updated intact box must be used in the actual room.");
            Assert.That(authoredBox.gameObject.activeInHierarchy,Is.True);
            Vector3 center=obstruction.bounds.center;
            Put(player,new Vector3(center.x+2.10f,.03f,center.z));
            var view=(Camera)Field(player,"aimCamera");
            Vector3 right=Vector3.ProjectOnPlane(view.transform.right,Vector3.up).normalized;
            var aim=new Vector2(Vector3.Dot(Vector3.left,right),Vector3.Dot(Vector3.left,Vector3.Cross(right,Vector3.up)));
            InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=aim,rightTrigger=1f});
            yield return Until(() => (float)Read(hp,"Current") < (float)Read(hp,"Max"),
                "Adam's primary attack hits a real room prop through the projectile collider.");
            Assert.That(intact.activeSelf && obstruction.enabled,Is.True,"The first wave doesn't break a full box.");
            yield return Until(() => debris.activeSelf,"A second scream breaks the box.");
            Queue();
            Assert.That(!intact.activeSelf && !obstruction.enabled,Is.True);
            Assert.That(authoredBox.gameObject.activeInHierarchy,Is.False);
            Assert.That(debris.GetComponentsInChildren<Collider>(),Is.Empty);
            Assert.That(debris.GetComponentsInChildren<Rigidbody>(),Is.Empty);

            yield return Go(run,floor,player,layout,tvRoom);
            var television=((Component)Read(run,"CurrentRoom"))
                .GetComponentsInChildren(GameType("FamilyPortrait.Environment.ChildhoodTelevision"),true).First();
            var screen=(GameObject)Field(television,"picture");
            var spill=(Light)Field(television,"spill");
            Assert.That(Field(television,"switchClick"),Is.Not.Null);
            void NearTelevision()
            {
                Vector3 front=television.transform.position-television.transform.forward*1.25f;
                Put(player,new Vector3(front.x,.03f,front.z));
            }

            NearTelevision();
            yield return null;
            Assert.That(Read(run,"NearbyPropAction"),Is.EqualTo(string.Empty),"No prompt during combat.");
            Queue(GamepadButton.South);
            yield return null;
            Assert.That(screen.activeSelf,Is.False);
            Queue();
            yield return Clear(run);
            NearTelevision();
            yield return Until(() => !string.IsNullOrEmpty((string)Read(run,"NearbyPropAction")),"TV action appears after clearing.");
            yield return null;
            Assert.That(((Text)Field(Find("FamilyPortrait.Childhood.Stage02Hud"),"pickupAction")).text,
                Is.EqualTo(Read(television,"ActionLabel")));
            Queue(GamepadButton.South);
            yield return Until(() => screen.activeSelf && spill.enabled,"Ordinary interaction powers the CRT and light.");
            CaptureProp(screen.transform,television.transform);
            Queue();
            yield return null;

            yield return Go(run,floor,player,layout,storage);
            Assert.That(debris.activeInHierarchy && !intact.activeSelf && !obstruction.enabled,Is.True,
                "Broken state persists after a real door traversal.");
            yield return Go(run,floor,player,layout,tvRoom);
            Assert.That(screen.activeInHierarchy && spill.enabled,Is.True,"The selected channel persists on revisit.");
            NearTelevision();
            Queue(GamepadButton.South);
            yield return Until(() => !screen.activeSelf && !spill.enabled,"The player can switch the set off again.");
#else
            Assert.Ignore("The desktop test selects a reproducible floor seed in the Unity Editor.");
            yield break;
#endif
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PiggyBanksBlockWalkingScatterCoinsAndPreserveRewardOnContinue()
        {
#if UNITY_EDITOR
            var config=UnityEditor.AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int Baseline(FloorRoom room)
            {
                uint key=unchecked((uint)room.ContentSeed*0x846CA68Bu);
                uint roll=(key^(key>>16))%6u;
                return roll<1u?0:roll==1u?1:2;
            }
            // Exercise both bank templates, including a real empty one. Pick an
            // ordinary accessible combat room without a conditional route lock.
            var examples=new[] {
                (template:"storage-paper",reward:1,capped:false),
                (template:"storage-stacks",reward:2,capped:false),
                (template:"storage-paper",reward:0,capped:false),
                (template:"storage-stacks",reward:2,capped:true)
            };
            foreach(var example in examples)
            {
                int seed=Enumerable.Range(1,512).First(value=>
                {
                    var plan=FloorGenerator.Generate(config,value);
                    return plan.Rooms.Any(room=>room.Kind==RoomKind.Combat &&
                        room.Template.Identifier==example.template && Baseline(room)==example.reward &&
                        room.Id!=plan.Routes.GatedRoomId && room.Id!=plan.Routes.ConditionalRoomId &&
                        room.Id!=plan.Routes.PostBossRoomId);
                });
                Component run=null;
                yield return StartRun(seed,value=>run=value);
                var floor=(Component)Read(run,"Floor");
                var player=(Component)Read(run,"Player");
                var layout=(FloorLayout)Read(floor,"Layout");
                var storage=layout.Rooms.First(room=>room.Kind==RoomKind.Combat &&
                    room.Template.Identifier==example.template && Baseline(room)==example.reward &&
                    room.Id!=layout.Routes.GatedRoomId && room.Id!=layout.Routes.ConditionalRoomId &&
                    room.Id!=layout.Routes.PostBossRoomId);
                var path=Path(layout,(FloorRoom)Read(floor,"Current"),storage);
                var previous=(FloorRoom)Read(floor,"Current");
                foreach(var direction in path)
                {
                    Assert.That(layout.TryGetNeighbor(previous,direction,out var next),Is.True);
                    if(next==storage) break;
                    previous=next;
                }
                yield return Go(run,floor,player,layout,storage);
                yield return Clear(run);
                var instance=(Component)Read(run,"CurrentRoom");
                var bank=instance.GetComponentsInChildren(GameType("FamilyPortrait.Combat.BreakableTarget"),true)
                    .Single(c=>c.name=="Ceramic piggy bank");
                var intact=(GameObject)Field(bank,"intact");
                var broken=(GameObject)Field(bank,"broken");
                var upper=(BoxCollider)Field(bank,"obstruction");
                var table=bank.transform.Find("Piggy bank table support").GetComponent<BoxCollider>();
                var hp=bank.GetComponent(GameType("FamilyPortrait.Combat.Health"));
                Assert.That(Read(hp,"Max"),Is.EqualTo(2f));
                Assert.That(intact.activeSelf&&!broken.activeSelf&&upper.enabled&&!upper.isTrigger&&
                    table.enabled&&!table.isTrigger,Is.True);
                int solid=LayerMask.GetMask("EnvironmentSolid");
                var capsule=player.GetComponent<CharacterController>();
                Physics.SyncTransforms();
                Vector3 center=bank.transform.position;
                Vector3 heading=Vector3.zero, approach=Vector3.zero;
                foreach(Vector3 side in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left})
                {
                    var point=center+side*1.65f;
                    point.y=.03f;
                    Vector3 middle=point+capsule.transform.TransformVector(capsule.center);
                    float axial=Mathf.Max(0f,capsule.height*.5f-capsule.radius);
                    Vector3 a=middle+Vector3.up*axial,b=middle-Vector3.up*axial;
                    if(Physics.CheckCapsule(a,b,capsule.radius*.95f,solid,QueryTriggerInteraction.Ignore))
                        continue;
                    var first=Physics.CapsuleCastAll(a,b,capsule.radius*.95f,-side,2f,solid,QueryTriggerInteraction.Ignore)
                        .OrderBy(hit=>hit.distance).FirstOrDefault();
                    if(first.collider==null||!first.collider.transform.IsChildOf(bank.transform)) continue;
                    if(!Physics.Raycast(point+Vector3.up*.62f,-side,out var shot,2f,solid,QueryTriggerInteraction.Ignore)
                        ||shot.collider!=upper) continue;
                    approach=point;heading=side;break;
                }
                Assert.That(heading,Is.Not.EqualTo(Vector3.zero),"There is a real clear approach to the intact prop.");
                Put(player,approach);
                Physics.SyncTransforms();
                var flags=capsule.Move(-heading*2f);
                Assert.That((flags&CollisionFlags.Sides)!=0,Is.True,"Adam's real controller cannot walk through the intact bank.");
                Assert.That(Vector3.Dot(player.transform.position-center,heading),Is.GreaterThan(.28f));
                Put(player,approach);
                Queue();yield return null;yield return null;
                int cap=(int)Type.GetType("FamilyPortrait.Saving.PlayerSnapshot, FamilyPortrait.RunSaving",true).GetField("CoinLimit").GetRawConstantValue();
                if(example.capped)
                    player.GetType().GetMethod("AddCoins",Hidden).Invoke(player,new object[]{cap});
                if(!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("FP_PIGGY_CAPTURE_DIR")))
                    yield return new WaitForSeconds(.70f); // actual camera settles, no artificial camera move
                string prefix=$"{example.template}-{seed}-{storage.Id}-reward{example.reward}"+(example.capped?"-capped":"");
                CapturePiggyBank(prefix+"-intact");
                int before=(int)Read(player,"Coins");
                int amount=(int)floor.GetType().GetMethod("ModifyOptionalCoins",Hidden)
                    .Invoke(floor,new object[]{Baseline(storage)});
                Assert.That(amount,Is.EqualTo(example.reward),"The audit is in ordinary unmodified economy.");
                if(example.capped) Assert.That(before,Is.EqualTo(cap));
                int expected=Mathf.Min(amount,cap-before);
                var view=(Camera)Field(player,"aimCamera");
                Vector3 right=Vector3.ProjectOnPlane(view.transform.right,Vector3.up).normalized;
                Vector3 aim=-heading;
                Vector2 stick=new(Vector3.Dot(aim,right),Vector3.Dot(aim,Vector3.Cross(right,Vector3.up)));
                InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=stick,rightTrigger=1f});
                yield return Until(()=>broken.activeSelf,"Adam's ordinary scream breaks the live bank.");
                Queue();
                Assert.That(!intact.activeSelf&&!upper.enabled&&table.enabled&&!table.isTrigger,Is.True);
                Assert.That((int)Read(player,"Coins"),Is.EqualTo(before+expected),"The original coin reward is credited once.");
                var audio=Find("FamilyPortrait.Audio.Stage02Audio");
                var clips=((AudioSource[])Field(audio,"voices")).Where(x=>x!=null).Select(x=>x.clip);
                Assert.That(clips.Any(c=>c!=null&&c.name=="ChildhoodPiggyBankBreak"),Is.True,
                    "Material-specific recorded ceramic cue is played on the actual break.");
                var ceramicType=GameType("FamilyPortrait.Environment.PiggyBankCeramicBurst");
                var ceramic=instance.GetComponentInChildren(ceramicType);
                Assert.That(ceramic,Is.Not.Null,"Even a coinless piggy bank fractures into ceramic pieces.");
                var fragments=ceramic.GetComponentsInChildren<MeshFilter>();
                var authored=Resources.Load<GameObject>("ChildhoodPiggyBankArt/Fracture").GetComponentsInChildren<MeshFilter>(true)
                    .Where(x=>x.name.StartsWith("Shard_",StringComparison.Ordinal)).Select(x=>x.sharedMesh).ToArray();
                Assert.That(authored.Length,Is.InRange(8,16));
                Assert.That(fragments.Length,Is.EqualTo(authored.Length));
                Assert.That(fragments.Select(x=>x.sharedMesh).Distinct().Count(),Is.EqualTo(authored.Length));
                foreach(var fragment in fragments)
                {
                    Vector3 size=fragment.sharedMesh.bounds.size;
                    // FBX local coordinates use importer-dependent units; measure the
                    // actual transformed local axes in game meters, not mesh units.
                    Vector3 physical=new(fragment.transform.TransformVector(Vector3.right*size.x).magnitude,
                        fragment.transform.TransformVector(Vector3.up*size.y).magnitude,
                        fragment.transform.TransformVector(Vector3.forward*size.z).magnitude);
                    Debug.Log($"FP_PIGGY_SHARD {fragment.transform.parent.name} vertices={fragment.sharedMesh.vertexCount} local={size} actual={physical} center={fragment.transform.parent.position}");
                    Assert.That(authored.Contains(fragment.sharedMesh)&&fragment.sharedMesh.vertexCount>16,Is.True);
                    Assert.That(Mathf.Min(physical.x,Mathf.Min(physical.y,physical.z)),Is.GreaterThan(.003f));
                    Assert.That(Mathf.Max(physical.x,Mathf.Max(physical.y,physical.z)),Is.LessThan(.32f));
                }
                Assert.That(ceramic.GetComponentsInChildren<Collider>(),Is.Empty);
                Assert.That(ceramic.GetComponentsInChildren<Rigidbody>(),Is.Empty);
                Assert.That(ceramic.GetComponentsInChildren<SpriteRenderer>(),Is.Empty);
                Vector3[] fractureStart=fragments.Select(x=>x.transform.parent.position).ToArray();
                void AssertCeramicFlight()
                {
                    Assert.That(fragments.Select((x,i)=>Vector3.Distance(x.transform.parent.position,fractureStart[i])).Max(),Is.GreaterThan(.12f));
                    AssertCeramicGeometry();
                }
                void AssertCeramicGeometry()
                {
                    foreach(var fragment in fragments.Where(x=>x.GetComponent<MeshRenderer>().enabled))
                    {
                        Assert.That(fragment.sharedMesh.isReadable,Is.True,"The exact support vertices are available.");
                        var vertices=fragment.sharedMesh.vertices;
                        float minimum=vertices.Min(v=>fragment.transform.TransformPoint(v).y);
                        Assert.That(minimum,Is.GreaterThanOrEqualTo(center.y-.006f),"No ceramic passes under the room floor.");
                        for(int v=0;v<vertices.Length;v+=Mathf.Max(1,vertices.Length/48))
                        {
                            Vector3 point=fragment.transform.TransformPoint(vertices[v]);
                            Assert.That(capsule.bounds.Contains(point),Is.False,"Visible ceramic does not intersect Adam.");
                            Assert.That(Physics.CheckSphere(point,.0006f,solid,QueryTriggerInteraction.Ignore),Is.False,
                                "A ceramic surface vertex never penetrates a real furniture/wall collider.");
                        }
                    }
                }
                void AssertCeramicRest()
                {
                    AssertCeramicGeometry();
                    var pieces=(Array)Field(ceramic,"pieces");
                    int visibleRest=0;
                    foreach(var piece in pieces)
                    {
                        if(!(bool)Field(piece,"Resting")||(bool)Field(piece,"Hidden")) continue;
                        var renderer=(MeshRenderer)Field(piece,"Renderer");
                        var filter=renderer.GetComponent<MeshFilter>();
                        float low=filter.sharedMesh.vertices.Min(v=>filter.transform.TransformPoint(v).y);
                        Assert.That(low-(float)Field(piece,"SupportY"),Is.InRange(-.003f,.009f),
                            "A settled shard really contacts the support plane; no floating on a conservative sweep sphere.");
                        visibleRest++;
                    }
                    Assert.That(visibleRest,Is.GreaterThan(0),"Ceramic pieces genuinely finish their bounce and settle.");
                }
                var burstType=GameType("FamilyPortrait.Environment.PiggyBankCoinBurst");
                var burst=instance.GetComponentInChildren(burstType);
                if(expected>0)
                {
                    Assert.That(burst,Is.Not.Null);
                    var meshes=burst.GetComponentsInChildren<MeshFilter>();
                    Assert.That(meshes.Length,Is.EqualTo(Mathf.Clamp(expected+2,3,5)));
                    Assert.That(meshes.All(m=>m.sharedMesh.vertexCount>100&&m.sharedMesh.bounds.size.y>.01f &&
                        m.sharedMesh.bounds.size.x<.161f&&m.sharedMesh.bounds.size.x>.138f&&m.sharedMesh.subMeshCount==3&&
                        m.GetComponent<MeshRenderer>().sharedMaterials.Length==3&&m.GetComponent<MeshRenderer>().enabled),Is.True,
                        "Each visible token is a tiny genuinely three-dimensional bevelled coin.");
                    Assert.That(burst.GetComponentsInChildren<Collider>(),Is.Empty);
                    Assert.That(burst.GetComponentsInChildren<Rigidbody>(),Is.Empty);
                    Assert.That(burst.GetComponentsInChildren<SpriteRenderer>(),Is.Empty);
                    Vector3[] start=meshes.Select(m=>m.transform.position).ToArray();
                    yield return WaitPiggyVideo(.14f,prefix,example.reward==1);
                    Assert.That(meshes.Select((m,i)=>Vector3.Distance(m.transform.position,start[i])).Max(),Is.GreaterThan(.12f));
                    AssertCeramicFlight();
                    // A distinct metal cue must be spatially visible, not hidden
                    // inside the ceramic scatter. Measure actual camera projection.
                    var coinView=Camera.main;
                    float maxGap=0f;
                    void CheckCoinView(string moment)
                    {
                        foreach(var token in meshes)
                        {
                            Vector3 projected=coinView.WorldToViewportPoint(token.transform.position);
                            float separation=fragments.Where(x=>x.GetComponent<MeshRenderer>().enabled)
                                .Min(x=>Vector2.Distance(projected,coinView.WorldToViewportPoint(x.transform.parent.position)));
                            maxGap=Mathf.Max(maxGap,separation);
                            Debug.Log($"FP_PIGGY_COIN_VIEW {prefix} {moment} {token.name} viewport={projected.x:F4},{projected.y:F4} ceramicGap={separation:F4}");
                        }
                    }
                    CheckCoinView("flight");
                    CapturePiggyBank(prefix+"-flight");
                    yield return WaitPiggyVideo(.26f,prefix,example.reward==1);
                    AssertCeramicGeometry();
                    CheckCoinView("falling");
                    Assert.That(maxGap,Is.GreaterThan(.018f),"At least one coin visibly separates from nearby ceramic centers in actual view during flight.");
                    CapturePiggyBank(prefix+"-falling");
                    yield return WaitPiggyVideo(.49f,prefix,example.reward==1);
                    AssertCeramicRest();
                    CapturePiggyBank(prefix+"-landing");
                    Assert.That((int)Read(burst,"SoundedCount"),Is.GreaterThan(0),"At least one real contact plays a recorded coin drop.");
                    Assert.That((int)Read(burst,"SoundedCount"),Is.LessThanOrEqualTo(3));
                    Assert.That(meshes.Any(m=>m.transform.position.y < center.y+.25f),Is.True,"Coins actually fall towards the floor.");
                    yield return Until(()=>burst==null,"Temporary coin presentation ends.");
                    CapturePiggyBank(prefix+"-finished");
                }
                else
                {
                    Assert.That(burst,Is.Null,"An empty bank or full wallet must not display false credited coins.");
                    yield return new WaitForSeconds(.14f);
                    AssertCeramicFlight();
                    CapturePiggyBank(prefix+"-empty-flight");
                    yield return new WaitForSeconds(.40f);
                    AssertCeramicGeometry();
                    CapturePiggyBank(prefix+"-empty-falling");
                    yield return new WaitForSeconds(.49f);
                    AssertCeramicRest();
                    CapturePiggyBank(prefix+"-empty-landing");
                }
                Assert.That(Call(hp,"ApplyDamage",100f,Vector3.zero,player.gameObject),Is.False,
                    "A broken bank cannot grant money again.");
                Assert.That((int)Read(player,"Coins"),Is.EqualTo(before+expected));
                Put(player,approach);
                Physics.SyncTransforms();
                flags=capsule.Move(-heading*2f);
                Assert.That((flags&CollisionFlags.Sides)!=0,Is.True,
                    "The visible surviving table still physically blocks Adam, not the removed ceramic.");
                yield return Go(run,floor,player,layout,previous);
                yield return Go(run,floor,player,layout,storage);
                Assert.That(broken.activeInHierarchy&&!upper.enabled&&table.enabled,Is.True);
                Assert.That(instance.GetComponentInChildren(burstType),Is.Null);
                Assert.That(instance.GetComponentInChildren(ceramicType),Is.Null,
                    "Transient ceramic fragments never replay on room revisit.");
                Assert.That((int)Read(player,"Coins"),Is.EqualTo(before+expected),"No duplicate coins on revisit.");
                if(example.reward==1)
                {
                    Call(run,"ReturnToMenu");
                    yield return Until(()=>SceneManager.GetActiveScene().name=="MainMenu","Saved run returns to menu.");
                    yield return null;
                    var resume=GameObject.Find("Continue run button").GetComponent<Button>();
                    resume.onClick.Invoke();
                    yield return Until(()=>SceneManager.GetActiveScene().name=="Childhood","Continue restores real scene.");
                    run=Find("FamilyPortrait.Childhood.Stage02Run");
                    yield return Until(()=>Read(run,"Floor")!=null,"Restored floor initializes.");
                    yield return null;
                    floor=(Component)Read(run,"Floor");
                    player=(Component)Read(run,"Player");
                    Assert.That(((FloorRoom)Read(floor,"Current")).Id,Is.EqualTo(storage.Id));
                    instance=(Component)Read(run,"CurrentRoom");
                    bank=instance.GetComponentsInChildren(GameType("FamilyPortrait.Combat.BreakableTarget"),true)
                        .Single(c=>c.name=="Ceramic piggy bank");
                    Assert.That(((GameObject)Field(bank,"broken")).activeInHierarchy,Is.True);
                    Assert.That(((Collider)Field(bank,"obstruction")).enabled,Is.False);
                    Assert.That(bank.transform.Find("Piggy bank table support").GetComponent<BoxCollider>().enabled,Is.True);
                    Assert.That(instance.GetComponentInChildren(burstType),Is.Null,"Restoring does not replay the coin burst.");
                    Assert.That((int)Read(player,"Coins"),Is.EqualTo(before+expected),"Checkpoint preserves the exact wallet.");
                }
                Debug.Log($"PIGGY_BANK_PASS {prefix}: credited {expected}, table retained, no duplicate.");
            }
#else
            Assert.Ignore("The desktop test selects reproducible floor seeds in Unity Editor.");
            yield break;
#endif
        }

        private static IEnumerator WaitPiggyVideo(float duration,string prefix,bool enabled)
        {
            if(!enabled || System.Environment.GetEnvironmentVariable("FP_PIGGY_VIDEO")!="1" ||
                string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("FP_PIGGY_CAPTURE_DIR")))
            {
                yield return new WaitForSeconds(duration);
                yield break;
            }
            float until=Time.time+duration;
            do
            {
                // Capture actual game time, not an interpolated or retimed state.
                CapturePiggyBank(prefix+"-movie-"+Mathf.RoundToInt(Time.timeSinceLevelLoad*1000f).ToString("D8"));
                yield return null;
                if(Time.time>=until) break;
                yield return new WaitForSeconds(.035f);
            } while(Time.time<until);
        }
        private static void CapturePiggyBank(string label)
        {
#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            string directory=System.Environment.GetEnvironmentVariable("FP_PIGGY_CAPTURE_DIR");
            if(string.IsNullOrEmpty(directory)||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
                return;
            System.IO.Directory.CreateDirectory(directory);
            SchoolRoomPresentationPlayModeTests.Capture(Camera.main,System.IO.Path.Combine(directory,label+".png"));
#endif
        }

        [UnityTest]
        public IEnumerator LiveCordWarnsBeforeDamagingAdamAndEnemiesAndShutsOffOnClear()
        {
#if UNITY_EDITOR
            Component run=null;
            yield return StartRun(1,value=>run=value);
            var floor=(Component)Read(run,"Floor");
            var player=(Component)Read(run,"Player");
            var layout=(FloorLayout)Read(floor,"Layout");
            var tvRoom=layout.Rooms.First(room=>room.Template.Identifier.StartsWith("televisions-",StringComparison.Ordinal));
            yield return Go(run,floor,player,layout,tvRoom);

            var room=(Component)Read(run,"CurrentRoom");
            var fault=room.GetComponentsInChildren(GameType("FamilyPortrait.Environment.ChildhoodElectricalFault"),true).Single();
            var strip=fault.transform.Find("PowerStrip");
            Assert.That(strip,Is.Not.Null);
            var authoredStrip=strip.Find("Authored utility visual");
            Assert.That(authoredStrip,Is.Not.Null,"The hazard has the updated visual under its original model child.");
            Assert.That(authoredStrip.gameObject.activeInHierarchy,Is.True);
            var actors=((Array)Field(room,"enemies")).Cast<Component>().ToArray();
            Assert.That(actors,Is.Not.Empty);
            // Keep the real enemy Health and subscriptions, but isolate this test from unrelated hitboxes.
            foreach (var actor in actors)
                actor.GetType().GetField("activated",Hidden).SetValue(actor,false);
            var foe=actors[0];
            var foeHealth=Read(foe,"EnemyHealth");
            var playerHealth=Read(player,"Health");
            float playerBefore=(float)Read(playerHealth,"Current");
            float foeBefore=(float)Read(foeHealth,"Current");
            var field=fault.GetComponent<MeshRenderer>();
            Vector3 center=fault.transform.position;
            Vector3 across=Vector3.right*Mathf.Sign(center.x-room.transform.position.x);
            Put(player,center+across*1.65f+Vector3.up*.03f);
            Put(foe,center-across*.52f+Vector3.up*.03f);
            Assert.That(fault.GetComponentInChildren<Collider>(),Is.Null,"The warning zone blocks no doorway or movement.");
            Assert.That(Field(fault,"chargingCue"),Is.Not.Null);
            Assert.That(Field(fault,"dischargeCue"),Is.Not.Null);

            string Phase()=>Read(fault,"CurrentPhase").ToString();
            Assert.That(Phase(),Is.EqualTo("Rest"));
            Assert.That(field.enabled,Is.False);
            yield return Until(() => Phase()=="Warning" && field.enabled,"An amber boundary appears before discharge.");
            Assert.That(Read(foeHealth,"Current"),Is.EqualTo(foeBefore));
            Assert.That(Read(playerHealth,"Current"),Is.EqualTo(playerBefore));
            Assert.That(fault.GetComponent<MeshFilter>().sharedMesh.vertexCount,Is.GreaterThan(48));
            Assert.That(authoredStrip.gameObject.activeInHierarchy,Is.True,"The warning mesh is separate from the strip art.");
            CaptureRoomFrame("FP_HAZARD_CAPTURE_DIR","childhood-electrical-warning.png");

            yield return Until(() => Phase()=="Discharge","The mark becomes electrical arcs.");
            Assert.That(Read(foeHealth,"Current"),Is.EqualTo(foeBefore-2.5f).Within(.001f));
            Assert.That(Read(playerHealth,"Current"),Is.EqualTo(playerBefore),"Standing outside the readable radius is safe.");
            yield return Until(() => Phase()=="Warning","The wire charges again after the recovery pause.");
            Put(player,center+across*.40f+Vector3.up*.03f);
            Call(run,"SetPaused",true);
            float beforePause=(float)Field(fault,"timeLeft");
            yield return new WaitForSecondsRealtime(.32f);
            Assert.That((float)Field(fault,"timeLeft"),Is.EqualTo(beforePause),"The warning timer freezes in pause.");
            Assert.That(Read(playerHealth,"Current"),Is.EqualTo(playerBefore));
            Call(run,"SetPaused",false);

            yield return Until(() => Phase()=="Discharge","The player is inside the second discharge.");
            Assert.That(Read(playerHealth,"Current"),Is.EqualTo(playerBefore-1f).Within(.001f));
            yield return Until(() => Phase()=="Rest","The arcs do not deliver repeated ticks.");
            Assert.That(Read(playerHealth,"Current"),Is.EqualTo(playerBefore-1f).Within(.001f));
            yield return Clear(run);
            Assert.That(Phase(),Is.EqualTo("Off"));
            Assert.That(field.enabled,Is.False);
            var neighbor=Enumerable.Range(0,4)
                .Select(i=>layout.TryGetNeighbor(tvRoom,FloorGrid.Direction(i),out var n)?n:null)
                .First(n=>n!=null && n.Kind!=RoomKind.Boss && n.Kind!=RoomKind.Secret);
            yield return Go(run,floor,player,layout,neighbor);
            yield return Go(run,floor,player,layout,tvRoom);
            Assert.That(Phase(),Is.EqualTo("Off"),"A cleared room stays safe after returning.");
            Assert.That(field.enabled,Is.False);
#else
            Assert.Ignore("The desktop test selects a reproducible floor seed in the Unity Editor.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator RehearsalIsOptionalAndOnlyPaysAfterBothWaves()
        {
#if UNITY_EDITOR
            var config=UnityEditor.AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int seed=Enumerable.Range(1,256).First(value=>FloorGenerator.Generate(config,value)
                .Rooms.Any(room=>room.Kind==RoomKind.Challenge));
            Debug.Log("Rehearsal navigation seed: "+seed);
            Component run=null;
            yield return StartRun(seed,value=>run=value);
            var floor=(Component)Read(run,"Floor");
            var player=(Component)Read(run,"Player");
            var layout=(FloorLayout)Read(floor,"Layout");
            var trial=layout.Rooms.Single(room=>room.Kind==RoomKind.Challenge);
            var neighbor=Enumerable.Range(0,4)
                .Select(i=>layout.TryGetNeighbor(trial,FloorGrid.Direction(i),out var n)?n:null)
                .Single(n=>n!=null);
            yield return Go(run,floor,player,layout,trial);
            var room=(Component)Read(run,"CurrentRoom");
            var bell=room.GetComponentInChildren(GameType("FamilyPortrait.Childhood.ChallengeBell"));
            var door=((Array)Field(room,"doors")).Cast<Component>().Single();
            Assert.That(Read(room,"ChallengePending"),Is.True);
            Assert.That(Read(run,"EnemyCount"),Is.EqualTo(0));
            Assert.That(Read(door,"Passable"),Is.True);
            Assert.That(Call(floor,"HasUnclaimedReward",trial),Is.False);
            Queue(GamepadButton.South);
            yield return null;
            Assert.That(Read(room,"ChallengePending"),Is.True,"Pressing interact far from the drum does not start it.");
            Queue();
            yield return Go(run,floor,player,layout,neighbor);
            yield return Go(run,floor,player,layout,trial);
            Assert.That(Read(room,"ChallengePending"),Is.True,"The player can leave safely and return.");

            Put(player,bell.transform.position+new Vector3(.38f,.03f,-.41f));
            yield return Until(() => !string.IsNullOrEmpty((string)Read(run,"NearbyPropAction")),"The drum tells players the risk.");
            yield return null;
            Assert.That(((Text)Field(Find("FamilyPortrait.Childhood.Stage02Hud"),"pickupAction")).text,
                Is.EqualTo(Read(run,"NearbyPropAction")));

            CaptureRoomFrame("FP_CHALLENGE_CAPTURE_DIR","childhood-rehearsal.png");
            Queue(GamepadButton.South);
            yield return Until(() => (int)Read(room,"ChallengeWave")==1,"The normal interact input rings the drum.");
            Queue();
            Assert.That(Read(run,"EnemyCount"),Is.EqualTo(1));
            Assert.That(Read(door,"State").ToString(),Is.EqualTo("Blocked"));
            Assert.That(Call(floor,"Status",trial).ToString(),Is.EqualTo("Active"));
            Assert.That(((Light)Field(bell,"lamp")).enabled,Is.False);
            Assert.That(Call(floor,"HasUnclaimedReward",trial),Is.False);
            foreach (Component enemy in (Array)Field(room,"enemies"))
                Call(Read(enemy,"EnemyHealth"),"ApplyDamage",999f,Vector3.zero,null);
            yield return Until(() => (bool)Read(room,"BetweenWaves"),"The first wave ends without finishing the rehearsal.");
            Assert.That(Read(room,"BetweenWaves"),Is.True);
            Assert.That(Read(door,"State").ToString(),Is.EqualTo("Blocked"));
            Assert.That(Call(floor,"HasUnclaimedReward",trial),Is.False);
            yield return Until(() => (int)Read(room,"ChallengeWave")==2,"Two enemies arrive after the second cue.");
            Assert.That(Read(run,"EnemyCount"),Is.EqualTo(2));
            Assert.That(Read(door,"State").ToString(),Is.EqualTo("Blocked"));
            yield return Clear(run);
            Assert.That(Call(floor,"Status",trial).ToString(),Is.EqualTo("Cleared"));
            Assert.That(Call(floor,"HasUnclaimedReward",trial),Is.True);
            yield return Until(() => (bool)Read(door,"Passable"),"The exit opens after both waves.");
            string reward=null;
            yield return Take(run,floor,player,false,id=>reward=id);
            Assert.That(reward,Is.Not.Null);
            Assert.That(Call(floor,"HasUnclaimedReward",trial),Is.False);

            yield return Go(run,floor,player,layout,neighbor);
            yield return Go(run,floor,player,layout,trial);
            Assert.That(Read(room,"ChallengePending"),Is.False);
            Assert.That(Read(run,"EnemyCount"),Is.EqualTo(0));
            Assert.That(Call(floor,"HasUnclaimedReward",trial),Is.False);
#else
            Assert.Ignore("The desktop test selects a reproducible floor seed in the Unity Editor.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator MirrorBargainIsOptionalNonlethalAndOnlyPaidOnce()
        {
#if UNITY_EDITOR
            var config=UnityEditor.AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int seed=Enumerable.Range(1,256).First(value=>FloorGenerator.Generate(config,value)
                .Rooms.Any(room=>room.Kind==RoomKind.Curse));
            Debug.Log("Mirror bargain navigation seed: "+seed);
            Component run=null;
            yield return StartRun(seed,value=>run=value);
            var floor=(Component)Read(run,"Floor");
            var player=(Component)Read(run,"Player");
            var health=Read(player,"Health");
            var layout=(FloorLayout)Read(floor,"Layout");
            var room=layout.Rooms.Single(r=>r.Kind==RoomKind.Curse);
            var parent=Enumerable.Range(0,4)
                .Select(i=>layout.TryGetNeighbor(room,FloorGrid.Direction(i),out var n)?n:null)
                .Single(n=>n!=null);
            yield return Go(run,floor,player,layout,room);
            var live=(Component)Read(run,"CurrentRoom");
            var mirror=live.GetComponentInChildren(GameType("FamilyPortrait.Childhood.CurseMirror"));
            Assert.That(mirror,Is.Not.Null);
            var door=((Array)Field(live,"doors")).Cast<Component>().Single();
            Assert.That(Read(door,"Passable"),Is.True);
            Assert.That(Read(run,"EnemyCount"),Is.EqualTo(0));
            Assert.That(Call(floor,"HasUnclaimedReward",room),Is.False);
            float original=(float)Read(health,"Current");
            yield return Go(run,floor,player,layout,parent);
            yield return Go(run,floor,player,layout,room);
            Assert.That(Read(health,"Current"),Is.EqualTo(original),"Entering and leaving is free.");

            Vector3 near=mirror.transform.position+new Vector3(.16f,.03f,-.35f);
            Put(player,near);
            Assert.That(Call(health,"ApplyDamage",original-2f,Vector3.zero,null),Is.True);
            yield return null;
            Assert.That((string)Read(run,"NearbyPropAction"),Does.Contain("3 ОЗ"));
            Queue(GamepadButton.South);
            yield return null;
            Assert.That(Read(mirror,"Paid"),Is.False);
            Assert.That(Read(health,"Current"),Is.EqualTo(2f));
            Assert.That(Call(floor,"HasUnclaimedReward",room),Is.False);
            Queue();
            Call(health,"Heal",1f);
            yield return null;
            Assert.That((string)Read(run,"NearbyPropAction"),Does.Contain("2 ОЗ →"));
            bool invulnerable=(bool)Read(health,"Invulnerable");
            Queue(GamepadButton.South);
            yield return Until(() => (bool)Read(mirror,"Paid"),"Interaction accepts the advertised trade at 3 HP.");
            Assert.That(Read(health,"Current"),Is.EqualTo(1f));
            Assert.That(Read(health,"Invulnerable"),Is.EqualTo(invulnerable));
            Assert.That(Read(run,"Dead"),Is.False);
            Assert.That(Read(door,"Passable"),Is.True);
            Assert.That(Call(floor,"HasUnclaimedReward",room),Is.True);
            Queue();
            yield return Go(run,floor,player,layout,parent);
            yield return Go(run,floor,player,layout,room);
            Assert.That(Read(mirror,"Paid"),Is.True);
            Assert.That(Call(floor,"HasUnclaimedReward",room),Is.True,"The prepaid item waits on revisit.");
            string reward=null;
            yield return Take(run,floor,player,false,id=>reward=id);
            Assert.That(reward,Is.Not.Null);
            Assert.That(Read(health,"Current"),Is.EqualTo(1f));
            Put(player,near);
            Queue(GamepadButton.South);
            yield return null;
            Assert.That(Call(floor,"HasUnclaimedReward",room),Is.False);
            Assert.That(Read(health,"Current"),Is.EqualTo(1f),"Taking the item and using the empty mirror costs nothing.");
#else
            Assert.Ignore("The desktop test selects a reproducible floor seed in the Unity Editor.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ChoiceRoomLetsYouKeepExactlyOneItem()
        {
#if UNITY_EDITOR
            var config=UnityEditor.AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int seed=Enumerable.Range(1,512).First(value=>FloorGenerator.Generate(config,value)
                .Rooms.Any(room=>room.Kind==RoomKind.Choice));
            Debug.Log("Choice room seed: "+seed);
            Component run=null;
            yield return StartRun(seed,value=>run=value);
            var floor=(Component)Read(run,"Floor");
            var player=(Component)Read(run,"Player");
            var layout=(FloorLayout)Read(floor,"Layout");
            var room=layout.Rooms.Single(r=>r.Kind==RoomKind.Choice);
            var parent=Enumerable.Range(0,4)
                .Select(i=>layout.TryGetNeighbor(room,FloorGrid.Direction(i),out var n)?n:null).Single(n=>n!=null);
            yield return Go(run,floor,player,layout,room);
            var live=(Component)Read(run,"CurrentRoom");
            var options=live.GetComponentsInChildren(GameType("FamilyPortrait.Childhood.CatalogPickup"),true);
            Assert.That(options.Length,Is.EqualTo(2));
            Assert.That(Read(options[0],"ItemId"),Is.Not.EqualTo(Read(options[1],"ItemId")));
            Put(player,options[0].transform.position+Vector3.up*.03f);
            string item=null;
            yield return Take(run,floor,player,false,id=>item=id);
            Assert.That(options.All(option=>!option.gameObject.activeSelf),Is.True);
            Assert.That(Read(options[0],"ItemId"),Is.EqualTo(item));
            Assert.That(Call(player,"OwnsItem",Read(options[1],"ItemId")),Is.False);
            yield return Go(run,floor,player,layout,parent);
            yield return Go(run,floor,player,layout,room);
            Assert.That(Call(floor,"HasUnclaimedReward",room),Is.False);
#else
            Assert.Ignore("The desktop test selects a reproducible floor seed in the Unity Editor.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator SafeRoomInteractionsWorkOnceOnTheMainRoute()
        {
#if UNITY_EDITOR
            var config=UnityEditor.AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            foreach (var kind in new[]{RoomKind.Event,RoomKind.Sonya,RoomKind.Shop,RoomKind.Abandoned})
            {
                int seed=Enumerable.Range(1,512).First(value=>FloorGenerator.Generate(config,value)
                    .Rooms.Any(room=>room.Kind==kind));
                Debug.Log(kind+" room seed: "+seed);
                Component run=null;
                yield return StartRun(seed,value=>run=value);
                var floor=(Component)Read(run,"Floor");
                var player=(Component)Read(run,"Player");
                var health=Read(player,"Health");
                var layout=(FloorLayout)Read(floor,"Layout");
                var room=layout.Rooms.Single(r=>r.Kind==kind);
                var parent=Enumerable.Range(0,4)
                    .Select(i=>layout.TryGetNeighbor(room,FloorGrid.Direction(i),out var n)?n:null).First(n=>n!=null);
                yield return Go(run,floor,player,layout,room);
                var instance=((Array)Field(floor,"instances")).GetValue(room.Id);
                var prop=instance.GetType().GetField("QuietProp").GetValue(instance);
                Assert.That(prop,Is.Not.Null,"Fixed authored prop exists for "+kind);
                var anchor=(Transform)Field(prop,"anchor");
                Assert.That(Read(run,"EnemyCount"),Is.EqualTo(0));
                if(kind is RoomKind.Sonya or RoomKind.Shop)
                {
                    // A rejected hit leaves Sonya at full health; she correctly
                    // refuses to consume her note then. Establish the missing-HP
                    // fixture rather than silently ignoring ApplyDamage's result.
                    yield return Until(() => (bool)Read(health,"DamageEnabled") &&
                        !(bool)Read(health,"Invulnerable"),$"{kind}: health can receive the setup hit.");
                    Assert.That(Call(health,"ApplyDamage",2f,Vector3.zero,null),Is.EqualTo(true),
                        $"{kind}: the setup hit actually removed health.");
                }
                float max=(float)Read(health,"Max"), hp=(float)Read(health,"Current");
                if(kind is RoomKind.Sonya or RoomKind.Shop)
                    Assert.That(hp,Is.LessThan(max),$"{kind}: health is below maximum.");
                Queue();
                yield return null;
                // The old fixed offset was .583m from the bed/table pivot, which
                // can be inside their solid colliders. Seek a walkable approach
                // within the real interaction radius, not an overlapping teleport.
                var controller=player.GetComponent<CharacterController>();
                int solid=LayerMask.GetMask("EnvironmentSolid");
                float reach=kind==RoomKind.Event ? 2.4f : 1.8f;
                object telephone=instance.GetType().GetField("Telephone").GetValue(instance);
                Transform handset=telephone==null ? null : (Transform)Field(telephone,"anchor");
                bool found=false;
                foreach(float distance in new[]{.72f,.91f,1.10f,1.29f,1.48f,1.67f,1.86f,2.05f,2.24f})
                {
                    if(distance>reach-.06f) break;
                    for(int i=0;i<16;i++)
                    {
                        float angle=i*Mathf.PI/8f;
                        var pos=new Vector3(anchor.position.x+Mathf.Cos(angle)*distance,.03f,
                            anchor.position.z+Mathf.Sin(angle)*distance);
                        if(handset && Vector3.ProjectOnPlane(pos-handset.position,Vector3.up).sqrMagnitude <
                            Mathf.Min(1.65f*1.65f,distance*distance)+.03f) continue;
                        Vector3 center=pos+controller.transform.TransformVector(controller.center);
                        float offset=Mathf.Max(0,controller.height*.5f-controller.radius);
                        if(Physics.CheckCapsule(center-Vector3.up*offset,center+Vector3.up*offset,
                            controller.radius,solid,QueryTriggerInteraction.Ignore)) continue;
                        Put(player,pos);
                        yield return null;
                        yield return null;
                        string quiet=(string)Read(floor,"NearbyQuietAction");
                        string advertised=(string)Read(run,"NearbyPropAction");
                        if(string.IsNullOrEmpty(quiet) || quiet!=advertised || (bool)Read(run,"CanTakeItem") ||
                            (bool)Read(run,"CanFinishFloor") || (bool)Read(floor,"CanAnswerTelephone") ||
                            !(bool)Read(player,"CanControl")) continue;
                        found=true;
                        break;
                    }
                    if(found) break;
                }
                Assert.That(found,Is.True,$"{kind}: a capsule-clear approach advertises the intended quiet prop.");
                Assert.That(Read(floor,"Current"),Is.SameAs(room),$"{kind}: approach remains inside the room.");
                Debug.Log($"[Safe prop] {kind}/{room.Template.Identifier} seed {seed}, health {hp}/{max}, " +
                    $"position {player.transform.position}, anchor {anchor.position}, " +
                    $"telephone {handset?.position}, prompt {Read(run,"NearbyPropAction")}");
                Queue(GamepadButton.South);
                yield return Until(() => (bool)Field(prop,"used"),
                    $"{kind}: ordinary input consumes the intended quiet interaction.");
                if(kind==RoomKind.Sonya)
                    Assert.That(Read(health,"Current"),Is.EqualTo(Mathf.Min(max,hp+2f)));
                else if(kind==RoomKind.Shop)
                {
                    Assert.That(Read(health,"Max"),Is.EqualTo(max-1f));
                    Assert.That(Read(health,"Current"),Is.EqualTo(Mathf.Min(max-1f,hp+3f)));
                }
                else
                    Assert.That(Read(health,"Current"),Is.EqualTo(hp));
                Queue();
                yield return Go(run,floor,player,layout,parent);
                yield return Go(run,floor,player,layout,room);
                Assert.That(Field(prop,"used"),Is.EqualTo(true),"Used props stay consumed when revisited.");
            }
#else
            Assert.Ignore("The desktop test selects a reproducible floor seed in the Unity Editor.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator ContinueRestoresThePaidMirrorWithoutChargingOrRestartingIntro()
        {
#if UNITY_EDITOR
            const string env="FP_TEST_RUN_CHECKPOINT_ROOT";
            string previous=System.Environment.GetEnvironmentVariable(env);
            string directory=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"FP-Continue-"+Guid.NewGuid().ToString("N"));
            System.Environment.SetEnvironmentVariable(env,directory);
            try
            {
                Component run=null;
                yield return StartRun(5,value=>run=value);
                var floor=(Component)Read(run,"Floor");
                var player=(Component)Read(run,"Player");
                var layout=(FloorLayout)Read(floor,"Layout");
                var target=layout.Rooms.Single(room=>room.Kind==RoomKind.Curse);
                yield return Go(run,floor,player,layout,target);
                var live=(Component)Read(run,"CurrentRoom");
                var mirror=live.GetComponentInChildren(GameType("FamilyPortrait.Childhood.CurseMirror"));
                Put(player,mirror.transform.position+new Vector3(.16f,.03f,-.35f));
                Queue();
                yield return null;
                Queue(GamepadButton.South);
                yield return Until(() => (bool)Read(mirror,"Paid"),"The test pays the mirror using normal input.");
                Queue();
                float remaining=(float)Read(Read(player,"Health"),"Current");
                Assert.That(Call(floor,"HasUnclaimedReward",target),Is.True);
                yield return null;
                Call(run,"ReturnToMenu");
                yield return Until(() => SceneManager.GetActiveScene().name=="MainMenu","Returning to menu saves safely.");
                yield return null;
                var button=GameObject.Find("Continue run button")?.GetComponent<Button>();
                Assert.That(button,Is.Not.Null);
                button.onClick.Invoke();
                yield return Until(() => SceneManager.GetActiveScene().name=="Childhood","Continue skips the introduction.");
                run=Find("FamilyPortrait.Childhood.Stage02Run");
                yield return Until(() => Read(run,"Floor")!=null,"The saved floor is available.");
                yield return null;
                floor=(Component)Read(run,"Floor");
                player=(Component)Read(run,"Player");
                var restored=(FloorRoom)Read(floor,"Current");
                Assert.That(restored.Kind,Is.EqualTo(RoomKind.Curse));
                Assert.That(restored.Id,Is.EqualTo(target.Id));
                Assert.That(Read(Read(player,"Health"),"Current"),Is.EqualTo(remaining));
                live=(Component)Read(run,"CurrentRoom");
                Assert.That(Read(live.GetComponentInChildren(GameType("FamilyPortrait.Childhood.CurseMirror")),"Paid"),Is.True);
                Assert.That(Call(floor,"HasUnclaimedReward",restored),Is.True);
                string received=null;
                yield return Take(run,floor,player,false,id=>received=id);
                Assert.That(received,Is.Not.Null);
                Assert.That(Call(floor,"HasUnclaimedReward",restored),Is.False);
                Assert.That(Read(Read(player,"Health"),"Current"),Is.EqualTo(remaining));
            }
            finally
            {
                System.Environment.SetEnvironmentVariable(env,previous);
            }
#else
            Assert.Ignore("The desktop test selects a reproducible floor seed in the Unity Editor.");
            yield break;
#endif
        }

        private static void CaptureRoomFrame(string directoryVariable,string fileName)
        {
            string folder=System.Environment.GetEnvironmentVariable(directoryVariable);
            var camera=Camera.main;
            if(string.IsNullOrEmpty(folder) || camera==null)
                return;
            var target=RenderTexture.GetTemporary(1120,700,24);
            var prior=camera.targetTexture;
            var active=RenderTexture.active;
            var image=new Texture2D(1120,700,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;
                camera.Render();
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,1120,700),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,fileName),image.EncodeToPNG());
            }
            catch(Exception ex) { Debug.LogWarning("Optional room capture: "+ex.Message); }
            finally
            {
                camera.targetTexture=prior;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }
        }

        private static void CaptureProp(Transform screen,Transform facing)
        {
            string folder=System.Environment.GetEnvironmentVariable("FP_PROP_CAPTURE_DIR");
            Camera camera=Camera.main;
            if(string.IsNullOrEmpty(folder) || camera==null)
                return;
            Vector3 eye=camera.transform.position;
            Quaternion look=camera.transform.rotation;
            float size=camera.orthographicSize;
            bool orthographic=camera.orthographic;
            RenderTexture prior=camera.targetTexture, active=RenderTexture.active;
            var target=RenderTexture.GetTemporary(900,600,24);
            var image=new Texture2D(900,600,TextureFormat.RGB24,false);
            try
            {
                camera.transform.position=screen.position-facing.forward*3f+facing.right*.56f+Vector3.up*.92f;
                camera.transform.LookAt(screen.position-Vector3.up*.17f);
                // Detail-only QA capture uses a deliberate orthographic product shot.
                camera.orthographic=true;
                camera.orthographicSize=.78f;
                camera.ResetProjectionMatrix();
                camera.targetTexture=target;
                camera.Render();
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,900,600),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"childhood-turned-on-tv.png"),image.EncodeToPNG());
            }
            catch(Exception ex) { Debug.LogWarning("Optional CRT capture: "+ex.Message); }
            finally
            {
                camera.transform.SetPositionAndRotation(eye,look);
                camera.orthographic=orthographic;
                camera.orthographicSize=size;
                camera.ResetProjectionMatrix();
                camera.targetTexture=prior;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }
        }

        private IEnumerator StartRun(int seed,Action<Component> receive)
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.SetInt(FamilyPortrait.Floors.FloorModifierRules.PreviewOverrideKey, 0);
            UnityEditor.SessionState.SetBool(FamilyPortrait.Floors.RoomFormatPlan.PreviewLegacyKey, true);
            UnityEditor.SessionState.SetBool("FamilyPortrait.FloorPreview.HasSeed",true);
            UnityEditor.SessionState.SetInt("FamilyPortrait.FloorPreview.Seed",seed);
#endif
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Call(Find("FamilyPortrait.UI.MainMenuController"),"NewGame");
            var normal = GameObject.Find("Normal difficulty option").GetComponent<Button>();
            normal.onClick.Invoke();
            if ((float)Field(Find("FamilyPortrait.UI.MainMenuController"), "confirmNewRunUntil") > Time.unscaledTime)
                normal.onClick.Invoke(); // The second press confirms replacement of this test's earlier run.
            yield return Until(() => SceneManager.GetActiveScene().name=="Intro","New Game opens the introduction.");
            if (pad == null || !pad.added)
                pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Queue();
            yield return null;
            Queue(GamepadButton.Start);
            yield return Until(() => SceneManager.GetActiveScene().name=="Childhood","The normal intro hands off to Childhood.");
            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            yield return Until(() => Read(run,"Floor") != null,"The procedural floor starts.");
            Queue();
            yield return null;
            yield return null;
            receive(run);
        }

        private IEnumerator Go(Component run,Component floor,Component player,FloorLayout layout,FloorRoom target)
        {
            var current=(FloorRoom)Read(floor,"Current");
            var steps=Path(layout,current,target);
            foreach (RoomExits direction in steps)
            {
                yield return Clear(run);
                current=(FloorRoom)Read(floor,"Current");
                Assert.That(layout.TryGetNeighbor(current,direction,out var next),Is.True);
                Transform exit;
                Vector3 heading, before;
                if(current.Kind==RoomKind.Start)
                {
                    exit=(Transform)Field(floor,"bedroomExit");
                    heading=Vector3.left;
                    before=exit.position+Vector3.right*.68f;
                }
                else
                {
                    Component room=(Component)Read(run,"CurrentRoom");
                    var opening=room.GetComponentsInChildren(GameType("FamilyPortrait.Environment.RoomOpening"),true)
                        .Single(component=>component.name==direction.ToString());
                    var door=Read(opening,"Door");
                    yield return Until(() => (bool)Read(door,"Passable"),"A cleared room unlocks its next door.");
                    exit=opening.transform;
                    heading=exit.forward;
                    before=exit.TransformPoint(new Vector3(0,0,-.96f));
                }
                // Place the harness near a door, then cross the last segment via real input and FloorSession.Tick.
                Put(player,new Vector3(before.x,.03f,before.z));
                var motor=player.GetComponent(GameType("FamilyPortrait.Characters.GameplayHeroMotor"));
                var view=(Transform)Field(motor,"view");
                Vector3 right=view==null?Vector3.right:Vector3.ProjectOnPlane(view.right,Vector3.up).normalized;
                Vector3 forward=Vector3.Cross(right,Vector3.up);
                var stick=new Vector2(Vector3.Dot(heading,right),Vector3.Dot(heading,forward));
                InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=stick});
                yield return Until(() => ReferenceEquals(Read(floor,"Current"),next),"Failed to cross "+direction+" from room "+current.Id+".");
                Queue();
                yield return null;
            }
        }

        private static List<RoomExits> Path(FloorLayout layout,FloorRoom start,FloorRoom target)
        {
            var next=new Queue<(FloorRoom room,List<RoomExits> steps)>();
            var seen=new HashSet<int>{start.Id};
            next.Enqueue((start,new List<RoomExits>()));
            while(next.Count>0)
            {
                var node=next.Dequeue();
                if(node.room==target)
                    return node.steps;
                for(int i=0;i<4;i++)
                {
                    var side=FloorGrid.Direction(i);
                    if(!layout.TryGetNeighbor(node.room,side,out var room) || room.Kind==RoomKind.Secret ||
                        room.Kind==RoomKind.Boss || room.Id==layout.Routes.GatedRoomId ||
                        room.Id==layout.Routes.ConditionalRoomId || room.Id==layout.Routes.PostBossRoomId ||
                        (layout.Routes.SecretShortcut is FloorRouteLink shortcut && shortcut.Includes(node.room.Id,room.Id)) ||
                        !seen.Add(room.Id))
                        continue;
                    var path=new List<RoomExits>(node.steps){side};
                    next.Enqueue((room,path));
                }
            }
            Assert.Fail("No available route through the room graph.");
            return null;
        }

        private static IEnumerator Clear(Component run)
        {
            var room=(Component)Read(run,"CurrentRoom");
            if (!(bool)Read(room,"HasCombat") || Read(room,"State").ToString() != "Active")
                yield break;

            float deadline = Time.realtimeSinceStartup + 10f;
            while (Read(room,"State").ToString() == "Active" && Time.realtimeSinceStartup < deadline)
            {
                foreach (Component enemy in (Array)Field(room,"enemies"))
                {
                    if (enemy == null || !enemy.gameObject.activeInHierarchy)
                        continue;
                    object health = Read(enemy,"EnemyHealth");
                    if (!(bool)Read(health,"IsDead"))
                        Call(health,"ApplyDamage",999f,Vector3.zero,null);
                }
                yield return null;
            }
            Assert.That(Read(room,"State").ToString(), Is.EqualTo("Cleared"),
                "Defeating all scheduled combat waves must clear the room.");
        }
        private IEnumerator Take(Component run,Component floor,Component player,bool treasure,Action<string> result)
        {
            var item=treasure
                ? ((Component)Read(run,"CurrentRoom")).GetComponentInChildren(GameType("FamilyPortrait.Childhood.CatalogPickup"),true)
                : (Component)Read(floor,"CurrentReward");
            Assert.That(item,Is.Not.Null);
            string id=(string)Read(item,"ItemId");
            Put(player,item.transform.position+new Vector3(.20f,.03f,0f));
            Queue();
            yield return null;
            yield return null;
            Assert.That(Read(run,"CanTakeItem"),Is.EqualTo(true));
            var hud=Find("FamilyPortrait.Childhood.Stage02Hud");
            Assert.That(((Text)Field(hud,"pickupAction")).text,Is.EqualTo(Read(item,"ItemName")));
            Queue(GamepadButton.South);
            yield return Until(() => !item.gameObject.activeSelf,"The ordinary interaction picks up the reward.");
            Assert.That(Call(player,"OwnsItem",id),Is.EqualTo(true));
            Queue();
            yield return null;
            result(id);
        }

        private static void Put(Component player,Vector3 position)
        {
            var controller=player.GetComponent<CharacterController>();
            controller.enabled=false;
            player.transform.position=position;
            controller.enabled=true;
            Physics.SyncTransforms();
        }

        private void Queue(params GamepadButton[] keys) => InputSystem.QueueStateEvent(pad,new GamepadState(keys));

        private static IEnumerator Until(Func<bool> test,string message)
        {
            float deadline=Time.realtimeSinceStartup+9f;
            while(!test() && Time.realtimeSinceStartup<deadline)
                yield return null;
            Assert.That(test(),Is.True,message);
        }
    }
}

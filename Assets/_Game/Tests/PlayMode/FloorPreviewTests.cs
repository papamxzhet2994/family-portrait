#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class FloorPreviewTests
    {
        private const string ScenePath = "Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity";
        private const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";
        private const string HasSeed = "FamilyPortrait.FloorPreview.HasSeed";
        private const string SeedKey = "FamilyPortrait.FloorPreview.Seed";
        private const string EncounterVersionKey = "FamilyPortrait.FloorPreview.EncounterVersion";
        private Component run;
        private Component session;
        private Component player;
        private Gamepad pad;
        private FloorLayout layout;
        private InputSettings.BackgroundBehavior previousBackgroundBehavior;
        private int previousCaptureFramerate;
        private object previousAimMode;
        private static Type ControlType => Type.GetType("FamilyPortrait.Controls.GameControls, Assembly-CSharp",true);

        [SetUp]
        public void RouteInputToTheGame()
        {
            previousCaptureFramerate = Time.captureFramerate;
            previousAimMode = ControlType.GetProperty("AimMode").GetValue(null);
            ControlType.GetMethod("SetPadAimMode").Invoke(null,new[]{Enum.Parse(previousAimMode.GetType(),"Analog")});
            previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator LeavePreview()
        {
            SessionState.EraseBool(HasSeed);
            SessionState.EraseInt("FamilyPortrait.FloorPreview.CampaignFloor");
            SessionState.EraseBool("FamilyPortrait.TestSingleFloor");
            SessionState.EraseInt(EncounterVersionKey);
            SessionState.EraseInt(ChildhoodBossPool.PreviewOverrideKey);
            Time.captureFramerate = previousCaptureFramerate;
            if(previousAimMode!=null)ControlType.GetMethod("SetPadAimMode").Invoke(null,new[]{previousAimMode});
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
            if (pad != null)
                InputSystem.RemoveDevice(pad);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [UnityTest]
        public IEnumerator ShapedSchoolRoomsKeepLoosePagesOnTheRealFloor()
        {
            var config = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            int seed = Enumerable.Range(1, 200).First(value =>
                new[] { FloorModifier.None, FloorModifierRules.ForSeed(value) }.All(modifier =>
                    FloorGenerator.Generate(config, value, template => template.Identifier == "school1-assembly-hall", modifier, true)
                        .Rooms.Any(room => room.Kind == RoomKind.Combat && room.Template.HasValidShape)));
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor", 2);
            SessionState.SetInt(SeedKey, seed);
            SessionState.SetBool(HasSeed, true);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Bind();
            Assert.That(layout.Seed, Is.EqualTo(seed));
            var shaped = layout.Rooms.First(room => room.Kind == RoomKind.Combat && room.Template.HasValidShape);
            var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                .First(s => layout.TryGetNeighbor(shaped, s, out FloorRoom adjacent) && adjacent.Kind != RoomKind.Secret);
            CallPrivate(session, "Enter", shaped, FloorGrid.Opposite(side));
            Assert.That(Current.Id, Is.EqualTo(shaped.Id));
            var roomRoot = Prop<Component>(run, "CurrentRoom").transform;
            var rig = roomRoot.GetComponentsInChildren<MonoBehaviour>(true)
                .Single(c => c && c.GetType().Name == "RoomLightRig");
            Assert.That(rig.transform.parent.name, Does.StartWith(shaped.Template.ShapeEnvironment.name));
            Assert.That(roomRoot.GetComponentsInChildren<Transform>(true)
                .Any(t => t.name == "Shaped floor collision"), Is.True);
            var pages = rig.transform.Find("Loose pages");
            Assert.That(pages, Is.Not.Null);
            var mesh = pages.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.Positive);
            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 p = rig.transform.parent.InverseTransformPoint(pages.TransformPoint(vertex));
                Assert.That(RoomTemplate.IsShapeVoid(p, shaped.Template.ShapeCutouts), Is.False,
                    "No torn notebook pages over a missing corner tile.");
            }
        }

        [UnityTest]
        public IEnumerator DirectSchoolPreviewStartsInRealSchoolWithoutACheckpoint()
        {
            yield return OpenLaterFloor(2, "school1-", "SCHOOL I");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIIRewardTraysAppearInActualClearedRooms()
        {
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            string directory=System.Environment.GetEnvironmentVariable("FP_CH2_REWARD_TRAY_PROOF");
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
            yield return OpenPreview(13,false);
            Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
            foreach(var id in new[]{"ch2-missing-water","ch2-folded-luggage"})
            {
                var room=layout.Rooms.Single(r=>r.Template.Identifier==id&&layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
                var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(room.Exits&x)!=0);
                CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                Assert.That(Current,Is.SameAs(room));
                yield return new WaitForSecondsRealtime(1.35f);
                if(Progress(Current)=="Active")yield return ClearCombat();
                yield return new WaitForSecondsRealtime(.8f);
                var root=Prop<Component>(run,"CurrentRoom");
                var pickup=root.GetComponentsInChildren<MonoBehaviour>(false)
                    .Single(c=>c.GetType().Name=="CatalogPickup"&&c.transform.Find("Childhood II worn reward tray"));
                var tray=pickup.transform.Find("Childhood II worn reward tray");
                Assert.That(tray.GetComponentsInChildren<Renderer>(false).All(v=>v.enabled&&v.sharedMaterials.All(m=>m&&m.mainTexture)),Is.True);
                Assert.That(tray.GetComponentsInChildren<Collider>(true).All(c=>!c.enabled),Is.True);
                Assert.That((string)Prop<object>(pickup,"ItemId"),Is.EqualTo(id=="ch2-missing-water"?"childhood_photograph":"chorus"));
                var instance=((Array)session.GetType().GetField("instances",f).GetValue(session)).GetValue(room.Id);
                var grid=CallPrivate(session,"BuildSpawnSpace",room,instance);
                var gt=grid.GetType();
                Assert.That((bool)gt.GetMethod("HasUsableDoorRoutes",f).Invoke(grid,Array.Empty<object>()),Is.True);
                int entrySide=Enumerable.Range(0,4).First(i=>(room.Exits&FloorGrid.Direction(i))!=0);
                Vector3 entry=(Vector3)gt.GetMethod("PlayerEntry",f).Invoke(grid,new object[]{entrySide});
                var reach=(bool[])gt.GetMethod("ReachableFrom",f).Invoke(grid,new object[]{entry});
                var point=gt.GetMethod("Point",f);
                var points=Enumerable.Range(0,reach.Length).Where(i=>reach[i])
                    .Select(i=>(Vector3)point.Invoke(grid,new object[]{i})).ToArray();
                var dims=(Vector2)CallPrivate(session,"RoomDimensions",room);
                var target=id=="ch2-missing-water"?new Vector3(dims.x*.28f,0,dims.y*.28f):
                    new Vector3(-dims.x*.28f,0,dims.y*.28f);
                Vector3 world=root.transform.TransformPoint(points.OrderBy(v=>(v-target).sqrMagnitude).First());
                world.y=player.transform.position.y;
                Place(world);yield return new WaitForSecondsRealtime(.6f);
                if(!string.IsNullOrEmpty(directory))CaptureMinorRoom(directory,id+"-comparison");
                // Real 52 degree camera close-up, not a detached showroom render.
                var local=root.transform.InverseTransformPoint(pickup.transform.position);
                var close=points.OrderBy(v=>(v-(local+new Vector3(1.0f,0,-1.25f))).sqrMagnitude).First();
                world=root.transform.TransformPoint(close);world.y=player.transform.position.y;
                Place(world);yield return new WaitForSecondsRealtime(.6f);
                Assert.That(Camera.main.transform.eulerAngles.x,Is.EqualTo(52f).Within(.15f));
                if(!string.IsNullOrEmpty(directory))CaptureMinorRoom(directory,id+"-close");
                var glow=pickup.GetComponentsInChildren<Light>(true).Single(l=>l.name=="Reward tray soft glow");
                Assert.That(glow.isActiveAndEnabled,Is.True);
                Assert.That(glow.shadows,Is.EqualTo(LightShadows.None));
                if(!string.IsNullOrEmpty(directory))
                {
                    CaptureMinorRoom(directory,id+"-glow-on");
                    glow.enabled=false;
                    CaptureMinorRoom(directory,id+"-glow-off");
                    glow.enabled=true;
                }
                Debug.Log($"FP_CH2_REWARD_TRAY actual {id} item={Prop<object>(pickup,"ItemId")} routes=true");
                // Collect via the existing gameplay interaction; the tray disappears with its pickup.
                world=pickup.transform.position;world.y=player.transform.position.y;
                Place(world);yield return null;
                Assert.That((bool)Call(pickup,"InRange",player.transform),Is.True);
                Assert.That((bool)Call(pickup,"Take",player),Is.True);
                Assert.That(pickup.gameObject.activeSelf,Is.False);
                Assert.That(tray.gameObject.activeInHierarchy,Is.False);
                Assert.That(glow.gameObject.activeInHierarchy,Is.False);
            }
        }

        [UnityTest]
        public IEnumerator ChildhoodIIShapedRoomWallJunctionsUseMitresInActualGameplay()
        {
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            string directory=System.Environment.GetEnvironmentVariable("FP_CH2_SHAPE_PROOF_DIR");
            if(!string.IsNullOrEmpty(directory))System.IO.Directory.CreateDirectory(directory);
            // Seed 13 provides both authored shaped rooms without special-room overrides.
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
            yield return OpenPreview(13,false);
            Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
            int junctions=0;
            foreach(string id in new[]{"ch2-stretched-hall","ch2-unwound-toyroom"})
            {
                var room=layout.Rooms.Single(r=>r.Template.Identifier==id&&
                    layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
                CallPrivate(session,"DiscardEnvironmentWarmup");
                session.GetType().GetField("roomFormatVersion",f).SetValue(session,RoomFormatPlan.ShapeVersion);
                var formats=(RoomFormat[])session.GetType().GetField("roomFormats",f).GetValue(session);
                formats[room.Id]=RoomFormat.Standard;
                var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>
                    layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                Assert.That(Current,Is.SameAs(room));
                if(Progress(Current)=="Active")yield return ClearCombat();
                yield return new WaitForSecondsRealtime(1.35f);
                var root=Prop<Component>(run,"CurrentRoom");
                Assert.That(root.GetComponentsInChildren<Transform>(false).Any(t=>t.name=="Shaped floor collision"),Is.True,id);
                Assert.That(root.GetComponentsInChildren<MonoBehaviour>(true)
                    .Any(c=>c&&c.GetType().Name=="RoomShapeJunctionVisuals"),Is.True,id+" missing rendered mitre pass");
                var meshes=root.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.sharedMesh&&
                    m.sharedMesh.name.EndsWith("mitred junction",StringComparison.Ordinal)).ToArray();
                Assert.That(meshes.Length,Is.GreaterThanOrEqualTo(room.Template.ShapeCutouts.Length*10),id);
                var instance=((Array)session.GetType().GetField("instances",f).GetValue(session)).GetValue(room.Id);
                var grid=CallPrivate(session,"BuildSpawnSpace",room,instance);
                var gt=grid.GetType();
                Assert.That((bool)gt.GetMethod("HasUsableDoorRoutes",f).Invoke(grid,Array.Empty<object>()),Is.True,id);
                int entrySide=Enumerable.Range(0,4).First(i=>(room.Exits&FloorGrid.Direction(i))!=0);
                Vector3 entry=(Vector3)gt.GetMethod("PlayerEntry",f).Invoke(grid,new object[]{entrySide});
                var reach=(bool[])gt.GetMethod("ReachableFrom",f).Invoke(grid,new object[]{entry});
                var point=gt.GetMethod("Point",f);
                var points=Enumerable.Range(0,reach.Length).Where(i=>reach[i])
                    .Select(i=>(Vector3)point.Invoke(grid,new object[]{i})).ToArray();
                Assert.That(points,Is.Not.Empty,id);
                var saved=player.transform.position;
                var controller=player.GetComponent<CharacterController>();
                var cuts=room.Template.ShapeCutouts.ToArray();
                foreach(Vector4 cut in cuts)
                {
                    bool west=cut.x<0f,north=cut.y>0f;
                    float innerX=(west?cut.z:cut.x),innerZ=(north?cut.y:cut.w);
                    var name=(west?"W":"E")+(north?"N":"S");
                    var joints=new[]{new Vector3(innerX,0,innerZ),
                        new Vector3(west?-8f:8f,0,innerZ),
                        new Vector3(innerX,0,north?6f:-6f)};
                    for(int i=0;i<joints.Length;i++)
                    {
                        Vector3 target=joints[i];
                        bool positioned=false;
                        foreach(var p in points.OrderBy(v=>(v-target).sqrMagnitude))
                        {
                            Vector3 world=root.transform.TransformPoint(p);world.y=saved.y;
                            Vector3 center=world+player.transform.TransformVector(controller.center);
                            float radius=controller.radius*.95f,axis=Mathf.Max(0,controller.height*.5f-radius);
                            if(Physics.CheckCapsule(center+Vector3.up*axis,center-Vector3.up*axis,radius,
                                LayerMask.GetMask("EnvironmentSolid"),QueryTriggerInteraction.Ignore))continue;
                            Place(world);positioned=true;break;
                        }
                        Assert.That(positioned,Is.True,id+" "+name+" joint "+i+" not reachable");
                        yield return new WaitForSecondsRealtime(.55f);
                        Assert.That(Camera.main.transform.eulerAngles.x,Is.EqualTo(52f).Within(.15f));
                        if(!string.IsNullOrEmpty(directory))CaptureMinorRoom(directory,id+"-"+name+"-join"+i);
                        junctions++;
                    }
                }
                Place(saved);
                Debug.Log($"FP_CH2_SHAPED_MITRES {id} cuts={cuts.Length} meshes={meshes.Length} routes=true");
            }
            Assert.That(junctions,Is.EqualTo(18));
        }


        [UnityTest]
        public IEnumerator DirectChildhoodIIPreviewStartsInRealSecondFloorWithoutACheckpoint()
        {
            yield return OpenLaterFloor(1, "ch2-", "CHILDHOOD II");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIIReusesFittedApprovedFurnitureInActualCampaignRooms()
        {
            const string visual="Childhood II approved furniture visual";
            string capture=System.Environment.GetEnvironmentVariable("FP_CH2_LEGACY_FURNITURE_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(capture))System.IO.Directory.CreateDirectory(capture);
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var counts=new Dictionary<string,int>{
                ["ch2-landing"]=1,["ch2-crooked-gallery"]=1,["ch2-nursery-after"]=1,
                ["ch2-linen-canyon"]=4,["ch2-sideways-kitchen"]=2,["ch2-television-tide"]=5,
                ["ch2-unclaimed-gifts"]=1
            };
            foreach(var entry in counts)
            {
                int seed=Enumerable.Range(1,256).First(value=>
                {
                    var plan=FloorGenerator.Generate(config,value,t=>t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",
                        FloorModifierRules.ForSeed(value),true)
                        .WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
                    return plan.Rooms.Any(r=>r.Template.Identifier==entry.Key && r.Kind!=RoomKind.Secret &&
                        plan.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
                });
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(seed,false);
                Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
                var room=layout.Rooms.First(r=>r.Template.Identifier==entry.Key&&r.Kind!=RoomKind.Secret&&
                    layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
                if(room!=Current)
                {
                    var side=Enumerable.Range(0,4).Select(FloorGrid.Direction)
                        .First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                }
                yield return new WaitForSecondsRealtime(1.3f);
                Assert.That(Current,Is.SameAs(room));
                yield return ClearCombat();
                var current=Prop<Component>(run,"CurrentRoom");
                var models=current.GetComponentsInChildren<Transform>(true)
                    .Where(x=>x.name==visual&&x.gameObject.activeInHierarchy).ToArray();
                Assert.That(models.Length,Is.EqualTo(entry.Value),entry.Key);
                var camera=Camera.main;
                Assert.That(camera.transform.eulerAngles.x,Is.EqualTo(52f).Within(.1f));
                var body=player.GetComponent<CharacterController>();
                int solid=LayerMask.GetMask("EnvironmentSolid");
                foreach(var holder in models)
                {
                    var render=holder.GetComponentsInChildren<MeshRenderer>(true);
                    Assert.That(render.Length,Is.Positive);
                    Assert.That(render.All(r=>r.enabled&&r.sharedMaterial!=null&&
                        r.sharedMaterial.shader!=null&&r.sharedMaterial.shader.name!="Hidden/InternalErrorShader"),Is.True);
                    Assert.That(holder.GetComponentsInChildren<Collider>(true),Is.Empty);
                    var bounds=render[0].bounds;
                    foreach(var surface in render.Skip(1))bounds.Encapsulate(surface.bounds);
                    if(!string.IsNullOrEmpty(capture))
                    {
                        // Move Adam, not the approved 52-degree camera. Choose a
                        // physical free camera approach inside the actual room.
                        Vector3 inward=Vector3.ProjectOnPlane(current.transform.position-bounds.center,Vector3.up).normalized;
                        if(inward.sqrMagnitude<.01f)inward=Vector3.forward;
                        Vector2 dimensions=(Vector2)CallPrivate(session,"RoomDimensions",room);
                        foreach(var distance in new[]{2.4f,1.8f,3.0f})
                        {
                            Vector3 point=bounds.center+inward*distance;point.y=player.transform.position.y;
                            Vector3 p=current.transform.InverseTransformPoint(point);
                            if(Mathf.Abs(p.x)>dimensions.x*.5f-.70f||Mathf.Abs(p.z)>dimensions.y*.5f-.70f)continue;
                            Vector3 middle=point+body.transform.TransformVector(body.center);
                            float axis=Mathf.Max(0,body.height*.5f-body.radius);
                            if(Physics.CheckCapsule(middle+Vector3.up*axis,middle-Vector3.up*axis,
                                body.radius*.95f,solid,QueryTriggerInteraction.Ignore))continue;
                            Place(point);
                            break;
                        }
                        yield return new WaitForSecondsRealtime(.42f);
                        Vector3 view=camera.WorldToViewportPoint(bounds.center);
                        Debug.Log($"FP_CH2_LEGACY_FURNITURE_VIEW {entry.Key}/{holder.parent.name}: {view}");
                        string index=Array.IndexOf(models,holder).ToString("00");
                        SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(capture,
                            entry.Key+"-"+index+".png"));
                    }
                    Debug.Log($"FP_CH2_LEGACY_FURNITURE_LIVE {entry.Key}/{holder.parent.name} seed={seed}");
                }
                if(pad!=null)InputSystem.RemoveDevice(pad);
                pad=null;
            }
        }

        // Native runtime inventory, not concept art or a static prefab-only review. All
        // generated templates and eight special overlays have individual coverage keys.
        // Old two bosses retained only for checkpoint compatibility are covered separately
        // by ChildhoodIIArtReview.Capture (which renders all 27 authored templates).
        [UnityTest, Timeout(1200000)]
        public IEnumerator ChildhoodIIAllGeneratedRoomLayoutAudit()
        {
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            string directory=System.Environment.GetEnvironmentVariable("FP_CH2_LAYOUT_AUDIT_DIR");
            if(string.IsNullOrEmpty(directory))Assert.Ignore("Manual complete-room capture; set FP_CH2_LAYOUT_AUDIT_DIR to a new output directory.");
            System.IO.Directory.CreateDirectory(directory);
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var expected=new HashSet<string>(config.Templates.Where(t=>
                t.Identifier!="ch2-static-archive"&&t.Identifier!="ch2-nursery-stage").Select(t=>t.Identifier));
            var specials=new HashSet<string>(Enumerable.Range(1,8)
                .Select(i=>"special-"+((ChildhoodIISpecialRoomKind)i).ToString()));
            expected.UnionWith(specials);
            var pending=new HashSet<string>(expected);
            var covered=new HashSet<string>();
            var notes=new List<string>{"key\tseed\troom\texits\twidth\tdepth\tshape\tdoorRoutes\trenderers\tsolids"};
            var issues=new List<string>();
            string Key(FloorLayout plan,FloorRoom room)
            {
                var special=plan.SpecialRooms.KindFor(room.Id);
                return special!=ChildhoodIISpecialRoomKind.None?"special-"+special:room.Template.Identifier;
            }
            // Greedy set coverage over candidate generated seeds makes this run tractable,
            // while every claimed room is re-identified in a real live preview.
            var plans=Enumerable.Range(1,512).Select(seed=>(seed,plan:FloorGenerator.Generate(config,seed,
                t=>t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",FloorModifier.None,true)
                .WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion))).ToArray();
            while(pending.Count>0)
            {
                var candidate=plans.OrderByDescending(c=>c.plan.Rooms.Select(r=>Key(c.plan,r))
                    .Distinct().Count(pending.Contains)).First();
                if(!candidate.plan.Rooms.Any(r=>pending.Contains(Key(candidate.plan,r))))
                    break;
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(candidate.seed,false);
                Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
                int prior=pending.Count;
                foreach(var room in layout.Rooms.ToArray())
                {
                    string key=Key(layout,room);
                    if(!pending.Contains(key))continue;
                    if(room!=Current)
                    {
                        var side=Enumerable.Range(0,4).Select(FloorGrid.Direction)
                            .First(x=>(room.Exits&x)!=0);
                        CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    }
                    yield return new WaitForSecondsRealtime(1.35f);
                    Assert.That(Current,Is.SameAs(room),key);
                    var root=Prop<Component>(run,"CurrentRoom");
                    var instance=((Array)session.GetType().GetField("instances",f).GetValue(session)).GetValue(room.Id);
                    var grid=instance.GetType().GetField("SpawnSpace",f).GetValue(instance);
                    var physicalGrid=CallPrivate(session,"BuildSpawnSpace",room,instance);
                    bool storedGrid=grid!=null;
                    if(grid==null)grid=physicalGrid;
                    var dims=(Vector2)CallPrivate(session,"RoomDimensions",room);
                    bool shaped=root.GetComponentsInChildren<Transform>(false).Any(t=>t.name=="Shaped floor collision");
                    bool routes=grid!=null&&(bool)grid.GetType().GetMethod("HasUsableDoorRoutes",f)
                        .Invoke(grid,Array.Empty<object>());
                    bool physicalRoutes=physicalGrid!=null&&(bool)physicalGrid.GetType().GetMethod("HasUsableDoorRoutes",f).Invoke(physicalGrid,Array.Empty<object>());
                    if(!routes||!physicalRoutes)issues.Add(key+" door route: stored="+storedGrid+" grid="+routes+" physical="+physicalRoutes);
                    var renderers=root.GetComponentsInChildren<Renderer>(false).Where(r=>r.enabled).ToArray();
                    var solid=root.GetComponentsInChildren<Collider>(false).Where(c=>c.enabled&&!c.isTrigger&&
                        c.gameObject.layer==LayerMask.NameToLayer("EnvironmentSolid")).ToArray();
                    Physics.SyncTransforms();
                    string prefix=key+"-seed"+candidate.seed+"-r"+room.Id;
                    CaptureMinorRoom(directory,prefix+"-entry");
                    if(Progress(Current)=="Active")
                    {
                        if(room.Kind==RoomKind.Boss)
                        {
                            var boss=Prop<Component>(root,"Boss");
                            Assert.That(boss,Is.Not.Null,key);
                            yield return WaitFor(()=>!Prop<bool>(boss,"IntroActive"));
                            Call(Prop<Component>(boss,"Health"),"ApplyDamage",1000f,Vector3.zero,player.gameObject);
                            yield return WaitFor(()=>Prop<bool>(boss,"Cleared"));
                            yield return WaitFor(()=>Progress(Current)=="Cleared");
                        }
                        else yield return ClearCombat();
                        // Combat objects may be destroyed on clearance; recount static scenery.
                        renderers=root.GetComponentsInChildren<Renderer>(false).Where(r=>r.enabled).ToArray();
                        solid=root.GetComponentsInChildren<Collider>(false).Where(c=>c.enabled&&!c.isTrigger&&
                            c.gameObject.layer==LayerMask.NameToLayer("EnvironmentSolid")).ToArray();
                        Physics.SyncTransforms();
                    }
                    var inventory=new List<string>{"type\tpath\tcenter\tsize\tmaterials\tviewport"};
                    string PathOf(Transform t)
                    {
                        var names=new List<string>();
                        for(;t&&t!=root.transform;t=t.parent)names.Add(t.name);
                        names.Reverse();return string.Join("/",names);
                    }
                    foreach(var r in renderers)
                    {
                        var b=r.bounds;
                        var m=r.sharedMaterials;
                        if(m.Any(x=>!x||!x.shader||ShaderUtil.ShaderHasError(x.shader)))
                            issues.Add(key+" shader/material "+PathOf(r.transform));
                        var v=Camera.main.WorldToViewportPoint(b.center);
                        inventory.Add("render\t"+PathOf(r.transform)+"\t"+b.center.ToString("F3")+"\t"+b.size.ToString("F3")+
                            "\t"+string.Join(",",m.Select(x=>x?x.name:"MISSING"))+"\t"+v.ToString("F3"));
                    }
                    foreach(var c in solid)
                        inventory.Add("solid\t"+PathOf(c.transform)+"\t"+c.bounds.center.ToString("F3")+"\t"+c.bounds.size.ToString("F3")+"\t\t");
                    // Report candidate intersections between distinct substantial objects.
                    // Compound mesh parts, wall joints and floor shells are not automatically bugs.
                    var boxes=solid.OfType<BoxCollider>().Where(c=>c.bounds.max.y>.20f&&c.bounds.min.y<1.42f&&
                        c.bounds.size.x<dims.x*.7f&&c.bounds.size.z<dims.y*.7f).ToArray();
                    for(int i=0;i<boxes.Length;i++)for(int j=i+1;j<boxes.Length;j++)
                    {
                        var x=boxes[i];var y=boxes[j];
                        if(x.transform.IsChildOf(y.transform)||y.transform.IsChildOf(x.transform)||
                            x.transform.parent==y.transform.parent||!x.bounds.Intersects(y.bounds))continue;
                        if(Physics.ComputePenetration(x,x.transform.position,x.transform.rotation,y,
                            y.transform.position,y.transform.rotation,out _,out float depth)&&depth>.08f)
                            inventory.Add("overlap-candidate\t"+PathOf(x.transform)+" <> "+PathOf(y.transform)+"\t"+depth.ToString("F3"));
                    }
                    // Capture the real camera looking from reachable points toward each
                    // quadrant, not a zoomed-out fake render or new camera configuration.
                    if(grid!=null)
                    {
                        int side=Enumerable.Range(0,4).First(i=>(room.Exits&FloorGrid.Direction(i))!=0);
                        var gt=grid.GetType();
                        Vector3 entry=(Vector3)gt.GetMethod("PlayerEntry",f).Invoke(grid,new object[]{side});
                        var reach=(bool[])gt.GetMethod("ReachableFrom",f).Invoke(grid,new object[]{entry});
                        var point=gt.GetMethod("Point",f);
                        var points=Enumerable.Range(0,reach.Length).Where(i=>reach[i])
                            .Select(i=>(Vector3)point.Invoke(grid,new object[]{i})).ToArray();
                        var saved=player.transform.position;
                        var controller=player.GetComponent<CharacterController>();
                        foreach(var target in new[]{new Vector3(-dims.x*.28f,0,dims.y*.28f),
                            new Vector3(dims.x*.28f,0,dims.y*.28f),new Vector3(-dims.x*.28f,0,-dims.y*.28f),
                            new Vector3(dims.x*.28f,0,-dims.y*.28f)})
                        {
                            if(points.Length==0)break;
                            Vector3 world=root.transform.TransformPoint(points.OrderBy(v=>(v-target).sqrMagnitude).First());
                            world.y=saved.y;
                            Vector3 center=world+player.transform.TransformVector(controller.center);
                            float radius=controller.radius*.95f,axis=Mathf.Max(0,controller.height*.5f-radius);
                            if(Physics.CheckCapsule(center+Vector3.up*axis,center-Vector3.up*axis,radius,
                                LayerMask.GetMask("EnvironmentSolid"),QueryTriggerInteraction.Ignore))continue;
                            Place(world);
                            yield return new WaitForSecondsRealtime(.55f);
                            CaptureMinorRoom(directory,prefix+"-"+(target.x<0?"W":"E")+(target.z<0?"S":"N"));
                        }
                        Place(saved);
                    }
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(directory,prefix+".tsv"),inventory);
                    notes.Add($"{key}\t{candidate.seed}\t{room.Id}\t{room.Exits}\t{dims.x}\t{dims.y}\t{shaped}\t{routes}\t{renderers.Length}\t{solid.Length}");
                    string expectedBody=key switch
                    {
                        "special-TheBargain"=>"BargainDesk",
                        "special-SecondChance"=>"RewindBench",
                        "special-QuietRoom"=>"QuietNook",
                        _=>null
                    };
                    if(expectedBody!=null)
                    {
                        var bodyObject=root.GetComponentsInChildren<Transform>(false).FirstOrDefault(t=>t.name==expectedBody);
                        var box=bodyObject?bodyObject.GetComponent<BoxCollider>():null;
                        if(!box)issues.Add(key+" no solid native body at this seed (inspect placement and fallback)");
                        else
                        {
                            var center=box.bounds.center;
                            if(!box.Raycast(new Ray(center+Vector3.back*2f,Vector3.forward),out _,3f))
                                issues.Add(key+" body raycast missed");
                        }
                    }
                    covered.Add(key);pending.Remove(key);
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(directory,"manifest.tsv"),notes);
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(directory,"issues.txt"),issues);
                    Debug.Log($"FP_CH2_LAYOUT_AUDIT {key} {covered.Count}/{expected.Count} {candidate.seed}/{room.Id} routes={routes} solids={solid.Length}");
                }
                if(pad!=null)InputSystem.RemoveDevice(pad);
                pad=null;
                if(prior==pending.Count)break;
            }
            Assert.That(pending,Is.Empty,"Not actually visited: "+string.Join(",",pending));
            Assert.That(issues,Is.Empty,string.Join("\n",issues));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIIMirrorBackboardsBlockActualAdam()
        {
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
            yield return OpenPreview(441,false);
            var room=layout.Rooms.First(r=>r.Template.Identifier=="ch2-mirror-seam"&&layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
            if(Current!=room)
            {
                var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
            }
            yield return new WaitForSecondsRealtime(1.35f);
            Assert.That(Current,Is.SameAs(room));
            if(Progress(Current)=="Active")yield return ClearCombat();
            var root=Prop<Component>(run,"CurrentRoom");
            var boards=root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Stripped backboard").OrderBy(t=>t.localPosition.x).ToArray();
            Assert.That(boards.Length,Is.EqualTo(5));
            var body=player.GetComponent<CharacterController>();var saved=player.transform.position;
            var scale=body.transform.lossyScale;
            float radius=body.radius*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z)),height=body.height*Mathf.Abs(scale.y);
            float axis=Mathf.Max(0,height*.5f-radius);
            float core=radius-body.skinWidth*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z))-.012f;
            int solid=LayerMask.GetMask("EnvironmentSolid");var offset=body.transform.TransformVector(body.center);
            foreach(var board in boards)
            {
                var box=board.Find("Fitted backboard solid").GetComponent<BoxCollider>();
                Assert.That(box.enabled&&!box.isTrigger,Is.True);
                Vector3 center=box.transform.TransformPoint(box.center),toward=Vector3.ProjectOnPlane(root.transform.position-center,Vector3.up).normalized;
                var bscale=box.transform.lossyScale;float hx=Mathf.Abs(box.size.x*bscale.x)*.5f,hz=Mathf.Abs(box.size.z*bscale.z)*.5f;
                // The row is angled against the wall. A capsule can be shielded by
                // the preceding board during one arbitrary approach. Test real
                // accessible lanes at center and small face offsets; only accept
                // a cast in which this board is the first physical obstacle.
                Vector3 x=box.transform.right,z=box.transform.forward;
                var directions=new[]{x,-x,z,-z,toward,Vector3.forward,
                    (z+toward).normalized,(-z+toward).normalized}
                    .Where(v=>v.sqrMagnitude>.8f&&Vector3.Dot(v,toward)>.2f)
                    .OrderByDescending(v=>Vector3.Dot(v,toward)).ToArray();
                bool tested=false;int free=0,first=0,maxPushes=0;
                foreach(Vector3 direction in directions)
                {
                    float extent=Mathf.Abs(Vector3.Dot(x,direction))*hx+Mathf.Abs(Vector3.Dot(z,direction))*hz;
                    Vector3 tangent=Vector3.Cross(Vector3.up,direction).normalized;
                    foreach(float margin in new[]{.50f,.32f,.18f,.08f,.035f})
                    foreach(float lateral in new[]{0f,.07f,-.07f,.13f,-.13f})
                    {
                        Vector3 start=center+direction*(extent+radius+margin)+tangent*lateral-offset;start.y=saved.y;
                        Vector3 mid=start+offset;
                        if(Physics.CheckCapsule(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.98f,solid,QueryTriggerInteraction.Ignore))continue;
                        free++;
                        var hits=Physics.CapsuleCastAll(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.95f,-direction,1.3f,solid,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray();
                        if(hits.Length==0||!hits.Any(h=>h.collider==box&&h.distance<=hits[0].distance+.012f))continue;
                        first++;Place(start);int pushes=0;
                        for(int step=0;step<40;step++)
                        {
                            var flags=body.Move(-direction*.045f);
                            Physics.SyncTransforms();
                            Vector3 actual=body.transform.TransformPoint(body.center);
                            Assert.That(Physics.OverlapCapsule(actual+Vector3.up*axis,actual-Vector3.up*axis,core,solid,QueryTriggerInteraction.Ignore).Any(hit=>hit==box),Is.False,"Board penetrated");
                            if((flags&CollisionFlags.Sides)!=0&&Vector3.Distance(actual,box.ClosestPoint(actual))<=radius+.08f)pushes++;
                            if(pushes>=8)break;
                        }
                        maxPushes=Mathf.Max(maxPushes,pushes);
                        if(pushes>=8){tested=true;break;}
                    }
                    if(tested)break;
                }
                Debug.Log($"FP_CH2_MIRROR_BACKBOARD_APPROACH {board.localPosition} free={free} first={first} pushes={maxPushes}");
                Assert.That(tested,Is.True,"Actual Adam must meet the backboard at "+board.localPosition);
                Debug.Log($"FP_CH2_MIRROR_BACKBOARD_CONTACT {board.localPosition} eight blocked pushes");
                Place(saved);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIIScenicBodiesBlockActualAdamAndKeepPaths()
        {
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var variants=new[]{
                (seed:13,kind:ChildhoodIISpecialRoomKind.QuietRoom,name:"QuietNook"),
                (seed:441,kind:ChildhoodIISpecialRoomKind.SecondChance,name:"RewindBench"),
                (seed:280,kind:ChildhoodIISpecialRoomKind.TheBargain,name:"BargainDesk"),
                (seed:13,kind:ChildhoodIISpecialRoomKind.QuietRoom,name:"QuietWindowsill"),
                (seed:13,kind:ChildhoodIISpecialRoomKind.LostAndFound,name:"Lost and found scenic register"),
                (seed:441,kind:ChildhoodIISpecialRoomKind.TheCollector,name:"Collector scenic display cabinet"),
                (seed:13,kind:ChildhoodIISpecialRoomKind.BehindTheWall,name:"PaperLayers"),
                (seed:441,kind:ChildhoodIISpecialRoomKind.WrongDoor,name:"Wrong Door scenic slab"),
                (seed:441,kind:ChildhoodIISpecialRoomKind.WrongDoor,name:"Wrong Door scenic marks"),
                (seed:441,kind:ChildhoodIISpecialRoomKind.DoubleTrouble,name:"TwinStandLeft"),
                (seed:441,kind:ChildhoodIISpecialRoomKind.DoubleTrouble,name:"TwinStandRight")
            };
            foreach(var variant in variants)
            {
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(variant.seed,false);
                var room=layout.Rooms.First(r=>layout.SpecialRooms.KindFor(r.Id)==variant.kind);
                var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(room.Exits&x)!=0);
                if(room!=Current)CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                yield return new WaitForSecondsRealtime(1.35f);
                Assert.That(Current,Is.SameAs(room),variant.name);
                if(Progress(Current)=="Active")yield return ClearCombat();
                var root=Prop<Component>(run,"CurrentRoom");
                var instance=((Array)session.GetType().GetField("instances",f).GetValue(session)).GetValue(room.Id);
                var grid=instance.GetType().GetField("SpawnSpace",f).GetValue(instance);
                var physical=CallPrivate(session,"BuildSpawnSpace",room,instance);
                Assert.That(grid,Is.Not.Null);
                Assert.That((bool)grid.GetType().GetMethod("HasUsableDoorRoutes",f).Invoke(grid,Array.Empty<object>()),Is.True);
                Assert.That((bool)physical.GetType().GetMethod("HasUsableDoorRoutes",f).Invoke(physical,Array.Empty<object>()),Is.True);
                var box=root.GetComponentsInChildren<Transform>().Single(x=>x.name==variant.name).GetComponent<BoxCollider>();
                Assert.That(box&&box.enabled&&!box.isTrigger,Is.True,variant.name);
                Assert.That(box.gameObject.layer,Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                var playerBody=player.GetComponent<CharacterController>();
                var saved=player.transform.position;
                var center=box.bounds.center; var extents=box.bounds.extents;
                var offset=playerBody.transform.TransformVector(playerBody.center);
                float radius=playerBody.radius*Mathf.Max(Mathf.Abs(playerBody.transform.lossyScale.x),Mathf.Abs(playerBody.transform.lossyScale.z));
                float height=playerBody.height*Mathf.Abs(playerBody.transform.lossyScale.y);
                float axis=Mathf.Max(0,height*.5f-radius);
                float core=radius-playerBody.skinWidth*Mathf.Max(Mathf.Abs(playerBody.transform.lossyScale.x),Mathf.Abs(playerBody.transform.lossyScale.z))-.012f;
                int solid=LayerMask.GetMask("EnvironmentSolid");
                bool checkedFace=false;
                foreach(var face in new[]{(normal:Vector3.right,extent:extents.x),(normal:Vector3.left,extent:extents.x),
                    (normal:Vector3.forward,extent:extents.z),(normal:Vector3.back,extent:extents.z)})
                {
                    Vector3 start=center+face.normal*(face.extent+radius+.50f)-offset;start.y=saved.y;
                    Vector3 mid=start+offset;
                    Physics.SyncTransforms();
                    if(Physics.CheckCapsule(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.98f,solid,QueryTriggerInteraction.Ignore))continue;
                    var hits=Physics.CapsuleCastAll(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.95f,
                        -face.normal,2f,solid,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray();
                    if(hits.Length==0||hits[0].collider!=box)continue;
                    Place(start);
                    int pushes=0;
                    for(int step=0;step<40;step++)
                    {
                        var flags=playerBody.Move(-face.normal*.055f);
                        Physics.SyncTransforms();
                        Vector3 actual=playerBody.transform.TransformPoint(playerBody.center);
                        Assert.That(Physics.OverlapCapsule(actual+Vector3.up*axis,actual-Vector3.up*axis,core,
                            solid,QueryTriggerInteraction.Ignore).Any(hit=>hit==box),Is.False,variant.name+" penetrated");
                        if((flags&CollisionFlags.Sides)!=0&&Vector3.Dot(actual-center,face.normal)-face.extent<=radius+.1f)pushes++;
                        if(pushes>=8)break;
                    }
                    if(pushes>=8){checkedFace=true;break;}
                }
                Assert.That(checkedFace,Is.True,variant.name+" did not block eight actual controller pushes");
                Debug.Log($"FP_CH2_SCENIC_BODY_REAL {variant.name} seed={variant.seed} eight pushes blocked");
                string output=System.Environment.GetEnvironmentVariable("FP_CH2_LAYOUT_AUDIT_DIR");
                if(!string.IsNullOrEmpty(output)){yield return new WaitForSecondsRealtime(.8f);CaptureMinorRoom(output,variant.name+"-actual-contact");}
                Place(saved);
                if(pad!=null)InputSystem.RemoveDevice(pad);pad=null;
            }
        }
        [UnityTest, Timeout(120000)]
        public IEnumerator ChildhoodIISpecialFloorWearRestsOnRealFloorAndRenders()
        {
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
            yield return OpenPreview(1,false);
            var room=layout.Rooms.First(r=>layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.LostAndFound);
            var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
            if(Current!=room)CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
            yield return new WaitForSecondsRealtime(1.35f);
            Assert.That(Current,Is.SameAs(room));
            var root=Prop<Component>(run,"CurrentRoom");
            var marks=root.GetComponentsInChildren<MeshRenderer>(false).Where(r=>r.name=="Floor wear · scuffed surface").ToArray();
            Assert.That(marks,Is.Not.Empty);
            string directory=System.Environment.GetEnvironmentVariable("FP_CH2_WEAR_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(directory))CaptureMinorRoom(directory,"wear-room");
            foreach(var m in marks)
            {
                var mesh=m.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.bounds.size.y,Is.LessThan(.0001f));
                Assert.That(m.GetComponentsInChildren<Collider>(),Is.Empty);
                Assert.That(m.sharedMaterial.shader.name,Is.EqualTo("FamilyPortrait/ChildhoodIIFloorWear"));
                // The local room floor sits at zero; all vertices are in the same thin plane.
                Assert.That(m.transform.localPosition.y,Is.EqualTo(.008f).Within(.0001f));
                if(!string.IsNullOrEmpty(directory))
                {
                    var camera=Camera.main;var saved=camera.transform.position;
                    camera.transform.position=m.bounds.center-camera.transform.forward*2.7f;
                    try{CaptureMinorRoom(directory,"wear-close-"+Array.IndexOf(marks,m));}
                    finally{camera.transform.position=saved;}
                }
                Assert.That(ShaderUtil.ShaderHasError(m.sharedMaterial.shader),Is.False);
                Debug.Log($"FP_FLOOR_WEAR_LIVE room={room.Id} world={m.transform.position} tris={mesh.triangles.Length/3}");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIILostFoundSceneryAppearsInRealSpecialRooms()
        {
            var visited = new HashSet<string>();
            string directory = System.Environment.GetEnvironmentVariable("FP_CH2_LOST_FOUND_CAPTURE_DIR");
            for (int seed=1;seed<=24&&visited.Count<3;seed++)
            {
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(seed,false);
                var rooms=layout.Rooms.Where(r=>layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.LostAndFound ||
                    layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.TheCollector).ToArray();
                foreach(var room in rooms)
                {
                    if(room!=Current)
                    {
                        var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                        CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    }
                    yield return new WaitForSecondsRealtime(1.35f);
                    Assert.That(Current,Is.SameAs(room));
                    var root=Prop<Component>(run,"CurrentRoom");
                    foreach(string name in new[]{"PigeonholeParcels","ClaimStubs","CollectionStubs"})
                    {
                        var model=root.GetComponentsInChildren<Transform>(false).SingleOrDefault(t=>t.name==name);
                        if(!model || !visited.Add(name))continue;
                        var filter=model.GetComponent<MeshFilter>();
                        var renderer=model.GetComponent<MeshRenderer>();
                        Assert.That(filter.sharedMesh,Is.SameAs(Resources.Load<Mesh>("ChildhoodIISpecialArt/LostFoundScenery/"+(name=="CollectionStubs"?"ClaimStubs":name)+"Native")));
                        Assert.That(renderer.sharedMaterials.All(m=>m&&!ShaderUtil.ShaderHasError(m.shader)&&m.GetTexture("_BaseMap")!=null),Is.True);
                        if(name=="PigeonholeParcels")
                        {
                            var bodies=model.GetComponents<BoxCollider>();
                            Assert.That(bodies,Has.Length.EqualTo(3));
                            Physics.SyncTransforms();
                            Assert.That(bodies.All(b=>b.enabled&&!b.isTrigger&&b.gameObject.layer==LayerMask.NameToLayer("EnvironmentSolid")),Is.True);
                        }
                        else Assert.That(model.GetComponentsInChildren<Collider>(),Is.Empty);
                        Debug.Log($"FP_LOST_FOUND_LIVE seed={seed} room={room.Id} {name} world={model.position}");
                        if(!string.IsNullOrEmpty(directory))
                        {
                            var saved = player.transform.position;
                            var controller=player.GetComponent<CharacterController>();
                            int solid=LayerMask.GetMask("EnvironmentSolid");
                            var away=(root.transform.position-model.position);away.y=0f;
                            if(away.sqrMagnitude<.01f)away=Vector3.back;
                            Vector3 toward=model.position+away.normalized*1.65f;toward.y=saved.y;
                            Vector3 center=toward+player.transform.TransformVector(controller.center);
                            float radius=controller.radius*.95f, axis=Mathf.Max(0f,controller.height*.5f-radius);
                            if(!Physics.CheckCapsule(center+Vector3.up*axis,center-Vector3.up*axis,radius,solid,QueryTriggerInteraction.Ignore))
                            {
                                Place(toward);
                                yield return new WaitForSecondsRealtime(1.15f);
                            }
                            CaptureMinorRoom(directory,name+"-game");
                            var camera=Camera.main;
                            // In-world detail capture: same 52-degree direction and FOV, closer to the
                            // actual mesh; no changed lighting, materials, scene, or production camera.
                            var original=camera.transform.position;
                            Vector3 focus=model.position+Vector3.up*(name=="PigeonholeParcels"?.66f:.02f);
                            camera.transform.position=focus-camera.transform.forward*(name=="PigeonholeParcels"?4.8f:3.2f);
                            try { CaptureMinorRoom(directory,name+"-detail"); }
                            finally { camera.transform.position=original; Place(saved); }
                        }
                    }
                }
                if(pad!=null)InputSystem.RemoveDevice(pad);
                pad=null;
            }
            CollectionAssert.AreEquivalent(new[]{"PigeonholeParcels","ClaimStubs","CollectionStubs"},visited);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ChildhoodIIPhysicalHazardsAppearAndPlayRecordedCuesInGeneratedRooms()
        {
            string target=System.Environment.GetEnvironmentVariable("FP_CH2_HAZARD_CAPTURE_DIR");
            string movie=System.Environment.GetEnvironmentVariable("FP_CH2_HAZARD_VIDEO_DIR");
            if(!string.IsNullOrEmpty(movie))System.IO.Directory.CreateDirectory(movie);
            if(!string.IsNullOrEmpty(target))System.IO.Directory.CreateDirectory(target);
            var expected=new HashSet<string>{"Wire","Television","Furniture","Mirror","Floor","Toy","MovingObstacle","Explosive"};
            string only=System.Environment.GetEnvironmentVariable("FP_CH2_HAZARD_PREVIEW_KIND");
            if(!string.IsNullOrEmpty(only))expected.IntersectWith(only.Split(','));
            Assert.That(expected.Count,Is.Positive);
            var captured=new HashSet<string>();
            var type=Type.GetType("FamilyPortrait.Environment.ChildhoodIIHazard, Assembly-CSharp",true);
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
            var phase=type.GetField("phase",f);var progress=type.GetProperty("PhaseProgress",f);var kind=type.GetProperty("Kind",f);
            string Phase(Component h)=>phase.GetValue(h).ToString();
            float ProgressOf(Component h)=>(float)progress.GetValue(h);
            for(int seed=1;seed<=16&&captured.Count<expected.Count;seed++)
            {
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(seed,false);
                var hp=Prop<Component>(run,"Health");hp.GetType().GetProperty("DamageEnabled").SetValue(hp,false);
                foreach(var room in layout.Rooms.Where(r=>r.Kind==RoomKind.Combat))
                {
                    if(captured.Count==expected.Count)break;
                    if(room!=Current)
                    {
                        var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                        CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    }
                    yield return new WaitForSecondsRealtime(1.35f);
                    Assert.That(Current,Is.SameAs(room));
                    var current=Prop<Component>(run,"CurrentRoom");
                    foreach(Component hazard in current.GetComponentsInChildren(type,false))
                    {
                        string id=kind.GetValue(hazard).ToString();
                        if(!expected.Contains(id)||captured.Contains(id))continue;
                        if(id!="Floor")
                        {
                            var authored=hazard.GetComponentsInChildren<Transform>(true).SingleOrDefault(x=>x.name=="Hazard model authored detail");
                            Assert.That(authored,Is.Not.Null,id+" actual room uses new source model, not fallback");
                            Assert.That(authored.GetComponentsInChildren<MeshRenderer>(true).All(r=>r.enabled&&r.sharedMaterials.All(m=>m&&!ShaderUtil.ShaderHasError(m.shader))),Is.True,id+" native source material renders");
                        }
                        if(id=="Floor")
                        {
                            var view=hazard.GetComponent(Type.GetType("FamilyPortrait.Environment.ChildhoodIIHazardPresentation, Assembly-CSharp",true));
                            bool ceramic=(bool)view.GetType().GetField("floorCeramic",f).GetValue(view);
                            Debug.Log("FP_HAZARD_FLOOR_FINISH "+room.Template.Identifier+" ceramic="+ceramic+" matches="+string.Join(",",current.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="FloorTile Mesh").SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name).Distinct()));
                            if(room.Template.Identifier=="ch2-missing-water")Assert.That(ceramic,Is.True,"Bathroom floor must use ceramic fragments");
                        }
                        // Actual generated mechanism, real camera and existing player. Test-only
                        // survival permission above; no hazard clock, reach or placement edits.
                        var capsule=player.GetComponent<CharacterController>();Vector3 source=hazard.transform.position;
                        Vector3 inward=Vector3.ProjectOnPlane(current.transform.position-source,Vector3.up).normalized;
                        if(inward.sqrMagnitude<.1f)inward=Vector3.back;
                        bool placed=false;
                        foreach(var heading in new[]{inward,Vector3.back,Vector3.left,Vector3.right,Vector3.forward})
                        {
                            float radius=id=="Toy"?1.15f:2.1f;
                            Vector3 point=source+heading*radius;point.y=player.transform.position.y;
                            Vector3 center=point+capsule.transform.TransformVector(capsule.center);
                            float axis=Mathf.Max(0f,capsule.height*.5f-capsule.radius);
                            if(Physics.CheckCapsule(center+Vector3.up*axis,center-Vector3.up*axis,capsule.radius*.95f,LayerMask.GetMask("EnvironmentSolid"),QueryTriggerInteraction.Ignore))continue;
                            Place(point);yield return new WaitForSecondsRealtime(.55f);
                            Vector3 v=Camera.main.WorldToViewportPoint(source+Vector3.up*.4f);
                            if(v.z>0&&v.x>.12f&&v.x<.88f&&v.y>.15f&&v.y<.85f){placed=true;break;}
                        }
                        if(!placed)continue;
                        if(id is "Furniture" or "Mirror" or "Explosive")
                        {
                            var health=hazard.GetComponent(Type.GetType("FamilyPortrait.Combat.Health, Assembly-CSharp",true));
                            if(Phase(hazard)!="Rest")continue;
                            if(!(bool)Call(health,"ApplyDamage",100f,Vector3.zero,player.gameObject))continue;
                        }
                        else if(id=="Toy"&&Phase(hazard)=="Rest")
                            CallPrivate(hazard,"Interact");
                        bool warned=false,released=false,warnSound=false,releaseSound=false;
                        int movieFrame=0;
                        string clip=string.IsNullOrEmpty(movie)?null:System.IO.Path.Combine(movie,id+"-"+seed+"-"+room.Id);
                        if(clip!=null)System.IO.Directory.CreateDirectory(clip);
                        float stop=Time.realtimeSinceStartup+9f;
                        var warning=Resources.Load<AudioClip>("ChildhoodIIHazardFoley/"+id+"-Warning");
                        var release=Resources.Load<AudioClip>("ChildhoodIIHazardFoley/"+id+"-Release");
                        Assert.That(warning,Is.Not.Null);Assert.That(release,Is.Not.Null);
                        while(Time.realtimeSinceStartup<stop&&(!released||(clip!=null&&Phase(hazard)=="Active")))
                        {
                            string now=Phase(hazard);
                            if(clip!=null && (now=="Warning" || now=="Active") && movieFrame<85)
                            {
                                if(movieFrame==0)
                                {
                                    // Deterministic capture only; game physics and the hazard clock
                                    // still use their original seconds. No camera override.
                                    Time.captureFramerate=20;
                                    stop=Time.realtimeSinceStartup+35f;
                                }
                                CaptureHazardMovieFrame(Camera.main,System.IO.Path.Combine(clip,$"{movieFrame++:D4}.jpg"));
                            }
                            if(now=="Warning")
                            {
                                warnSound|=Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a=>a.clip==warning&&Vector3.Distance(a.transform.position,source)<2.7f);
                                if(!warned&&ProgressOf(hazard)>=.28f)
                                {
                                    warned=true;
                                    if(!string.IsNullOrEmpty(target))SchoolRoomPresentationPlayModeTests.Capture(Camera.main,System.IO.Path.Combine(target,id+"-warning.png"));
                                }
                            }
                            if(now=="Active")
                            {
                                releaseSound|=Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a=>a.clip==release&&Vector3.Distance(a.transform.position,source)<2.7f);
                                if(!released&&warned&&ProgressOf(hazard)>=(id=="Furniture"?.58f:.22f)&&ProgressOf(hazard)<.85f)
                                {
                                    var mark=hazard.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r=>r.name.Contains("physical action"));
                                    Assert.That(mark&&mark.enabled,Is.True,id+" authored solid release visible");
                                    Assert.That(Camera.main.transform.eulerAngles.x,Is.EqualTo(52f).Within(.15f));
                                    if(!string.IsNullOrEmpty(target))SchoolRoomPresentationPlayModeTests.Capture(Camera.main,System.IO.Path.Combine(target,id+"-active.png"));
                                    released=true;
                                }
                            }
                            if(!released||clip!=null)yield return null;
                        }
                        Time.captureFramerate=previousCaptureFramerate;
                        if(released)
                        {
                            captured.Add(id);
                            var hazardShader=Resources.Load<Shader>("ChildhoodIIHazardVfx/HazardAtmosphere");
                            Assert.That(hazardShader&&!ShaderUtil.ShaderHasError(hazardShader),Is.True,id+" atmosphere shader must compile after live render");
                            Debug.Log($"FP_PHYSICAL_HAZARD_REAL {id} seed={seed} room={room.Template.Identifier} warningBus={warnSound} releaseBus={releaseSound} clipFrames={movieFrame} clip={clip}");
                            Assert.That(releaseSound,Is.True,id+" uses the recorded clip through the actual audio pool");
                        }
                    }
                    if(Progress(Current)=="Active" && captured.Count==expected.Count)yield return ClearCombat();
                }
                hp.GetType().GetProperty("DamageEnabled").SetValue(hp,true);
                if(pad!=null)InputSystem.RemoveDevice(pad);pad=null;
            }
            Assert.That(captured,Is.EquivalentTo(expected),"All eight actual seeded room hazards seen");
        }


        private static void CaptureHazardMovieFrame(Camera camera,string output)
        {
            const int w=960,h=540;
            var target=RenderTexture.GetTemporary(w,h,24);
            var active=RenderTexture.active;var previous=camera.targetTexture;
            var image=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                var request=new RenderPipeline.StandardRequest{destination=target};
                if(RenderPipeline.SupportsRenderRequest(camera,request))RenderPipeline.SubmitRenderRequest(camera,request);
                else { camera.targetTexture=target; camera.Render(); }
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
                System.IO.File.WriteAllBytes(output,image.EncodeToJPG(90));
            }
            finally
            {
                camera.targetTexture=previous;RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(target);Object.Destroy(image);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIIDiffusePilotShowsSameRealRoomsBeforeAndAfter()
        {
            string target=System.Environment.GetEnvironmentVariable("FP_CH2_DIFFUSE_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(target))System.IO.Directory.CreateDirectory(target);
            var look=AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
            // The Static Archive is a legacy No Signal arena (not in the current boss pool); its cookie and four screens are covered in EditMode.
            foreach(string id in new[]{"ch2-linen-canyon","ch2-faded-projection","ch2-negative-darkroom"})
            {
                int seed=Enumerable.Range(1,512).FirstOrDefault(value=>
                {
                    var plan=FloorGenerator.Generate(config,value,t=>t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",FloorModifier.None,true)
                        .WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
                    return plan.Rooms.Any(r=>r.Template.Identifier==id&&(id=="ch2-negative-darkroom" ? r.Kind==RoomKind.Secret : r.Kind!=RoomKind.Secret&&plan.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None));
                });
                Assert.That(seed, Is.Positive, "No generated room for " + id);
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(seed,false);
                var room=layout.Rooms.First(r=>r.Template.Identifier==id&&(id=="ch2-negative-darkroom" ? r.Kind==RoomKind.Secret : r.Kind!=RoomKind.Secret&&layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None));
                if(room!=Current)
                {
                    var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                }
                yield return new WaitForSecondsRealtime(1.35f);
                Assert.That(Current,Is.SameAs(room));
                var current=Prop<Component>(run,"CurrentRoom");
                var rig=current.GetComponentsInChildren<MonoBehaviour>(true).Single(x=>x.GetType().Name=="RoomLightRig");
                var window=(Light)rig.GetType().GetField("window",f).GetValue(rig);
                var scheme=((IEnumerable)look.GetType().GetField("rooms").GetValue(look)).Cast<object>().Single(s=>(string)s.GetType().GetField("room").GetValue(s)==id);
                var before=(Texture2D)scheme.GetType().GetField("window").GetValue(scheme);
                var after=window.cookie;
                Assert.That(after,Is.Not.SameAs(before));
                Assert.That(after.name,Does.Contain(id));
                Assert.That(Camera.main.transform.eulerAngles.x,Is.EqualTo(52f).Within(.15f));
                var screens=id=="ch2-static-archive"?current.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(x=>x.name=="ScreenGlass"&&x.sharedMaterial&&x.sharedMaterial.name=="FP_CH2_ArchiveCRT_Glass").ToArray():Array.Empty<MeshRenderer>();
                if(id=="ch2-static-archive")Assert.That(screens.Length,Is.EqualTo(4));
                var saved=new MaterialPropertyBlock[screens.Length];
                for(int i=0;i<screens.Length;i++){saved[i]=new MaterialPropertyBlock();screens[i].GetPropertyBlock(saved[i]);}
                float oldScale=Time.timeScale;
                var camera=Camera.main;Vector3 position=camera.transform.position;Quaternion rotation=camera.transform.rotation;
                float power=window.intensity;Color color=window.color;
                try
                {
                    Time.timeScale=0;
                    window.cookie=before;
                    CallPrivate(rig,"Refresh");
                    for(int i=0;i<screens.Length;i++)
                    {
                        var block=new MaterialPropertyBlock();screens[i].GetPropertyBlock(block);
                        block.SetColor("_EmissionColor",screens[i].sharedMaterial.GetColor("_EmissionColor"));
                        screens[i].SetPropertyBlock(block);
                    }
                    yield return null;
                    var first=SchoolRoomPresentationPlayModeTests.Capture(camera,string.IsNullOrEmpty(target)?null:System.IO.Path.Combine(target,id+"-before.png"));
                    window.cookie=after;CallPrivate(rig,"Refresh");
                    for(int i=0;i<screens.Length;i++)screens[i].SetPropertyBlock(saved[i]);
                    yield return null;
                    var second=SchoolRoomPresentationPlayModeTests.Capture(camera,string.IsNullOrEmpty(target)?null:System.IO.Path.Combine(target,id+"-after.png"));
                    Assert.That(Vector3.Distance(camera.transform.position,position),Is.LessThan(.0001f));
                    Assert.That(Quaternion.Angle(camera.transform.rotation,rotation),Is.LessThan(.001f));
                    Assert.That(window.intensity,Is.EqualTo(power));Assert.That(window.color,Is.EqualTo(color));
                    Assert.That(first.Where((px,i)=>px.r!=second[i].r||px.g!=second[i].g||px.b!=second[i].b).Count(),Is.GreaterThan(first.Length/100));
                    Debug.Log($"FP_CH2_DIFFUSE_LIVE {id} seed={seed} source={before.name} corrected={after.name} cam={camera.transform.eulerAngles.x} power={power}");
                }
                finally
                {
                    window.cookie=after;CallPrivate(rig,"Refresh");
                    for(int i=0;i<screens.Length;i++)screens[i].SetPropertyBlock(saved[i]);
                    Time.timeScale=oldScale;
                }
                if(pad!=null)InputSystem.RemoveDevice(pad);pad=null;
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FadedProjectorUsesUprightPhysicalCartAndLiveAlignedOptics()
        {
            const string id="ch2-faded-projection";
            string target=System.Environment.GetEnvironmentVariable("FP_CH2_FADED_PROJECTOR_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(target))System.IO.Directory.CreateDirectory(target);
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            int seed=Enumerable.Range(1,512).First(value=>
            {
                var plan=FloorGenerator.Generate(config,value,t=>t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",FloorModifierRules.ForSeed(value),true)
                    .WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
                return plan.Rooms.Any(r=>r.Template.Identifier==id&&r.Kind!=RoomKind.Secret&&plan.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
            });
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
            yield return OpenPreview(seed,false);
            Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
            var room=layout.Rooms.First(r=>r.Template.Identifier==id&&r.Kind!=RoomKind.Secret&&layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
            if(room!=Current)
            {
                var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
            }
            yield return new WaitForSecondsRealtime(1.35f);
            Assert.That(Current,Is.SameAs(room));
            var current=Prop<Component>(run,"CurrentRoom");
            var cart=current.GetComponentsInChildren<Transform>().Single(x=>x.name=="SlideProjectorCart");
            var visual=cart.Find("Upright faded projector visual");Assert.That(visual,Is.Not.Null);
            var lip=visual.Find("Optical lens lip");var screen=current.GetComponentsInChildren<Transform>().Single(x=>x.name=="Blank projection patch");
            var beam=current.GetComponentsInChildren<Transform>().Single(x=>x.name=="Faded projector optical air");
            var box=cart.GetComponent<BoxCollider>();Assert.That(box.enabled&&!box.isTrigger,Is.True);
            Assert.That(box.size,Is.EqualTo(new Vector3(.69f,1.0053467f,.533f)));Assert.That(box.center,Is.EqualTo(new Vector3(0f,.50332665f,.0115f)));
            var targetPoint=screen.TransformPoint(new Vector3(0f,0f,-.5f));
            Assert.That(Vector3.Angle(lip.forward,targetPoint-lip.position),Is.LessThan(.5f));
            var filter=beam.GetComponent<MeshFilter>();var geometry=filter.sharedMesh.vertices;
            Vector3 near=Vector3.zero,far=Vector3.zero;
            for(int k=0;k<4;k++){near+=beam.TransformPoint(geometry[k])*.25f;far+=beam.TransformPoint(geometry[k+4])*.25f;}
            Assert.That(Vector3.Distance(near,lip.position),Is.LessThan(.012f));Assert.That(Vector3.Distance(far,targetPoint),Is.LessThan(.001f));
            var rack=current.GetComponentsInChildren<Transform>().Single(x=>x.name=="Drying negatives");
            Assert.That(rack.localPosition,Is.EqualTo(new Vector3(6.15f,0f,2.25f)));
            var photos=rack.GetComponentsInChildren<MeshRenderer>();
            Assert.That(photos.Length,Is.EqualTo(3));
            var rackBounds=photos[0].bounds;foreach(var r in photos)rackBounds.Encapsulate(r.bounds);
            var opticalBounds=new Bounds(beam.TransformPoint(geometry[0]),Vector3.zero);
            for(int k=1;k<8;k++)opticalBounds.Encapsulate(beam.TransformPoint(geometry[k]));
            Assert.That(rackBounds.Intersects(opticalBounds),Is.False,"In the generated room the drying rack and its sheets are clear of the actual ray.");
            var renderer=beam.GetComponent<MeshRenderer>();Assert.That(renderer.enabled&&renderer.gameObject.activeInHierarchy,Is.True);
            Assert.That(renderer.sharedMaterial,Is.SameAs(Resources.Load<Material>("MemoryExit/MemoryExitBeam")));
            Assert.That(beam.GetComponentsInChildren<Collider>(),Is.Empty);Assert.That(beam.GetComponentsInChildren<Light>(),Is.Empty);
            Assert.That(Camera.main.transform.eulerAngles.x,Is.EqualTo(52f).Within(.1f));
            if(!string.IsNullOrEmpty(target))
            {
                var camera=Camera.main;var character=player.GetComponent<CharacterController>();
                // Move Adam onto actual unobstructed approaches, never override the approved camera.
                Vector3 mid=(lip.position+targetPoint)*.5f;Vector3 inward=Vector3.ProjectOnPlane(current.transform.position-mid,Vector3.up).normalized;
                int count=0;
                foreach(Vector3 focus in new[]{mid+inward*1.35f,cart.position+inward*2.15f,mid+inward*2.6f})
                {
                    Vector3 point=focus;point.y=player.transform.position.y;
                    Vector3 center=point+character.transform.TransformVector(character.center);
                    float axis=Mathf.Max(0f,character.height*.5f-character.radius);
                    if(Physics.CheckCapsule(center+Vector3.up*axis,center-Vector3.up*axis,character.radius*.95f,LayerMask.GetMask("EnvironmentSolid"),QueryTriggerInteraction.Ignore))continue;
                    Place(point);yield return new WaitForSecondsRealtime(.55f);
                    Debug.Log($"FP_FADED_PROJECTOR_VIEW seed={seed} lip={camera.WorldToViewportPoint(lip.position)} screen={camera.WorldToViewportPoint(targetPoint)}");
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,$"FadedProjector-real-{count++}.png"));
                }
                Assert.That(count,Is.Positive,"At least one real free camera/player approach.");
            }
            Debug.Log($"FP_FADED_PROJECTOR_LIVE seed={seed} room={room.Id} angle={Vector3.Angle(lip.forward,targetPoint-lip.position):F3}deg ray={Vector3.Distance(lip.position,targetPoint):F3}m");
        }
        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIIReusesFittedApprovedRoomPropsInActualCampaignRooms()
        {
            const string visual="Childhood II approved small prop visual";
            string capture=System.Environment.GetEnvironmentVariable("FP_CH2_LEGACY_PROPS_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(capture))System.IO.Directory.CreateDirectory(capture);
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var counts=new Dictionary<string,int>{
                ["ch2-landing"]=2,["ch2-crooked-gallery"]=1,["ch2-nursery-after"]=5,
                ["ch2-linen-canyon"]=1,["ch2-sideways-kitchen"]=2,["ch2-unclaimed-gifts"]=3
            };
            string only=System.Environment.GetEnvironmentVariable("FP_CH2_LEGACY_PROPS_ONLY_ROOMS");
            var selected=string.IsNullOrEmpty(only)?counts.ToArray():counts.Where(x=>only.Split(',').Contains(x.Key)).ToArray();
            Assert.That(selected.Length,Is.Positive);
            foreach(var entry in selected)
            {
                int seed=Enumerable.Range(1,256).First(value=>
                {
                    var plan=FloorGenerator.Generate(config,value,t=>t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",
                        FloorModifierRules.ForSeed(value),true)
                        .WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
                    return plan.Rooms.Any(r=>r.Template.Identifier==entry.Key && r.Kind!=RoomKind.Secret &&
                        plan.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
                });
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(seed,false);
                Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
                var room=layout.Rooms.First(r=>r.Template.Identifier==entry.Key&&r.Kind!=RoomKind.Secret&&
                    layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
                if(room!=Current)
                {
                    var side=Enumerable.Range(0,4).Select(FloorGrid.Direction)
                        .First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                }
                yield return new WaitForSecondsRealtime(1.3f);
                Assert.That(Current,Is.SameAs(room));
                yield return ClearCombat();
                var current=Prop<Component>(run,"CurrentRoom");
                var models=current.GetComponentsInChildren<Transform>(true)
                    .Where(x=>x.name==visual&&x.gameObject.activeInHierarchy).ToArray();
                Assert.That(models.Length,Is.EqualTo(entry.Value),entry.Key);
                var camera=Camera.main;
                Assert.That(camera.transform.eulerAngles.x,Is.EqualTo(52f).Within(.1f));
                var body=player.GetComponent<CharacterController>();
                int solid=LayerMask.GetMask("EnvironmentSolid");
                foreach(var holder in models)
                {
                    var render=holder.GetComponentsInChildren<MeshRenderer>(true);
                    Assert.That(render.Length,Is.Positive);
                    Assert.That(render.All(r=>r.enabled&&r.sharedMaterial!=null&&
                        r.sharedMaterial.shader!=null&&r.sharedMaterial.shader.name!="Hidden/InternalErrorShader"),Is.True);
                    Assert.That(holder.GetComponentsInChildren<Collider>(true),Is.Empty);
                    if(holder.parent.name is "Toy on the high table" or "Birthday toy under the frame")
                        Assert.That(holder.localPosition.y,Is.GreaterThan(.05f),holder.parent.name+" supported by real desk");
                    else if(holder.parent.name is "Truck whose wheels don't touch" or "Rag rabbit fallen over" or "Face to the wall")
                    {
                        Vector3 lift=holder.parent.TransformVector(holder.localPosition);
                        Assert.That(lift.y,Is.GreaterThan(.010f),holder.parent.name+" contact correction");
                        Assert.That(Vector3.ProjectOnPlane(lift,Vector3.up).magnitude,Is.LessThan(.004f),holder.parent.name+" original tilt and XZ retained");
                    }
                    else
                        Assert.That(holder.localPosition,Is.EqualTo(Vector3.zero),holder.parent.name+" original story pose");
                    var bounds=render[0].bounds;
                    foreach(var surface in render.Skip(1))bounds.Encapsulate(surface.bounds);
                    if(!string.IsNullOrEmpty(capture))
                    {
                        // Move Adam, not the approved 52-degree camera. Choose a
                        // physical free camera approach inside the actual room.
                        Vector3 inward=Vector3.ProjectOnPlane(current.transform.position-bounds.center,Vector3.up).normalized;
                        if(inward.sqrMagnitude<.01f)inward=Vector3.forward;
                        Vector2 dimensions=(Vector2)CallPrivate(session,"RoomDimensions",room);
                        foreach(var distance in new[]{2.4f,1.8f,3.0f})
                        {
                            Vector3 point=bounds.center+inward*distance;point.y=player.transform.position.y;
                            Vector3 p=current.transform.InverseTransformPoint(point);
                            if(Mathf.Abs(p.x)>dimensions.x*.5f-.70f||Mathf.Abs(p.z)>dimensions.y*.5f-.70f)continue;
                            Vector3 middle=point+body.transform.TransformVector(body.center);
                            float axis=Mathf.Max(0,body.height*.5f-body.radius);
                            if(Physics.CheckCapsule(middle+Vector3.up*axis,middle-Vector3.up*axis,
                                body.radius*.95f,solid,QueryTriggerInteraction.Ignore))continue;
                            Place(point);
                            break;
                        }
                        yield return new WaitForSecondsRealtime(.42f);
                        Vector3 view=camera.WorldToViewportPoint(bounds.center);
                        Debug.Log($"FP_CH2_LEGACY_PROP_VIEW {entry.Key}/{holder.parent.name}: {view}");
                        string index=Array.IndexOf(models,holder).ToString("00");
                        SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(capture,
                            entry.Key+"-"+index+".png"));
                    }
                    Debug.Log($"FP_CH2_LEGACY_PROP_LIVE {entry.Key}/{holder.parent.name} seed={seed}");
                }
                if(pad!=null)InputSystem.RemoveDevice(pad);
                pad=null;
            }
        }

        [UnityTest]
        public IEnumerator ChildhoodIIGuestModelsUseRefreshedArtWithoutFirstFloorBalance()
        {
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor", 1);
            yield return OpenPreview(41, false);
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.True);
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            foreach (string kind in new[] { "Whisper", "Watcher" })
            {
                var art = Resources.Load<GameObject>("ChildhoodIClassic/" + kind);
                Assert.That(art, Is.Not.Null, kind);
                var prefab = art.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "Stage02Enemy");
                var type = prefab.GetType().GetProperty("EnemyType", f).PropertyType;
                var resolved = (Component)CallPrivate(session, "FindEncounterEnemy", Enum.Parse(type, kind));
                Assert.That(resolved, Is.SameAs(prefab), kind + " must resolve to the detailed model.");
                var guest = Object.Instantiate(resolved.gameObject);
                try
                {
                    var actor = guest.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "Stage02Enemy");
                    CallPrivate(actor, "EnableRoomRoles");
                    Assert.That(actor.GetType().GetProperty("SolidStrikes", f).GetValue(actor), Is.True,
                        "Room roles cannot disable actual 3D strikes.");
                    Assert.That(actor.GetType().GetProperty("UsesFirstFloorBalance", f).GetValue(actor), Is.False);
                }
                finally { Object.Destroy(guest); }
            }
        }

        [UnityTest]
        public IEnumerator PilotServiceRiserStopsAdamWithoutBlockingDoorRoutes()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_RISER_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            bool checkedController = false;
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => r.Template.Identifier == "playroom-rabbit").ToArray())
                {
                    if (room.Exits == RoomExits.None) continue;
                    var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction).First(x => (room.Exits & x) != 0);
                    CallPrivate(session, "Enter", room, FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run, "CurrentRoom");
                    var group = current.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Physical service riser");
                    if (group == null) { yield return ClearCombat(); continue; }
                    var boxes = group.GetComponents<BoxCollider>();
                    Assert.That(boxes.Length, Is.EqualTo(3));
                    Assert.That(boxes.All(b => b.enabled && !b.isTrigger), Is.True);
                    var controller = player.GetComponent<CharacterController>();
                    int solid = LayerMask.NameToLayer("EnvironmentSolid");
                    Assert.That(Physics.GetIgnoreLayerCollision(player.gameObject.layer, solid), Is.False);
                    var baseBox = boxes.OrderBy(b => b.bounds.min.y).First();
                    var center = baseBox.bounds.center;
                    var towardRoom = -group.forward;
                    var saved = player.transform.position;
                    float reach = baseBox.bounds.extents.z + controller.radius + .9f;
                    Vector3 approach = center + towardRoom * reach; approach.y = saved.y;
                    Vector3 capsuleCenter = approach + player.transform.TransformVector(controller.center);
                    float radius = controller.radius * .95f;
                    float height = Mathf.Max(0,controller.height*.5f-radius);
                    if (Physics.CheckCapsule(capsuleCenter+Vector3.up*height,
                        capsuleCenter-Vector3.up*height, radius, 1<<solid, QueryTriggerInteraction.Ignore))
                    { yield return ClearCombat(); continue; }
                    Place(approach);
                    Physics.SyncTransforms();
                    CollisionFlags flags = controller.Move(-towardRoom*(reach+.45f));
                    Assert.That((flags & CollisionFlags.Sides) != 0, Is.True);
                    Assert.That(Vector3.Dot(player.transform.position-center,towardRoom), Is.GreaterThan(.02f));
                    if (!string.IsNullOrEmpty(target))
                    {
                        var camera = Camera.main;
                        Vector3 original = camera.transform.position;
                        Vector3 focus = original + camera.transform.forward *
                            ((center.y-original.y)/camera.transform.forward.y);
                        try
                        {
                            camera.transform.position = original + center - focus;
                            SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,"riser.png"));
                        }
                        finally { camera.transform.position = original; }
                    }
                    Place(saved); Physics.SyncTransforms();
                    checkedController = true;
                    yield return ClearCombat(); break;
                }
                if (checkedController) break;
                if (pad != null) InputSystem.RemoveDevice(pad);
                pad = null;
            }
            Assert.That(checkedController, Is.True, "An active riser must stop the real player controller.");
        }

        [UnityTest]
        public IEnumerator AllCampaignFloorsUseSameGameplayPerspectiveAndKeepAdamInFrame()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_CAMERA52_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            foreach (int floor in new[] { 0, 1, 2 })
            {
                if (floor != 0) SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor", floor);
                yield return OpenPreview(41,false);
                yield return new WaitForSecondsRealtime(1.3f);
                var camera = Camera.main;
                Assert.That(camera.orthographic, Is.False);
                Assert.That(camera.fieldOfView, Is.EqualTo(30f).Within(.1f));
                Assert.That(Quaternion.Angle(camera.transform.rotation,Quaternion.Euler(52f,0f,0f)), Is.LessThan(.1f),
                    "Starting room on floor " + floor);
                var room = layout.Rooms.First(r => r.Kind == RoomKind.Combat && r.Exits != RoomExits.None &&
                    r.Template.Identifier != "school1-reading-room" && r.Template.Identifier != "school1-computer-lab" &&
                    r.Template.Identifier != "school1-gym");
                var exit = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                CallPrivate(session,"Enter",room,FloorGrid.Opposite(exit));
                yield return new WaitForSecondsRealtime(1.3f);
                Assert.That(Quaternion.Angle(camera.transform.rotation,Quaternion.Euler(52f,0f,0f)), Is.LessThan(.1f),
                    "Combat room on floor " + floor);
                var head = camera.WorldToViewportPoint(player.transform.position + 1.3f*Vector3.up);
                Assert.That(head.z,Is.Positive);
                Assert.That(head.x,Is.InRange(.02f,.98f));
                Assert.That(head.y,Is.InRange(.02f,.98f));
                if (!string.IsNullOrEmpty(target))
                    SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,"floor-"+floor+"-"+room.Template.Identifier+".png"));
                yield return ClearCombat();
                if (pad != null) InputSystem.RemoveDevice(pad);
                pad = null;
            }
        }

        [UnityTest]
        public IEnumerator ApprovedKitchenFurnitureKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_KITCHEN_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "KenneyKitchenDrawers", "KenneyKitchenSink", "KenneyStove" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (r.Template.Identifier == "living-after" ||
                    r.Template.Identifier == "exchange") && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved kitchen props must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedBathroomFurnitureKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_BATHROOM_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "KenneyBathtub", "KenneyWashbasin", "KenneyWasher" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (r.Template.Identifier == "storage-paper" ||
                    r.Template.Identifier == "storage-stacks") && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved bathroom props must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedCommonFurnitureKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_FURNITURE_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "KenneyTableclothTable", "KenneyLowBookcase", "KenneyLowBench" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (new [] { "hall-shoes", "hall-clock", "playroom-truck", "playroom-rabbit", "toys-corner", "living-set", "sonya-stacks", "sonya-window", "photographs-wall", "televisions-single", "televisions-twins", "wardrobes", "gift-room", "keepsake-room", "photo-event" }.Contains(r.Template.Identifier)) && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved common furniture props must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedSuitcaseKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_SUITCASE_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "HardshellSuitcase" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (new [] { "hall-shoes", "wardrobes", "lost-corner", "curse-faded-mirror" }.Contains(r.Template.Identifier)) && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved suitcase must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedTwistedBedKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_TWISTED_BED_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "TwistedChildBed" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (new [] { "wardrobes" }.Contains(r.Template.Identifier)) && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains("IronChildBed")),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved twisted bed must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedFinalFurnitureKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_FINAL_FURNITURE_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "MilkCrate", "LeaningWardrobe" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (new [] { "wardrobes", "storage-paper", "storage-stacks" }.Contains(r.Template.Identifier)) && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved final furniture must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedWorkshopFurnitureKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_WORKSHOP_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "MetalToolbox", "TapeEditingConsole" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (new [] { "storage-stacks", "exchange", "televisions-single" }.Contains(r.Template.Identifier)) && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved workshop furniture must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedSlideScreenKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_SLIDE_SCREEN_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "FamilySlideScreen" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (new [] { "photo-event" }.Contains(r.Template.Identifier)) && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    var projectorEffect = current.GetComponentsInChildren<Transform>()
                        .SingleOrDefault(x => x.name == "Family slide projection");
                    Assert.That(projectorEffect, Is.Not.Null, "Generated photo-event includes the active projector beam");
                    Assert.That(projectorEffect.GetComponentsInChildren<Collider>(), Is.Empty);
                    if (!string.IsNullOrEmpty(target))
                        SchoolRoomPresentationPlayModeTests.Capture(Camera.main, System.IO.Path.Combine(target, "PhotoEventProjection.png"));
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved slide screen must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedVacuumKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_VACUUM_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "CanisterVacuum" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (new [] { "storage-stacks" }.Contains(r.Template.Identifier)) && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved vacuum must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedProjectorKeepsPhysicalFootprintsAndMaterials()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_PROJECTOR_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "SlideProjectorCart" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => (new [] { "photo-event" }.Contains(r.Template.Identifier)) && r.Exits != RoomExits.None).ToArray())
                {
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x => (room.Exits & x)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run,"CurrentRoom");
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => missing.Contains(x.name) &&
                        x.GetComponent<BoxCollider>() != null).ToArray())
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual,Is.Not.Null,prop.name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box.enabled && !box.isTrigger,Is.True,prop.name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length,Is.Zero);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).ToArray();
                        Assert.That(materials.Length,Is.Positive);
                        Assert.That(materials.All(m=>m&&m.shader&&m.shader.name!="Hidden/InternalErrorShader"&&
                            m.name.Contains(prop.name)),Is.True,prop.name);
                        if (!string.IsNullOrEmpty(target))
                        {
                            var camera=Camera.main;
                            Vector3 original=camera.transform.position, center=box.bounds.center;
                            Vector3 focus=original+camera.transform.forward*((center.y-original.y)/camera.transform.forward.y);
                            try
                            {
                                camera.transform.position=original+center-focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(target,prop.name+".png"));
                            }
                            finally {camera.transform.position=original;}
                        }
                        missing.Remove(prop.name);
                    }
                    yield return ClearCombat();
                    if (missing.Count==0) break;
                }
                if (missing.Count==0) break;
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(missing,Is.Empty,"Approved projector must appear solid in generated rooms.");
        }

        [UnityTest]
        public IEnumerator ApprovedLargeFurnitureAppearsInRealRoomsWithSolidColliders()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_APPROVED_MODEL_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var expected = new Dictionary<string, string>
            {
                {"living-after", "KenneyFridge"}, {"exchange", "KenneyFridge"},
                {"toys-corner", "KenneyBunkBed"}, {"challenge-rehearsal", "PuppetBooth"},
                {"playroom-truck", "PuppetBooth"}
            };
            var missing = new HashSet<string>(expected.Values);
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => expected.ContainsKey(r.Template.Identifier) &&
                    missing.Contains(expected[r.Template.Identifier])).ToArray())
                {
                    if (room.Exits == RoomExits.None) continue;
                    var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction).First(x => (room.Exits & x) != 0);
                    CallPrivate(session, "Enter", room, FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run, "CurrentRoom");
                    string name = expected[room.Template.Identifier];
                    foreach (var prop in current.GetComponentsInChildren<Transform>().Where(x => x.name == name && x.GetComponent<BoxCollider>() != null))
                    {
                        var visual = prop.Find("Authored furniture visual");
                        Assert.That(visual, Is.Not.Null, name);
                        var box = prop.GetComponent<BoxCollider>();
                        Assert.That(box, Is.Not.Null, name);
                        Assert.That(box.enabled && !box.isTrigger, Is.True, name);
                        Assert.That(visual.GetComponentsInChildren<Collider>().Length, Is.Zero, name);
                        var materials = visual.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).ToArray();
                        Assert.That(materials.Length, Is.Positive, name);
                        Assert.That(materials.All(m => m != null && m.shader != null &&
                            m.shader.name != "Hidden/InternalErrorShader" && m.name.Contains(name)), Is.True, name);
                        if (!string.IsNullOrEmpty(target))
                            {
                            var camera = Camera.main;
                            Vector3 original = camera.transform.position;
                            Vector3 center = box.bounds.center;
                            Vector3 focus = original + camera.transform.forward *
                                ((center.y - original.y) / camera.transform.forward.y);
                            try
                            {
                                camera.transform.position = original + center - focus;
                                SchoolRoomPresentationPlayModeTests.Capture(camera, System.IO.Path.Combine(target, name + ".png"));
                            }
                            finally { camera.transform.position = original; }
                        }
                        missing.Remove(name);
                    }
                    yield return ClearCombat();
                }
                if (missing.Count == 0) break;
                if (pad != null) InputSystem.RemoveDevice(pad);
                pad = null;
            }
            Assert.That(missing, Is.Empty, "All three approved models must appear in real generated rooms.");
        }

        [UnityTest]
        public IEnumerator PhotoGarlandsGlowInRealLivingRoomsAndRespectAccessibility()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_GARLAND_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var settings = Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
            var flashes = settings.GetProperty("FlashIntensity", f);
            var details = settings.GetProperty("EffectsIntensity", f);
            var missing = new HashSet<string> { "living-after", "living-set" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => missing.Contains(r.Template.Identifier)).ToArray())
                {
                    if (room.Exits == RoomExits.None) continue;
                    var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction).First(s => (room.Exits & s) != 0);
                    CallPrivate(session, "Enter", room, FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.30f);
                    var current = Prop<Component>(run, "CurrentRoom");
                    var line = current.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("Contact prints", StringComparison.Ordinal));
                    if (line == null) { yield return ClearCombat(); continue; }
                    Assert.That(Camera.main, Is.Not.Null);
                    if (!string.IsNullOrEmpty(target))
                        SchoolRoomPresentationPlayModeTests.Capture(Camera.main, System.IO.Path.Combine(target, room.Template.Identifier + "-" + seed + ".png"));
                    var glass = line.Find("Garland bulbs");
                    Assert.That(glass, Is.Not.Null, room.Template.Identifier);
                    var renderer = glass.GetComponent<MeshRenderer>();
                    Assert.That(renderer.enabled, Is.True);
                    Assert.That(glass.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.EqualTo(1400));
                    Assert.That(line.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(2));
                    Assert.That(line.GetComponentsInChildren<Collider>(true), Is.Empty);
                    var type = Type.GetType("FamilyPortrait.Environment.ChildhoodFairyLights, Assembly-CSharp", true);
                    var effect = line.GetComponent(type);
                    Assert.That(effect, Is.Not.Null);
                    object previousFlash = flashes.GetValue(null), previousEffects = details.GetValue(null);
                    try
                    {
                        flashes.SetValue(null, 0f);
                        details.SetValue(null, 0f);
                        type.GetMethod("Refresh", f).Invoke(effect, null);
                        for (int i = 0; i < 2; i++)
                        {
                            var block = new MaterialPropertyBlock();
                            renderer.GetPropertyBlock(block, i);
                            Assert.That(block.GetColor("_EmissionColor").maxColorComponent, Is.GreaterThan(2f));
                        }
                        Assert.That(line.GetComponentsInChildren<Light>().All(l => l.intensity > 0f), Is.True);
                    }
                    finally
                    {
                        flashes.SetValue(null, previousFlash);
                        details.SetValue(null, previousEffects);
                        type.GetMethod("Refresh", f).Invoke(effect, null);
                    }
                    missing.Remove(room.Template.Identifier);
                    yield return ClearCombat();
                }
                if (missing.Count == 0) break;
                InputSystem.RemoveDevice(pad);
                pad = null;
            }
            Assert.That(missing, Is.Empty, "Both furnished living rooms must have a visible photo strand.");
        }

        [UnityTest]
        public IEnumerator ChildhoodWindowsShowCourtyardInRealLivingRooms()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_WINDOW_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var missing = new HashSet<string> { "living-after", "living-set", "playroom-truck" };
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17, 1, 2, 3 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => missing.Contains(r.Template.Identifier)).ToArray())
                {
                    if (room.Exits == RoomExits.None) continue;
                    var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction).First(s => (room.Exits & s) != 0);
                    CallPrivate(session, "Enter", room, FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.30f);
                    var current = Prop<Component>(run, "CurrentRoom");
                    var pane = current.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Window courtyard glass");
                    if (pane == null) { yield return ClearCombat(); continue; }
                    Assert.That(pane.GetComponent<MeshRenderer>().enabled, Is.True);
                    Assert.That(pane.GetComponent<MeshRenderer>().sharedMaterial.shader.name,
                        Is.EqualTo("FamilyPortrait/Environment/CourtyardGlass"));
                    Assert.That(pane.parent.Find("Window cold spill").GetComponent<Light>().intensity, Is.GreaterThan(0));
                    Assert.That(pane.parent.GetComponentsInChildren<Collider>(), Is.Empty);
                    var block = new MaterialPropertyBlock();
                    pane.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                    Assert.That(block.GetTexture("_Backdrop"),
                        Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Environment/IntroNight/Night street.png")));
                    var rig = current.GetComponentsInChildren<MonoBehaviour>().Single(c => c && c.GetType().Name == "RoomLightRig");
                    const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    var key = (Light)rig.GetType().GetField("window",f).GetValue(rig);
                    var at = pane.parent.InverseTransformPoint(key.transform.position);
                    Assert.That(at.x,Is.EqualTo(0f).Within(.02f));
                    Assert.That(at.y,Is.EqualTo(2.45f).Within(.02f));
                    Assert.That(at.z,Is.EqualTo(-.306f).Within(.02f));
                    var air = (MeshRenderer)rig.GetType().GetField("air",f).GetValue(rig);
                    air.GetPropertyBlock(block);
                    if (air.enabled)
                    {
                        Vector4 projected = block.GetMatrix("_Projector") * new Vector4(key.transform.position.x,
                            key.transform.position.y,key.transform.position.z,1);
                        Assert.That(new Vector3(projected.x,projected.y,projected.z).magnitude,Is.LessThan(.02f),
                            "The optical volume must begin at the same actual light as the real pane.");
                    }

                    if (!string.IsNullOrEmpty(target))
                    {
                        var camera = Camera.main;
                        SchoolRoomPresentationPlayModeTests.Capture(camera, System.IO.Path.Combine(target, room.Template.Identifier + "-" + seed + ".png"));
                        // Keep the actual gameplay angle and perspective; pan
                        // the QA camera toward the sash for a close inspection.
                        if (room.Template.Identifier == "playroom-truck")
                        {
                            Vector3 original = camera.transform.position;
                            Vector3 look = original + camera.transform.forward *
                                ((pane.parent.position.y - original.y) / camera.transform.forward.y);
                            Vector3 wanted = pane.parent.TransformPoint(new Vector3(0,0,-1.9f));
                            wanted.y = look.y;
                            try
                            {
                                camera.transform.position = original + wanted - look;
                                SchoolRoomPresentationPlayModeTests.Capture(camera, System.IO.Path.Combine(target, "teal-window-close.png"));
                            }
                            finally { camera.transform.position = original; }
                        }
                    }
                    missing.Remove(room.Template.Identifier);
                    yield return ClearCombat();
                }
                if (missing.Count == 0) break;
                if (pad != null) InputSystem.RemoveDevice(pad);
                pad = null;
            }
            Assert.That(missing, Is.Empty, "Both living rooms and the teal playroom must have finished windows.");
        }

        [UnityTest]
        public IEnumerator BareChildhoodRoomsKeepPracticalLightWithoutPhantomWindowBeams()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_NO_PHANTOM_WINDOW_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            // Reproduce the exact modern generated rooms reported by the camera audit,
            // alongside living and Sonya rooms with real glazed openings.
            var examples = new[] {
                (seed:578367908, id:14, template:"lost-corner", real:false),
                (seed:-1245011017, id:13, template:"lost-corner", real:false),
                (seed:-1245011017, id:4, template:"storage-paper", real:false),
                (seed:-1392937646, id:2, template:"storage-stacks", real:false),
                (seed:578367908, id:13, template:"living-set", real:true),
                (seed:578367908, id:5, template:"sonya-window", real:true),
                (seed:578367908, id:1, template:"playroom-truck", real:true)
            };
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            string Output(string label) => string.IsNullOrEmpty(target) ? null :
                System.IO.Path.Combine(target,label+".png");
            float Luma(Color32 c) => .2126f*c.r + .7152f*c.g + .0722f*c.b;
            foreach (var group in examples.GroupBy(x=>x.seed))
            {
                SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey,
                    (int)(ChildhoodBossUnlocks.NoSignal | ChildhoodBossUnlocks.MrCuddles));
                yield return OpenPreview(group.Key,false);
                foreach(var example in group)
                {
                    var room = layout.Rooms.Single(r=>r.Id==example.id);
                    Assert.That(room.Template.Identifier, Is.EqualTo(example.template));
                    var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(d=>(room.Exits&d)!=0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current=Prop<Component>(run,"CurrentRoom");
                    var rig=current.GetComponentsInChildren<MonoBehaviour>()
                        .Single(c=>c && c.GetType().Name=="RoomLightRig");
                    var type=rig.GetType();
                    var key=(Light)type.GetField("window",flags).GetValue(rig);
                    var air=(MeshRenderer)type.GetField("air",flags).GetValue(rig);
                    var suppressed=type.GetField("childhoodWindowSuppressed",flags);
                    var transforms=current.GetComponentsInChildren<Transform>();
                    var pane=transforms.FirstOrDefault(t=>t.name=="Window courtyard glass");
                    string label=example.template+"-"+example.seed+"-r"+example.id;
                    Assert.That(key.enabled, Is.EqualTo(example.real), label);
                    Assert.That((bool)suppressed.GetValue(rig), Is.EqualTo(!example.real), label);
                    Assert.That(air.enabled, Is.True, "Keep the atmospheric/contact/door renderer active.");
                    var block=new MaterialPropertyBlock();
                    air.GetPropertyBlock(block);
                    Assert.That(block.GetVector("_Air").y,Is.Positive,"Ambient and practical fog must survive.");
                    Assert.That(block.GetVector("_AirFlow").w,Is.EqualTo(example.real?1f:0f).Within(.0001f));
                    if (example.real)
                    {
                        Assert.That(pane,Is.Not.Null,label+" actual courtyard aperture");
                        Assert.That(block.GetVector("_Air").w,Is.Positive);
                        Assert.That(block.GetVector("_PhysicalWindow").x,Is.GreaterThan(0));
                        Assert.That((key.transform.position-pane.position).magnitude,Is.LessThan(3.2f),
                            "The source must remain attached to one actual sash.");
                        if (!string.IsNullOrEmpty(target))
                            SchoolRoomPresentationPlayModeTests.Capture(Camera.main,Output(label+"-real"));
                        // The original small window also survives a missing optional
                        // courtyard pane. Verify its exact aperture in the real Sonya room.
                        if (example.template=="sonya-window")
                        {
                            var sash=transforms.Single(t=>t.name=="SashWindow");
                            foreach(var frame in transforms.Where(t=>t.name is "Port velvet" or "Port velvet(Clone)" or
                                "Teal velvet" or "Teal velvet(Clone)"))
                                frame.gameObject.SetActive(false);
                            type.GetField("childhoodWindowAligned",flags).SetValue(rig,false);
                            CallPrivate(rig,"AlignChildhoodWindow",rig.transform.parent,room.Template.RoomSize,true);
                            Assert.That(key.enabled,Is.True);
                            Assert.That(Vector3.Distance(key.transform.position,
                                sash.parent.TransformPoint(new Vector3(0,.92f,-.168f))),Is.LessThan(.025f));
                            Assert.That(key.spotAngle,Is.EqualTo(42f).Within(.01f));
                            if (!string.IsNullOrEmpty(target))
                                SchoolRoomPresentationPlayModeTests.Capture(Camera.main,Output(label+"-small-sash"));
                        }
                    }
                    else
                    {
                        Assert.That(pane,Is.Null,label+" must not invent a glazed opening");
                        Assert.That(transforms.Any(t=>t.name=="SashWindow"),Is.False);
                        Assert.That(block.GetVector("_WindowDepth"),Is.EqualTo(Vector4.zero));
                        Assert.That(block.GetVector("_Air").w,Is.EqualTo(0f));
                        var otherLights=current.GetComponentsInChildren<Light>().Where(l=>l!=key).ToArray();
                        var enabled=otherLights.Select(l=>l.enabled).ToArray();
                        var powers=otherLights.Select(l=>l.intensity).ToArray();
                        Assert.That(otherLights.Any(l=>l.enabled && l.intensity>0 && l.name=="Room fill"),Is.True);
                        Assert.That(otherLights.Count(l=>l.enabled && l.intensity>0),Is.GreaterThan(2),
                            "The room still needs its legitimate practicals and secondary pools.");
                        var after=SchoolRoomPresentationPlayModeTests.Capture(Camera.main,Output(label+"-after"));
                        Color32[] before;
                        try
                        {
                            // A same-camera A/B: restore only the pre-fix phantom
                            // projection, not the environment, actors, film clock or fill.
                            suppressed.SetValue(rig,false);
                            key.enabled=true;
                            CallPrivate(rig,"Refresh");
                            before=SchoolRoomPresentationPlayModeTests.Capture(Camera.main,Output(label+"-before"));
                        }
                        finally
                        {
                            key.enabled=false;
                            suppressed.SetValue(rig,true);
                            CallPrivate(rig,"Refresh");
                        }
                        CollectionAssert.AreEqual(enabled,otherLights.Select(l=>l.enabled));
                        CollectionAssert.AreEqual(powers,otherLights.Select(l=>l.intensity));
                        float beforeMean=before.Average(Luma), afterMean=after.Average(Luma);
                        Assert.That(afterMean,Is.GreaterThan(11f),label+" room became too dark");
                        Assert.That(afterMean,Is.GreaterThan(beforeMean*.43f),
                            label+" legitimate ambient/practical lighting lost too much readability");
                        int changed=Enumerable.Range(0,after.Length).Count(i=>
                            Mathf.Abs(after[i].b-before[i].b)>6 || Mathf.Abs(after[i].r-before[i].r)>6);
                        Assert.That(changed,Is.GreaterThan(after.Length/100),
                            "The targeted phantom projection must actually disappear in the rendered frame.");
                        if (!string.IsNullOrEmpty(target))
                            System.IO.File.AppendAllText(System.IO.Path.Combine(target,"luminance.tsv"),
                                $"{label}\t{beforeMean:F2}\t{afterMean:F2}\t{changed}\n");
                    }
                    yield return ClearCombat();
                }
                if(pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
        }
        [UnityTest]
        public IEnumerator ChildhoodPhysicalGroundedPropsInRealRooms()
        {
            var tested = new HashSet<string>();
            int curtainCount = 0, propCount = 0;
            bool checkedController = false;
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125 })
            {
                yield return OpenPreview(seed, false);
                foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat &&
                    !tested.Contains(r.Template.Identifier)).ToArray())
                {
                    if (room.Exits == RoomExits.None) continue;
                    var side = Enumerable.Range(0,4).Select(FloorGrid.Direction).First(d => (room.Exits & d) != 0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                    yield return new WaitForSecondsRealtime(1.3f);
                    var current = Prop<Component>(run, "CurrentRoom");
                    Physics.SyncTransforms();
                    foreach (var box in current.GetComponentsInChildren<BoxCollider>()
                        .Where(b => b.name.StartsWith("Physical curtain hem") || b.name.StartsWith("Physical footprint")))
                    {
                        Assert.That(box.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                        Assert.That(box.isTrigger, Is.False);
                        Assert.That(box.enabled, Is.True);
                        // Cast at the active collision body from its open-floor side.
                        Vector3 center = box.transform.TransformPoint(box.center);
                        Vector3 approach = box.transform.forward;
                        float reach = box.bounds.extents.magnitude + 1f;
                        Assert.That(box.Raycast(new Ray(center + approach*reach, -approach), out _, reach*2f), Is.True,
                            "Actor movement must meet the real solid: " + box.name);
                        if (box.name.StartsWith("Physical curtain hem")) curtainCount++;
                        else propCount++;
                    }
                    var pane = current.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Window courtyard glass");
                    if (pane != null) Assert.That(pane.parent.GetComponentsInChildren<Collider>(), Is.Empty,
                        "Do not fill the optical window with a solid wall.");
                    if (!checkedController)
                    {
                        var controller = player.GetComponent<CharacterController>();
                        int solid = LayerMask.NameToLayer("EnvironmentSolid");
                        Assert.That(Physics.GetIgnoreLayerCollision(player.gameObject.layer, solid), Is.False);
                        var saved = player.transform.position;
                        foreach (var curtain in current.GetComponentsInChildren<BoxCollider>()
                            .Where(b => b.name.StartsWith("Physical curtain hem")))
                        {
                            Vector3 towardRoom = -curtain.transform.forward;
                            Vector3 center = curtain.transform.TransformPoint(curtain.center);
                            float reach = curtain.bounds.extents.z + controller.radius + .9f;
                            Vector3 approach = center + towardRoom * reach;
                            approach.y = saved.y;
                            Vector3 capsuleCenter = approach + player.transform.TransformVector(controller.center);
                            float radius = controller.radius * .95f;
                            float height = Mathf.Max(0,controller.height*.5f-radius);
                            if (Physics.CheckCapsule(capsuleCenter+Vector3.up*height,
                                capsuleCenter-Vector3.up*height, radius, 1<<solid, QueryTriggerInteraction.Ignore))
                                continue;
                            Place(approach);
                            Physics.SyncTransforms();
                            CollisionFlags flags = controller.Move(-towardRoom*(reach+.45f));
                            Assert.That((flags & CollisionFlags.Sides) != 0, Is.True,
                                "Adam's actual controller must collide with the new curtain footprint.");
                            Assert.That(Vector3.Dot(player.transform.position-center,towardRoom), Is.GreaterThan(.02f),
                                "Adam must remain on the room side rather than passing into the window.");
                            Place(saved);
                            Physics.SyncTransforms();
                            checkedController = true;
                            break;
                        }
                    }
                    tested.Add(room.Template.Identifier);
                    yield return ClearCombat();
                }
                if (curtainCount > 0 && propCount > 0 && tested.Count >= 6 && checkedController) break;
                if (pad != null) InputSystem.RemoveDevice(pad);
                pad = null;
            }
            Assert.That(curtainCount, Is.GreaterThan(0), "Expected actual floor-reaching curtains.");
            Assert.That(propCount, Is.GreaterThan(0), "Expected actual grounded physical props.");
            Assert.That(checkedController, Is.True, "An actual Adam controller approach must be checked.");
        }
        private IEnumerator OpenLaterFloor(int index, string prefix, string title)
        {
            const string key = "FamilyPortrait.FloorPreview.CampaignFloor";
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic;
            SessionState.SetInt(key, index);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Bind();
            Assert.That(SessionState.GetInt(key, 0), Is.Zero, "A launch request is consumed once.");
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.EqualTo(index == 1));
            Assert.That(Prop<bool>(run, "IsThirdFloor"), Is.EqualTo(index == 2));
            Assert.That(run.GetType().GetProperty("FloorTitle", f).GetValue(run), Is.EqualTo(title));
            Assert.That(Current.Kind, Is.EqualTo(RoomKind.Start));
            Assert.That(Current.Template.Identifier, Does.StartWith(prefix));
            Assert.That(run.GetType().GetField("checkpointDisabled", f).GetValue(run), Is.True);
            Assert.That(run.GetType().GetField("checkpointStore", f).GetValue(run), Is.Null);
            Assert.That(run.GetType().GetProperty("HistoryPractice", f).GetValue(run), Is.True);
            var profile = Type.GetType("FamilyPortrait.Progression.ProfileProgress, Assembly-CSharp", true);
            Assert.That(profile.GetProperty("SuppressOrdinaryRunStats", f).GetValue(null), Is.True);
            Assert.That((bool)Call(session, "PreviewEnterCombat"), Is.True);
            Assert.That(Current.Kind, Is.EqualTo(RoomKind.Combat));
            Assert.That(Current.Template.Identifier, Does.StartWith(prefix));
            var room = Prop<Component>(run, "CurrentRoom");
            Assert.That(room.GetComponent(Type.GetType(
                "FamilyPortrait.Environment.RoomFootprints, Assembly-CSharp", true)), Is.Not.Null);
            yield return null;
            yield return CheckRoomRendering(index == 1 ? "Blue Hour Childhood II" : "Blue Hour School I");
        }
#endif

        [UnityTest, Timeout(180000)]
        public IEnumerator PiggyBankSolidFootprintsLeaveActualStorageRoomRoutes()
        {
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            int checkedRooms=0;
            var templates=new HashSet<string>();
            // Include the known storage-paper/stacks seeds from the final room
            // audit plus different ordinary rectangular and shaped routes.
            foreach(int seed in new[]{-1245011017,-1392937646,1,13,24,578367908,-2110988630,42})
            {
                yield return OpenPreview(seed,false);
                foreach(var candidate in layout.Rooms.Where(r=>r.Kind==RoomKind.Combat &&
                    r.Template.Identifier is "storage-paper" or "storage-stacks").ToArray())
                {
                    var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(d=>(candidate.Exits&d)!=0);
                    CallPrivate(session,"Enter",candidate,FloorGrid.Opposite(side));
                    Assert.That(Current.Id,Is.EqualTo(candidate.Id));
                    yield return null;
                    var instance=((Array)session.GetType().GetField("instances",f).GetValue(session)).GetValue(candidate.Id);
                    var space=instance.GetType().GetField("SpawnSpace",f).GetValue(instance);
                    Assert.That(space,Is.Not.Null);
                    string label=$"{seed}/{candidate.Id}/{candidate.Template.Identifier}";
                    Assert.That(space.GetType().GetMethod("HasUsableDoorRoutes",f).Invoke(space,Array.Empty<object>()),
                        Is.EqualTo(true),label+" actual solid bank must not block a mandatory path.");
                    var live=Prop<Component>(run,"CurrentRoom");
                    var bank=live.GetComponentsInChildren<MonoBehaviour>(true).Single(c=>c.name=="Ceramic piggy bank"&&
                        c.GetType().Name=="BreakableTarget");
                    var upper=(BoxCollider)bank.GetType().GetField("obstruction",f).GetValue(bank);
                    var table=bank.transform.Find("Piggy bank table support").GetComponent<BoxCollider>();
                    Assert.That(upper.enabled&&!upper.isTrigger&&table.enabled&&!table.isTrigger,Is.True,label);
                    Physics.SyncTransforms();
                    int mask=LayerMask.GetMask("EnvironmentSolid");
                    foreach(var box in new[]{upper,table})
                    {
                        var bounds=box.bounds;
                        var overlap=Physics.OverlapBox(bounds.center,bounds.extents-Vector3.one*.015f,
                            Quaternion.identity,mask,QueryTriggerInteraction.Ignore)
                            .Where(c=>!c.transform.IsChildOf(bank.transform)).Select(c=>c.name).ToArray();
                        Assert.That(overlap,Is.Empty,label+" physical bank must not intersect other solid furniture.");
                    }
                    checkedRooms++;
                    templates.Add(candidate.Template.Identifier);
                    Debug.Log("PIGGY_BANK_ROUTE_PASS "+label);
                    yield return ClearCombat();
                }
                if(pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(checkedRooms,Is.GreaterThanOrEqualTo(4));
            CollectionAssert.AreEquivalent(new[]{"storage-paper","storage-stacks"},templates);
        }

        [UnityTest]
        public IEnumerator ChildhoodCombatUsesTheSharedRoomEffects()
        {
            yield return OpenPreview(41);
            Assert.That((bool)Call(session, "PreviewEnterCombat"), Is.True);
            yield return null;
            yield return CheckRoomRendering("Blue Hour");
        }

        private IEnumerator CheckRoomRendering(string grade)
        {
            yield return null;
            var room = Prop<Component>(run, "CurrentRoom");
            var rig = room.GetComponentsInChildren<MonoBehaviour>()
                .Single(c => c && c.GetType().Name == "RoomLightRig");
            var volume = rig.GetComponents<Component>().Single(c => c && c.GetType().Name == "Volume");
            var profile = (Object)volume.GetType().GetField("sharedProfile").GetValue(volume);
            Assert.That(profile.name, Is.EqualTo(grade));
            var structure = rig.transform.Find("Wall returns and service lines");
            Assert.That(structure, Is.Not.Null);
            Assert.That(structure.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.Positive);
            Assert.That(structure.GetComponent<Collider>(), Is.Null);
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            string directory = System.Environment.GetEnvironmentVariable("FP_INTERIOR_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(directory) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                System.IO.Directory.CreateDirectory(directory);
                yield return new WaitForSecondsRealtime(1.55f);
                SchoolRoomPresentationPlayModeTests.Capture(Camera.main, System.IO.Path.Combine(directory,grade+".png"));
            }
#endif
            var pages = rig.transform.Find("Loose pages").GetComponent<MeshFilter>().sharedMesh;
            Assert.That(pages.vertexCount, Is.Positive);
            Assert.That(pages.tangents.Length, Is.EqualTo(pages.vertexCount));
            // First-floor ordinary rooms now require an actual visible aperture;
            // other floors and the deliberately staged boss keys keep their
            // existing optical projection contract. The ambient layer stays alive
            // regardless, carrying practical glow, contact shading and door spill.
            bool physicalWindow = room.GetComponentsInChildren<Transform>()
                .Where(t => t.name is "Window courtyard glass" or "Port velvet" or "Port velvet(Clone)" or
                    "Teal velvet" or "Teal velvet(Clone)" or "SashWindow")
                .Any(t => t.GetComponentsInChildren<MeshRenderer>()
                    .Any(renderer => renderer.enabled && !renderer.forceRenderingOff &&
                        renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh));
            bool expectedKey = grade != "Blue Hour" || Current.Kind == RoomKind.Boss || physicalWindow;
            const System.Reflection.BindingFlags lightFields = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            var key = (Light)rig.GetType().GetField("window",lightFields).GetValue(rig);
            string roomLabel = $"{grade}, seed={layout.Seed}, room={Current.Id}, {Current.Template.Identifier}";
            Assert.That(key.isActiveAndEnabled, Is.EqualTo(expectedKey), roomLabel);
            Debug.Log($"FP_SHARED_RENDER {roomLabel}, physicalWindow={physicalWindow}, expectedKey={expectedKey}");
            var pipeline = GraphicsSettings.currentRenderPipeline;
            bool depthTexture = pipeline && pipeline.GetType().GetProperty("supportsCameraDepthTexture")?.GetValue(pipeline) is true;
            foreach (string name in new[] { "Window air", "Suspended dust" })
            {
                var layer = rig.transform.Find(name).GetComponent<MeshRenderer>();
                Assert.That(ShaderUtil.ShaderHasError(layer.sharedMaterial.shader), Is.False, name);
                if (name == "Window air" && depthTexture)
                    Assert.That(layer.enabled, Is.True, roomLabel + " ambient/contact/door renderer");
                if (!layer.enabled) continue;
                var block = new MaterialPropertyBlock();
                layer.GetPropertyBlock(block);
                Assert.That(block.GetVector("_AirFlow").w, Is.EqualTo(expectedKey ? 1f : 0f), roomLabel + " " + name);
                Assert.That(block.GetVector("_Air").y, Is.Positive, roomLabel + " ambient/practical scattering");
                if (!expectedKey)
                {
                    Assert.That(block.GetVector("_Air").w, Is.Zero, roomLabel + " unsupported shaft");
                    Assert.That(block.GetVector("_WindowDepth"), Is.EqualTo(Vector4.zero), roomLabel + " unsupported window haze");
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ChildhoodNorthSouthCorridorFitsSolidFurnitureAndKeepsComposition()
        {
            const int seed = -2110988630;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey,
                (int)(ChildhoodBossUnlocks.NoSignal | ChildhoodBossUnlocks.MrCuddles));
            yield return OpenPreview(seed, false);
            var formats = (RoomFormat[])session.GetType().GetField("roomFormats", flags).GetValue(session);
            var room = layout.Rooms.First(r => r.Template.Identifier == "living-after" &&
                formats[r.Id] == RoomFormat.CorridorNorthSouth);
            Assert.That(room.Id, Is.EqualTo(3));
            Assert.That(room.ContentSeed, Is.EqualTo(-847142987));
            var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction).First(s => (room.Exits & s) != 0);
            CallPrivate(session, "Enter", room, FloorGrid.Opposite(side));
            Assert.That(Current.Id, Is.EqualTo(room.Id));
            var instance = ((Array)session.GetType().GetField("instances", flags).GetValue(session)).GetValue(room.Id);
            var frame = ((GameObject)instance.GetType().GetField("Root",
                flags | System.Reflection.BindingFlags.Public).GetValue(instance)).transform;
            Assert.That((Vector2)Call(session, "RoomDimensions", room), Is.EqualTo(new Vector2(9.2f, 14.2f)));
            var prefab = room.Template.Environment.transform;
            foreach (string model in new[] { "DeepArmchair", "KenneyFridge", "LowDivan" })
            {
                var node = frame.GetComponentsInChildren<Transform>(false).Single(t => t.name == model);
                var authored = prefab.GetComponentsInChildren<Transform>(true).Single(t => t.name == model);
                var box = node.GetComponent<BoxCollider>();
                var authoredBox = authored.GetComponent<BoxCollider>();
                Assert.That(box.center, Is.EqualTo(authoredBox.center), model);
                Assert.That(box.size, Is.EqualTo(authoredBox.size), model);
                Assert.That(node.localScale, Is.EqualTo(authored.localScale), model);
                // The selected model, its anchor, and the surface props in the same
                // composition retain local transforms. Only their owning group moves.
                Assert.That(node.parent.localPosition, Is.EqualTo(authored.parent.localPosition), model);
                Assert.That(node.parent.localRotation, Is.EqualTo(authored.parent.localRotation), model);
                var physical = Project(box.center, box.size, box.transform, frame);
                Assert.That(physical.min.x, Is.GreaterThanOrEqualTo(-4.52f - .005f), model);
                Assert.That(physical.max.x, Is.LessThanOrEqualTo(4.52f + .005f), model);
                foreach (var filter in node.GetComponentsInChildren<MeshFilter>(false))
                {
                    if (!filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled ||
                        renderer.forceRenderingOff || !filter.sharedMesh) continue;
                    Bounds visual = Project(filter.sharedMesh.bounds.center, filter.sharedMesh.bounds.size,
                        filter.transform, frame);
                    Assert.That(visual.min.x, Is.GreaterThanOrEqualTo(-4.52f - .005f), model);
                    Assert.That(visual.max.x, Is.LessThanOrEqualTo(4.52f + .005f), model);
                }
                var composition = node.parent.parent;
                var source = authored.parent.parent;
                foreach (Transform child in composition)
                {
                    var previous = source.Find(child.name);
                    if (previous == null) continue;
                    Assert.That(child.localPosition, Is.EqualTo(previous.localPosition), child.name);
                    Assert.That(child.localRotation, Is.EqualTo(previous.localRotation), child.name);
                }
            }
            var space = session.GetType().GetMethod("BuildSpawnSpace", flags).Invoke(session, new[] { (object)room, instance });
            Assert.That(space.GetType().GetMethod("HasUsableDoorRoutes", flags).Invoke(space, null), Is.True);

            // The corrected grouped layout is idempotent. Standard rooms and
            // unaffected props never acquire arbitrary spacing translations.
            var dressing = frame.GetComponentsInChildren<MonoBehaviour>(false)
                .Single(c => c.GetType().Name == "RoomDressing");
            var fit = dressing.GetType().GetMethod("FitChildhoodICorridorFurniture", flags);
            Assert.That(fit.Invoke(dressing, new object[] { frame, 9.2f, (Func<bool>)(() => true) }), Is.EqualTo(0));
            var control = Object.Instantiate(room.Template.Environment, frame.parent);
            control.SetActive(false);
            try
            {
                var standardDressing = control.GetComponentsInChildren<MonoBehaviour>(true)
                    .Single(c => c.GetType().Name == "RoomDressing");
                standardDressing.GetType().GetMethod("Apply").Invoke(standardDressing, new object[] { room.ContentSeed, null });
                standardDressing.GetType().GetMethod("InstallChildhoodIFurniture", flags).Invoke(standardDressing, null);
                var unchanged = control.GetComponentsInChildren<Transform>(true).ToDictionary(t => t, t => t.localPosition);
                Assert.That(fit.Invoke(standardDressing,
                    new object[] { control.transform, 16f, (Func<bool>)(() => true) }), Is.EqualTo(0));
                foreach (var pair in unchanged) Assert.That(pair.Key.localPosition, Is.EqualTo(pair.Value), pair.Key.name);
            }
            finally { Object.Destroy(control); }
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            string directory = System.Environment.GetEnvironmentVariable("FP_INTERIOR_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(directory) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                System.IO.Directory.CreateDirectory(directory);
                yield return new WaitForSecondsRealtime(1.55f);
                SchoolRoomPresentationPlayModeTests.Capture(Camera.main,
                    System.IO.Path.Combine(directory, "living-after-ns-corridor-after.png"));
            }

#endif
            static Bounds Project(Vector3 center, Vector3 size, Transform part, Transform root)
            {
                Matrix4x4 toFrame = root.worldToLocalMatrix * part.localToWorldMatrix;
                Bounds area = new Bounds(toFrame.MultiplyPoint3x4(center), Vector3.zero);
                for (int c = 0; c < 8; c++)
                    area.Encapsulate(toFrame.MultiplyPoint3x4(center + Vector3.Scale(size * .5f,
                        new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1))));
                return area;
            }
        }



        [UnityTest]
        public IEnumerator ChildhoodInteriorsLeaveDoorRoutesAndRewardsClear()
        {
            yield return OpenPreview(41, false);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance;
            var shell = session.GetType().GetMethod("BuildRoomShell", flags);
            var buildSpace = session.GetType().GetMethod("BuildSpawnSpace", flags);
            var formats = (RoomFormat[])session.GetType().GetField("roomFormats", flags).GetValue(session);
            var slot = layout.Rooms.First(r => r.Kind == RoomKind.Combat);
            int inspected = 0, furnished = 0;
            foreach (string path in System.IO.Directory.GetFiles("Assets/_Game/Floors/ChildhoodI/Layout", "*.asset"))
            {
                var template = AssetDatabase.LoadAssetAtPath<RoomTemplate>(path);
                if (template.RoomKinds == RoomKind.Start || template.RoomKinds == RoomKind.Boss) continue;
                bool combat = (template.RoomKinds & RoomKind.Combat) != 0;
                foreach (RoomFormat format in Enum.GetValues(typeof(RoomFormat)))
                {
                    if (!combat && format != RoomFormat.Standard) continue;
                    formats[slot.Id] = format;
                    string label = template.Identifier + " " + format;
                    var room = (FloorRoom)Activator.CreateInstance(typeof(FloorRoom), flags, null, new object[] {
                        slot.Id, slot.Cell, combat ? RoomKind.Combat : template.RoomKinds, RoomExits.All, 3, template, 41 }, null);
                    object result = shell.Invoke(session, new object[] { room });
                    var instance = result.GetType().GetField("Item1").GetValue(result);
                    var env = (GameObject)result.GetType().GetField("Item2").GetValue(result);
                    try
                    {
                        var stage = env.transform.Find("Childhood · interior");
                        Assert.That(stage, Is.Not.Null, label);
                        // Optional furniture detours are separate from the deliberately
                        // solid, wall-side curtain hems installed by RoomDressing.
                        var detourGroup = stage.Find("Detours");
                        var pieces = detourGroup ? detourGroup.GetComponentsInChildren<BoxCollider>(true)
                            : Array.Empty<BoxCollider>();
                        if (!combat) Assert.That(pieces, Is.Empty, label);
                        foreach (var hem in stage.GetComponentsInChildren<BoxCollider>(true).Except(pieces))
                        {
                            Assert.That(hem.name, Does.StartWith("Physical curtain hem"), label);
                            Assert.That(hem.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")), label);
                            Assert.That(hem.isTrigger, Is.False, label);
                        }
                        // RoomDressing fits the current models to the original colliders.
                        // Extra detours under the interior stage are optional.
                        bool detours = pieces.Length > 0 && detourGroup.gameObject.activeSelf;
                        var fittings = env.GetComponentsInChildren<Transform>(true)
                            .Where(t => t.name == "Authored furniture visual" && t.parent.GetComponent<BoxCollider>())
                            .ToArray();
                        if (combat && (detours || fittings.Length > 0))
                        {
                            furnished++;
                            var space = buildSpace.Invoke(session, new[] { room, instance });
                            Assert.That(space.GetType().GetMethod("HasUsableDoorRoutes", flags).Invoke(space, null),
                                Is.True, label);
                            foreach (var visual in fittings)
                            {
                                Assert.That(visual.GetComponentsInChildren<Renderer>(true), Is.Not.Empty, label);
                                Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty, label);
                            }
                        }
                        if (detours)
                        {
                            var size = (Vector2)Call(session, "RoomDimensions", room);
                            Assert.That(pieces.Select(p => p.name).Distinct().Count(), Is.EqualTo(pieces.Length),
                                label + " repeats a furniture group");
                            foreach (var piece in pieces)
                            {
                                Assert.That(piece.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")), label);
                                // The room is still inactive. Test clearance in each rotated box's local space.
                                var area = new Bounds(piece.center, piece.size);
                                var toBox = piece.transform.worldToLocalMatrix * env.transform.localToWorldMatrix;
                                Assert.That(area.SqrDistance(toBox.MultiplyPoint3x4(Vector3.zero)), Is.GreaterThan(1f), label);
                                Assert.That(piece.GetComponentsInChildren<MeshRenderer>(true).Length, Is.Positive, label);
                                foreach (var anchor in template.EnemySpawns.ToArray())
                                {
                                    var point = new Vector3(anchor.x * size.x/16f, .3f, anchor.z * size.y/12f);
                                    Assert.That(area.SqrDistance(toBox.MultiplyPoint3x4(point)), Is.GreaterThan(.56f*.56f), label);
                                }
                            }
                        }
                        inspected++;
                    }
                    finally { Object.Destroy(env.transform.parent.gameObject); }
                    yield return null;
                }
            }
            Assert.That(inspected, Is.GreaterThanOrEqualTo(67));
            Assert.That(furnished, Is.GreaterThanOrEqualTo(30));
        }

        [UnityTest]
        public IEnumerator ChildhoodWetShoesPrintAlternatingFadingSolesOnlyOnContact()
        {
            int previousRate = Time.captureFramerate;
            var settings = Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);
            var effects = settings.GetProperty("EffectsIntensity", System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            float previousEffects = (float)effects.GetValue(null);
            try
            {
                Time.captureFramerate = 30;
                effects.SetValue(null, 1f);
                yield return OpenPreview(41, false);
                for (int i = 0; i < 4; ++i)
                {
                    Assert.IsTrue((bool)Call(session, "PreviewEnterCombat"));
                    yield return ClearCombat();
                }
                var room = Prop<Component>(run, "CurrentRoom").transform;
                var pool = room.Find("Bloodstain");
                Assert.That(pool, Is.Not.Null);
                Transform Prints() => room.Find("Adam · shoe prints");
                player.transform.rotation = Quaternion.LookRotation(Vector3.right);
                Place(pool.position + Vector3.down * .068f);
                yield return new WaitForSeconds(1.7f);
                Assert.That(Prints(), Is.Null, "Standing in a pool does not generate repeated prints.");
                Send(new GamepadState { leftStick = Vector2.right * .5f });
                yield return new WaitForSeconds(2.6f);
                Send(default);
                yield return new WaitForSeconds(.7f);
                var batch = Prints();
                Assert.That(batch, Is.Not.Null);
                Assert.That(batch.GetComponent<Collider>(), Is.Null);
                var mesh = batch.GetComponent<MeshFilter>().sharedMesh;
                int count = (int)mesh.GetIndexCount(0) / 6;
                Assert.That(count, Is.InRange(3, 10));
                var tread = new List<Vector4>();
                mesh.GetUVs(0, tread);
                Assert.That(tread[0].x * tread[4].x, Is.Negative, "Left and right tread are mirrored.");
                Assert.That(tread[8].z, Is.LessThan(tread[0].z), "Less fluid on the next step.");
                foreach (var vertex in mesh.vertices.Take(count*4))
                    Assert.That(mesh.bounds.Contains(vertex), Is.True, "Keep distant marks visible.");
                effects.SetValue(null, 0f);
                yield return null;
                yield return null;
                Assert.That(batch.GetComponent<MeshRenderer>().enabled, Is.False);
                effects.SetValue(null, 1f);
                yield return new WaitForSeconds(.4f);
                Assert.That(batch.GetComponent<MeshRenderer>().enabled, Is.True);
                Assert.That((int)mesh.GetIndexCount(0), Is.EqualTo(count*6));
            }
            finally
            {
                effects.SetValue(null, previousEffects);
                Time.captureFramerate = previousRate;
            }
        }

        [UnityTest]
        public IEnumerator FloatingCombatToolsDoNotAutoPauseButManualPauseStillWorks()
        {
            yield return OpenPreview(41);
            var focus = run.GetType().GetMethod("OnApplicationFocus",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var editorWindow = Type.GetType("FamilyPortrait.Editor.CombatPreviewWindow, Assembly-CSharp-Editor", true);
            var tool = ScriptableObject.CreateInstance(editorWindow);
            try
            {
                focus.Invoke(run, new object[] { false });
                Assert.That(Prop<bool>(run, "Paused"), Is.False);
                Assert.That(Call(session, "PreviewEnterCombat"), Is.True);
                Call(run, "SetPaused", true);
                Assert.That(Time.timeScale, Is.Zero);
                Call(run, "SetPaused", false);
                focus.Invoke(run, new object[] { false });
                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(tool);
                Call(run, "SetPaused", false);
            }

            focus.Invoke(run, new object[] { false });
            Assert.That(Prop<bool>(run, "Paused"), Is.True, "Closing the combat tool restores automatic pause.");
            Call(run, "SetPaused", false);
        }

        [UnityTest]
        public IEnumerator ExplorationAndBossGameplayTrackAdamWhileIntroductionsKeepTheirFrame()
        {
            yield return OpenPreview(41);
            var camera = Camera.main;
            var frame = Find("FamilyPortrait.Environment.RoomCameraFrame");
            var type = frame.GetType();
            const System.Reflection.BindingFlags state = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            var scale = type.GetField("explorationScale", state);
            var targetZoom = type.GetField("destinationZoom", state);
            float TargetZoom() => (float)targetZoom.GetValue(frame);
            float newScale = (float)scale.GetValue(frame);
            Assert.That(newScale, Is.EqualTo(.60f).Within(.0001f));

            float OldTarget()
            {
                scale.SetValue(frame, .67f);
                Call(frame, "Fit");
                float old = TargetZoom();
                scale.SetValue(frame, newScale);
                Call(frame, "Fit");
                return old;
            }

            Assert.That(TargetZoom(), Is.EqualTo(OldTarget()).Within(.001f));
            Assert.That(Call(session, "PreviewEnterCombat"), Is.True);
            float combatZoom = TargetZoom();
            Assert.That(combatZoom / OldTarget(), Is.EqualTo(.60f / .67f).Within(.001f));
            yield return ClearCombat();

            var room = Prop<Component>(run, "CurrentRoom");
            var bounds = Prop<Bounds>(room, "CameraBounds");
            foreach (float aspect in new[] { 16f / 9f, 4f / 3f, 21f / 9f })
            {
                camera.aspect = aspect;
                Call(frame, "Fit");
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 spot = bounds.center + new Vector3(side * (bounds.extents.x - 1.1f), 0f,
                        side * (bounds.extents.z - 1.1f));
                    spot.y = player.transform.position.y;
                    Place(spot);
                    yield return new WaitForSeconds(.85f);
                    Vector3 head = camera.WorldToViewportPoint(player.transform.position + 1.3f * Vector3.up);
                    Assert.That(head.x, Is.InRange(.035f, .965f));
                    Assert.That(head.y, Is.InRange(.035f, .965f));
                    Assert.That(head.z, Is.GreaterThan(0f));
                    Assert.That(camera.orthographic, Is.False);
                    Assert.That(camera.fieldOfView, Is.EqualTo(30f).Within(.01f));
                    // In perspective the near floor edge and the distant wall
                    // have different widths. Intersect the actual bottom rays.
                    Plane floor = new Plane(Vector3.up, player.transform.position);
                    foreach(float edge in new[]{0f,1f})
                    {
                        Ray ray=camera.ViewportPointToRay(new Vector3(edge,0f));
                        Assert.That(floor.Raycast(ray,out float hit),Is.True);
                        float reach=Mathf.Abs(ray.GetPoint(hit).x-bounds.center.x);
                        Assert.That(reach,Is.LessThan(bounds.extents.x+.55f),"Do not expose the next room at the near floor edge.");
                    }
                }
            }

            Assert.That(Call(session, "PreviewEnterBoss", false), Is.True);
            Assert.That(TargetZoom(), Is.EqualTo(OldTarget()).Within(.001f), "Boss introduction frame");
            var boss = Prop<Component>(Prop<Component>(run, "CurrentRoom"), "Boss");
            yield return WaitFor(() => !Prop<bool>(boss, "IntroActive"));
            Assert.That(TargetZoom() / OldTarget(), Is.EqualTo(.60f / .67f).Within(.001f),
                "Boss gameplay returns to the same tracking lens as ordinary combat");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIIApprovedArenaSceneryAndDrawingAppearInActualRooms()
        {
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            string output=System.Environment.GetEnvironmentVariable("FP_CH2_ARENA_ART_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(output))System.IO.Directory.CreateDirectory(output);
            foreach(var pair in new[]{("ch2-puppet-master","PuppetTheatre",11030),("ch2-other-me","MirrorGallery",4101),("ch2-uninvited","EmptySupper",8112),("ch2-nursery-after","DrawingHouse",2828)})
            {
                bool drawing=pair.Item2=="DrawingHouse";
                string[] arenaIds={"ch2-puppet-master","ch2-other-me","ch2-uninvited"};
                int seed=Enumerable.Range(1,256).First(value=>
                {
                    var plan=FloorGenerator.Generate(config,value,t=>arenaIds.Contains(t.Identifier),drawing?FloorModifierRules.ForSeed(value):FloorModifier.None,true).WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
                    return plan.Rooms.Any(r=>r.Template.Identifier==pair.Item1&&(drawing? r.Kind!=RoomKind.Secret&&plan.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None:r.Kind==RoomKind.Boss));
                });
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(seed,false);
                var room=layout.Rooms.First(r=>r.Template.Identifier==pair.Item1&&(drawing? r.Kind!=RoomKind.Secret&&layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None:r.Kind==RoomKind.Boss));
                Component boss=null;
                if(drawing)
                {
                    if(room!=Current){var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));}
                    yield return ClearCombat();
                }
                else
                {
                    Assert.That(Call(session,"PreviewEnterBoss",false),Is.True);
                    boss=Prop<Component>(Prop<Component>(run,"CurrentRoom"),"Boss");
                    yield return WaitFor(()=>!Prop<bool>(boss,"IntroActive"));
                }
                Assert.That(Current,Is.SameAs(room));
                var current=Prop<Component>(run,"CurrentRoom");
                var props=current.GetComponentsInChildren<Transform>(true).Where(t=>t.name==pair.Item2+" / Blender scenery"&&t.gameObject.activeInHierarchy).ToArray();
                Assert.That(props.Length,Is.EqualTo(drawing?1:2),pair.Item1);
                var camera=Camera.main;float until=Time.realtimeSinceStartup+8f;
                while(Mathf.Abs(camera.transform.eulerAngles.x-52f)>.1f&&Time.realtimeSinceStartup<until)yield return null;
                Assert.That(camera.transform.eulerAngles.x,Is.EqualTo(52f).Within(.1f));
                if(!string.IsNullOrEmpty(output))SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(output,pair.Item2+"-gameplay.png"));
                foreach(var prop in props)
                {
                    Assert.That(prop.GetComponentsInChildren<Collider>(true),Is.Empty);
                    Assert.That(prop.GetComponentsInChildren<Light>(true),Is.Empty);
                    Assert.That(prop.GetComponentsInChildren<Camera>(true),Is.Empty);
                    Assert.That(prop.GetComponentsInChildren<ReflectionProbe>(true),Is.Empty);
                    var r=prop.GetComponentsInChildren<MeshRenderer>().Single();
                    var mf=r.GetComponent<MeshFilter>();
                    Assert.That(Enumerable.Range(0,mf.sharedMesh.subMeshCount).Sum(i=>(long)mf.sharedMesh.GetIndexCount(i)/3),Is.EqualTo(pair.Item3));
                    Assert.That(r.sharedMaterials.All(m=>m&&m.shader&&m.shader.isSupported&&!ShaderUtil.ShaderHasError(m.shader)),Is.True);
                    Assert.That(r.bounds.min.y-current.transform.position.y,Is.InRange(-.015f,.025f),pair.Item2+" actual floor contact");
                    if(pair.Item2=="MirrorGallery")
                    {
                        var glass=r.sharedMaterials.Single(m=>m.shader.name=="FamilyPortrait/StaticAntiqueMirror");
                        float deadline=Time.realtimeSinceStartup+4f;
                        do
                        {
                            bool wasAsync=ShaderUtil.allowAsyncCompilation;
                            try
                            {
                                ShaderUtil.allowAsyncCompilation=false;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,null);
                                int pass=glass.FindPass("MirrorForward");
                                if(pass>=0&&!ShaderUtil.IsPassCompiled(glass,pass))ShaderUtil.CompilePass(glass,pass,true);
                            }finally{ShaderUtil.allowAsyncCompilation=wasAsync;}
                            if(glass.FindPass("MirrorForward")>=0&&ShaderUtil.IsPassCompiled(glass,glass.FindPass("MirrorForward")))break;
                            yield return null;
                        }while(Time.realtimeSinceStartup<deadline);
                        string diagnostic=$"Actual mirror active shader={glass.shader.name}; passes={string.Join(",",Enumerable.Range(0,glass.passCount).Select(glass.GetPassName))}; pipeline={GraphicsSettings.currentRenderPipeline?.name}";
                        Assert.That(glass.FindPass("MirrorForward"),Is.GreaterThanOrEqualTo(0),diagnostic);
                        Assert.That(glass.GetShaderPassEnabled("MirrorForward"),Is.True,diagnostic);
                        Assert.That(ShaderUtil.IsPassCompiled(glass,glass.FindPass("MirrorForward")),Is.True,diagnostic);
                        Assert.That(ShaderUtil.ShaderHasError(glass.shader),Is.False,diagnostic);
                    }
                    if(drawing){var old=current.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Drawn house torn off the wall");Assert.That(old.GetComponentsInChildren<Renderer>(true).All(x=>!x.enabled),Is.True);}
                    if(!string.IsNullOrEmpty(output))
                    {
                        Vector3 save=camera.transform.position; var rot=camera.transform.rotation;
                        try
                        {
                            camera.transform.position=r.bounds.center-camera.transform.forward*(drawing?3.5f:6.4f);
                            string file=pair.Item2+"-"+System.Array.IndexOf(props,prop);
                            SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(output,file+"-detail.png"));
                            if(pair.Item2=="MirrorGallery")
                            {
                                camera.transform.rotation=Quaternion.Euler(52,16,0);camera.transform.position=r.bounds.center-camera.transform.forward*6.4f;
                                SchoolRoomPresentationPlayModeTests.Capture(camera,System.IO.Path.Combine(output,file+"-angle.png"));
                            }
                        }finally{camera.transform.SetPositionAndRotation(save,rot);}
                    }
                }
                if(boss!=null){var hp=Prop<Component>(boss,"Health");Assert.That(Call(hp,"ApplyDamage",1000f,Vector3.zero,player.gameObject),Is.EqualTo(true));yield return WaitFor(()=>Prop<bool>(boss,"Cleared"));}
                if(pad!=null)InputSystem.RemoveDevice(pad);pad=null;
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ChildhoodIIBossRecordedFoleyPlaysAtRealEncounterEvents()
        {
            string[] ids = { "ch2-puppet-master", "ch2-other-me", "ch2-uninvited" };
            string[] names = { "PuppetMaster", "OtherMe", "Uninvited" };
            var config = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            for (int i = 0; i < ids.Length; i++)
            {
                int bossIndex = i;
                int seed = Enumerable.Range(1, 256).First(value =>
                    FloorGenerator.Generate(config,value,t => ids.Contains(t.Identifier),
                        FloorModifier.None,true).Rooms.Single(r => r.Kind == RoomKind.Boss).Template.Identifier == ids[bossIndex]);
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(seed,false);
                Assert.That(layout.Rooms.Single(r => r.Kind == RoomKind.Boss).Template.Identifier,
                    Is.EqualTo(ids[bossIndex]));
                Component audio = Find("FamilyPortrait.Audio.Stage02Audio");
                var voices = audio.GetComponentsInChildren<AudioSource>(true)
                    .Where(v => v.name.StartsWith("Gameplay SFX ", StringComparison.Ordinal)).ToArray();
                Assert.That(voices, Is.Not.Empty);
                AudioClip Asset(string cue) =>
                    Resources.Load<AudioClip>("ChildhoodIIBossFoley/" + names[bossIndex] + "-" + cue);
                bool Played(AudioClip clip) => clip != null && voices.Any(v => v.clip == clip);
                void ResetVoices()
                {
                    foreach (var voice in voices) { voice.Stop(); voice.clip = null; }
                }

                ResetVoices();
                Assert.That(Call(session, "PreviewEnterBoss", false), Is.True);
                var boss = Prop<Component>(Prop<Component>(run, "CurrentRoom"), "Boss");
                yield return WaitFor(() => Played(Asset("Entrance")));
                yield return WaitFor(() => !Prop<bool>(boss, "IntroActive"));
                ResetVoices();
                var attackBank = bossIndex == 0
                    ? new[] { "Rake", "Slash", "Shear", "Swing", "Rush", "Catch", "Weight", "Crash", "Pull" }
                        .Select(n => Resources.Load<AudioClip>("PuppetFoley/" + n)).ToArray()
                    : Enumerable.Range(0, bossIndex == 1 ? 6 : 7).Select(k => Asset("Release-" + k)).ToArray();
                Assert.That(attackBank, Is.Not.Empty);
                // No forced attack state: wait for the real encounter wheel to release a cue.
                yield return WaitFor(() => attackBank.Any(Played));
                ResetVoices();
                var hp = Prop<Component>(boss, "Health");
                Assert.That(Call(hp, "ApplyDamage", 1f, Vector3.zero, player.gameObject), Is.EqualTo(true));
                Assert.That(Played(Asset("Hurt")), Is.True);
                ResetVoices();
                Assert.That(Call(hp, "ApplyDamage", Prop<float>(hp, "Max") * .49f, Vector3.zero, player.gameObject),
                    Is.EqualTo(true));
                Assert.That(Played(Asset("Phase")), Is.True);
                ResetVoices();
                Assert.That(Call(hp, "ApplyDamage", 1000f, Vector3.zero, player.gameObject), Is.EqualTo(true));
                Assert.That(Played(Asset("Defeat")), Is.True);
                yield return WaitFor(() => Played(Asset("Breakup")));
                Assert.That(voices.Any(v => v.clip == Asset("Breakup") && v.outputAudioMixerGroup != null &&
                    v.outputAudioMixerGroup.name == "SFX"), Is.True);
                yield return WaitFor(() => Prop<bool>(boss, "Cleared"));
                if (pad != null) InputSystem.RemoveDevice(pad);
                pad = null;
            }
        }

        [UnityTest]
        public IEnumerator BossUnlocksFromThePlanAreUsedInThePreviewOnly()
        {
            var configuration = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            const ChildhoodBossUnlocks options = ChildhoodBossUnlocks.NoSignal;
            int seed = Enumerable.Range(1, 200).First(i => FloorGenerator.Generate(configuration, i,
                t => options.Allows(t)).Rooms.Single(r => r.Kind == RoomKind.Boss).Template.Identifier == "no-signal-arena");
            SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey, (int)options);
            yield return OpenPreview(seed);

            Assert.That(layout.Seed, Is.EqualTo(seed));
            var selected = layout.Rooms.Single(r => r.Kind == RoomKind.Boss);
            Assert.That(selected.Template.Identifier, Is.EqualTo("no-signal-arena"));
            Assert.That(Call(session, "PreviewEnterBoss", false), Is.True);
            Assert.That(Prop<string>(Prop<Component>(Prop<Component>(run, "CurrentRoom"), "Boss"), "EncounterId"),
                Is.EqualTo("no_signal"));
            Assert.That(SessionState.GetInt(ChildhoodBossPool.PreviewOverrideKey, -1), Is.EqualTo(-1));
        }

        [UnityTest]
        public IEnumerator AuthoredRoomRunsProceduralInvasionAsTwoDoorSafeWaves()
        {
            // Search a few real preview layouts (boss gating/route version are the same as
            // gameplay). Force the rare roll so this integration test does not depend on odds.
            FloorRoom candidate = null;
            int side = -1;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (int seed in new[] { 41, 12, 63, 117, 200 })
            {
                yield return OpenPreview(seed, false, 2);
                var state = session.GetType();
                Assert.That(state.GetField("encounterVersion", flags).GetValue(session), Is.EqualTo(2));
                var original = (FloorConfiguration)state.GetField("configuration", flags).GetValue(session);
                var preview = Object.Instantiate(original);
                try
                {
                    preview.ProceduralEncounters.invasionChance = 100;
                    preview.ProceduralEncounters.invasionDepth = 3;
                    state.GetField("configuration", flags).SetValue(session, preview);
                    var plans = (Array)CallPrivate(session, "MakeEncounterPlans", FloorModifier.None, 0);
                    state.GetField("encounterPlans", flags).SetValue(session, plans);
                    foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat))
                    {
                        var plan = plans.GetValue(room.Id);
                        if ((int)plan.GetType().GetField("FirstWaveSize", flags).GetValue(plan) == 0)
                            continue;
                        side = Enumerable.Range(0, 4).First(i => (room.Exits & FloorGrid.Direction(i)) != 0);
                        var entry = CallPrivate(session, "CreateRoom", room, side, null);
                        var combat = (Component)entry.GetType().GetField("Combat", flags).GetValue(entry);
                        var root = (GameObject)entry.GetType().GetField("Root", flags).GetValue(entry);
                        var spawned = root.GetComponentsInChildren<MonoBehaviour>(true)
                            .Where(e => e.GetType().Name == "Stage02Enemy").ToArray();
                        if (spawned.Length < 10)
                            continue; // Legitimate fallback with obstacle/entrance geometry.
                        candidate = room;
                        var space = entry.GetType().GetField("SpawnSpace", flags).GetValue(entry);
                        var reserved = (bool[])space.GetType().GetProperty("EnemyEntranceCells", flags).GetValue(space);
                        var free = (bool[])space.GetType().GetField("free", flags).GetValue(space);
                        var point = space.GetType().GetMethod("Point", flags);
                        var legal = new HashSet<Vector3>(Enumerable.Range(0, reserved.Length)
                            .Where(i => free[i] && !reserved[i]).Select(i => (Vector3)point.Invoke(space, new object[] { i })));
                        Assert.That(combat.GetType().GetProperty("WaveCount", flags).GetValue(combat), Is.EqualTo(2));
                        Assert.That(spawned.All(e => legal.Contains(e.transform.localPosition)), Is.True);
                        TestContext.WriteLine($"Native invasion: seed {seed}, {room.Template.Identifier}, {spawned.Length} actors.");
                        break;
                    }
                }
                finally
                {
                    state.GetField("configuration", flags).SetValue(session, original);
                    Object.DestroyImmediate(preview);
                }
                if (candidate != null)
                    break;
                InputSystem.RemoveDevice(pad);
                pad = null;
            }
            Assert.That(candidate, Is.Not.Null, "At least one real geometry should fit a wave of five or six.");
            CallPrivate(session, "Enter", candidate, FloorGrid.Opposite(FloorGrid.Direction(side)));
            var live = Prop<Component>(run, "CurrentRoom");
            Assert.That(Progress(candidate), Is.EqualTo("Active"));
            Assert.That(Prop<int>(live, "Remaining"), Is.InRange(5, 6));
            Assert.That(DoorStates(), Has.Some.EqualTo("Blocked"));

            Vector3 from = player.transform.position;
            foreach (Component enemy in live.GetComponentsInChildren<MonoBehaviour>()
                .Where(e => e.GetType().Name == "Stage02Enemy"))
            {
                var delta = enemy.transform.position - from;
                delta.y = 0;
                Assert.That(delta.magnitude, Is.GreaterThanOrEqualTo(3.77f));
                Assert.That(Prop<float>(Prop<Component>(enemy, "EnemyHealth"), "Max"), Is.LessThan(7.5f));
            }

            yield return ClearCombat();
            Assert.That(Prop<int>(live, "ChallengeWave"), Is.EqualTo(2));
            Assert.That(DoorStates(), Has.None.EqualTo("Blocked"));
            var checkpoint = CallPrivate(session, "CaptureCheckpoint", 15f, false);
            Assert.That(checkpoint.GetType().GetField("encounterVersion").GetValue(checkpoint), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator NewMinorEnemiesAppearThroughTheLiveFloorPlanner()
        {
            var wanted = new HashSet<string> { "Mite", "Fly", "Dustling", "WindUp" };
            var seen = new HashSet<string>();
            var seedCount = new HashSet<int>();
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (int seed in new[] { 41, 63, 23, 81, 97, 125, 176, 12, 118, 5, 6, 14, 17 })
            {
                yield return OpenPreview(seed, false, 4);
                var state = session.GetType();
                Assert.That(state.GetField("encounterVersion", f).GetValue(session), Is.EqualTo(4));
                var plans = (Array)state.GetField("encounterPlans", f).GetValue(session);
                foreach(var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat && r.Depth > 1))
                {
                    var plan = plans.GetValue(room.Id);
                    var roster = ((Array)plan.GetType().GetField("Roster", f).GetValue(plan))
                        .Cast<object>().Select(type=>type.ToString()).ToArray();
                    if (roster.Length == 0 || !roster.Any(k => wanted.Contains(k) && !seen.Contains(k)) ||
                        plan.GetType().GetField("Style", f).GetValue(plan).ToString() != "Group")
                        continue;
                    int at = Enumerable.Range(0,4).First(i => (room.Exits & FloorGrid.Direction(i)) != 0);
                    CallPrivate(session,"Enter",room,FloorGrid.Opposite(FloorGrid.Direction(at)));
                    var combat = Prop<Component>(run,"CurrentRoom");
                    bool found = false;
                    foreach(var enemy in combat.GetComponentsInChildren<MonoBehaviour>()
                        .Where(e=>e.GetType().Name=="Stage02Enemy"))
                    {
                        string kind=Prop<object>(enemy,"EnemyType").ToString();
                        if (!wanted.Contains(kind)) continue;
                        var coll=enemy.GetComponent<CharacterController>();
                        Assert.That(coll.radius,Is.InRange(.20f,.30f),kind);
                        Assert.That(coll.height,Is.LessThan(.82f),kind);
                        var model=enemy.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.sharedMaterial!=null&&
                            r.sharedMaterial.name.StartsWith(kind+"-",StringComparison.Ordinal)).ToArray();
                        Assert.That(model.Length,Is.EqualTo(1),kind+" skinned actor");
                        Assert.That(model[0].bones.Length,Is.GreaterThanOrEqualTo(5),kind);
                        Assert.That(model[0].sharedMesh.GetIndexCount(0),Is.InRange(27000,30000),kind);
                        Assert.That(model[0].sharedMaterial.GetTexture("_BumpMap"),Is.Not.Null);
                        Assert.That(model.All(r=>r.sharedMaterial.GetTexture("_BaseMap")!=null),Is.True);
                        var rig=enemy.GetComponentInChildren<Animation>();
                        Assert.That(new[]{ "Idle","Chase","Reposition","Spawn","Telegraph","Attack","Recovery","Hurt","Death" }
                            .All(stateName=>rig.GetClip(stateName)!=null),Is.True,kind);
                        Assert.That(Vector3.Distance(enemy.transform.position,player.transform.position),Is.GreaterThan(3.75f));
                        var record=enemy.GetType().GetProperty("BaseBestiaryId").GetValue(enemy);
                        Assert.That(record,Is.Not.Empty);
                        seen.Add(kind);
                        found=true;
                    }
                    if(found)
                    {
                        seedCount.Add(seed);
                        TestContext.WriteLine($"Natural roster seed {seed}, {room.Template.Identifier}: {string.Join(",",roster)}.");
                        string capture=System.Environment.GetEnvironmentVariable("FP_TEST_MINOR_CAPTURE");
                        if(!string.IsNullOrEmpty(capture))
                        {
                            CallPrivate(player,"SetControlEnabled",false);
                            var focus = combat.GetComponentsInChildren<MonoBehaviour>()
                                .First(e=>e.GetType().Name=="Stage02Enemy" &&
                                    wanted.Contains(Prop<object>(e,"EnemyType").ToString()));
                            Vector3 toward=focus.transform.position-player.transform.position;
                            toward.y=0f;
                            Place(player.transform.position + toward.normalized * Mathf.Max(0f,toward.magnitude-2.8f));
                            yield return new WaitForSeconds(1.15f);
                            CaptureMinorRoom(capture,$"{seed}-{room.Template.Identifier}");
                            CallPrivate(player,"SetControlEnabled",true);
                        }
                    }
                    yield return ClearCombat();
                    if(seen.SetEquals(wanted))
                        break;
                }
                if(seen.SetEquals(wanted)) break;
                InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(seen, Is.EquivalentTo(wanted));
            Assert.That(seedCount.Count, Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest]
        public IEnumerator RecordPolishedMinorEnemiesInNaturalRooms()
        {
            string directory=System.Environment.GetEnvironmentVariable("FP_TEST_MINOR_GAMEPLAY");
            if(string.IsNullOrEmpty(directory)) Assert.Ignore("Gameplay capture is opt-in.");
            System.IO.Directory.CreateDirectory(directory);
            var watched=new HashSet<string>();
            foreach(var take in new[] {
                (41,"televisions-single","Mite",6), (23,"storage-paper","Fly",7),
                (41,"sonya-stacks","WindUp",8), (41,"dustling","Dustling",7) })
            {
                const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                Component combat=null;
                Component target=null;
                Component[] Actors()=>combat.GetComponentsInChildren<MonoBehaviour>()
                    .Where(e=>e.GetType().Name=="Stage02Enemy" &&
                        !Prop<bool>(e,"IsDefeated")).Cast<Component>().ToArray();
                string Kind(Component c)=>Prop<object>(c,"EnemyType").ToString();
                int actualSeed=take.Item1;
                // Encounter recipes change. Prefer the original take, but search seeded
                // live rooms instead of assuming that a specific old roster still exists.
                foreach(int seed in new[]{take.Item1,41,23,63,97,125,13,51,72,81}.Distinct())
                {
                    yield return OpenPreview(seed,false);
                    var plans=(Array)session.GetType().GetField("encounterPlans",f).GetValue(session);
                    bool GroupHasTarget(FloorRoom r)
                    {
                        if(r.Kind!=RoomKind.Combat)return false;
                        var plan=plans.GetValue(r.Id);
                        return plan.GetType().GetField("Style",f).GetValue(plan).ToString()=="Group" &&
                            ((Array)plan.GetType().GetField("Roster",f).GetValue(plan)).Cast<object>()
                                .Any(t=>t.ToString()==take.Item3);
                    }
                    foreach(var room in layout.Rooms.Where(GroupHasTarget)
                        .OrderByDescending(r=>r.Template.Identifier==take.Item2))
                    {
                        int side=Enumerable.Range(0,4).First(s=>(room.Exits & FloorGrid.Direction(s))!=0);
                        CallPrivate(session,"Enter",room,FloorGrid.Opposite(FloorGrid.Direction(side)));
                        combat=Prop<Component>(run,"CurrentRoom");
                        target=Actors().FirstOrDefault(e=>Kind(e)==take.Item3);
                        if(target!=null) break;
                        yield return ClearCombat();
                    }
                    if(target!=null)
                    {
                        actualSeed=seed;
                        break;
                    }
                    Send(default);
                    InputSystem.RemoveDevice(pad);
                    pad=null;
                }
                Assert.That(target,Is.Not.Null,$"No live {take.Item3} in candidate rooms.");
                string actualRoom=Current.Template.Identifier;
                // Establish a useful game-camera composition before recording. From the
                // first captured frame onward all character movement and attacks use input.
                Vector3 toEnemy=target.transform.position-player.transform.position;
                toEnemy.y=0f;
                Vector3 at=player.transform.position + toEnemy.normalized*Mathf.Max(0f,toEnemy.magnitude-2.95f);
                int solid=1<<LayerMask.NameToLayer("EnvironmentSolid");
                if(!Physics.CheckSphere(at+Vector3.up*.62f,.32f,solid,QueryTriggerInteraction.Ignore))
                    Place(at);
                var camera=Camera.main;
                Assert.That(camera,Is.Not.Null);
                var shotCount=0;
                Action<bool> shot=_=>shotCount++;
                var fired=player.GetType().GetEvent("Fired");
                fired.AddEventHandler(player,shot);
                var firstPosition=player.transform.position;
                yield return CaptureMinorFight(System.IO.Path.Combine(directory,take.Item2+".mp4"),
                    camera,take.Item4,frame=>
                {
                    var live=Actors();
                    var hero=player.transform.position;
                    foreach(var enemy in live)
                    {
                        var xy=camera.WorldToViewportPoint(enemy.transform.position+Vector3.up*.37f);
                        if(xy.x is > .06f and < .94f && xy.y is > .06f and < .94f && xy.z>0)
                            watched.Add(Kind(enemy));
                    }
                    var closest=live.OrderBy(e=>Vector3.Distance(e.transform.position,hero)).FirstOrDefault();
                    var aimTarget=frame<100 && target!=null && target.gameObject.activeInHierarchy &&
                        !Prop<bool>(target,"IsDefeated") ? target : closest;
                    var aim=aimTarget==null?Vector3.zero:aimTarget.transform.position-hero;
                    aim.y=0f;
                    var heading=aim.normalized;
                    var tangent=Vector3.Cross(Vector3.up,heading);
                    var retreat=closest==null?Vector3.zero:hero-closest.transform.position;
                    retreat.y=0f;
                    float travel=frame<13?0f:frame<46?.50f:frame<95?.70f:frame<143?.38f:.18f;
                    float sideBias=frame<83?1f:-1f;
                    Vector3 stride=(tangent*sideBias+retreat.normalized*(retreat.magnitude<1.38f?.84f:.15f))*travel;
                    if(hero.x < combat.transform.position.x-4.1f || hero.x>combat.transform.position.x+4.1f ||
                        hero.z < combat.transform.position.z-3.5f || hero.z>combat.transform.position.z+3.5f)
                        stride=Vector3.ProjectOnPlane(combat.transform.position-hero,Vector3.up).normalized*.46f;
                    var right=Vector3.ProjectOnPlane(camera.transform.right,Vector3.up).normalized;
                    var forward=Vector3.Cross(right,Vector3.up);
                    if(frame>=62 && aimTarget!=null)
                        Send(new GamepadState{leftStick=new Vector2(Vector3.Dot(stride,right),Vector3.Dot(stride,forward)),
                            rightStick=new Vector2(Vector3.Dot(heading,right),Vector3.Dot(heading,forward)),rightTrigger=.96f});
                    else
                        Send(new GamepadState{leftStick=new Vector2(Vector3.Dot(stride,right),Vector3.Dot(stride,forward))});
                });
                fired.RemoveEventHandler(player,shot);
                Assert.That(Vector3.Distance(firstPosition,player.transform.position),Is.GreaterThan(.28f),take.Item2);
                Assert.That(shotCount,Is.Positive,"Adam must fire using the normal gamepad binding.");
                TestContext.WriteLine($"Captured {actualRoom}, seed {actualSeed}; shots {shotCount}.");
                Send(default);
                InputSystem.RemoveDevice(pad);
                pad=null;
                yield return null;
            }
            Assert.That(new[]{"Mite","Fly","Dustling","WindUp"}.All(watched.Contains),Is.True,
                "All four must be in the actual game-camera frames.");
        }

        [UnityTest]
        public IEnumerator LiveMinorPacksSpawnTogetherAndPursueAfterEntry()
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            string directory = System.Environment.GetEnvironmentVariable("FP_TEST_PACK_GAMEPLAY");
            if (!string.IsNullOrEmpty(directory)) System.IO.Directory.CreateDirectory(directory);
            int tested = 0;
            foreach (int seed in new[] { 41, 23, 63, 97, 125, 13, 51, 72, 81, 3, 5, 6, 8, 10, 14, 17 })
            {
                yield return OpenPreview(seed, false);
                var plans = (Array)session.GetType().GetField("encounterPlans", f).GetValue(session);
                foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat))
                {
                    var plan = plans.GetValue(room.Id);
                    if (!(bool)plan.GetType().GetField("IsMinorPack", f).GetValue(plan)) continue;
                    int side = Enumerable.Range(0, 4).First(s => (room.Exits & FloorGrid.Direction(s)) != 0);
                    CallPrivate(session, "Enter", room, FloorGrid.Opposite(FloorGrid.Direction(side)));
                    var combat = Prop<Component>(run, "CurrentRoom");
                    var actors = combat.GetComponentsInChildren<MonoBehaviour>()
                        .Where(e => e.GetType().Name == "Stage02Enemy").ToArray();
                    bool IsPack(MonoBehaviour e) => (bool)e.GetType().GetField("minorPack", f).GetValue(e);
                    if (actors.Length == 0 || !actors.Any(IsPack)) break; // Valid geometry fallback.
                    Assert.That(actors.All(IsPack), Is.True);
                    Assert.That(actors.Length, Is.EqualTo(((Array)plan.GetType().GetField("Roster", f).GetValue(plan)).Length));
                    var start = actors.Select(e => e.transform.position).ToArray();
                    Assert.That(start.All(p => Vector3.Distance(p, player.transform.position) >= 4.49f), Is.True);
                    for (int i = 0; i < start.Length; i++)
                    for (int j = i + 1; j < start.Length; j++)
                        Assert.That(Vector3.Distance(start[i], start[j]), Is.InRange(.99f, 2.46f));
                    string State(MonoBehaviour e) => Prop<object>(e, "CurrentState").ToString();
                    Assert.That(actors.All(e => State(e) is not ("Attack" or "Telegraph")), Is.True);
                    var camera = Camera.main;
                    var distances = new float[actors.Length];
                    bool moved = false, attacked = false, together = false;
                    Vector3 groupCenter = start.Aggregate(Vector3.zero, (sum, p) => sum + p) / start.Length;
                    Vector3 towardPack = Vector3.ProjectOnPlane(groupCenter - player.transform.position, Vector3.up).normalized;
                    Vector3 playerEntry = player.transform.position;
                    Vector2 Stick(Vector3 direction)
                    {
                        Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
                        Vector3 forward = Vector3.Cross(right, Vector3.up);
                        return new Vector2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward));
                    }
                    void Observe()
                    {
                        for (int i = 0; i < actors.Length; i++)
                            distances[i] = Mathf.Max(distances[i], Vector3.Distance(start[i], actors[i].transform.position));
                        moved |= distances.All(distance => distance > .62f);
                        attacked |= actors.Any(a => State(a) is "Attack" or "Telegraph");
                        together |= actors.All(e =>
                        {
                            var v = camera.WorldToViewportPoint(e.transform.position + Vector3.up * .32f);
                            return v.z > 0f && v.x is > .04f and < .96f && v.y is > .04f and < .96f;
                        });
                    }
                    if (!string.IsNullOrEmpty(directory) && tested < 2)
                    {
                        yield return CaptureMinorFight(System.IO.Path.Combine(directory, $"{seed}-{room.Template.Identifier}.mp4"),
                            camera, 8, frame =>
                        {
                            Observe();
                            Vector3 hero = player.transform.position;
                            var enemy = actors.Where(e => e.gameObject.activeInHierarchy && !Prop<bool>(e, "IsDefeated"))
                                .OrderBy(e => Vector3.Distance(e.transform.position, hero)).FirstOrDefault();
                            if (enemy == null) { Send(default); return; }
                            Vector3 aim = Vector3.ProjectOnPlane(enemy.transform.position - hero, Vector3.up).normalized;
                            Vector3 tangent = Vector3.Cross(Vector3.up, aim);
                            Vector3 stride = frame < 30 ? Vector3.zero : frame < 64 ? towardPack * .75f :
                                frame < 103 ? tangent * .55f : (tangent * -.43f - aim * .23f);
                            Send(new GamepadState
                            {
                                leftStick = Stick(stride),
                                rightStick = frame >= 125 ? Stick(aim) : Vector2.zero,
                                rightTrigger = frame >= 125 ? .96f : 0f
                            });
                        });
                    }
                    else
                    {
                        float began = Time.time;
                        while (Time.time < began + 7f && !(moved && attacked && together))
                        {
                            Observe();
                            Send(new GamepadState { leftStick = Time.time - began is > 1.25f and < 2.67f ?
                                Stick(towardPack * .75f) : Vector2.zero });
                            yield return null;
                        }
                    }
                    Assert.That(moved && together && attacked, Is.True,
                        $"{seed} {room.Template.Identifier}: moved={moved}, on-camera={together}, attacked={attacked}; " +
                        $"travel=[{string.Join(",", distances.Select(d => d.ToString("F2")))}], " +
                        $"states=[{string.Join(",", actors.Select(State))}], Adam moved {Vector3.Distance(playerEntry, player.transform.position):F2} m.");
                    TestContext.WriteLine($"Live pack: seed {seed}, {room.Template.Identifier}, {actors.Length} enemies.");
                    tested++;
                    break;
                }
                Send(default);
                InputSystem.RemoveDevice(pad);
                pad = null;
                if (tested >= 3) break;
            }
            Assert.That(tested, Is.EqualTo(3), "Three naturally generated packs must survive physical spawn validation.");
        }

        [UnityTest]
        public IEnumerator LiveSecondWaveShowsAllFourAttacksAndSharesTheItemPipeline()
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            string directory = System.Environment.GetEnvironmentVariable("FP_TEST_SECOND_WAVE");
            if (!string.IsNullOrEmpty(directory)) System.IO.Directory.CreateDirectory(directory);
            var seeds = new HashSet<int>();
            foreach (var spec in new (string name, int preferred, float range)[] { ("Tick",41,2.68f), ("Spitter",23,4.35f),
                ("Popper",63,1.66f), ("Splitter",97,2.52f) })
            {
                Component combat = null;
                MonoBehaviour subject = null;
                Vector3 start = default;
                int actualSeed = 0;
                int solid = 1 << LayerMask.NameToLayer("EnvironmentSolid");
                MonoBehaviour[] Enemies() => combat.GetComponentsInChildren<MonoBehaviour>()
                    .Where(e => e.GetType().Name == "Stage02Enemy" && !Prop<bool>(e, "IsDefeated")).ToArray();
                string Kind(MonoBehaviour enemy) => Prop<object>(enemy, "EnemyType").ToString();
                bool FindStart(MonoBehaviour enemy, out Vector3 position)
                {
                    Bounds bounds = Prop<Bounds>(combat, "CameraBounds");
                    var origin = enemy.transform.position;
                    Vector3 entry = Vector3.ProjectOnPlane(player.transform.position - origin, Vector3.up).normalized;
                    foreach (float yaw in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
                    {
                        Vector3 ray = Quaternion.AngleAxis(yaw, Vector3.up) * entry;
                        var p = origin + ray * spec.range;
                        if (Mathf.Abs(p.x - bounds.center.x) > bounds.extents.x - .90f ||
                            Mathf.Abs(p.z - bounds.center.z) > bounds.extents.z - .90f ||
                            Physics.CheckSphere(p + Vector3.up * .42f, .34f, solid, QueryTriggerInteraction.Ignore) ||
                            Physics.Linecast(origin + Vector3.up * .41f, p + Vector3.up * .41f,
                                solid, QueryTriggerInteraction.Ignore) ||
                            Enemies().Any(e => e != enemy && Vector3.Distance(e.transform.position, p) < 1.28f))
                            continue;
                        position = p;
                        return true;
                    }
                    position = default;
                    return false;
                }

                foreach (int seed in new[] { spec.preferred, 41, 23, 63, 97, 125, 13, 51, 72, 81, 3, 5, 6, 8, 10, 14, 17 }.Distinct())
                {
                    if (seeds.Contains(seed)) continue;
                    yield return OpenPreview(seed, false);
                    var plans = (Array)session.GetType().GetField("encounterPlans", f).GetValue(session);
                    int Count(FloorRoom room)
                    {
                        if (room.Kind != RoomKind.Combat) return 0;
                        var plan = plans.GetValue(room.Id);
                        if (plan.GetType().GetField("Style", f).GetValue(plan).ToString() != "Group") return 0;
                        var roster = ((Array)plan.GetType().GetField("Roster", f).GetValue(plan)).Cast<object>()
                            .Select(x => x.ToString()).ToArray();
                        return roster.Count(x => x == spec.name) == 1 ? roster.Length : 0;
                    }
                    foreach (var room in layout.Rooms.Where(r => Count(r) > 0).OrderBy(Count))
                    {
                        int side = Enumerable.Range(0, 4).First(s => (room.Exits & FloorGrid.Direction(s)) != 0);
                        CallPrivate(session, "Enter", room, FloorGrid.Opposite(FloorGrid.Direction(side)));
                        combat = Prop<Component>(run, "CurrentRoom");
                        Physics.SyncTransforms();
                        subject = Enemies().FirstOrDefault(e => Kind(e) == spec.name);
                        if (subject != null && FindStart(subject, out start)) break;
                        subject = null;
                        yield return ClearCombat();
                    }
                    if (subject != null) { actualSeed = seed; break; }
                    InputSystem.RemoveDevice(pad);
                    pad = null;
                }
                Assert.That(subject, Is.Not.Null, "No live room for " + spec.name);
                seeds.Add(actualSeed);
                string roomName = Current.Template.Identifier;
                Assert.That((bool)Call(player, "EquipItem", "broken_microphone"), Is.True);
                Assert.That(((string[])player.GetType().GetMethod("VisibleRunMutations", f).Invoke(player, null)).Contains("broken_microphone"), Is.True);
                if (spec.name == "Splitter")
                    Assert.That((bool)Call(player, "EquipItem", "inner_demons"), Is.True);
                var pool = (Component)run.GetType().GetField("projectiles", f).GetValue(run);
                var entries = ((IEnumerable)pool.GetType().GetField("projectiles", f).GetValue(pool)).Cast<Component>().ToArray();
                bool pendingDeadPixels = spec.name == "Spitter";
                if (pendingDeadPixels)
                {
                    var itemCatalog = session.GetType().GetField("catalog", f).GetValue(session);
                    var item = itemCatalog.GetType().GetMethod("FindActive", f).Invoke(itemCatalog, new object[] { "dead_pixels" });
                    player.GetType().GetMethod("EquipActiveItem", f).Invoke(player, new object[] { item, 6 });
                }
                Place(start);
                var camera = Camera.main;
                int fired = 0;
                Action<bool> firedCallback = _ => fired++;
                var firedEvent = player.GetType().GetEvent("Fired");
                firedEvent.AddEventHandler(player, firedCallback);
                bool onCamera = false, slash = false, pixels = false, drained = false;
                int attackFrame = -1, splitAt = -1, children = 0;
                float initial = Prop<float>(Prop<Component>(subject, "EnemyHealth"), "Current");
                void Drive(int frame)
                {
                    var hero = player.transform.position;
                    var state = Prop<object>(subject, "CurrentState").ToString();
                    Assert.That(state, Is.Not.EqualTo("Telegraph"), spec.name);
                    if (state == "Attack" && attackFrame < 0) attackFrame = frame;
                    slash |= state == "Attack" && spec.name != "Popper";
                    if (spec.name == "Popper")
                        slash |= (bool)subject.GetType().GetProperty("SelfDetonated", f).GetValue(subject);
                    drained |= Prop<float>(Prop<Component>(subject, "EnemyHealth"), "Current") < initial - .1f;
                    var view = camera.WorldToViewportPoint(subject.transform.position + Vector3.up * .32f);
                    onCamera |= view.z > 0 && view.x is > .06f and < .94f && view.y is > .06f and < .94f;
                    int count = Enemies().Count(e => Kind(e) == "SplitterWhelp");
                    if (count > 0 && splitAt < 0)
                    {
                        splitAt = frame;
                        Assert.That(Prop<int>(combat, "Remaining"), Is.GreaterThanOrEqualTo(count));
                    }
                    children = Mathf.Max(children, count);
                    if (pendingDeadPixels && entries.Any(shot => shot.gameObject.activeSelf &&
                        (bool)shot.GetType().GetProperty("IsHostileFlight", f).GetValue(shot) &&
                        (bool)Call(shot, "BelongsToHostile", subject.gameObject)))
                    {
                        Assert.That(entries.Count(shot => shot.gameObject.activeSelf &&
                            (bool)Call(shot, "BelongsToHostile", subject.gameObject)), Is.EqualTo(1));
                        pendingDeadPixels = false;
                        pixels = (bool)run.GetType().GetMethod("TryActivateEquippedItem", f).Invoke(run, null);
                    }
                    var target = !Prop<bool>(subject, "IsDefeated") ? subject :
                        Enemies().OrderBy(e => Vector3.Distance(e.transform.position, hero)).FirstOrDefault();
                    if (target == null) { Send(default); return; }
                    Vector3 heading = Vector3.ProjectOnPlane(target.transform.position - hero, Vector3.up).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, heading);
                    Vector3 steer = Vector3.zero;
                    int since = attackFrame < 0 ? 0 : frame - attackFrame;
                    if (spec.name == "Popper" && attackFrame >= 0 && since < 27)
                        steer = (-heading + side * .25f).normalized * .80f;
                    else if (spec.name == "Tick" && attackFrame >= 0 && since is > 5 and < 26)
                        steer = side * .76f;
                    else if (frame > 119 && target != subject && frame % 68 < 35)
                        steer = side * .38f - heading * .10f;
                    bool shoot = spec.name == "Splitter" ? frame > 28 && (splitAt < 0 || frame - splitAt > 28) :
                        spec.name == "Popper" ? frame > 115 && target != subject :
                        frame > 82 && (slash || frame > 142);
                    Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
                    Vector3 forward = Vector3.Cross(right, Vector3.up);
                    Vector2 Axes(Vector3 v) => new(Vector3.Dot(v, right), Vector3.Dot(v, forward));
                    Send(new GamepadState { leftStick = Axes(steer), rightStick = shoot ? Axes(heading) : Vector2.zero,
                        rightTrigger = shoot ? .96f : 0f });
                }
                if (!string.IsNullOrEmpty(directory))
                    yield return CaptureMinorFight(System.IO.Path.Combine(directory, $"{spec.name}-{actualSeed}.mp4"),
                        camera, 9, Drive);
                else
                {
                    float began = Time.time;
                    while (Time.time - began < 9f)
                    {
                        Drive(Mathf.FloorToInt((Time.time - began) * 24f));
                        yield return null;
                    }
                }
                firedEvent.RemoveEventHandler(player, firedCallback);
                Assert.That(onCamera, Is.True, spec.name);
                if (spec.name != "Splitter")
                    Assert.That(attackFrame >= 0 && slash, Is.True, $"{spec.name} seed {actualSeed} {roomName}: attack={attackFrame}, release={slash}");
                if (spec.name == "Spitter") Assert.That(pixels, Is.True, "Dead Pixels must catch a real Spitter projectile.");
                if (spec.name == "Splitter")
                {
                    Assert.That(fired, Is.Positive);
                    Assert.That(drained, Is.True);
                    Assert.That(children, Is.EqualTo(2), $"A real altered scream must expose two non-splitting children; seed {actualSeed} {roomName}.");
                }
                TestContext.WriteLine($"{spec.name} seed {actualSeed}, {roomName}; attack {slash}; fired {fired}; children {children}; Dead Pixels {pixels}");
                Send(default);
                yield return ClearCombat();
                Assert.That(Enemies().Any(e => Kind(e) == "SplitterWhelp"), Is.False);
                InputSystem.RemoveDevice(pad);
                pad = null;
            }
        }

        [Test]
        public void RefreshedClassicPrefabsUseIsolatedModelsAndAuthoredClips()
        {
            foreach (string kind in new[] { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" })
            {
                var old = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"Assets/_Game/Prefabs/Characters/Stage02/{kind}.prefab");
                var refresh = Resources.Load<GameObject>($"ChildhoodIClassic/{kind}");
                Assert.That(refresh, Is.Not.Null, kind);
                Assert.That(refresh, Is.Not.SameAs(old), kind);
                var oldBody = old.GetComponent<CharacterController>();
                var newBody = refresh.GetComponent<CharacterController>();
                Assert.That(newBody.radius, Is.EqualTo(oldBody.radius), kind);
                Assert.That(newBody.height, Is.EqualTo(oldBody.height), kind);
                Assert.That(newBody.center, Is.EqualTo(oldBody.center), kind);
                Assert.That(newBody.stepOffset, Is.EqualTo(oldBody.stepOffset), kind);
                Assert.That(newBody.skinWidth, Is.EqualTo(oldBody.skinWidth), kind);
                Assert.That(newBody.minMoveDistance, Is.EqualTo(oldBody.minMoveDistance), kind);
                Assert.That(newBody.slopeLimit, Is.EqualTo(oldBody.slopeLimit), kind);
                var oldEnemy = new SerializedObject(old.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "Stage02Enemy"));
                var newEnemy = new SerializedObject(refresh.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "Stage02Enemy"));
                Assert.That(newEnemy.FindProperty("overrideTuning").boolValue, Is.EqualTo(oldEnemy.FindProperty("overrideTuning").boolValue), kind);
                foreach (string field in new[] { "health", "move", "reach", "warning", "dash", "attack", "recovery",
                    "damage", "knockback", "shotSpeed", "impactRadius", "staggerThreshold", "staggerInterval", "releaseDelay" })
                    Assert.That(newEnemy.FindProperty("tuning." + field).floatValue,
                        Is.EqualTo(oldEnemy.FindProperty("tuning." + field).floatValue), kind + "/" + field);
                Assert.That(newEnemy.FindProperty("strikeMesh").objectReferenceValue, Is.Not.Null, kind);
                Assert.That(newEnemy.FindProperty("strikeMaterial").objectReferenceValue, Is.Not.Null, kind);
                if (kind is "Watcher" or "Mockery")
                    Assert.That(newEnemy.FindProperty("shotMesh").objectReferenceValue, Is.Not.Null, kind);
                var mesh = refresh.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.That(mesh, Is.Not.Null, kind);
                Assert.That(mesh.sharedMesh.vertexCount, Is.GreaterThan(9000), kind);
                Assert.That(mesh.sharedMaterial.GetTexture("_BumpMap"), Is.Not.Null, kind);
                Assert.That(mesh.sharedMaterial.IsKeywordEnabled("_EMISSION"), Is.True, kind + " windup light");
                StringAssert.Contains("/ChildhoodI/ClassicArt/", AssetDatabase.GetAssetPath(mesh.sharedMesh), kind);
                Assert.That(mesh.sharedMaterials.Any(m => m != null && m.HasProperty("_BaseMap") &&
                    m.GetTexture("_BaseMap") != null), Is.True, kind + " has authored surface wear");
                var rig = refresh.GetComponentInChildren<Animation>();
                Assert.That(rig, Is.Not.Null, kind);
                if (kind == "Tantrum") Assert.That(rig.GetClip("Frenzy"), Is.Not.Null);
                foreach (string state in new[] { "Idle", "Chase", "Reposition", "Spawn", "Telegraph", "Attack", "Recovery", "Hurt", "Death" })
                {
                    var clip = rig.GetClip(state);
                    Assert.That(clip, Is.Not.Null, kind + "/" + state);
                    StringAssert.Contains("/ChildhoodI/ClassicArt/", AssetDatabase.GetAssetPath(clip), kind + "/" + state);
                }
                foreach (string cue in new[] { "Spawn", "Movement", "Tell", "Strike", "Hurt", "Death" })
                    Assert.That(Resources.Load<AudioClip>($"ChildhoodILegacyFoley/{kind}-{cue}"), Is.Not.Null,
                        kind + "/" + cue);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SecondFloorMainFoesBindAllEighteenReplacementClips()
        {
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);yield return OpenPreview(41,false);Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
            var fixture=new GameObject("Second-floor main enemy audio verification");fixture.transform.position=new Vector3(420,0,420);
            try{
                var roster=Resources.Load<ScriptableObject>("ChildhoodII/ChildhoodIIEnemies");Assert.That(roster,Is.Not.Null);
                var prefabs=((Array)roster.GetType().GetProperty("Prefabs",f).GetValue(roster)).Cast<Component>().ToArray();
                var expected=new[]{"Puppet","Hollow","Twins","Grudge","Reflection","BrokenDoll"};
                foreach(var kind in expected){var prefab=prefabs.Single(a=>Prop<object>(a,"EnemyType").ToString()==kind);var actor=(Component)CallPrivate(session,"MakeDormant",prefab,fixture.transform,Vector3.up*.03f,.52f);Assert.That(actor.gameObject.activeSelf,Is.False);var sounds=actor.GetType().GetField("sound",f).GetValue(actor);foreach(var (field,cue) in new[]{("tell","Warn"),("strike","Attack"),("death","Death")}){var clip=sounds.GetType().GetField(field,f).GetValue(sounds) as AudioClip;Assert.That(clip,Is.Not.Null,kind+"/"+cue);string path="Assets/_Game/Floors/ChildhoodII/EnemySound/"+kind+"-"+cue+".wav";Assert.That(AssetDatabase.GetAssetPath(clip),Is.EqualTo(path));Assert.That(clip,Is.SameAs(AssetDatabase.LoadAssetAtPath<AudioClip>(path)));Assert.That(clip.samples,Is.Positive);Assert.That(clip.channels,Is.EqualTo(1));Assert.That(clip.frequency,Is.EqualTo(32000));Assert.That(clip.length,Is.GreaterThan(.1f));Debug.Log($"FP_CH2_MAIN_FOLEY {kind}/{cue}: {clip.samples} samples, {clip.frequency} Hz");}}
            }finally{Object.Destroy(fixture);}
            yield return null;
        }
        [UnityTest]
        public IEnumerator SecondFloorVisitingClassicsUseApprovedFoleyBeforeActivation()
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor", 1);
            yield return OpenPreview(41, false);
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.True);
            var fixture = new GameObject("Second-floor guest audio verification");
            fixture.transform.position = new Vector3(420f, 0f, 420f);
            try
            {
                foreach (string kind in new[] { "Whisper", "Watcher" })
                {
                    var model = Resources.Load<GameObject>("ChildhoodIClassic/" + kind);
                    Assert.That(model, Is.Not.Null);
                    var template = model.GetComponents<MonoBehaviour>()
                        .Single(c => c.GetType().Name == "Stage02Enemy");
                    var enumValue = Prop<object>(template, "EnemyType");
                    // Ask the real active II floor to resolve the roster and instantiate
                    // its dormant stage, using the same binding as normal SpawnEnemies.
                    var selected = (Component)CallPrivate(session, "FindEncounterEnemy", enumValue);
                    Assert.That(selected, Is.SameAs(template), kind);
                    var actor = (Component)CallPrivate(session, "MakeDormant", selected, fixture.transform,
                        Vector3.up * .03f, .52f);
                    Assert.That(actor.gameObject.activeSelf, Is.False);
                    Assert.That(actor.GetType().GetField("secondFloorGuestFoley", f).GetValue(actor), Is.True);
                    Assert.That(actor.GetType().GetProperty("UsesSecondFloorAssignedVariantFoley", f).GetValue(actor), Is.True);
                    Assert.That(actor.GetType().GetField("legacyRefreshEnabled", f).GetValue(actor), Is.False);
                    Assert.That(actor.GetType().GetProperty("UsesFirstFloorBalance", f).GetValue(actor), Is.False);
                    var sounds = actor.GetType().GetField("sound", f).GetValue(actor);
                    var cues = new List<string> { "Spawn", "Movement", "Tell", "Strike", "Hurt", "Death" };
                    if (kind == "Whisper") cues.AddRange(new[] { "MovementAlternate", "HurtAlternate" });
                    foreach (string cue in cues)
                    {
                        string field = char.ToLowerInvariant(cue[0]) + cue.Substring(1);
                        var expected = Resources.Load<AudioClip>("ChildhoodILegacyFoley/" + kind + "-" + cue);
                        Assert.That(expected, Is.Not.Null, kind + cue);
                        Assert.That(sounds.GetType().GetField(field, f).GetValue(sounds),
                            Is.SameAs(expected), kind + cue + " no old placeholder fallback");
                    }
                    var fresh = Resources.Load<GameObject>("ChildhoodIClassic/" + kind)
                        .GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
                    Assert.That(actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Any(mesh => mesh.sharedMesh == fresh), Is.True);
                }
                // Main II actor retains serialized approved warn/strike/death
                // and intentional silence for spawn, movement and special hurt.
                var roster = Resources.Load<ScriptableObject>("ChildhoodII/ChildhoodIIEnemies");
                var puppet = ((Array)roster.GetType().GetProperty("Prefabs", f).GetValue(roster))
                    .Cast<Component>().Single(a => Prop<object>(a, "EnemyType").ToString() == "Puppet");
                var main = (Component)CallPrivate(session, "MakeDormant", puppet, fixture.transform,
                    Vector3.up * .03f, .52f);
                Assert.That(main.GetType().GetField("secondFloorGuestFoley", f).GetValue(main), Is.False);
                var mainSounds = main.GetType().GetField("sound", f).GetValue(main);
                foreach (var field in new[] { "spawn", "movement", "hurt" })
                    Assert.That(mainSounds.GetType().GetField(field, f).GetValue(mainSounds), Is.Null);
                foreach (var field in new[] { "tell", "strike", "death" })
                    Assert.That(mainSounds.GetType().GetField(field, f).GetValue(mainSounds), Is.Not.Null);
            }
            finally { Object.Destroy(fixture); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecordedEnemyFoleyIsBoundBeforeTutorialAndChallengeActivation()
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            string[] cues = { "Spawn", "Movement", "Tell", "Strike", "Hurt", "Death" };
            int seen = 0;
            void Verify(Component actor)
            {
                var type = actor.GetType();
                string kind = Prop<object>(actor, "EnemyType").ToString();
                var sounds = type.GetField("sound", f).GetValue(actor);
                Assert.That(type.GetProperty("SolidStrikes", f).GetValue(actor), Is.True, kind + " real 3D strike");
                var newArt = Resources.Load<GameObject>("ChildhoodIClassic/" + kind);
                Assert.That(newArt, Is.Not.Null, kind);
                var model = newArt.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
                Assert.That(actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(m => m.sharedMesh == model), Is.True, kind);
                Assert.That(type.GetField("legacyRefreshEnabled", f).GetValue(actor), Is.False, "recipe0 tuning must remain legacy");
                Assert.That(type.GetProperty("UsesFirstFloorBalance", f).GetValue(actor), Is.False, "recipe0 balance must remain legacy");
                var marker = actor.transform.Find("Attack cue");
                // A dormant reserve has not necessarily run Awake yet.
                Assert.That(!marker || !marker.GetComponent<MeshRenderer>().enabled, Is.True, kind + " no floor aim");
                foreach (string cue in cues)
                {
                    string field = char.ToLowerInvariant(cue[0]) + cue.Substring(1);
                    var actual = (AudioClip)sounds.GetType().GetField(field, f).GetValue(sounds);
                    var expected = Resources.Load<AudioClip>("ChildhoodILegacyFoley/" + kind + "-" + cue);
                    Assert.That(expected, Is.Not.Null, kind + cue);
                    Assert.That(actual, Is.SameAs(expected), kind + cue + " has no old placeholder fallback");
                }
                seen++;
            }
            yield return OpenPreview(41, false, 0);
            Assert.That((int)session.GetType().GetField("encounterVersion", f).GetValue(session), Is.Zero);
            var tutorial = layout.Rooms.First(r => r.Kind == RoomKind.Combat && r.Depth == 1);
            int side = Enumerable.Range(0,4).First(s => (tutorial.Exits & FloorGrid.Direction(s)) != 0);
            CallPrivate(session,"Enter",tutorial,FloorGrid.Opposite(FloorGrid.Direction(side)));
            var room = Prop<Component>(run, "CurrentRoom");
            foreach (var actor in room.GetComponentsInChildren<MonoBehaviour>(true).Where(e => e.GetType().Name == "Stage02Enemy"))
                Verify(actor);
            Assert.That(seen, Is.Positive, "Tutorial roster must include recorded legacy enemy");
            yield return ClearCombat();
            var challenge = layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Challenge);
            foreach (int seed in new[] { 63, 23, 81, 97, 125 })
            {
                if (challenge != null) break;
                InputSystem.RemoveDevice(pad);
                pad = null;
                yield return OpenPreview(seed, false, 0);
                challenge = layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Challenge);
            }
            Assert.That(challenge, Is.Not.Null, "Generated challenge room");
            side = Enumerable.Range(0,4).First(s => (challenge.Exits & FloorGrid.Direction(s)) != 0);
            CallPrivate(session,"Enter",challenge,FloorGrid.Opposite(FloorGrid.Direction(side)));
            room = Prop<Component>(run, "CurrentRoom");
            var dormant = room.GetComponentsInChildren<MonoBehaviour>(true).Where(e => e.GetType().Name == "Stage02Enemy").ToArray();
            Assert.That(dormant.Length, Is.GreaterThanOrEqualTo(3), "Challenge reserve waves");
            foreach (var actor in dormant) Verify(actor);
        }

        [UnityTest]
        public IEnumerator CurrentFirstFloorArtDoesNotChangeTutorialOrStandardBalanceGates()
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            string[] classics = { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
            int seen = 0;
            void VerifyClassicActors(bool deep)
            {
                var room = Prop<Component>(run, "CurrentRoom");
                foreach (var actor in room.GetComponentsInChildren<MonoBehaviour>(true).Where(e => e.GetType().Name == "Stage02Enemy"))
                {
                    string kind = Prop<object>(actor, "EnemyType").ToString();
                    if (!classics.Contains(kind)) continue;
                    var type = actor.GetType();
                    var expected = Resources.Load<GameObject>("ChildhoodIClassic/" + kind);
                    var model = expected.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
                    Assert.That(actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(m => m.sharedMesh == model), Is.True, kind);
                    Assert.That(type.GetProperty("SolidStrikes", f).GetValue(actor), Is.True, kind);
                    Assert.That(type.GetField("legacyRefreshEnabled", f).GetValue(actor), Is.EqualTo(deep), kind);
                    Assert.That(type.GetProperty("UsesFirstFloorBalance", f).GetValue(actor), Is.EqualTo(deep), kind);
                    Assert.That(actor.transform.Find("Attack cue").GetComponent<MeshRenderer>().enabled, Is.False, kind);
                    seen++;
                }
            }

            yield return OpenPreview(41, false, 6);
            Assert.That((int)session.GetType().GetField("encounterVersion", f).GetValue(session), Is.EqualTo(6));
            var tutorial = layout.Rooms.First(r => r.Kind == RoomKind.Combat && r.Depth == 1);
            int side = Enumerable.Range(0,4).First(s => (tutorial.Exits & FloorGrid.Direction(s)) != 0);
            CallPrivate(session,"Enter",tutorial,FloorGrid.Opposite(FloorGrid.Direction(side)));
            VerifyClassicActors(false);
            Assert.That(seen, Is.Positive, "Current tutorial contains classic art without deep balance");
            yield return ClearCombat();
            int before = seen;
            var plans = (Array)session.GetType().GetField("encounterPlans", f).GetValue(session);
            foreach (var dest in layout.Rooms.Where(r => r.Kind == RoomKind.Combat && r.Depth > 1))
            {
                var plan = plans.GetValue(dest.Id);
                if (plan == null) continue;
                var roster = ((Array)plan.GetType().GetField("Roster", f).GetValue(plan))
                    .Cast<object>().Select(x => x.ToString()).ToArray();
                if (!roster.Any(classics.Contains)) continue;
                side = Enumerable.Range(0,4).First(s => (dest.Exits & FloorGrid.Direction(s)) != 0);
                CallPrivate(session,"Enter",dest,FloorGrid.Opposite(FloorGrid.Direction(side)));
                VerifyClassicActors(true);
                if (seen > before) break;
                yield return ClearCombat();
            }
            Assert.That(seen, Is.GreaterThan(before), "Current standard room keeps its deep pressure/balance gate");
        }

        [UnityTest, Timeout(420000)]
        public IEnumerator LiveClassicRefreshFightsAlongsideMinorEnemies()
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            string directory = System.Environment.GetEnvironmentVariable("FP_TEST_CLASSICS");
            string[] classics = { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
            int repeats = string.IsNullOrEmpty(directory) ? 1 : 2;
            if (repeats == 2) System.IO.Directory.CreateDirectory(directory);
            var used = new HashSet<(int seed, int room)>();
            var launched = new HashSet<string>();
            var minorsSeen = new HashSet<string>();
            int cleared = 0;
            for (int pass = 0; pass < repeats; pass++)
            for (int subjectIndex = 0; subjectIndex < classics.Length; subjectIndex++)
            {
                string subject = classics[subjectIndex];
                Component room = null;
                MonoBehaviour[] actors = Array.Empty<MonoBehaviour>();
                var chosenSeed = 0;
                string Kind(MonoBehaviour enemy) => Prop<object>(enemy, "EnemyType").ToString();
                MonoBehaviour[] Actors() => room.GetComponentsInChildren<MonoBehaviour>()
                    .Where(e => e.GetType().Name == "Stage02Enemy" && !Prop<bool>(e, "IsDefeated")).ToArray();

                int[] seeds = { 13, 23, 41, 63, 81, 125, 3, 5, 6, 8, 10, 14, 17, 26, 34, 51, 72, 97,
                    108, 116, 121, 127, 131, 135, 137, 147, 153, 165, 175, 179 };
                int offset = subjectIndex + pass * 6;
                int preferred = new[] { 13, 23, 81, 63, 116, 147, 3, 34, 116, 72, 121, 183 }[offset];
                var candidates = new[] { preferred }.Concat(seeds.Skip(offset)).Concat(seeds.Take(offset))
                    .Concat(Enumerable.Range(180, 121)).Distinct();
                foreach (int seed in candidates)
                {
                    yield return OpenPreview(seed, false, 5);
                    Assert.That((int)session.GetType().GetField("encounterVersion", f).GetValue(session), Is.EqualTo(5));
                    var plans = (Array)session.GetType().GetField("encounterPlans", f).GetValue(session);
                    foreach (var dest in layout.Rooms.Where(r => r.Kind == RoomKind.Combat && r.Depth > 1 &&
                        !used.Contains((seed, r.Id))))
                    {
                        var plan = plans.GetValue(dest.Id);
                        if (plan.GetType().GetField("Style", f).GetValue(plan).ToString() != "Group") continue;
                        var expected = ((Array)plan.GetType().GetField("Roster", f).GetValue(plan))
                            .Cast<object>().Select(x => x.ToString()).ToArray();
                        if (!expected.Contains(subject) || expected.All(classics.Contains)) continue;
                        int side = Enumerable.Range(0, 4).First(s => (dest.Exits & FloorGrid.Direction(s)) != 0);
                        CallPrivate(session, "Enter", dest, FloorGrid.Opposite(FloorGrid.Direction(side)));
                        room = Prop<Component>(run, "CurrentRoom");
                        actors = Actors();
                        if (actors.Any(a => Kind(a) == subject) && actors.Select(Kind).Any(k => !classics.Contains(k)))
                        {
                            chosenSeed = seed;
                            used.Add((seed, dest.Id));
                            break;
                        }
                        yield return ClearCombat();
                        actors = Array.Empty<MonoBehaviour>();
                    }
                    if (actors.Length != 0) break;
                    InputSystem.RemoveDevice(pad);
                    pad = null;
                }
                Assert.That(actors, Is.Not.Empty, $"No natural mixed room for {subject}, pass {pass}.");
                string template = Current.Template.Identifier;
                string[] initial = actors.Select(Kind).ToArray();
                foreach (string minor in initial.Where(a => !classics.Contains(a))) minorsSeen.Add(minor);
                Vector3 Ground(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
                Vector3 start = player.transform.position;
                foreach (var actor in actors)
                {
                    Assert.That(Ground(actor.transform.position - start).magnitude, Is.GreaterThan(3.55f));
                    Assert.That(Prop<object>(actor, "CurrentState").ToString(), Is.Not.EqualTo("Attack"));
                }

                var camera = Camera.main;
                var bounds = Prop<Bounds>(room, "CameraBounds");
                int solid = 1 << LayerMask.NameToLayer("EnvironmentSolid");
                const int duration = 12;
                int casts = 0, firstSubjectAttack = -1;
                float initialHP = actors.Sum(e => Prop<float>(Prop<Component>(e, "EnemyHealth"), "Current"));
                var fired = player.GetType().GetEvent("Fired");
                Action<bool> count = _ => casts++;
                fired.AddEventHandler(player, count);
                void Drive(int frame)
                {
                    if (Prop<bool>(run, "Dead")) { Send(default); return; }
                    var live = Actors();
                    var hero = player.transform.position;
                    foreach (var actor in live)
                    {
                        string kind = Kind(actor);
                        string status = Prop<object>(actor, "CurrentState").ToString();
                        Assert.That(status, Is.Not.EqualTo("Telegraph"), kind);
                        if (kind == subject && status == "Attack")
                        {
                            launched.Add(kind);
                            if (firstSubjectAttack < 0) firstSubjectAttack = frame;
                        }
                    }
                    if (live.Length == 0) { Send(default); return; }
                    float Distance(MonoBehaviour a) => Ground(a.transform.position - hero).sqrMagnitude;
                    bool Open(MonoBehaviour a) => !Physics.Linecast(hero + Vector3.up * .39f,
                        a.transform.position + Vector3.up * .39f, solid, QueryTriggerInteraction.Ignore);
                    bool canStrikeSubject = firstSubjectAttack >= 0 && frame > firstSubjectAttack + 22 || frame > 175;
                    var aimAt = live.Where(Open)
                        .OrderBy(a => Distance(a) + (!canStrikeSubject && Kind(a) == subject ? 200f : 0f))
                        .FirstOrDefault();
                    var focus = live.OrderBy(Distance).First();
                    var bearing = Ground(focus.transform.position - hero).normalized;
                    var flank = Vector3.Cross(Vector3.up, bearing);
                    var correction = Ground(bounds.center - hero);
                    var half = bounds.extents;
                    var nearest = Mathf.Sqrt(Distance(focus));
                    var ideal = nearest < 2.5f ? flank * .82f - bearing * .74f :
                        nearest > 4f ? bearing * .78f + flank * .50f : flank;
                    var demonstration = live.FirstOrDefault(e => Kind(e) == subject);
                    if (demonstration != null && !canStrikeSubject)
                    {
                        var vector = Ground(demonstration.transform.position - hero);
                        var toward = vector.normalized;
                        var sidestep = Vector3.Cross(Vector3.up, toward);
                        string state = Prop<object>(demonstration, "CurrentState").ToString();
                        float approach = subject == "Crawler" ? 1.25f :
                            subject is "Whisper" or "Tantrum" ? 1.47f : subject == "Toy" ? 2.4f : 4.3f;
                        ideal = state == "Attack"
                            ? sidestep * .95f - toward * .38f
                            : vector.magnitude > approach ? toward : sidestep * .14f;
                    }
                    float Score(Vector3 d)
                    {
                        var dest = hero + d * .80f;
                        if (Mathf.Abs(dest.x - bounds.center.x) > half.x - 1f ||
                            Mathf.Abs(dest.z - bounds.center.z) > half.z - 1f ||
                            Physics.SphereCast(hero + Vector3.up * .42f, .29f, d, out _, .78f,
                                solid, QueryTriggerInteraction.Ignore)) return -20f;
                        float threat = live.Min(e => Ground(e.transform.position - dest).magnitude);
                        return Vector3.Dot(d, ideal.normalized) * (canStrikeSubject ? 1f : 2.3f) + Mathf.Min(2.8f, threat) * .70f +
                            Vector3.Dot(correction.normalized, d) * .23f;
                    }
                    var steer = Enumerable.Range(0, 8).Select(i => Quaternion.Euler(0, i * 45f, 0) * ideal.normalized)
                        .OrderByDescending(Score).First();
                    if (Score(steer) < -10f) steer = Vector3.zero;
                    Vector3 right = Ground(camera.transform.right).normalized;
                    Vector3 forward = Vector3.Cross(right, Vector3.up);
                    Vector2 Axes(Vector3 v) => new(Vector3.Dot(v, right), Vector3.Dot(v, forward));
                    bool shoot = aimAt != null && canStrikeSubject;
                    var aim = shoot ? Ground(aimAt.transform.position - hero).normalized : Vector3.zero;
                    Send(new GamepadState { leftStick = Axes(steer * Mathf.Clamp(ideal.magnitude, .12f, .74f)), rightStick = Axes(aim),
                        rightTrigger = shoot ? .96f : 0f });
                }

                if (repeats == 2)
                    yield return CaptureMinorFight(System.IO.Path.Combine(directory,
                        $"{pass}-{subjectIndex}-{subject}-{chosenSeed}-{template}.mp4"), camera, duration, Drive);
                else
                {
                    int oldRate = Time.captureFramerate;
                    try
                    {
                        Time.captureFramerate = 24;
                        for (int frame = 0; frame < duration * 24; frame++) { Drive(frame); yield return null; }
                    }
                    finally { Time.captureFramerate = oldRate; }
                }
                fired.RemoveEventHandler(player, count);
                Assert.That(casts, Is.Positive, $"{subject} seed {chosenSeed}: normal input fired no screams");
                Assert.That(Prop<bool>(run, "Dead"), Is.False, $"{subject} seed {chosenSeed}: player died");
                float remainingHP = Actors().Sum(e => Prop<float>(Prop<Component>(e, "EnemyHealth"), "Current"));
                Assert.That(remainingHP, Is.LessThan(initialHP), $"{subject} seed {chosenSeed}: no enemy damage");
                if (Progress(Current) == "Cleared") cleared++;
                TestContext.WriteLine($"{subject} seed {chosenSeed} {template}: {string.Join("+", initial)}; " +
                    $"{casts} screams, attack frame {firstSubjectAttack}, {initialHP:F1}->{remainingHP:F1} enemy health, {Progress(Current)}");
                Send(default);
                InputSystem.RemoveDevice(pad);
                pad = null;
            }
            Assert.That(launched, Is.EquivalentTo(classics), "Each old enemy must fire or commit its signature strike on camera.");
            Assert.That(minorsSeen.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(cleared, Is.GreaterThanOrEqualTo(repeats));
        }

        // Opt-in: use only an isolated QA checkout/profile. The production floor receives
        // normal gamepad events; seed and selected difficulty are the only launch inputs.
        [UnityTest, Timeout(1200000)]
        public IEnumerator LiveChildhoodIBalanceFullRuns() => DriveChildhoodIBalanceRuns(false);

        [UnityTest, Timeout(1200000)]
        public IEnumerator LiveChildhoodIInvasionViaDoors() => DriveChildhoodIBalanceRuns(true);

        private IEnumerator DriveChildhoodIBalanceRuns(bool invasionOnly)
        {
            string key = invasionOnly ? "FP_TEST_BALANCE_INVASION" : "FP_TEST_BALANCE_FULL_RUNS";
            string mode = System.Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrEmpty(mode)) Assert.Ignore($"Opt in via {key}.");
            string saveRoot = System.Environment.GetEnvironmentVariable("FP_TEST_RUN_CHECKPOINT_ROOT");
            Assert.That(saveRoot, Is.Not.Null.And.Not.Empty, "Use an isolated QA save root.");
            Assert.That(Application.productName, Does.EndWith(" QA"),
                "Use a disposable Unity copy with productName ending in ' QA' to isolate profile progress.");
            // The test accepts the first exit, then opens the next independent seed.
            // Suppress the campaign handoff that would otherwise consume that launch.
            SessionState.SetBool("FamilyPortrait.TestSingleFloor", true);
            bool capture = mode != "measure";
            if (capture) System.IO.Directory.CreateDirectory(mode);
            var results = new List<string>();
            var enemyType = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
            var isMinor = enemyType.GetProperty("IsMinorEnemy", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            var scenarios = invasionOnly ? new[] { (seed: 26, hard: true) } :
                new[] { (seed: 23, hard: false), (seed: 81, hard: false), (seed: 116, hard: true) };
            foreach (var spec in scenarios)
            {
                if (pad != null) { InputSystem.RemoveDevice(pad); pad = null; }
                SessionState.SetInt(SeedKey, spec.seed);
                SessionState.SetBool(HasSeed, true);
                SessionState.EraseBool(RoomFormatPlan.PreviewLegacyKey);
                SessionState.EraseInt(EncounterVersionKey);
                var pending = Type.GetType("FamilyPortrait.Childhood.PendingRunDifficulty, Assembly-CSharp", true);
                var set = pending.GetMethod("Set", System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Static);
                set.Invoke(null, new[] { Enum.Parse(set.GetParameters()[0].ParameterType, spec.hard ? "Hard" : "Normal") });
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Scenes/Childhood.unity",
                    new LoadSceneParameters(LoadSceneMode.Single));
                pad = InputSystem.AddDevice<Gamepad>();
                yield return null;
                Bind();
                Assert.That(layout.Seed, Is.EqualTo(spec.seed));
                Assert.That(Prop<object>(run, "Difficulty").ToString(), Is.EqualTo(spec.hard ? "Hard" : "Normal"));
                var bossRoom = layout.Rooms.Single(r => r.Kind == RoomKind.Boss);
                var invasion = invasionOnly ? layout.Rooms.Single(r => r.Id == 9) : null;
                if (invasionOnly)
                {
                    Assert.That(invasion.Template.Identifier, Is.EqualTo("storage-stacks"));
                    Assert.That(invasion.Kind, Is.EqualTo(RoomKind.Combat));
                }
                var wavePeak = new int[2];
                var mixedRooms = new HashSet<int>();
                var visited = new HashSet<int>();
                var cleared = new HashSet<int>();
                var species = new HashSet<string>();
                var crowdedMs = new List<float>();
                var health = Prop<Component>(run, "Health");
                float initial = Prop<float>(health, "Current"), minHp = initial;
                float roomEntered = Time.time, lastFrame = Time.realtimeSinceStartup;
                FloorRoom last = null, goal = null;
                Component room = null;
                var camera = Camera.main;
                int solid = 1 << LayerMask.NameToLayer("EnvironmentSolid");
                int peak = 0, shots = 0;
                var projectileType = Type.GetType("FamilyPortrait.Combat.CombatProjectile, Assembly-CSharp", true);
                var isFlight = projectileType.GetProperty("IsHostileFlight",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Component[] nearbyShots = Array.Empty<Component>();
                int cachedShotFrame = -8;
                bool won = false, bossDefeated = false;
                Vector3 Ground(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
                Action<bool> count = _ => shots++;
                var fired = player.GetType().GetEvent("Fired");
                fired.AddEventHandler(player, count);
                void Drive(int frame)
                {
                    if (won || Prop<bool>(run, "Dead")) { Send(default); return; }
                    float now = Time.realtimeSinceStartup;
                    float frameMs = (now - lastFrame) * 1000f;
                    lastFrame = now;
                    var current = Current;
                    if (current != last)
                    {
                        last = current;
                        room = Prop<Component>(run, "CurrentRoom");
                        visited.Add(current.Id);
                        roomEntered = Time.time;
                    }
                    minHp = Mathf.Min(minHp, Prop<float>(health, "Current"));
                    string status = Progress(current);
                    if (status == "Cleared" && (current.Kind == RoomKind.Combat || current == bossRoom) &&
                        cleared.Add(current.Id))
                        TestContext.WriteLine($"seed {spec.seed}: cleared {current.Template.Identifier} in {Time.time-roomEntered:F1}s; HP {Prop<float>(health, "Current"):F1}");
                    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.NonPublic;
                    bossDefeated |= current == bossRoom && status == "Cleared";
                    won = bossDefeated && ((bool)run.GetType().GetField("leaving", Hidden).GetValue(run) ||
                        Prop<bool>(run, "Completed"));
                    if (invasionOnly) won = current == invasion && status == "Cleared";
                    if (won) { Send(default); return; }
                    if (!Prop<bool>(player, "CanControl")) { Send(default); return; }

                    var hero = player.transform.position;
                    var live = status != "Active" ? Array.Empty<Component>() : room.GetComponentsInChildren<MonoBehaviour>()
                        .Where(e => enemyType.IsInstanceOfType(e) && !Prop<bool>(e, "IsDefeated"))
                        .Cast<Component>().ToArray();
                    foreach (var actor in live) species.Add(Prop<object>(actor, "EnemyType").ToString());
                    if (live.Length != 0 && current.Kind == RoomKind.Combat)
                    {
                        bool classics = false, minors = false;
                        foreach (var actor in live)
                            if ((bool)isMinor.GetValue(actor)) minors = true;
                            else classics = true;
                        if (classics && minors) mixedRooms.Add(current.Id);
                    }
                    if (current == invasion)
                    {
                        int wave = Prop<int>(room, "ChallengeWave");
                        if (wave is 1 or 2) wavePeak[wave - 1] = Math.Max(wavePeak[wave - 1], live.Length);
                    }
                    peak = Math.Max(peak, live.Length);
                    if (!capture && live.Length >= 4) crowdedMs.Add(frameMs);
                    Vector2 Axes(Vector3 v)
                    {
                        var right = Ground(camera.transform.right).normalized;
                        var forward = Vector3.Cross(right, Vector3.up);
                        return new Vector2(Vector3.Dot(v, right), Vector3.Dot(v, forward));
                    }
                    var bounds = Prop<Bounds>(room, "CameraBounds");
                    var origin = hero + Vector3.up * .40f;
                    float Distance(Component a) => Ground(a.transform.position - hero).sqrMagnitude;
                    bool Open(Component a) => !Physics.Linecast(origin, a.transform.position + Vector3.up * .40f,
                        solid, QueryTriggerInteraction.Ignore);
                    bool fighting = status == "Active";
                    bool crossing = false;
                    Vector3 desired, aim = Vector3.zero;
                    if (fighting)
                    {
                        var boss = Prop<Component>(room, "Boss");
                        if (boss != null)
                            live = live.Append(Prop<Component>(boss, "Health")).Where(a => a != null).ToArray();
                        var focus = live.OrderBy(Distance).FirstOrDefault();
                        var target = live.Where(Open).OrderBy(Distance).FirstOrDefault();
                        if (focus == null) { Send(default); return; } // wave handoff
                        if (frame >= cachedShotFrame + 4)
                        {
                            nearbyShots = Object.FindObjectsByType(projectileType, FindObjectsSortMode.None)
                                .Cast<Component>().Where(p => (bool)isFlight.GetValue(p)).ToArray();
                            cachedShotFrame = frame;
                        }
                        var heading = Ground(focus.transform.position - hero).normalized;
                        var flank = Vector3.Cross(Vector3.up, heading);
                        float distance = Mathf.Sqrt(Distance(focus));
                        desired = flank * .85f + heading * (distance < 2.85f ? -.85f : distance > 4f ? .86f : 0f);
                        if (target != null && Distance(target) < 49f)
                            aim = Ground(target.transform.position - hero).normalized;
                    }
                    else if (current == bossRoom && bossDefeated)
                    {
                        var boss = Prop<Component>(room, "Boss");
                        if ((bool)run.GetType().GetProperty("CanFinishFloor", Hidden).GetValue(run))
                        {
                            Send(frame % 12 == 0 ? new GamepadState(GamepadButton.RightShoulder, GamepadButton.South) : default);
                            return;
                        }
                        var hatch = (GameObject)boss.GetType().GetField("exit", Hidden).GetValue(boss);
                        desired = Ground(hatch.transform.position - hero);
                    }
                    else
                    {
                        // Fight the main route to the boss, with a reachable combat detour if the
                        // seed provides one. No direct room entry or repositioning.
                        if (invasionOnly) goal = invasion;
                        else if (goal == null || goal == current)
                            goal = visited.Count < 4 ? layout.Rooms.Where(r => r.Kind == RoomKind.Combat &&
                                !visited.Contains(r.Id))
                                .Select(r => (room: r, distance: Path(current, r, true).Count()))
                                .Where(h => h.distance > 0).OrderBy(h => h.distance)
                                .Select(h => h.room).FirstOrDefault() : bossRoom;
                        goal ??= bossRoom;
                        var route = Path(current, goal, true).ToArray();
                        if (route.Length == 0) { Send(default); return; }
                        var hop = route[0];
                        var opening = room.GetComponentsInChildren<MonoBehaviour>()
                            .FirstOrDefault(c => c.GetType().Name == "RoomOpening" && c.name == hop.side.ToString());
                        Vector3 threshold;
                        if (current.Kind == RoomKind.Start)
                        {
                            var field = session.GetType().GetField("bedroomExit", System.Reflection.BindingFlags.Instance |
                                System.Reflection.BindingFlags.NonPublic);
                            threshold = ((Transform)field.GetValue(session)).position + Vector3.left * .18f;
                        }
                        else if (opening != null)
                        {
                            var door = Prop<Component>(opening, "Door");
                            bool open = (bool)door.GetType().GetProperty("Passable", Hidden).GetValue(door);
                            // Give the swinging leaf room, then walk through the opening.
                            // The obstacle probe extends beyond the sill on a short final step.
                            threshold = opening.transform.TransformPoint(0f, 0f, open ? 0f : -1.65f);
                            Vector3 inside = opening.transform.InverseTransformPoint(hero);
                            crossing = open && inside.z > -1.4f && Mathf.Abs(inside.x) < .57f;
                        }
                        else { Send(default); return; }
                        desired = Ground(threshold - hero);
                    }

                    float best = float.NegativeInfinity;
                    var steer = Vector3.zero;
                    for (int i = 0; i < 16; i++)
                    {
                        int angle = i == 0 ? 0 : (i % 2 == 1 ? 1 : -1) * ((i + 1) / 2);
                        var direction = Quaternion.Euler(0, angle * 22.5f, 0) * desired.normalized;
                        var end = hero + direction * .65f;
                        if (!crossing && Physics.SphereCast(origin, .26f, direction, out _, .56f, solid, QueryTriggerInteraction.Ignore))
                            continue;
                        if (fighting && (Mathf.Abs(end.x - bounds.center.x) > bounds.extents.x - .58f ||
                            Mathf.Abs(end.z - bounds.center.z) > bounds.extents.z - .58f)) continue;
                        float threat = live.Length > 0 ? live.Min(e => Ground(e.transform.position - end).magnitude) : 0f;
                        float score = Vector3.Dot(direction, desired.normalized) +
                            (fighting ? Mathf.Min(3.2f, threat) * .28f : 0f);
                        if (fighting)
                            foreach (var projectile in nearbyShots)
                            {
                                if (projectile == null || !projectile.gameObject.activeInHierarchy) continue;
                                Vector3 from = Ground(projectile.transform.position - hero);
                                if (from.sqrMagnitude > 9f) continue;
                                Vector3 flight = Ground(projectile.transform.forward).normalized * 6f;
                                Vector3 relativeVelocity = flight - direction * 3.2f;
                                float t = Mathf.Clamp(-Vector3.Dot(from, relativeVelocity) /
                                    Mathf.Max(.01f, relativeVelocity.sqrMagnitude), 0f, .34f);
                                float miss = (from + relativeVelocity * t).magnitude;
                                if (miss < .72f) score -= (.72f - miss) * 5f;
                            }
                        if (score <= best) continue;
                        best = score;
                        steer = direction;
                    }
                    Send(new GamepadState { leftStick = Axes(steer * Mathf.Clamp(desired.magnitude * 2f, .35f, .95f)),
                        rightStick = Axes(aim), rightTrigger = aim.sqrMagnitude > .1f ? .96f : 0f });
                }

                string label = (invasionOnly ? "Invasion-" : "") + $"{(spec.hard ? "Hard" : "Normal")}-{spec.seed}";
                try
                {
                    if (capture)
                        yield return CaptureMinorFight(System.IO.Path.Combine(mode, $"{label}.mp4"), camera, 125, Drive,
                            () => won || Prop<bool>(run, "Dead"));
                    else
                    {
                        float deadline = Time.realtimeSinceStartup + 125f;
                        int frame = 0;
                        while (!won && !Prop<bool>(run, "Dead") && Time.realtimeSinceStartup < deadline)
                        {
                            Drive(frame++);
                            yield return null;
                        }
                    }
                }
                finally
                {
                    fired.RemoveEventHandler(player, count);
                    Send(default);
                }
                crowdedMs.Sort();
                string timing = crowdedMs.Count == 0 ? "no uncaptured crowded timing" :
                    $"crowded frame interval p95={crowdedMs[(crowdedMs.Count-1)*95/100]:F2}ms ({crowdedMs.Count} samples)";
                string outcome = won ? (invasionOnly ? "invasion cleared" : "floor exit accepted") : Prop<bool>(run, "Dead") ? "died" :
                    bossDefeated ? "boss defeated, exit not accepted" : "timeout";
                string report = $"{label}: {outcome}; " +
                    $"{visited.Count} distinct rooms, {cleared.Count} cleared, peak {peak}, {shots} screams, HP min {minHp:F1}/{initial:F1}; " +
                    $"{string.Join(",", species.OrderBy(x => x))}; mixed rooms {string.Join(",", mixedRooms.OrderBy(x => x))}; {timing}";
                if (invasionOnly) report += $"; invasion wave peaks {wavePeak[0]}/{wavePeak[1]}";
                TestContext.WriteLine(report);
                if (capture) System.IO.File.WriteAllText(System.IO.Path.Combine(mode, $"{label}.txt"), report);
                if (!won || cleared.Count < 3 || shots == 0 ||
                    invasionOnly && (wavePeak[0] != 6 || wavePeak[1] != 6))
                    results.Add(report);
            }
            Assert.That(results, Is.Empty, string.Join("\n", results));
        }

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [Test]
        public void SecondFloorMinorArtAndFoleyAreImportedSeparately()
        {
            // Imported models can discard their CPU copy. UV0 is a per-vertex stream.
            static bool HasUVs(Mesh mesh) => mesh != null && mesh.vertexCount > 0 &&
                mesh.HasVertexAttribute(VertexAttribute.TexCoord0) &&
                mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord0) >= 2;

            string[] names = { "ButtonEye", "JackSpring", "TinSkate", "Viewfinder", "SeamDoll", "PullCord" };
            string[] signatureParts = { "EyeThread", "BrokenLid", "WheelFrontR", "Optics", "BodyLeft", "RadioGrille" };
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                const string root = "ChildhoodIIMinors/";
                var actor = Resources.Load<GameObject>(root + "Actors/" + name);
                var art = Resources.Load<GameObject>(root + "Art/" + name);
                Assert.That(actor, Is.Not.Null, name);
                Assert.That(art, Is.Not.Null, name);
                var meshes = art.GetComponentsInChildren<MeshFilter>(true);
                if (name == "SeamDoll")
                {
                    var cloth = art.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    Assert.That(cloth.Select(x => x.name), Is.EquivalentTo(new[] { "BodyLeft", "BodyRight" }));
                    foreach (var half in cloth)
                    {
                        Assert.That(HasUVs(half.sharedMesh), Is.True, half.name);
                        var channels = Enumerable.Range(0, half.sharedMesh.blendShapeCount)
                            .Select(channel => half.sharedMesh.GetBlendShapeName(channel).Split('.').Last());
                        Assert.That(channels, Does.Contain("Step").And.Contain("Curl"));
                        Assert.That(half.sharedMaterials.Length, Is.EqualTo(2), half.name);
                    }
                }
                else if (name != "Viewfinder")
                    Assert.That(meshes.Any(x => x.name == signatureParts[i]), Is.True, name + " is not using the latest mesh.");
                if (name == "JackSpring")
                {
                    Assert.That(meshes.Select(x => x.name), Is.EquivalentTo(new[] { "Body", "BrokenLid", "Spring", "Head" }));
                    var jack = art.GetComponentsInChildren<Renderer>(true).First().sharedMaterial;
                    Assert.That(jack.GetTexture("_BumpMap"), Is.Not.Null);
                    Assert.That(jack.GetTexture("_MetallicGlossMap"), Is.Not.Null);
                }
                if (name == "TinSkate")
                    Assert.That(meshes.Select(x => x.name),
                        Is.EquivalentTo(new[] { "Body", "WheelRearL", "WheelRearR", "WheelFrontR" }));
                if (name == "Viewfinder")
                {
                    var optic = art.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
                    Assert.That(optic.sharedMesh.name, Is.EqualTo("Optics"));
                    Assert.That(HasUVs(optic.sharedMesh), Is.True, optic.name);
                    var channels = Enumerable.Range(0, optic.sharedMesh.blendShapeCount)
                        .Select(channel => optic.sharedMesh.GetBlendShapeName(channel).Split('.').Last());
                    Assert.That(channels, Does.Contain("Focus").And.Contain("Recoil"));
                }
                if (name is not ("SeamDoll" or "Viewfinder"))
                    Assert.That(meshes.Count(x => HasUVs(x.sharedMesh)),
                        Is.GreaterThanOrEqualTo(name is "JackSpring" or "TinSkate" ? 4 : 5), name);
                Assert.That(art.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                    .All(m => m != null && m.shader.name == "Universal Render Pipeline/Lit" &&
                        m.GetTexture("_BaseMap") != null), Is.True, name);
                foreach (string cue in new[] { "spawn", "tell", "attack", "hurt", "death" })
                    Assert.That(Resources.Load<AudioClip>(root + $"Foley/{name}-{cue}"), Is.Not.Null, name + " " + cue);
            }
            Assert.That(Resources.Load<GameObject>("ChildhoodIIMinors/Actors/SeamScrap"), Is.Not.Null);
        }

        // Opt-in footage from ordinary campaign rooms, with a staged first-floor exit and
        // normal controller combat. No damage grants, freeze, debug enemies or HP restoration mid-fight.
        [UnityTest, Timeout(1200000)]
        public IEnumerator LiveChildhoodIIMinorsGameplay()
        {
            string capture = System.Environment.GetEnvironmentVariable("FP_TEST_CHILDHOOD_II_MINORS");
            if (string.IsNullOrEmpty(capture)) Assert.Ignore("Opt in with FP_TEST_CHILDHOOD_II_MINORS.");
            Assert.That(Application.productName, Does.EndWith(" QA"));
            Assert.That(System.Environment.GetEnvironmentVariable("FP_TEST_RUN_CHECKPOINT_ROOT"), Is.Not.Null.And.Not.Empty);
            if (capture != "measure") System.IO.Directory.CreateDirectory(capture);
            const string scene = "Assets/_Game/Scenes/Childhood.unity";
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic;
            string[] kinds = { "ButtonEye", "JackSpring", "TinSkate", "Viewfinder", "SeamDoll", "PullCord" };
            var remaining = new HashSet<string>(kinds);
            var pending = Type.GetType("FamilyPortrait.Saving.PendingRunCheckpoint, FamilyPortrait.RunSaving", true);
            Component room = null;
            string Kind(Component e) => Prop<object>(e, "EnemyType").ToString();
            Component[] Live() => room.GetComponentsInChildren<MonoBehaviour>()
                .Where(e => e.GetType().Name == "Stage02Enemy" && !Prop<bool>(e, "IsDefeated")).ToArray();
            Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
            SessionState.EraseBool(RoomFormatPlan.PreviewLegacyKey);
            SessionState.EraseBool("FamilyPortrait.TestSingleFloor");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
            pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Bind();
            var marker = CallPrivate(session, "CaptureCheckpoint", 0f, false);
            Assert.That(marker, Is.Not.Null);
            void Stamp(string key, object data) => marker.GetType().GetField(key, f).SetValue(marker, data);
            Stamp("history", CallPrivate(run, "CaptureRunJournal"));
            Stamp("advanceToSecondFloor", true);
            Stamp("initialModifierFlags", 0);
            Stamp("activeModifierFlags", 0);
            var boss = marker.GetType().GetField("boss", f).GetValue(marker);
            var state = boss.GetType().GetField("status", f);
            state.SetValue(boss, Enum.Parse(state.FieldType, "Defeated"));

            int clearedCount = 0;
            foreach (int root in Enumerable.Range(0, 16))
            {
                if (remaining.Count == 0) break;
                Stamp("seed", root);
                pending.GetMethod("Set", f).Invoke(null, new[] { marker });
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                Bind();
                Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.True);
                yield return WaitFor(() => Prop<bool>(player, "CanControl"));
                Assert.That(session.GetType().GetField("encounterVersion", f).GetValue(session), Is.EqualTo(8));
                var plans = (Array)session.GetType().GetField("encounterPlans", f).GetValue(session);
                var targets = layout.Rooms.Where(r => r.Kind == RoomKind.Combat)
                    .Select(r => (room: r, plan: plans.GetValue(r.Id)))
                    .Where(x => x.plan != null && x.plan.GetType().GetField("Style", f).GetValue(x.plan).ToString() == "Group")
                    .Select(x => (room: x.room, roster: ((Array)x.plan.GetType().GetField("Roster", f).GetValue(x.plan))
                        .Cast<object>().Select(e => e.ToString()).ToArray()))
                    .Where(x => x.roster.Any(remaining.Contains) && x.roster.Any(k => !kinds.Contains(k)))
                    .OrderByDescending(x => x.roster.Count(remaining.Contains)).ToArray();
                if (targets.Length == 0) continue;
                var target = targets[0].room;
                int side = Enumerable.Range(0, 4).First(s => (target.Exits & FloorGrid.Direction(s)) != 0);
                CallPrivate(session, "Enter", target, FloorGrid.Opposite(FloorGrid.Direction(side)));
                room = Prop<Component>(run, "CurrentRoom");
                Assert.That(Current.Id, Is.EqualTo(target.Id));
                var roster = Live().Select(Kind).ToArray();
                if (!roster.Any(remaining.Contains)) continue; // spatial fallback uses the actual legal roster
                yield return WaitFor(() => Prop<bool>(player, "CanControl"));
                var camera = Camera.main;
                int solid = 1 << LayerMask.NameToLayer("EnvironmentSolid");
                var bounds = Prop<Bounds>(room, "CameraBounds");
                var acts = new HashSet<string>();
                bool Finished() => Progress(target) == "Cleared" || Prop<bool>(run, "Dead");
                void Drive(int frame)
                {
                    if (Finished()) { Send(default); return; }
                    var live = Live();
                    foreach (var actor in live)
                        if (Prop<object>(actor, "CurrentState").ToString() == "Attack") acts.Add(Kind(actor));
                    if (live.Length == 0) { Send(default); return; }
                    Vector3 here = player.transform.position, eye = here + Vector3.up * .39f;
                    float Range(Component e) => Flat(e.transform.position - here).sqrMagnitude;
                    var focus = live.OrderBy(Range).First();
                    var heading = Flat(focus.transform.position - here).normalized;
                    float dist = Mathf.Sqrt(Range(focus));
                    var ideal = Vector3.Cross(Vector3.up, heading) * .74f +
                        heading * (dist > 4f ? .8f : dist < 2.45f ? -.85f : 0f);
                    var right = Flat(camera.transform.right).normalized;
                    var forward = Vector3.Cross(right, Vector3.up);
                    Vector2 Axes(Vector3 v) => new(Vector3.Dot(v, right), Vector3.Dot(v, forward));
                    var shoot = live.Where(e => Range(e) < 44f && !Physics.Linecast(eye,
                        e.transform.position + Vector3.up * .39f, solid, QueryTriggerInteraction.Ignore))
                        .OrderBy(e => Range(e) + (frame < 88 && remaining.Contains(Kind(e)) && !acts.Contains(Kind(e)) ? 55f : 0f))
                        .FirstOrDefault();
                    var aim = shoot == null ? Vector3.zero : Flat(shoot.transform.position - here).normalized;
                    Vector3 walk = Vector3.zero;
                    float best = float.NegativeInfinity;
                    for (int d = 0; d < 12; ++d)
                    {
                        Vector3 ray = Quaternion.Euler(0, d * 30f, 0) * ideal.normalized, end = here + ray * .65f;
                        if (Mathf.Abs(end.x - bounds.center.x) > bounds.extents.x - .55f ||
                            Mathf.Abs(end.z - bounds.center.z) > bounds.extents.z - .55f ||
                            Physics.SphereCast(eye, .28f, ray, out _, .58f, solid, QueryTriggerInteraction.Ignore)) continue;
                        float rank = Vector3.Dot(ray, ideal.normalized) +
                            .27f * Mathf.Min(3f, live.Min(e => Flat(e.transform.position - end).magnitude));
                        if (rank > best) { best = rank; walk = ray; }
                    }
                    Send(new GamepadState { leftStick = Axes(walk * .88f), rightStick = Axes(aim),
                        rightTrigger = aim.sqrMagnitude > .1f && frame > 28 ? .96f : 0f });
                }

                string label = $"II-root{root}-seed{layout.Seed}-{target.Template.Identifier}";
                if (capture != "measure")
                    yield return CaptureMinorFight(System.IO.Path.Combine(capture, label + ".mp4"), camera, 33, Drive, Finished);
                else
                {
                    float deadline = Time.realtimeSinceStartup + 33f;
                    for (int frame = 0; !Finished() && Time.realtimeSinceStartup < deadline; frame++)
                    { Drive(frame); yield return null; }
                }
                Send(default);
                bool clear = Progress(target) == "Cleared" && !Prop<bool>(run, "Dead");
                string result = $"{label}: {string.Join(", ", roster)}; attacks: {string.Join(", ", acts.OrderBy(x => x))}; cleared={clear}";
                TestContext.WriteLine(result);
                if (capture != "measure") System.IO.File.WriteAllText(System.IO.Path.Combine(capture, label + ".txt"), result);
                if (!clear) continue;
                clearedCount++;
                remaining.ExceptWith(roster);
            }
            Assert.That(clearedCount, Is.GreaterThan(1));
            Assert.That(remaining, Is.Empty, "No cleared playable room for " + string.Join(", ", remaining));
        }
#endif

        private static IEnumerator CaptureMinorFight(string path,Camera camera,int duration,Action<int> input, Func<bool> stop = null)
        {
            const int width=960,height=540,rate=24;
            int oldRate=Time.captureFramerate;
            float oldAspect=camera.aspect;
            var target=RenderTexture.GetTemporary(width,height,24);
            var pixels=new Texture2D(width,height,TextureFormat.RGBA32,false);
            var request=new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=target};
            var recorder=new GameObject("Enemy gameplay capture").AddComponent<AlbumFrameRecorder>();
            var overlays=Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)
                .Where(c=>c.isRootCanvas && c.renderMode==RenderMode.ScreenSpaceOverlay)
                .Select(c=>(canvas:c,mode:c.renderMode,cam:c.worldCamera,dist:c.planeDistance)).ToArray();
            bool recording=false;
            try
            {
                camera.aspect=width/(float)height;
                foreach(var c in overlays)
                {
                    c.canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    c.canvas.worldCamera=camera;
                    c.canvas.planeDistance=Mathf.Max(.12f,camera.nearClipPlane+.02f);
                }
                Time.captureFramerate=rate;
                var format=new UnityEditor.Media.VideoTrackAttributes
                {
                    width=width,height=height,frameRate=new UnityEditor.Media.MediaRational(rate),
                    bitRateMode=UnityEditor.VideoBitrateMode.High
                };
                int channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
                var audio=new UnityEditor.Media.AudioTrackAttributes
                {
                    sampleRate=new UnityEditor.Media.MediaRational(AudioSettings.outputSampleRate),channelCount=(ushort)channels
                };
                using var encoder=new UnityEditor.Media.MediaEncoder(path,format,audio);
                Assert.That(UnityEngine.AudioRenderer.Start(),Is.True);
                recording=true;
                for(int frame=0;frame<duration*rate && stop?.Invoke() != true;frame++)
                {
                    input(frame);
                    bool captured=false;
                    recorder.Capture=()=>
                    {
                        var oldTarget=camera.targetTexture;
                        var old=RenderTexture.active;
                        try
                        {
                            camera.targetTexture=target;
                            Canvas.ForceUpdateCanvases();
                            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,request);
                            RenderTexture.active=target;
                            pixels.ReadPixels(new Rect(0,0,width,height),0,0);
                            pixels.Apply(false,false);
                            captured=encoder.AddFrame(pixels);
                        }
                        finally
                        {
                            RenderTexture.active=old;
                            camera.targetTexture=oldTarget;
                        }
                    };
                    yield return null;
                    Assert.That(captured,Is.True,"Expected a frame from the real room camera.");
                    int samples=UnityEngine.AudioRenderer.GetSampleCountForCaptureFrame();
                    if(samples>0)
                    {
                        using var data=new Unity.Collections.NativeArray<float>(samples*channels,Unity.Collections.Allocator.Temp);
                        Assert.That(UnityEngine.AudioRenderer.Render(data)&&encoder.AddSamples(data),Is.True);
                    }
                }
            }
            finally
            {
                if(recording)UnityEngine.AudioRenderer.Stop();
                foreach(var c in overlays)
                    if(c.canvas!=null)
                    {
                        c.canvas.renderMode=c.mode;
                        c.canvas.worldCamera=c.cam;
                        c.canvas.planeDistance=c.dist;
                    }
                camera.aspect=oldAspect;
                Time.captureFramerate=oldRate;
                Object.DestroyImmediate(recorder.gameObject);
                Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void CaptureMinorRoom(string directory,string name)
        {
            System.IO.Directory.CreateDirectory(directory);
            var view=Camera.main;
            Assert.That(view,Is.Not.Null);
            var target=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(960,540,TextureFormat.RGB24,false);
            var old=RenderTexture.active;
            try
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,
                    new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=target});
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,960,540),0,0);
                pixels.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory,name+".jpg"),pixels.EncodeToJPG(90));
            }
            finally
            {
                RenderTexture.active=old;
                Object.DestroyImmediate(pixels);
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        [UnityTest]
        public IEnumerator BedroomApproachPreparesAnInactiveRoomAndReusesItOnEntry()
        {
            yield return OpenPreview(-401860127, false);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            var prepared = session.GetType().GetField("preparedRoom", flags);
            var exit = (Transform)session.GetType().GetField("bedroomExit", flags).GetValue(session);
            var bedroom = Current;
            Assert.That(layout.TryGetNeighbor(bedroom, RoomExits.West, out var next), Is.True);
            Vector3 point = exit.position + 2.7f * Vector3.right;
            point.y = .03f;
            Place(point);
            yield return WaitFor(() => prepared.GetValue(session) == next);
            yield return null;
            Assert.That(Current, Is.SameAs(bedroom));
            Assert.That(Progress(next), Is.EqualTo("Unvisited"));
            Transform root = session.transform.Find($"{next.Id:00} · {next.Template.Title}");
            Assert.That(root, Is.Not.Null);
            Assert.That(root.gameObject.activeInHierarchy, Is.False);
            Assert.That(root.GetComponentsInChildren<MonoBehaviour>(true)
                .Any(x => x && x.GetType().Name == "Stage02Enemy"), Is.False);
            MoveToThreshold(RoomExits.West);
            yield return WaitFor(() => Current == next);
            Assert.That(prepared.GetValue(session), Is.Null);
            Assert.That(Prop<Component>(run, "CurrentRoom").transform, Is.SameAs(root));
            Assert.That(root.gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator QuietPerspectiveFocusNeverBlursCombatOrTransition()
        {
            var effects = Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true).GetProperty("EffectsIntensity");
            float old = (float)effects.GetValue(null);
            int quality = QualitySettings.GetQualityLevel();
            try
            {
                int pc = Array.IndexOf(QualitySettings.names, "PC");
                Assert.That(pc, Is.GreaterThanOrEqualTo(0), "PC profile must exist in the desktop test");
                QualitySettings.SetQualityLevel(pc);
                effects.SetValue(null, 1f);
                yield return OpenPreview(41, false);
                var frame = Find("FamilyPortrait.Environment.RoomCameraFrame");
                const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var vf = frame.GetType().GetField("depthVolume", hidden);
                yield return WaitFor(() => vf.GetValue(frame) is Behaviour b && b.enabled);
                var volume = (Behaviour)vf.GetValue(frame);
                var profile = (Object)volume.GetType().GetField("sharedProfile").GetValue(volume);
                Assert.That(EditorUtility.IsPersistent(profile), Is.False);
                var depth = (Object)frame.GetType().GetField("depthEffect", hidden).GetValue(frame);
                string Mode() { var p = depth.GetType().GetField("mode").GetValue(depth); return p.GetType().GetProperty("value").GetValue(p).ToString(); }
                Assert.That(Mode(), Is.EqualTo("Bokeh"));
                // Reduced effects never consume the extra pass.
                effects.SetValue(null, .25f); yield return null; yield return null;
                Assert.That(volume.enabled, Is.False);
                effects.SetValue(null, 1f); yield return WaitFor(() => volume.enabled);
                int mobile = Array.IndexOf(QualitySettings.names, "Mobile");
                if (mobile >= 0)
                {
                    QualitySettings.SetQualityLevel(mobile); yield return null; yield return null;
                    Assert.That(volume.enabled, Is.False, "Mobile quality keeps its previous post-processing budget");
                    QualitySettings.SetQualityLevel(pc); yield return WaitFor(() => volume.enabled);
                }
                var start = Current; MoveToThreshold(RoomExits.West);
                yield return WaitFor(() => Current != start); yield return null;
                Assert.That((float)frame.GetType().GetProperty("DoorProgress",hidden).GetValue(frame), Is.LessThan(1f));
                Assert.That(volume.enabled, Is.False, "Door travel stays sharp");
                if (Progress(Current) != "Active") Assert.That(Call(session, "PreviewEnterCombat"), Is.True);
                yield return null; yield return null;
                Assert.That(volume.enabled, Is.False, "Combat stays sharp");
                yield return ClearCombat(); yield return WaitFor(() => volume.enabled);
                var room = Prop<Component>(run, "CurrentRoom");
                var bounds = Prop<Bounds>(room,"CameraBounds");
                Call(frame,"FrameRoom",bounds,.2f,false,true,(float?)34f); yield return null; yield return null;
                Assert.That(volume.enabled, Is.False, "Cinematic frames keep their authored focus");
                ((Behaviour)frame).enabled=false;
                Assert.That(volume.enabled, Is.False);
                yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null; yield return null;
                Assert.That(volume == null && profile == null && depth == null, Is.True, "Camera-owned runtime volume/profile must be destroyed");
            }
            finally { effects.SetValue(null,old); QualitySettings.SetQualityLevel(quality); }
        }

        [UnityTest]
        public IEnumerator CameraHoldsForShortReversalsAndTracksLongStrides()
        {
            yield return OpenPreview(41, false);
            Assert.That(Call(session, "PreviewEnterCombat"), Is.True);
            yield return ClearCombat();
            var camera = Camera.main;
            var frame = Find("FamilyPortrait.Environment.RoomCameraFrame");
            var bounds = Prop<Bounds>(Prop<Component>(run, "CurrentRoom"), "CameraBounds");
            Vector3 center = bounds.center;
            center.y = .03f;
            int oldRate = Time.captureFramerate;
            try
            {
                Time.captureFramerate = 30;
                camera.aspect = 16f / 9f;
                Place(center);
                Call(frame, "Fit");
                yield return new WaitForSeconds(2f);
                Vector3 start = camera.transform.position;
                float size = Prop<float>(frame, "ViewHalfHeight");
                for (int i = 0; i < 60; i++)
                {
                    float side = i % 12 < 6 ? 1f : -1f;
                    Send(new GamepadState { rightStick = Vector2.right * side });
                    Place(center + new Vector3(.18f, 0f, .12f) * side);
                    yield return null;
                    Assert.That(Vector3.Distance(camera.transform.position, start), Is.LessThan(.02f));
                    Assert.That(Prop<float>(frame, "ViewHalfHeight"), Is.EqualTo(size).Within(.01f));
                }
                Send(default);
                for (int i = 1; i <= 30; i++)
                {
                    Place(center + Vector3.forward * (i * .085f));
                    yield return null;
                    Assert.That(Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(52f, 0f, 0f)),
                        Is.LessThan(.08f));
                    Assert.That(Prop<float>(frame, "ViewHalfHeight"), Is.EqualTo(size).Within(.01f));
                }
                Assert.That(Vector3.Dot(camera.transform.position - start, camera.transform.up), Is.GreaterThan(.3f));
            }
            finally
            {
                camera.ResetAspect();
                Time.captureFramerate = oldRate;
                Send(default);
            }
        }

        [UnityTest]
        public IEnumerator CameraWidensForDistantEnemiesAndReturnsAfterClear()
        {
            yield return OpenPreview(-401860127, false);
            var view = Camera.main;
            var frame = Find("FamilyPortrait.Environment.RoomCameraFrame");
            var effects = Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true)
                .GetProperty("EffectsIntensity");
            float original = (float)effects.GetValue(null);
            try
            {
                effects.SetValue(null, 1f);
                var start = Current;
                MoveToThreshold(RoomExits.West);
                yield return WaitFor(() => Current != start);
                var room = Prop<Component>(run, "CurrentRoom");
                var bounds = Prop<Bounds>(room, "CameraBounds");
                var enemy = room.GetComponentsInChildren<MonoBehaviour>()
                    .First(x => x && x.GetType().Name == "Stage02Enemy");
                var baseSize = (float)frame.GetType().GetField("destinationZoom",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(frame);
                Vector3 center = bounds.center;
                center.y = .03f;
                Place(center - Vector3.forward * (bounds.extents.z - 1.2f));
                enemy.transform.position = center + Vector3.forward * (bounds.extents.z - 1.2f);
                yield return new WaitForSeconds(.4f);
                Assert.That(Prop<float>(frame,"ViewHalfHeight"), Is.InRange(baseSize * 1.04f, baseSize * 1.23f));
                Vector3 head = view.WorldToViewportPoint(player.transform.position + 1.3f * Vector3.up);
                Assert.That(head.y, Is.InRange(.035f, .965f));
                yield return ClearCombat();
                yield return new WaitForSeconds(1.2f);
                Assert.That(Prop<float>(frame,"ViewHalfHeight"), Is.EqualTo(baseSize).Within(.035f));
            }
            finally
            {
                effects.SetValue(null, original);
            }
        }

        [UnityTest]
        public IEnumerator DoorPanKeepsItsPivotAcrossPauseAndSettlesBeforeCombat()
        {
            yield return OpenPreview(41, false);
            var camera = Camera.main;
            var frame = Find("FamilyPortrait.Environment.RoomCameraFrame");
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            var progress = frame.GetType().GetProperty("DoorProgress", flags);
            var ready = frame.GetType().GetProperty("CombatViewReady", flags);
            float Travel() => (float)progress.GetValue(frame);
            int oldRate = Time.captureFramerate;
            try
            {
                Time.captureFramerate = 30;
                yield return new WaitForSeconds(1.5f);
                var start = Current;
                var leaf = GameObject.Find("Walnut door slab").transform.parent;
                Assert.That(leaf.GetComponentsInChildren<Renderer>(true).All(r => r.forceRenderingOff), Is.True,
                    "The film door must not obscure Adam at the shared threshold.");
                Assert.That(leaf.GetComponentsInChildren<Collider>(true).Any(c => c.enabled), Is.False);
                MoveToThreshold(RoomExits.West);
                yield return WaitFor(() => Current != start);
                Assert.That(Travel(), Is.LessThan(.25f));
                yield return new WaitForSeconds(.065f);
                Assert.That(Travel(), Is.InRange(.12f, .55f));
                Assert.That(ready.GetValue(frame), Is.False);
                Call(run, "SetPaused", true);
                var exit = (Transform)session.GetType().GetField("bedroomExit", flags).GetValue(session);
                var entry = Prop<Component>(run, "CurrentRoom").GetComponentsInChildren<MonoBehaviour>()
                    .Single(m => m.GetType().Name == "RoomOpening" && m.name == "East").transform;
                Vector3 original = exit.position, controller = player.transform.position;
                float separation = float.PositiveInfinity;
                void Inspect(UnityEngine.Rendering.ScriptableRenderContext context, Camera rendering)
                {
                    if (rendering == camera)
                        separation = Vector3.ProjectOnPlane(exit.position - entry.position, Vector3.up).magnitude;
                }
                var surface = new RenderTexture(320, 180, 24);
                var previous = camera.targetTexture;
                UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += Inspect;
                try
                {
                    camera.targetTexture = surface;
                    camera.Render();
                }
                finally
                {
                    UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= Inspect;
                    camera.targetTexture = previous;
                    Object.Destroy(surface);
                }
                Assert.That(separation, Is.LessThan(.02f), "Live openings must meet in the rendered view.");
                Assert.That(exit.position, Is.EqualTo(original));
                Assert.That(player.transform.position, Is.EqualTo(controller));
                var position = camera.transform.position;
                var rotation = camera.transform.rotation;
                float zoom = Prop<float>(frame, "ViewHalfHeight"), pausedAt = Travel();
                yield return null;
                yield return null;
                Assert.That(Travel(), Is.EqualTo(pausedAt));
                Assert.That(camera.transform.position, Is.EqualTo(position));
                Assert.That(camera.transform.rotation, Is.EqualTo(rotation));
                Assert.That(Prop<float>(frame, "ViewHalfHeight"), Is.EqualTo(zoom));
                Call(run, "SetPaused", false);

                for (int i = 0; i < 21; i++)
                {
                    float before = Travel();
                    yield return null;
                    Assert.That(Travel() - before, Is.InRange(0f, .13f));
                    if (Travel() < 1f) Assert.That(ready.GetValue(frame), Is.False);
                }
                Assert.That(Travel(), Is.EqualTo(1f));
                Assert.That(ready.GetValue(frame), Is.True);
                var head = camera.WorldToViewportPoint(player.transform.position + 1.3f * Vector3.up);
                Assert.That(head.x, Is.InRange(.035f, .965f));
                Assert.That(head.y, Is.InRange(.035f, .965f));
            }
            finally
            {
                Time.captureFramerate = oldRate;
                if (Prop<bool>(run, "Paused")) Call(run, "SetPaused", false);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TacticalChildhoodIIStartsFairAndRealScreamsHurtTheActualFoe()
        {
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
            yield return OpenPreview(41,false,8);
            Assert.That(Prop<bool>(run,"IsSecondFloor"),Is.True);
            var hp = Prop<Component>(player,"Health");
            Assert.That(Prop<float>(hp,"Max"),Is.EqualTo(3f));
            Assert.That((bool)Call(session,"PreviewEnterCombat"),Is.True);
            var room=Prop<Component>(run,"CurrentRoom");
            var actors=room.GetComponentsInChildren<MonoBehaviour>().Where(e=>e.GetType().Name=="Stage02Enemy").ToArray();
            Assert.That(actors.Length,Is.InRange(1,5));
            float before=Prop<float>(hp,"Current");
            var enemies=actors.Select(e=>Prop<Component>(e,"EnemyHealth")).ToArray();
            var initial=enemies.Select(e=>Prop<float>(e,"Current")).ToArray();
            float limit=Time.time+.75f;
            while(Time.time<limit)
            {
                Assert.That(Prop<float>(hp,"Current"),Is.EqualTo(before));
                yield return null;
            }
            int shots=0;
            Action<bool> count=_=>shots++;
            var fired=player.GetType().GetEvent("Fired");
            fired.AddEventHandler(player,count);
            float until=Time.realtimeSinceStartup+22f;
            while(Time.realtimeSinceStartup<until && !Prop<bool>(run,"Dead") && Progress(Current)=="Active")
            {
                var target=actors.Where(e=>e!=null && !Prop<bool>(e,"IsDefeated"))
                    .OrderBy(e=>(e.transform.position-player.transform.position).sqrMagnitude).FirstOrDefault();
                if(target==null) break;
                Vector3 delta=Vector3.ProjectOnPlane(target.transform.position-player.transform.position,Vector3.up);
                Vector3 dir=delta.normalized;
                Vector3 right=Vector3.ProjectOnPlane(Camera.main.transform.right,Vector3.up).normalized;
                Vector3 forward=Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized;
                Vector2 aim=new Vector2(Vector3.Dot(dir,right),Vector3.Dot(dir,forward));
                Vector2 step=delta.magnitude>5.3f?aim*.8f:delta.magnitude<2.8f?-aim*.9f:new Vector2(-aim.y,aim.x)*.5f;
                Send(new GamepadState{leftStick=step,rightStick=aim,rightTrigger=.96f});
                if(enemies.Where((e,i)=>e!=null && Prop<float>(e,"Current")<initial[i]-.05f).Any() && shots>=3) break;
                yield return null;
            }
            Send(default);
            fired.RemoveEventHandler(player,count);
            Assert.That(shots,Is.GreaterThanOrEqualTo(3));
            Assert.That(enemies.Where((e,i)=>e!=null && Prop<float>(e,"Current")<initial[i]-.05f).Any(),Is.True,"Actual projectile must reduce hostile health.");
            TestContext.WriteLine($"Second floor actual input: {shots} screams; Adam HP {before:F1} -> {Prop<float>(hp,"Current"):F1}; " +
                string.Join(",",actors.Select(e=>Prop<object>(e,"EnemyType"))));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TacticalMedicineCanWaitOnTheFloorAndIsSavedOnlyOnce()
        {
            yield return OpenPreview(41,false,8);
            FloorRoom medicine = layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat &&
                FloorRoutePlan.RollForRoom(layout.Seed,r.ContentSeed,0x7DF512B3u)%100u < 11u);
            for (int seed = 42; medicine == null && seed < 54; seed++)
            {
                InputSystem.RemoveDevice(pad); pad = null;
                yield return OpenPreview(seed,false,8);
                medicine = layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Combat &&
                    FloorRoutePlan.RollForRoom(layout.Seed,r.ContentSeed,0x7DF512B3u)%100u < 11u);
            }
            Assert.That(medicine, Is.Not.Null);
            int side = Enumerable.Range(0,4).First(s=>(medicine.Exits & FloorGrid.Direction(s)) != 0);
            CallPrivate(session,"Enter",medicine,FloorGrid.Opposite(FloorGrid.Direction(side)));
            yield return ClearCombat();
            yield return WaitFor(() => Prop<bool>(player,"CanControl"));
            var room = Prop<Component>(run,"CurrentRoom");
            var token = room.GetComponentsInChildren<Transform>(true).Single(t=>t.name.StartsWith("Clear resource /"));
            Assert.That(token.GetComponentsInChildren<MeshRenderer>().Length, Is.InRange(1,2));
            Assert.That(token.GetComponentsInChildren<Collider>().Length, Is.Zero);
            float amount=token.name.EndsWith("HalfHeart") ? .5f : 1f;
            var hp=Prop<Component>(player,"Health");
            Call(hp,"Heal",10f);
            Place(token.position);
            yield return new WaitForSeconds(.85f);
            Assert.That(token.gameObject.activeSelf, Is.True, "Full health should not waste the resource.");
            Call(hp,"ApplyDamage",1f,Vector3.zero,null);
            yield return WaitFor(()=>!token.gameObject.activeSelf);
            Assert.That(Prop<float>(hp,"Current"), Is.EqualTo(2f+amount).Within(.001f));
            var saved = CallPrivate(session,"CaptureCheckpoint",0f,false);
            var states = (Array)saved.GetType().GetField("rooms").GetValue(saved);
            var state=states.GetValue(medicine.Id);
            var actions=(Array)state.GetType().GetField("actions").GetValue(state);
            Assert.That(actions.Cast<object>().Count(a => (string)a.GetType().GetField("actionId").GetValue(a)=="clear-resource"), Is.EqualTo(1));
            float after=Prop<float>(hp,"Current");
            yield return new WaitForSeconds(.4f);
            Assert.That(Prop<float>(hp,"Current"), Is.EqualTo(after));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TacticalAdamWinsTheTutorialWithRealGamepadScreams()
        {
            yield return OpenPreview(41, false, 8);
            var hp = Prop<Component>(player, "Health");
            Assert.That(Prop<float>(hp, "Max"), Is.EqualTo(3f));
            var stats = Prop<object>(player, "Stats");
            Assert.That((float)stats.GetType().GetField("Damage").GetValue(stats), Is.EqualTo(2.9f));
            Assert.That((float)stats.GetType().GetField("MoveSpeed").GetValue(stats), Is.EqualTo(3.4f));
            var initial = Current;
            yield return WalkTo(new Vector3(9.27f, 0f, -.28f));
            yield return WalkTo(new Vector3(8.15f, 0f, -.1f), () => Current != initial);
            Assert.That(Current.Template.Identifier, Is.EqualTo("hall-shoes"));
            var room = Prop<Component>(run, "CurrentRoom");
            var actors = room.GetComponentsInChildren<MonoBehaviour>().Where(e => e.GetType().Name == "Stage02Enemy").ToArray();
            Assert.That(actors.Length, Is.EqualTo(1));
            var foe = actors[0];
            float before = Prop<float>(hp, "Current");
            var fired = player.GetType().GetEvent("Fired");
            int shots = 0;
            Action<bool> count = _ => shots++;
            fired.AddEventHandler(player, count);
            float until = Time.realtimeSinceStartup + 24f;
            while (Progress(Current) == "Active" && Time.realtimeSinceStartup < until && !Prop<bool>(run, "Dead"))
            {
                if (foe != null && !Prop<bool>(foe,"IsDefeated"))
                {
                    Vector3 delta = Vector3.ProjectOnPlane(foe.transform.position - player.transform.position, Vector3.up);
                    Vector3 heading = delta.normalized;
                    Vector3 right = Vector3.ProjectOnPlane(Camera.main.transform.right,Vector3.up).normalized;
                    Vector3 forward = Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized;
                    Vector2 aim = new Vector2(Vector3.Dot(heading,right),Vector3.Dot(heading,forward));
                    Vector2 step = delta.magnitude < 2.7f ? -aim * .75f : Vector2.zero;
                    Send(new GamepadState { leftStick = step, rightStick = aim, rightTrigger = .96f });
                }
                yield return null;
            }
            Send(default);
            fired.RemoveEventHandler(player, count);
            Assert.That(Progress(Current), Is.EqualTo("Cleared"), $"Real shots: {shots}, Adam HP: {Prop<float>(hp,"Current")}");
            Assert.That(shots, Is.GreaterThanOrEqualTo(3));
            Assert.That(Prop<bool>(run,"Dead"), Is.False);
            TestContext.WriteLine($"Actual input-driven tutorial: {shots} screams; health {before:F1} -> {Prop<float>(hp,"Current"):F1}.");
        }

        [UnityTest]
        public IEnumerator RecordedSeedKeepsEnemiesOffTheDoorAndGivesAdamTheFirstStep()
        {
            yield return OpenPreview(41, false);
            var start = Current;
            yield return WalkTo(new Vector3(9.27f, 0f, -.28f));
            yield return WalkTo(new Vector3(8.15f, 0f, -.1f), () => Current != start);
            Assert.That(Current.Template.Identifier, Is.EqualTo("hall-shoes"), "same room as the door review");
            var room = Prop<Component>(run, "CurrentRoom");
            var enemies = room.GetComponentsInChildren<MonoBehaviour>()
                .Where(e => e.GetType().Name == "Stage02Enemy").ToArray();
            Assert.That(enemies.Length, Is.EqualTo(1), "Keep the original single tutorial opponent.");
            Vector3 entry = player.transform.position;
            float PlanarDistance(Component enemy)
            {
                Vector3 delta = enemy.transform.position - entry;
                delta.y = 0f;
                return delta.magnitude;
            }
            Assert.That(enemies.Min(PlanarDistance), Is.GreaterThanOrEqualTo(4.39f));
            var states = enemies[0].GetType().GetProperty("CurrentState");
            string Phase(Component enemy) => states.GetValue(enemy).ToString();
            var health = Prop<Component>(player, "Health");
            float before = Prop<float>(health, "Current");
            var original = enemies.Select(e => e.transform.position).ToArray();
            float limit = Time.time + 1.03f;
            while (Time.time < limit)
            {
                Assert.That(enemies.Any(e => Phase(e) is "Telegraph" or "Attack"), Is.False);
                Assert.That(enemies.Min(PlanarDistance), Is.GreaterThan(3.35f));
                Assert.That(Prop<float>(health, "Current"), Is.EqualTo(before));
                yield return null;
            }
            Assert.That(enemies.Where((e, i) => Vector3.Distance(e.transform.position, original[i]) > .12f).Any(),
                Is.True, "Keep actors moving instead of freezing the room.");
            CallPrivate(player, "SetControlEnabled", false);
            float lockedUntil = Time.time + 1.65f;
            while (Time.time < lockedUntil)
            {
                Assert.That(enemies.Any(e => Phase(e) is "Telegraph" or "Attack"), Is.False);
                Assert.That(Prop<float>(health, "Current"), Is.EqualTo(before));
                yield return null;
            }
            CallPrivate(player, "SetControlEnabled", true);
            yield return WaitFor(() => enemies.Any(e => Phase(e) is "Telegraph" or "Attack"));
        }

        [UnityTest]
        public IEnumerator GeneratedDoorEntryLandsClearAndCanWalkIntoCombat()
        {
            yield return OpenPreview(41, false);
            var start = Current;
            Assert.That(layout.TryGetNeighbor(start, RoomExits.West, out var first), Is.True);
            yield return WalkTo(new Vector3(9.27f, 0f, -.28f));
            yield return WalkTo(new Vector3(8.15f, 0f, -.1f), () => Current != start);
            Assert.That(Current, Is.SameAs(first));
            var room = Prop<Component>(run, "CurrentRoom");
            Component entrance = room.GetComponentsInChildren<MonoBehaviour>()
                .Single(c => c.GetType().Name == "RoomOpening" && c.name == "East");
            Component door = Prop<Component>(entrance, "Door");
            Assert.That(CallPrivate(door, "ClearsArrival", player.transform.position), Is.EqualTo(true),
                "Arrival must clear the actual resized door sweep, not just the wall plane.");
            Vector3 arrival = player.transform.position;
            yield return WalkTo(arrival + Vector3.left * .72f);
            Assert.That(player.transform.position.x, Is.LessThan(arrival.x - .50f));
            Assert.That(Current, Is.SameAs(first));

            // A frame-rate spike or knockback can already have carried the
            // capsule past a yielding leaf. Recover without restarting the battle.
            Place(entrance.transform.TransformPoint(new Vector3(0f, .02f, .23f)));
            CallPrivate(session, "Tick");
            Assert.That(Current, Is.SameAs(first));
            Assert.That(Progress(first), Is.EqualTo("Active"));
            Assert.That(CallPrivate(door, "ClearsArrival", player.transform.position), Is.EqualTo(true));
        }

        [UnityTest]
        public IEnumerator BedroomDoorBattleRevisitRewardAndRestart()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            int seed = Enumerable.Range(1, 96).First(i =>
            {
                var plan = FloorGenerator.Generate(config, i);
                return plan.Rooms.Any(r => r.Kind == RoomKind.Secret) &&
                    plan.Rooms.Single(r => r.Kind == RoomKind.Treasure).Depth >= 3;
            });
            yield return OpenPreview(seed);

            FloorRoom start = Current;
            Assert.That(layout.Seed, Is.EqualTo(seed));
            Assert.That(start.Kind, Is.EqualTo(RoomKind.Start));
            Assert.That(layout.Rooms.Count(Visible), Is.EqualTo(2), "Only the bedroom and its neighbor begin revealed.");
            Assert.That(layout.Rooms.Where(r => r.Kind == RoomKind.Secret).Any(Visible), Is.False);
            var map = (RectTransform)GameObject.Find("Floor map").transform;
            Assert.That(map.sizeDelta.x, Is.EqualTo(188f));
            yield return Tap(GamepadButton.Select);
            Assert.That(map.sizeDelta.x, Is.EqualTo(390f));
            yield return Tap(GamepadButton.Select);
            Assert.That(map.sizeDelta.x, Is.EqualTo(188f));
            Send(new GamepadState(GamepadButton.Select));
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(map.sizeDelta.x, Is.EqualTo(390f));
            Send(default);
            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(map.sizeDelta.x, Is.EqualTo(188f), "Releasing a held map key restores the small plan.");
            yield return Tap(GamepadButton.Start);
            Assert.That(GameObject.Find("Run seed").GetComponent<UnityEngine.UI.Text>().text, Does.EndWith(seed.ToString()));
            yield return Tap(GamepadButton.Start);

            Assert.That(layout.TryGetNeighbor(start, RoomExits.West, out var first), Is.True);
            yield return WalkTo(new Vector3(9.27f, 0f, -.28f));
            yield return WalkTo(new Vector3(8.15f, 0f, -.1f), () => Current != start);
            Assert.That(Current, Is.SameAs(first), "Walking physically through the bedroom exit enters the graph.");
            Assert.That(Progress(first), Is.EqualTo("Active"));
            Assert.That(Prop<int>(run, "EnemyCount"), Is.EqualTo(1));
            Assert.That(DoorStates(), Has.All.EqualTo("Blocked"));

            var firstRoom = Prop<Component>(run, "CurrentRoom");
            MonoBehaviour firstEnemy = firstRoom.GetComponentsInChildren<MonoBehaviour>()
                .Single(component => component.GetType().Name == "Stage02Enemy");
            yield return new WaitForSeconds(.7f);
            Assert.That(Camera.main.transform.eulerAngles.x, Is.EqualTo(52f).Within(.6f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, Camera.main.transform.eulerAngles.y)), Is.LessThan(.6f));
            Vector3 viewport = Camera.main.WorldToViewportPoint(player.transform.position + Vector3.up);
            Assert.That(viewport.x, Is.InRange(.03f, .97f));
            Assert.That(viewport.y, Is.InRange(.03f, .97f));
            Physics.SyncTransforms();
            int solid = 1 << LayerMask.NameToLayer("EnvironmentSolid");
            Vector3 firingHeight = firstRoom.transform.position + Vector3.up;
            Assert.That(Physics.Raycast(firingHeight, Vector3.right, 8.5f, solid), Is.True, "East wall blocks chest-height shots.");
            Assert.That(Physics.Raycast(firingHeight, Vector3.back, 6.5f, solid), Is.True, "South wall blocks chest-height shots.");
            MoveToThreshold(RoomExits.East);
            yield return new WaitForSeconds(.3f);
            Assert.That(Current, Is.SameAs(first), "A live encounter blocks travel.");
            Place(firstRoom.transform.position + Vector3.right * 3f);
            yield return ClearCombat();
            Assert.That(Progress(first), Is.EqualTo("Cleared"));
            Assert.That(firstEnemy.gameObject.activeSelf, Is.False);
            var remains = firstRoom.GetComponentsInChildren<MonoBehaviour>()
                .Single(c => c.GetType().Name == "EnemyDeathBurst");
            Assert.That(remains.transform.parent, Is.EqualTo(firstRoom.transform));
            Assert.That(DoorStates(), Has.All.EqualTo("Open"));

            yield return Cross(RoomExits.East, start);
            yield return new WaitForSeconds(.95f);
            Assert.That(firstRoom.gameObject.activeSelf, Is.False);
            yield return Cross(RoomExits.West, first);
            Assert.That(Prop<Component>(run, "CurrentRoom"), Is.SameAs(firstRoom));
            Assert.That(Prop<int>(run, "EnemyCount"), Is.Zero, "A cleared room keeps its state when reactivated.");
            Assert.That(firstEnemy.gameObject.activeInHierarchy, Is.False, "A defeated enemy must stay hidden on revisit.");
            Assert.That(remains.gameObject.activeInHierarchy, Is.True);
            Assert.That(remains.enabled, Is.False, "Settled remains must not update on revisit.");

            var treasure = layout.Rooms.Single(r => r.Kind == RoomKind.Treasure);
            foreach (var hop in Path(first, treasure))
            {
                yield return ClearCombat();
                yield return Cross(hop.side, hop.room);
            }
            Assert.That(Current, Is.SameAs(treasure));
            Component reward = Prop<Component>(session, "CurrentReward");
            Assert.That(reward.gameObject.activeInHierarchy, Is.True);
            Place(reward.transform.position);
            yield return Tap(GamepadButton.South);
            Assert.That(Prop<bool>(player, "Overloaded"), Is.True);
            Assert.That(reward.gameObject.activeSelf, Is.False);
            foreach (var hop in Path(treasure, first))
                yield return Cross(hop.side, hop.room);
            foreach (var hop in Path(first, treasure))
                yield return Cross(hop.side, hop.room);
            Assert.That(Prop<Component>(session, "CurrentReward"), Is.Not.SameAs(reward), "An already claimed microphone is no longer offered.");
            Assert.That(reward.gameObject.activeSelf, Is.False);

            var previous = session;
            Call(Prop<Component>(run, "Health"), "ApplyDamage", 100f, Vector3.zero, null);
            Assert.That(Prop<bool>(run, "Dead"), Is.True);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Tap(GamepadButton.South);
            yield return WaitFor(() => previous == null);
            Bind();
            Assert.That(layout.Seed, Is.Not.EqualTo(seed));
            Assert.That(Current.Kind, Is.EqualTo(RoomKind.Start));
            Assert.That(Prop<bool>(player, "Overloaded"), Is.False);
            Assert.That(Prop<float>(Prop<Component>(run, "Health"), "Current"), Is.EqualTo(6f));
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(ScenePath));
        }

        [UnityTest]
        public IEnumerator BossGraphIntroPatternsRewardAndReentry()
        {
            yield return OpenPreview(41);
            FloorRoom bossRoom = layout.Rooms.Single(room => room.Kind == RoomKind.Boss);
            var route = Path(Current, bossRoom).ToArray();
            foreach (var hop in route)
            {
                yield return ClearCombat();
                yield return Cross(hop.side, hop.room);
            }

            var encounter = Prop<Component>(Prop<Component>(run, "CurrentRoom"), "Boss");
            var boss = Prop<Component>(encounter, "Boss");
            var health = Prop<Component>(boss, "Health");
            Assert.That(Progress(bossRoom), Is.EqualTo("Active"));
            Assert.That(DoorStates(), Has.All.EqualTo("Blocked"));
            Assert.That(Prop<bool>(encounter, "IntroActive"), Is.True);
            Assert.That(Prop<bool>(player, "CanControl"), Is.False);
            Assert.That(Call(health, "ApplyDamage", 1f, Vector3.zero, player.gameObject), Is.False);
            const string introduction = "Встреча с боссом";
            yield return WaitFor(() => GameObject.Find(introduction) != null);
            var audio = Find("FamilyPortrait.Audio.Stage02Audio");
            var sting = audio.transform.Find("Boss introduction").GetComponent<AudioSource>();
            var rip = audio.transform.Find("Torn photograph").GetComponent<AudioSource>();
            Assert.That(sting.outputAudioMixerGroup.name, Is.EqualTo("Music"));
            Assert.That(rip.outputAudioMixerGroup.name, Is.EqualTo("SFX"));
            Assert.That(sting.loop || sting.ignoreListenerPause || rip.loop || rip.ignoreListenerPause, Is.False);
            yield return WaitFor(() => sting.timeSamples > 0);
            yield return WaitFor(() => Camera.main.transform.eulerAngles.x < 34.8f);
            Call(run, "SetPaused", true);
            int pausedAt = sting.timeSamples;
            yield return new WaitForSecondsRealtime(.32f);
            Assert.That(Prop<bool>(encounter, "IntroActive"), Is.True);
            Assert.That(GameObject.Find(introduction), Is.Null);
            Assert.That(sting.timeSamples, Is.EqualTo(pausedAt).Within(2048));
            Call(run, "SetPaused", false);
            yield return WaitFor(() => GameObject.Find(introduction) != null);
            yield return WaitFor(() => rip.isPlaying);
            Assert.That(sting.time, Is.GreaterThan(1f), "Resuming must not restart the music pickup.");
            yield return WaitFor(() => Prop<bool>(player, "CanControl"));
            Assert.That(GameObject.Find(introduction), Is.Null);
            yield return WaitFor(() => Camera.main.transform.eulerAngles.x > 40f);

            Component playerHealth = Prop<Component>(run, "Health");
            Call(playerHealth, "Configure", 50f, .8f);
            yield return ForceAttack(boss, "Shout");
            yield return ForceAttack(boss, "Spit");
            yield return ForceAttack(boss, "Bite");
            Assert.That(Call(boss, "PreviewPhase", 2), Is.True);
            yield return WaitFor(() => Prop<int>(boss, "Phase") == 2);
            yield return ForceAttack(boss, "Laughter");
            Assert.That(Call(boss, "PreviewPhase", 3), Is.True);
            yield return WaitFor(() => Prop<int>(boss, "Phase") == 3);
            yield return ForceAttack(boss, "Outburst");

            var reward = Prop<Component>(encounter, "Reward");
            var pool = Find("FamilyPortrait.Combat.ProjectilePool");
            var attackEffects = pool.transform.Find("Enemy attack effects").GetComponent<MeshRenderer>();
            bool HostileStillActive() => pool.GetComponentsInChildren<MonoBehaviour>()
                .Any(shot => shot.GetType().Name == "CombatProjectile" && Prop<bool>(shot, "IsHostile"));
            Assert.That(reward.gameObject.activeSelf, Is.False);
            Assert.That(HostileStillActive(), Is.True, "Outburst should have launched pooled projectiles.");
            Assert.That(attackEffects.enabled, Is.True, "The last slam leaves a short visual burst after its release.");
            Call(health, "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
            Assert.That(State(boss), Is.EqualTo("Death"));
            Assert.That(HostileStillActive(), Is.False, "Boss death must remove live threats immediately.");
            Assert.That(attackEffects.enabled, Is.False, "Boss death clears the last visible attack effects.");
            Assert.That(Progress(bossRoom), Is.EqualTo("Active"), "Death animation must finish before the room opens.");
            yield return WaitFor(() => Progress(bossRoom) == "Cleared");
            Assert.That(DoorStates(), Has.All.EqualTo("Open"));
            Assert.That(reward.gameObject.activeInHierarchy, Is.True);
            Place(reward.transform.position);
            yield return Tap(GamepadButton.South);
            Assert.That(Prop<bool>(player, "Silenced"), Is.True);
            Assert.That(reward.gameObject.activeSelf, Is.False);
            Assert.That(Call(player, "EquipBrokenMicrophone"), Is.True);
            object stats = Prop<object>(player, "Stats");
            // Approved starter reduction: 3.2 damage, .29 radius. The two voice
            // upgrades are additive (+30% Silenced, +20% microphone, +19% radius);
            // restoration of the old starter basis begins only at the third voice upgrade.
            const float expectedDamage = 3.2f * (1f + .30f + .20f);
            const float expectedRadius = .29f * (1f + .19f);
            Assert.That((float)stats.GetType().GetField("Damage").GetValue(stats), Is.EqualTo(expectedDamage).Within(.001f));
            Assert.That((float)stats.GetType().GetField("Radius").GetValue(stats), Is.EqualTo(expectedRadius).Within(.001f));

            var previous = route.Length > 1 ? route[^2].room : layout.Rooms[0];
            yield return Cross(FloorGrid.Opposite(route[^1].side), previous);
            yield return Cross(route[^1].side, bossRoom);
            Assert.That(Prop<bool>(encounter, "IntroActive"), Is.False);
            Assert.That(GameObject.Find(introduction), Is.Null);
            Assert.That(sting.isPlaying || rip.isPlaying, Is.False);
            Assert.That(State(boss), Is.EqualTo("Defeated"));
            Assert.That(reward.gameObject.activeSelf, Is.False);

            var exit = (GameObject)encounter.GetType()
                .GetField("exit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(encounter);
            Place(exit.transform.position);
            var profile = Type.GetType("FamilyPortrait.Progression.ProfileProgress, Assembly-CSharp", true);
            var statistics = profile.GetProperty("Statistics",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
            var finished = statistics.GetType().GetField("finished");
            int before = (int)finished.GetValue(statistics);

            yield return Tap(GamepadButton.South);
            yield return WaitFor(() => GameObject.Find("Floor completion summary") != null);
            Assert.That(Prop<bool>(run, "Completed"), Is.True);
            Assert.That(Prop<bool>(player, "CanControl"), Is.False);
            var details = GameObject.Find("Floor completion summary").GetComponent<UnityEngine.UI.Text>();
            Assert.That(details.text, Does.Contain("Большой Рот").IgnoreCase);
            Assert.That(details.text, Does.Contain($"Сид {layout.Seed}"));
            Assert.That((int)finished.GetValue(statistics), Is.EqualTo(before),
                "A preview fight driven by debug attacks must not advance ordinary run statistics.");
            Assert.That(details.transform.parent.name, Is.EqualTo("Overlay card"));
            Assert.That(GameObject.Find("State title").GetComponent<UnityEngine.UI.Text>().text,
                Is.EqualTo("Демоверсия пройдена"));
            Assert.That(GameObject.Find("Demo completion note"), Is.Not.Null);

            // The old automatic return fired after 1.65 seconds. The summary now waits for a decision.
            yield return new WaitForSecondsRealtime(1.85f);
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(ScenePath));
            Assert.That(details.gameObject.activeInHierarchy, Is.True);
            Assert.That((int)finished.GetValue(statistics), Is.EqualTo(before),
                "A preview fight driven by debug attacks must not advance ordinary run statistics.");

            var hud = Find("FamilyPortrait.Childhood.Stage02HudView");
            var menu = (UnityEngine.UI.Button)hud.GetType()
                .GetField("menu", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(hud);
            var retry = (UnityEngine.UI.Button)hud.GetType()
                .GetField("retry", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(hud);
            Assert.That(menu.gameObject.activeInHierarchy && retry.gameObject.activeInHierarchy, Is.True);
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject,
                Is.SameAs(menu.gameObject));
            Assert.That(menu.navigation.selectOnDown, Is.SameAs(retry));
            Assert.That(retry.navigation.selectOnUp, Is.SameAs(menu));
            menu.onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu");
        }

        [UnityTest]
        public IEnumerator SimultaneousDeathsLeaveRewardHidden()
        {
            yield return OpenPreview(42);
            Assert.That(Call(session, "PreviewEnterBoss", false), Is.True);
            var encounter = Prop<Component>(Prop<Component>(run, "CurrentRoom"), "Boss");
            var boss = Prop<Component>(encounter, "Boss");
            yield return WaitFor(() => Prop<bool>(player, "CanControl"));
            Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
            Call(Prop<Component>(run, "Health"), "ApplyDamage", 1000f, Vector3.zero, boss.gameObject);
            Assert.That(Prop<bool>(run, "Dead"), Is.True);
            yield return new WaitForSeconds(2.4f);
            Assert.That(State(boss), Is.EqualTo("Defeated"));
            Assert.That(Prop<bool>(encounter, "Cleared"), Is.False);
            Assert.That(Prop<Component>(encounter, "Reward").gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator AutonomousThirdPhaseLinksTwoTelegraphedAttacks()
        {
            SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey, (int)ChildhoodBossUnlocks.None);
            yield return OpenPreview(128);
            Assert.That(Call(session, "PreviewEnterBoss", false), Is.True);
            var room = Prop<Component>(run, "CurrentRoom");
            var boss = Prop<Component>(Prop<Component>(room, "Boss"), "Boss");
            yield return WaitFor(() => Prop<bool>(player, "CanControl"));
            Call(Prop<Component>(run, "Health"), "Configure", 100f, .8f);
            Place(room.transform.position + 4.25f * Vector3.right);
            Assert.That(Call(boss, "PreviewPhase", 3), Is.True);
            yield return WaitFor(() => Prop<int>(boss, "Phase") == 3);

            string primary = null;
            bool sawRecovery = false;
            float deadline = Time.realtimeSinceStartup + 48f;
            while (Time.realtimeSinceStartup < deadline)
            {
                string state = State(boss);
                if (state == "Telegraph" && Prop<bool>(boss, "IsFollowUp"))
                    break;
                if (state == "Attack")
                {
                    primary = Prop<object>(boss, "CurrentAttack").ToString();
                    sawRecovery = false;
                }
                if (state == "Recovery" && primary != null)
                    sawRecovery = true;
                yield return null;
            }

            Assert.That(Prop<bool>(boss, "IsFollowUp"), Is.True, "The boss must sometimes link attacks at this distance.");
            Assert.That(sawRecovery, Is.True, "A linked attack still follows a recovery window.");
            string linked = Prop<object>(boss, "CurrentAttack").ToString();
            Assert.That(linked, Is.Not.EqualTo(primary));
            yield return WaitFor(() => State(boss) == "Attack");
            Assert.That(Prop<object>(boss, "CurrentAttack").ToString(), Is.EqualTo(linked));
            yield return WaitFor(() => State(boss) == "Move");
            Assert.That(Prop<bool>(boss, "IsFollowUp"), Is.False, "A chain ends after its second attack.");
        }

        private static string State(Component enemy) => Prop<object>(enemy, "CurrentState").ToString();

        private static IEnumerator ForceAttack(Component boss, string name)
        {
            yield return WaitFor(() => State(boss) is "Move" or "Recovery");
            var kind = Type.GetType("FamilyPortrait.Enemies.BigMouthAttack, Assembly-CSharp", true);
            Assert.That(Call(boss, "PreviewAttack", Enum.Parse(kind, name)), Is.True);
            Assert.That(State(boss), Is.EqualTo("Telegraph"));
            yield return WaitFor(() => State(boss) == "Attack");
            Assert.That(Prop<object>(boss, "CurrentAttack").ToString(), Is.EqualTo(name));
            yield return WaitFor(() => State(boss) is "Recovery" or "PhaseTransition");
        }

        [UnityTest]
        public IEnumerator OptionalTollStaysClosedUntilPaidAndRecordsTheOpeningOnce()
        {
            var configuration = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            int seed = Enumerable.Range(1, 200).First(i => FloorGenerator.Generate(configuration, i,
                t => ChildhoodBossUnlocks.None.Allows(t), FloorModifier.None, true).Routes.GatedRoomId >= 0);
            yield return OpenPreview(seed, legacy: false);

            var leaf = layout.Rooms[layout.Routes.GatedRoomId];
            var intoHost = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                .First(side => layout.TryGetNeighbor(leaf, side, out _));
            Assert.That(layout.TryGetNeighbor(leaf, intoHost, out var host), Is.True);
            var arrival = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                .First(side => side != FloorGrid.Opposite(intoHost) && layout.TryGetNeighbor(host, side, out _));
            CallPrivate(session, "Enter", host, FloorGrid.Opposite(arrival));
            yield return ClearCombat();

            var opening = Prop<Component>(run, "CurrentRoom").GetComponentsInChildren<Transform>(true)
                .Single(t => t.name == FloorGrid.Opposite(intoHost).ToString() &&
                    t.GetComponents<Component>().Any(c => c != null && c.GetType().Name == "RoomOpening"));
            void AtDoor(float localZ) => Place(opening.TransformPoint(new Vector3(0f, .02f, localZ)));
            AtDoor(-.45f);
            yield return Tap(GamepadButton.South);
            Assert.That(Current, Is.SameAs(host));
            Assert.That(CallPrivate(session, "RouteStyle", host, FloorGrid.Opposite(intoHost)).ToString(),
                Is.EqualTo("Locked"));

            CallPrivate(player, "AddCoins", 4);
            AtDoor(-1.25f);
            yield return Tap(GamepadButton.South);
            Assert.That(CallPrivate(session, "RouteStyle", host, FloorGrid.Opposite(intoHost)).ToString(),
                Is.EqualTo("Open"));
            const System.Reflection.BindingFlags All = System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            int Wallet() => (int)player.GetType().GetProperty("Coins", All).GetValue(player);
            Assert.That(Wallet(), Is.EqualTo(2));
            yield return Tap(GamepadButton.South);
            Assert.That(Wallet(), Is.EqualTo(2), "An already open door never charges again.");
            string saved = JsonUtility.ToJson(CallPrivate(session, "CaptureCheckpoint", 15f, false));
            Assert.That(saved, Does.Contain($"route.open.{host.Id}.{leaf.Id}"));
            yield return new WaitForSeconds(.65f);
            AtDoor(-.44f);
            yield return WaitFor(() => Current == leaf);
        }

        private static object CallPrivate(Component target, string name, params object[] args) =>
            target.GetType().GetMethod(name, System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(target, args);

        [UnityTest]
        public IEnumerator ReusedIntroCrtFitsAllTenChildhoodIPlacementsAndKeepsInteractivePicture()
        {
            string target = System.Environment.GetEnvironmentVariable("FP_FAMILY_CRT_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(target)) System.IO.Directory.CreateDirectory(target);
            var expected = new Dictionary<string,int>
            {
                {"living-set",1},{"televisions-single",1},{"televisions-twins",2},
                {"dinner-arena",2},{"mr-cuddles-arena",2},{"no-signal-arena",2}
            };
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            const ChildhoodBossUnlocks unlocks = ChildhoodBossUnlocks.NoSignal | ChildhoodBossUnlocks.MrCuddles;
            var asset = Resources.Load<GameObject>("ChildhoodIFurniture/FamilyCRT/Model");
            var tvType = Type.GetType("FamilyPortrait.Environment.ChildhoodTelevision, Assembly-CSharp",true);
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Assert.That(asset, Is.Not.Null);
            int checkedCount = 0, interactive = 0, groundedCrt = 0;
            float MinY(MeshFilter filter)
            {
                Bounds b=filter.sharedMesh.bounds;
                return Enumerable.Range(0,8).Min(i => filter.transform.TransformPoint(new Vector3(
                    (i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z)).y);
            }
            foreach (var item in expected)
            {
                int seed = Enumerable.Range(1,400).First(value =>
                    new[]{false,true}.All(routes => FloorGenerator.Generate(config,value,
                        t => unlocks.Allows(t),FloorModifier.None,routes).Rooms.Any(r=>r.Template.Identifier==item.Key)));
                SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey,(int)unlocks);
                yield return OpenPreview(seed,false);
                var room = layout.Rooms.First(r=>r.Template.Identifier==item.Key);
                var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(room.Exits&x)!=0);
                CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                yield return new WaitForSecondsRealtime(1.3f);
                var current=Prop<Component>(run,"CurrentRoom");
                var televisions=current.GetComponentsInChildren<Transform>().Where(t=>t.name is "WoodTelevision" or "SaggingTelevision").ToArray();
                Assert.That(televisions.Length, Is.EqualTo(item.Value),item.Key);
                foreach(var television in televisions)
                {
                    var holder=television.Find("Authored family CRT visual");
                    Assert.That(holder, Is.Not.Null,item.Key+" "+television.name);
                    var cabinet=holder.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="Cabinet");
                    var glass=holder.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="ScreenGlass" && f.transform.name=="ScreenGlass");
                    Assert.That(cabinet.sharedMesh,Is.SameAs(asset.transform.Find("Cabinet").GetComponent<MeshFilter>().sharedMesh));
                    Assert.That(glass.sharedMesh,Is.SameAs(asset.transform.Find("ScreenGlass").GetComponent<MeshFilter>().sharedMesh));
                    CollectionAssert.AreEqual(asset.transform.Find("Cabinet").GetComponent<MeshRenderer>().sharedMaterials,
                        cabinet.GetComponent<MeshRenderer>().sharedMaterials);
                    Assert.That(holder.GetComponentsInChildren<Collider>(true),Is.Empty);
                    var footprint = television.parent.GetComponentsInChildren<BoxCollider>()
                        .SingleOrDefault(c => c.name.StartsWith("Physical footprint") && c.name.EndsWith(television.name));
                    if (MinY(cabinet) < .16f)
                    {
                        Assert.That(footprint, Is.Not.Null, item.Key + " grounded CRT must obstruct walking");
                        Physics.SyncTransforms();
                        var center = footprint.transform.TransformPoint(footprint.center);
                        Assert.That(footprint.Raycast(new Ray(center-footprint.transform.forward*2f,
                            footprint.transform.forward),out _,4f),Is.True);
                        Assert.That(footprint.bounds.min.y,Is.EqualTo(MinY(cabinet)).Within(.04f));
                        groundedCrt++;
                    }
                    else Assert.That(footprint, Is.Null, item.Key + " raised CRT must not double its stand collider");
                    var old=television.GetComponent<MeshFilter>();
                    Assert.That(old,Is.Not.Null);
                    Assert.That(television.GetComponent<MeshRenderer>().enabled,Is.False);
                    Assert.That(Mathf.Abs(MinY(cabinet)-MinY(old)),Is.LessThan(.025f),item.Key+" floor support");
                    var local=holder.localScale;
                    Assert.That(local.x,Is.EqualTo(local.y).Within(.0001f));
                    Assert.That(local.x,Is.EqualTo(local.z).Within(.0001f));
                    Vector3 glassCenter=glass.transform.TransformPoint(glass.sharedMesh.bounds.center);
                    Vector3 cabinetCenter=cabinet.transform.TransformPoint(cabinet.sharedMesh.bounds.center);
                    Assert.That(Vector3.Dot(glassCenter-cabinetCenter,-television.parent.forward),Is.GreaterThan(.10f),
                        item.Key+" screen must face the room, not the wall");
                    var interaction=television.parent.GetComponent(tvType);
                    if (interaction != null)
                    {
                        interactive++;
                        var picture=(GameObject)tvType.GetField("picture",Hidden).GetValue(interaction);
                        var spill=(Light)tvType.GetField("spill",Hidden).GetValue(interaction);
                        var cue=tvType.GetField("switchClick",Hidden).GetValue(interaction);
                        Assert.That(picture.name,Is.EqualTo("CRT / Lost channel"));
                        Assert.That(picture.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(glass.sharedMesh));
                        Assert.That(picture.GetComponent<MeshRenderer>().sharedMaterial.shader.name,Is.EqualTo("FamilyPortrait/Childhood CRT"));
                        Assert.That(spill,Is.Not.Null); Assert.That(cue,Is.Not.Null);
                        Assert.That(picture.transform.parent,Is.SameAs(glass.transform.parent));
                        Assert.That((picture.transform.localPosition-glass.transform.localPosition).z,Is.EqualTo(glass.sharedMesh.bounds.center.z>cabinet.sharedMesh.bounds.center.z ? .0015f : -.0015f).Within(.0001f));
                        var front=interaction.transform.position-interaction.transform.forward*1.25f+interaction.transform.right*.70f;
                        Place(new Vector3(front.x,player.transform.position.y,front.z));
                        yield return new WaitForSecondsRealtime(.8f);
                        CallPrivate(interaction,"RestoreCheckpointState",false);
                        Assert.That(picture.activeSelf,Is.False); Assert.That(spill.enabled,Is.False);
                        string offPath=null,onPath=null;
                        float savedAspect=Camera.main.aspect;
                        if (item.Key=="televisions-single")
                        {
                            Camera.main.aspect=16f/9f;
                            yield return new WaitForSecondsRealtime(.30f);
                        }
                        Vector3 marker=Camera.main.WorldToViewportPoint(glassCenter);
                        if (item.Key=="televisions-single")
                        {
                            Assert.That(Vector3.Dot(Camera.main.transform.position-glassCenter,-interaction.transform.forward),Is.Positive);
                            Assert.That(marker.x,Is.InRange(.02f,.98f)); Assert.That(marker.y,Is.InRange(.02f,.98f));
                            string dir=string.IsNullOrEmpty(target)?Application.temporaryCachePath:target;
                            offPath=System.IO.Path.Combine(dir,"crt-off.png");
                            onPath=System.IO.Path.Combine(dir,"crt-on.png");
                            SchoolRoomPresentationPlayModeTests.Capture(Camera.main,offPath);
                        }
                        CallPrivate(interaction,"Toggle");
                        yield return null;
                        Assert.That(picture.activeSelf,Is.True); Assert.That(spill.enabled,Is.True);
                        if (item.Key=="televisions-single")
                        {
                            SchoolRoomPresentationPlayModeTests.Capture(Camera.main,onPath);
                            var offImage=new Texture2D(2,2); var onImage=new Texture2D(2,2);
                            try
                            {
                                Assert.That(ImageConversion.LoadImage(offImage,System.IO.File.ReadAllBytes(offPath)),Is.True);
                                Assert.That(ImageConversion.LoadImage(onImage,System.IO.File.ReadAllBytes(onPath)),Is.True);
                                Color32[] offPixels=offImage.GetPixels32(),onPixels=onImage.GetPixels32();
                                int width=offImage.width,height=offImage.height;
                                int cx=Mathf.RoundToInt(marker.x*(width-1)),cy=Mathf.RoundToInt(marker.y*(height-1));
                                float diff=0f;int samples=0,changed=0;
                                for(int dy=-7;dy<=7;dy++) for(int dx=-10;dx<=10;dx++)
                                {
                                    int xx=Mathf.Clamp(cx+dx,0,width-1),yy=Mathf.Clamp(cy+dy,0,height-1);
                                    var a=offPixels[yy*width+xx];var b=onPixels[yy*width+xx];
                                    int delta=Mathf.Max(Mathf.Abs(a.r-b.r),Mathf.Max(Mathf.Abs(a.g-b.g),Mathf.Abs(a.b-b.b)));
                                    diff+=delta;samples++;if(delta>15)changed++;
                                }
                                Debug.Log("FP_CRT_VISIBLE_SCREEN_DELTA "+(diff/samples)+" marker="+marker+" changed="+changed);
                                Assert.That(diff/samples,Is.GreaterThan(8f),"Visible picture ROI must change on switching the actual screen, not only component state");
                                Assert.That(changed,Is.GreaterThan(10),"The visible screen must contain multiple altered pixels");
                            }
                            finally
                            {
                                Object.Destroy(offImage);Object.Destroy(onImage);
                                if(string.IsNullOrEmpty(target)){System.IO.File.Delete(offPath);System.IO.File.Delete(onPath);}
                            }
                            Camera.main.aspect=savedAspect;
                        }
                        CallPrivate(interaction,"Toggle");
                        Assert.That(picture.activeSelf,Is.False); Assert.That(spill.enabled,Is.False);
                    }
                    checkedCount++;
                }
                if (!string.IsNullOrEmpty(target) && item.Key.EndsWith("-arena",StringComparison.Ordinal))
                    SchoolRoomPresentationPlayModeTests.Capture(Camera.main,System.IO.Path.Combine(target,item.Key+".png"));
                if (pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(checkedCount,Is.EqualTo(10));
            Assert.That(groundedCrt,Is.EqualTo(3));
            Assert.That(interactive,Is.EqualTo(3));

            // Actual second-floor preview and a generated combat room must not
            // receive the first-floor replacement, even for shared templates.
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
            yield return OpenPreview(41,false);
            var other=layout.Rooms.First(r=>r.Kind==RoomKind.Combat && r.Exits!=RoomExits.None);
            var nextSide=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(other.Exits&x)!=0);
            CallPrivate(session,"Enter",other,FloorGrid.Opposite(nextSide));
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(Prop<Component>(run,"CurrentRoom").GetComponentsInChildren<Transform>(true)
                .Any(t=>t.name=="Authored family CRT visual"),Is.False);
        }


        [UnityTest]
        public IEnumerator ChildhoodGroundedBucketsAndBasketsHaveLowerBodyCollision()
        {
            var configuration = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            var expected = new Dictionary<string,string> {
                {"storage-stacks","EnamelBucket"}, {"hall-shoes","KenneyWasteBasket"}
            };
            foreach (var item in expected)
            {
                int seed = Enumerable.Range(1,400).First(value =>
                    new[]{false,true}.All(routes => FloorGenerator.Generate(configuration,value,
                        t => ChildhoodBossUnlocks.None.Allows(t),FloorModifier.None,routes)
                        .Rooms.Any(r=>r.Template.Identifier==item.Key)));
                SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey,(int)ChildhoodBossUnlocks.None);
                yield return OpenPreview(seed,false);
                var room = layout.Rooms.First(r=>r.Template.Identifier==item.Key);
                var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(room.Exits&x)!=0);
                CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                yield return new WaitForSecondsRealtime(1.3f);
                var current=Prop<Component>(run,"CurrentRoom");
                var models=current.GetComponentsInChildren<Transform>().Where(t=>t.name==item.Value).ToArray();
                Assert.That(models.Length, Is.GreaterThan(0), item.Key);
                int physical=0;
                foreach(var model in models)
                {
                    var collider=model.parent.GetComponentsInChildren<BoxCollider>().SingleOrDefault(c=>
                        c.name.StartsWith("Physical footprint") && c.name.EndsWith(item.Value));
                    if (collider == null) continue;
                    Assert.That(collider.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                    Assert.That(collider.isTrigger,Is.False);
                    Physics.SyncTransforms();
                    var center=collider.transform.TransformPoint(collider.center);
                    Assert.That(collider.Raycast(new Ray(center-collider.transform.forward*2,
                        collider.transform.forward),out _,4),Is.True);
                    var bounds=model.GetComponentsInChildren<MeshRenderer>()
                        .Where(x=>x.enabled && !x.forceRenderingOff).Select(x=>x.bounds).ToArray();
                    Assert.That(bounds.Length,Is.GreaterThan(0));
                    Assert.That(collider.bounds.min.y,Is.EqualTo(bounds.Min(b=>b.min.y)).Within(.03f));
                    Assert.That(collider.bounds.max.y,Is.LessThan(bounds.Max(b=>b.max.y)-.025f));
                    physical++;
                }
                Assert.That(physical,Is.GreaterThan(0),item.Key+" must keep at least one fitted lower-body blocker");
                if(pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
        }
        [UnityTest, Timeout(120000)]
        public IEnumerator ChildhoodSpecialDoorArtIsVisibleFromTheApproachAndRetainsPhysicalTravel()
        {
            string target=System.Environment.GetEnvironmentVariable("FP_CHILDHOOD_DOOR_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(target))System.IO.Directory.CreateDirectory(target);
            var config=AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            const ChildhoodBossUnlocks unlocks=ChildhoodBossUnlocks.NoSignal|ChildhoodBossUnlocks.MrCuddles;
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance|
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
            var sides=Enumerable.Range(0,4).Select(FloorGrid.Direction).ToArray();
            string Style(RoomKind a,RoomKind b)=>a==RoomKind.Secret||b==RoomKind.Secret?"Ordinary":
                a==RoomKind.Boss||b==RoomKind.Boss?"Boss":
                a==RoomKind.Treasure||b==RoomKind.Treasure?"Treasure":
                a==RoomKind.Shop||b==RoomKind.Shop?"Shop":
                a==RoomKind.Challenge||b==RoomKind.Challenge?"Challenge":"Ordinary";
            var candidates=new List<(int seed,int source,int destination,RoomExits side,RoomExits arrival,
                RoomKind kind,bool shape,bool corridor)>();
            for(int seed=1;seed<=256;seed++)
            {
                var plan=FloorGenerator.Generate(config,seed,t=>unlocks.Allows(t),FloorModifier.None,true);
                var formats=RoomFormatPlan.Select(plan,RoomFormatPlan.ShapeVersion);
                foreach(var source in plan.Rooms.Where(r=>r.Kind==RoomKind.Combat))
                foreach(var side in sides)
                {
                    if(!plan.TryGetNeighbor(source,side,out var destination)||
                        destination.Kind is not(RoomKind.Boss or RoomKind.Shop or RoomKind.Treasure or RoomKind.Challenge)||
                        new[]{plan.Routes.GatedRoomId,plan.Routes.ConditionalRoomId,plan.Routes.PostBossRoomId}.Any(id=>id==source.Id||id==destination.Id)||plan.Routes.SecretShortcut?.Includes(source.Id,destination.Id)==true)continue;
                    var arrival=sides.FirstOrDefault(d=>d!=side&&plan.TryGetNeighbor(source,d,out var other)&&
                        other.Kind is RoomKind.Combat or RoomKind.Start);
                    if(arrival==RoomExits.None)continue;
                    candidates.Add((seed,source.Id,destination.Id,side,arrival,destination.Kind,
                        source.Template.HasValidShape,
                        formats[source.Id] is RoomFormat.CorridorEastWest or RoomFormat.CorridorNorthSouth));
                }
            }

            var usedDirections=new HashSet<RoomExits>();
            bool sawShape=false,sawCorridor=false;
            foreach(var kind in new[]{RoomKind.Boss,RoomKind.Shop,RoomKind.Treasure,RoomKind.Challenge})
            {
                // Pick real approach rooms, preferably exercising a shaped shell
                // and a resized corridor; use different cardinal approaches when available.
                var candidate=candidates.Where(x=>x.kind==kind)
                    .OrderByDescending(x=>!sawShape&&x.shape || sawShape&&!sawCorridor&&x.corridor)
                    .ThenByDescending(x=>!usedDirections.Contains(x.side)).ThenBy(x=>x.seed).First();
                SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey,(int)unlocks);
                yield return OpenPreview(candidate.seed,false);
                var source=layout.Rooms.Single(r=>r.Id==candidate.source);
                Assert.That(source.Kind,Is.EqualTo(RoomKind.Combat));
                Assert.That(layout.TryGetNeighbor(source,candidate.side,out var destination),Is.True);
                Assert.That(destination.Id,Is.EqualTo(candidate.destination));
                Assert.That(destination.Kind,Is.EqualTo(kind));
                CallPrivate(session,"Enter",source,FloorGrid.Opposite(candidate.arrival));
                yield return new WaitForSecondsRealtime(1.3f);
                Assert.That(Current,Is.SameAs(source));

                Component Opening(RoomExits side)=>Prop<Component>(run,"CurrentRoom")
                    .GetComponentsInChildren<MonoBehaviour>(true).Single(c=>c&&c.GetType().Name=="RoomOpening"&&
                        c.name==side.ToString());
                void VerifySkin(Component opening,string style)
                {
                    Assert.That(Prop<bool>(opening,"HasDoor"),Is.True);
                    var door=Prop<Component>(opening,"Door");
                    var filters=door.GetComponentsInChildren<MeshFilter>(true);
                    var leaf=filters.Single(x=>x.name is "Door Mesh" or "DoorCut Mesh");
                    string suffix=leaf.name=="DoorCut Mesh"?"Cut":"";
                    var frame=filters.Single(x=>x.name=="DoorFrame"+suffix+" Mesh");
                    foreach(var part in new[]{(name:"Leaf",filter:leaf),(name:"Frame",filter:frame)})
                    {
                        var resource=Resources.Load<GameObject>($"ChildhoodIDoors/{style}/{part.name}{suffix}");
                        Assert.That(resource,Is.Not.Null);
                        Assert.That(part.filter.sharedMesh,Is.SameAs(resource.GetComponentInChildren<MeshFilter>(true).sharedMesh),
                            $"{Current.Template.Identifier} {opening.name}: {style} {part.name}{suffix}");
                    }
                }
                var special=Opening(candidate.side);
                VerifySkin(special,kind.ToString());
                VerifySkin(Opening(candidate.arrival),"Ordinary");
                foreach(var side in sides)
                {
                    if(!layout.TryGetNeighbor(source,side,out var adjacent))continue;
                    var edge=Opening(side);
                    if(Prop<bool>(edge,"HasDoor"))VerifySkin(edge,Style(source.Kind,adjacent.Kind));
                    else if(adjacent.Kind==RoomKind.Secret)
                        Assert.That(Prop<bool>(edge,"HasDoor"),Is.False,"A new skin must not expose a secret passage.");
                }
                var specialDoor=Prop<Component>(special,"Door");
                var hinge=(BoxCollider)specialDoor.GetType().GetProperty("Leaf",f).GetValue(specialDoor);
                var indicator=(GameObject)specialDoor.GetType().GetField("lockIndicator",f).GetValue(specialDoor);
                var colliderCenter=hinge.center; var colliderSize=hinge.size;
                bool Passable()=>(bool)specialDoor.GetType().GetProperty("Passable",f).GetValue(specialDoor);
                yield return WaitFor(()=>indicator.activeSelf);
                Assert.That(Prop<object>(specialDoor,"State").ToString(),Is.EqualTo("Blocked"));
                Assert.That(Passable(),Is.False);
                Vector3 closedCenter=special.transform.InverseTransformPoint(hinge.transform.TransformPoint(hinge.center));

                // Real CharacterController cannot pass the closed leaf. Position
                // the test actor on the guaranteed approach lane, not in a prop.
                Vector3 at=special.transform.TransformPoint(new Vector3(0,.03f,-1.25f));
                Place(at);
                Physics.SyncTransforms();
                var body=player.GetComponent<CharacterController>();
                CollisionFlags contact=body.Move(special.transform.TransformVector(new Vector3(0,0,1.65f)));
                Assert.That((contact&CollisionFlags.Sides)!=0,Is.True,kind+" closed physical leaf");
                Assert.That(special.transform.InverseTransformPoint(player.transform.position).z,Is.LessThan(0f));
                Assert.That(Current,Is.SameAs(source));
                Place(special.transform.TransformPoint(new Vector3(0,.03f,-2.05f)));
                yield return new WaitForSecondsRealtime(.42f);
                if(!string.IsNullOrEmpty(target))SchoolRoomPresentationPlayModeTests.Capture(Camera.main,
                    System.IO.Path.Combine(target,$"{kind}-{candidate.seed}-{candidate.side}-blocked.png"));

                yield return ClearCombat();
                yield return WaitFor(()=>Passable());
                Assert.That(indicator.activeSelf,Is.False);
                Assert.That(hinge.center,Is.EqualTo(colliderCenter));
                Assert.That(hinge.size,Is.EqualTo(colliderSize));
                Vector3 openedCenter=special.transform.InverseTransformPoint(hinge.transform.TransformPoint(hinge.center));
                Assert.That(openedCenter.z,Is.LessThan(closedCenter.z-.5f),"Door opens towards the room, not the wall.");
                if(!string.IsNullOrEmpty(target))SchoolRoomPresentationPlayModeTests.Capture(Camera.main,
                    System.IO.Path.Combine(target,$"{kind}-{candidate.seed}-{candidate.side}-open.png"));

                // Cross through the real open threshold (actual resized opening,
                // never a guessed standard-room coordinate) and check the reverse.
                Place(at);
                yield return WalkTo(special.transform.TransformPoint(new Vector3(0,.03f,.25f)),
                    ()=>Current==destination);
                Assert.That(Current,Is.SameAs(destination));
                yield return new WaitForSecondsRealtime(1.3f);
                var opposite=Opening(FloorGrid.Opposite(candidate.side));
                VerifySkin(opposite,kind.ToString());
                Assert.That(CallPrivate(Prop<Component>(opposite,"Door"),"ClearsArrival",player.transform.position),
                    Is.EqualTo(true),"Arrival must clear the same door sweep after crossing.");

                bool shape=(bool)CallPrivate(session,"UsesShape",source);
                var formats=(RoomFormat[])session.GetType().GetField("roomFormats",f).GetValue(session);
                sawShape|=shape;
                sawCorridor|=formats[source.Id] is RoomFormat.CorridorEastWest or RoomFormat.CorridorNorthSouth;
                usedDirections.Add(candidate.side);
                Debug.Log($"FP_CHILDHOOD_DOOR {kind} seed={candidate.seed} source={source.Template.Identifier} side={candidate.side} shape={shape} format={formats[source.Id]}");
                if(pad!=null)InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(sawShape,Is.True,"The real cutout-shaped first floor must receive the new doorway.");
            Assert.That(sawCorridor,Is.True,"The real resized corridor must retain its physics and new doorway.");
        }
        [UnityTest, Timeout(120000)]
        public IEnumerator ChildhoodConditionalChallengeDoorRetainsItsHealthGateAfterCombat()
        {
            var config=AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            const ChildhoodBossUnlocks unlocks=ChildhoodBossUnlocks.NoSignal|ChildhoodBossUnlocks.MrCuddles;
            var sides=Enumerable.Range(0,4).Select(FloorGrid.Direction).ToArray();
            (int seed,int source,int destination,RoomExits side,RoomExits arrival) take=default;
            for(int seed=1;seed<=256&&take.seed==0;seed++)
            {
                var plan=FloorGenerator.Generate(config,seed,t=>unlocks.Allows(t),FloorModifier.None,true);
                foreach(var source in plan.Rooms.Where(r=>r.Kind==RoomKind.Combat))foreach(var side in sides)
                {
                    if(!plan.TryGetNeighbor(source,side,out var destination)||destination.Id!=plan.Routes.ConditionalRoomId||destination.Kind!=RoomKind.Challenge)continue;
                    var arrival=sides.FirstOrDefault(d=>d!=side&&plan.TryGetNeighbor(source,d,out var adjacent)&&adjacent.Kind is RoomKind.Combat or RoomKind.Start);
                    if(arrival!=RoomExits.None){take=(seed,source.Id,destination.Id,side,arrival);break;}
                }
            }
            Assert.That(take.seed,Is.Positive);SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey,(int)unlocks);yield return OpenPreview(take.seed,false);
            var room=layout.Rooms.Single(r=>r.Id==take.source);Assert.That(layout.Routes.ConditionalRoomId,Is.EqualTo(take.destination));Assert.That(layout.TryGetNeighbor(room,take.side,out var gated),Is.True);Assert.That(gated.Id,Is.EqualTo(take.destination));
            CallPrivate(session,"Enter",room,FloorGrid.Opposite(take.arrival));yield return new WaitForSecondsRealtime(1.3f);Assert.That(Current,Is.SameAs(room));
            var opening=Prop<Component>(run,"CurrentRoom").GetComponentsInChildren<MonoBehaviour>(true).Single(c=>c&&c.GetType().Name=="RoomOpening"&&c.name==take.side.ToString());
            var door=Prop<Component>(opening,"Door");var leaf=door.GetComponentsInChildren<MeshFilter>(true).Single(x=>x.name is "Door Mesh" or "DoorCut Mesh");string suffix=leaf.name=="DoorCut Mesh"?"Cut":"";
            Assert.That(leaf.sharedMesh,Is.SameAs(Resources.Load<GameObject>($"ChildhoodIDoors/Challenge/Leaf{suffix}").GetComponentInChildren<MeshFilter>(true).sharedMesh));
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
            bool Passable()=>(bool)door.GetType().GetProperty("Passable",f).GetValue(door);
            Assert.That(Passable(),Is.False);yield return ClearCombat();yield return new WaitForSecondsRealtime(1.3f);Assert.That(Passable(),Is.False,"Health-gated challenge remains closed without its original route interaction.");
            var at=opening.transform.TransformPoint(new Vector3(0,.03f,-1.25f));Place(at);Physics.SyncTransforms();var body=player.GetComponent<CharacterController>();
            Assert.That((body.Move(opening.transform.TransformVector(new Vector3(0,0,1.65f)))&CollisionFlags.Sides)!=0,Is.True);Assert.That(Current,Is.SameAs(room));
            Debug.Log("FP_CHILDHOOD_CONDITIONAL_CHALLENGE_LOCK retained after combat");
        }
        [UnityTest, Timeout(120000)]
        public IEnumerator ChildhoodFiveDoorTypesRemainReadableInTheActualNorthFacingGameplayView()
        {
            string target=System.Environment.GetEnvironmentVariable("FP_CHILDHOOD_DOOR_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(target))System.IO.Directory.CreateDirectory(target);
            var config=AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath);
            const ChildhoodBossUnlocks unlocks=ChildhoodBossUnlocks.NoSignal|ChildhoodBossUnlocks.MrCuddles;
            const RoomExits north=RoomExits.North;
            var directions=Enumerable.Range(0,4).Select(FloorGrid.Direction).Where(d=>d!=north).ToArray();
            var candidates=new Dictionary<RoomKind,(int seed,int room,RoomExits arrival)>();
            for(int seed=1;seed<=256&&candidates.Count<5;seed++)
            {
                var plan=FloorGenerator.Generate(config,seed,t=>unlocks.Allows(t),FloorModifier.None,true);
                var formats=RoomFormatPlan.Select(plan,RoomFormatPlan.ShapeVersion);
                foreach(var source in plan.Rooms.Where(r=>r.Kind==RoomKind.Combat&&!r.Template.HasValidShape&&formats[r.Id]==RoomFormat.Standard))
                {
                    if(!plan.TryGetNeighbor(source,north,out var adjacent)||
                        adjacent.Kind is not(RoomKind.Combat or RoomKind.Boss or RoomKind.Shop or RoomKind.Treasure or RoomKind.Challenge)||candidates.ContainsKey(adjacent.Kind)||
                        new[]{plan.Routes.GatedRoomId,plan.Routes.ConditionalRoomId,plan.Routes.PostBossRoomId}.Any(id=>id==source.Id||id==adjacent.Id)||plan.Routes.SecretShortcut?.Includes(source.Id,adjacent.Id)==true)continue;
                    var arrival=directions.FirstOrDefault(d=>plan.TryGetNeighbor(source,d,out var other)&&other.Kind!=RoomKind.Secret);
                    if(arrival!=RoomExits.None)candidates.Add(adjacent.Kind,(seed,source.Id,arrival));
                }
            }
            Assert.That(candidates.Count,Is.EqualTo(5));
            foreach(var kind in new[]{RoomKind.Combat,RoomKind.Boss,RoomKind.Shop,RoomKind.Treasure,RoomKind.Challenge})
            {
                var candidate=candidates[kind];
                string style=kind==RoomKind.Combat?"Ordinary":kind.ToString();
                SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey,(int)unlocks);
                yield return OpenPreview(candidate.seed,false);
                var source=layout.Rooms.Single(r=>r.Id==candidate.room);
                CallPrivate(session,"Enter",source,FloorGrid.Opposite(candidate.arrival));
                yield return new WaitForSecondsRealtime(1.3f);
                Assert.That(Current,Is.SameAs(source));
                var opening=Prop<Component>(run,"CurrentRoom").GetComponentsInChildren<MonoBehaviour>(true)
                    .Single(c=>c&&c.GetType().Name=="RoomOpening"&&c.name==north.ToString());
                Assert.That(Prop<bool>(opening,"HasDoor"),Is.True);
                var door=Prop<Component>(opening,"Door");
                var leaf=door.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="Door Mesh");
                var frame=door.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="DoorFrame Mesh");
                Assert.That(leaf.sharedMesh,Is.SameAs(Resources.Load<GameObject>($"ChildhoodIDoors/{style}/Leaf").GetComponentInChildren<MeshFilter>(true).sharedMesh));
                Assert.That(frame.sharedMesh,Is.SameAs(Resources.Load<GameObject>($"ChildhoodIDoors/{style}/Frame").GetComponentInChildren<MeshFilter>(true).sharedMesh));
                Vector3 at=opening.transform.TransformPoint(new Vector3(0,.03f,-2.05f));
                Place(at);
                yield return new WaitForSecondsRealtime(.5f);
                var camera=Camera.main;
                Assert.That(camera.transform.eulerAngles.x,Is.EqualTo(52f).Within(.1f));
                var view=camera.WorldToViewportPoint(leaf.GetComponent<MeshRenderer>().bounds.center);
                Assert.That(view.z,Is.Positive);
                Assert.That(view.x,Is.InRange(0f,1f));
                Assert.That(view.y,Is.InRange(0f,1f),"Door's main visual cue remains in the gameplay view.");
                if(!string.IsNullOrEmpty(target))SchoolRoomPresentationPlayModeTests.Capture(camera,
                    System.IO.Path.Combine(target,$"North-{style}-closed.png"));
                yield return ClearCombat();
                yield return WaitFor(()=>(bool)door.GetType().GetProperty("Passable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(door));
                Place(at);
                yield return new WaitForSecondsRealtime(.5f);
                if(!string.IsNullOrEmpty(target))SchoolRoomPresentationPlayModeTests.Capture(camera,
                    System.IO.Path.Combine(target,$"North-{style}-open.png"));
                Debug.Log($"FP_CHILDHOOD_DOOR_VIEW {style} seed={candidate.seed} room={source.Template.Identifier} pitch={camera.transform.eulerAngles.x:F2}");
                if(pad!=null)InputSystem.RemoveDevice(pad);
                pad=null;
            }
        }
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [UnityTest, Timeout(180000)]
        public IEnumerator ChildhoodIIUsesSharedDoorModelsAndRetainsPhysicalTravel()
        {
            yield return SharedDoorsOnLaterFloor(1);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SchoolIUsesSharedDoorModelsAndRetainsPhysicalTravel()
        {
            yield return SharedDoorsOnLaterFloor(2);
        }

        private IEnumerator SharedDoorsOnLaterFloor(int floor)
        {
            var config=Resources.Load<FloorConfiguration>(floor==1?
                "ChildhoodII/ChildhoodIIFloor":"SchoolI/SchoolIFloor");
            Assert.That(config,Is.Not.Null);
            var sides=Enumerable.Range(0,4).Select(FloorGrid.Direction).ToArray();
            var kinds=floor==1?new[]{RoomKind.Combat,RoomKind.Boss,RoomKind.Shop,RoomKind.Treasure,RoomKind.Challenge}:new[]{RoomKind.Combat,RoomKind.Boss,RoomKind.Shop,RoomKind.Treasure};
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance|
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
            bool Hidden(FloorLayout plan,FloorRoom room)=>room.Kind==RoomKind.Secret||
                plan.SpecialRooms.KindFor(room.Id)==ChildhoodIISpecialRoomKind.WrongDoor;
            string Style(FloorLayout plan,FloorRoom a,FloorRoom b)=>Hidden(plan,a)||Hidden(plan,b)?"Ordinary":
                a.Kind==RoomKind.Boss||b.Kind==RoomKind.Boss?"Boss":
                a.Kind==RoomKind.Treasure||b.Kind==RoomKind.Treasure?"Treasure":
                a.Kind==RoomKind.Shop||b.Kind==RoomKind.Shop?"Shop":
                a.Kind==RoomKind.Challenge||b.Kind==RoomKind.Challenge?"Challenge":"Ordinary";
            bool Unlocked(FloorLayout plan,FloorRoom a,FloorRoom b)=>
                !new[]{plan.Routes.GatedRoomId,plan.Routes.ConditionalRoomId,plan.Routes.PostBossRoomId}
                    .Any(id=>id==a.Id||id==b.Id)&&plan.Routes.SecretShortcut?.Includes(a.Id,b.Id)!=true;

            var candidates=new Dictionary<RoomKind,(int seed,int source,int destination,RoomExits side,RoomExits arrival)>();
            for(int seed=1;seed<=256&&candidates.Count<kinds.Length;seed++)
            {
                var plan=FloorGenerator.Generate(config,seed,t=>floor==1?
                    (t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited"):t.Identifier=="school1-assembly-hall",FloorModifierRules.ForSeed(seed),true)
                    .WithChildhoodIISpecialRooms(floor==1?ChildhoodIISpecialRoomPlan.CurrentVersion:0);
                foreach(var source in plan.Rooms.Where(r=>r.Kind==RoomKind.Combat))
                foreach(var side in sides)
                {
                    if(!plan.TryGetNeighbor(source,side,out var destination)||!kinds.Contains(destination.Kind)||
                        candidates.ContainsKey(destination.Kind)||Hidden(plan,destination)||!Unlocked(plan,source,destination))continue;
                    // Include a genuinely concealed branch in the ordinary-door case, not just passing vacuously.
                    if(destination.Kind==RoomKind.Combat&&!sides.Any(d=>plan.TryGetNeighbor(source,d,out var secret)&&Hidden(plan,secret)))continue;
                    var arrival=sides.FirstOrDefault(d=>d!=side&&plan.TryGetNeighbor(source,d,out var adjacent)&&
                        !Hidden(plan,adjacent)&&Unlocked(plan,source,adjacent));
                    if(arrival!=RoomExits.None)
                        candidates.Add(destination.Kind,(seed,source.Id,destination.Id,side,arrival));
                }
            }
            Assert.That(candidates.Count,Is.EqualTo(kinds.Length),"Every selected real ungated approach on floor "+floor);
            bool testedBlock=false, testedHidden=false;
            foreach(var kind in kinds)
            {
                var candidate=candidates[kind];
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",floor);
                yield return OpenPreview(candidate.seed,false);
                Assert.That(Prop<bool>(run,floor==1?"IsSecondFloor":"IsThirdFloor"),Is.True);
                Assert.That(layout.Seed,Is.EqualTo(candidate.seed));
                var source=layout.Rooms.Single(r=>r.Id==candidate.source);
                Assert.That(layout.TryGetNeighbor(source,candidate.side,out var destination),Is.True);
                Assert.That(destination.Id,Is.EqualTo(candidate.destination));
                Assert.That(destination.Kind,Is.EqualTo(kind));
                CallPrivate(session,"Enter",source,FloorGrid.Opposite(candidate.arrival));
                yield return new WaitForSecondsRealtime(1.3f);
                Assert.That(Current,Is.SameAs(source));

                Component Opening(RoomExits side)=>Prop<Component>(run,"CurrentRoom")
                    .GetComponentsInChildren<MonoBehaviour>(true).Single(c=>c&&c.GetType().Name=="RoomOpening"&&
                        c.name==side.ToString());
                void VerifySkin(Component opening,string style)
                {
                    var door=Prop<Component>(opening,"Door");
                    var filters=door.GetComponentsInChildren<MeshFilter>(true);
                    var leaf=filters.Single(x=>x.name is "Door Mesh" or "DoorCut Mesh");
                    string suffix=leaf.name=="DoorCut Mesh"?"Cut":"";
                    var frame=filters.Single(x=>x.name=="DoorFrame"+suffix+" Mesh");
                    foreach(var part in new[]{(name:"Leaf",filter:leaf),(name:"Frame",filter:frame)})
                    {
                        var resource=Resources.Load<GameObject>($"ChildhoodIDoors/{style}/{part.name}{suffix}");
                        Assert.That(resource,Is.Not.Null);
                        var expected=resource.GetComponentInChildren<MeshFilter>(true);
                        Assert.That(part.filter.sharedMesh,Is.SameAs(expected.sharedMesh),
                            $"{Current.Template.Identifier} {opening.name}: {style} {part.name}{suffix}");
                        CollectionAssert.AreEqual(expected.GetComponent<MeshRenderer>().sharedMaterials,
                            part.filter.GetComponent<MeshRenderer>().sharedMaterials);
                    }
                }
                foreach(var side in sides)
                    if(layout.TryGetNeighbor(source,side,out var neighbor))
                    {
                        var opening=Opening(side);
                        VerifySkin(opening,Style(layout,source,neighbor));
                        if(Hidden(layout,neighbor))
                        {
                            Assert.That(Prop<bool>(opening,"HasDoor"),Is.False,
                                "An unrevealed secret or Wrong Door stays a wall, not a visible door.");
                            Assert.That(Prop<Component>(opening,"Door").gameObject.activeInHierarchy,Is.False);
                            testedHidden=true;
                        }
                    }
                var special=Opening(candidate.side);
                Assert.That(Prop<bool>(special,"HasDoor"),Is.True);
                var door=Prop<Component>(special,"Door");
                var hinge=(BoxCollider)door.GetType().GetProperty("Leaf",f).GetValue(door);
                var indicator=(GameObject)door.GetType().GetField("lockIndicator",f).GetValue(door);
                var size=hinge.size; var center=hinge.center; var pivot=hinge.transform.localPosition;
                bool Passable()=>(bool)door.GetType().GetProperty("Passable",f).GetValue(door);
                Vector3 at=special.transform.TransformPoint(new Vector3(0,.03f,-1.25f));
                if(Progress(Current)=="Active")
                {
                    yield return WaitFor(()=>indicator.activeSelf);
                    Assert.That(Passable(),Is.False);
                    Place(at);
                    Physics.SyncTransforms();
                    var body=player.GetComponent<CharacterController>();
                    var contact=body.Move(special.transform.TransformVector(new Vector3(0,0,1.65f)));
                    Assert.That((contact&CollisionFlags.Sides)!=0,Is.True,"The closed leaf still blocks Adam.");
                    Assert.That(special.transform.InverseTransformPoint(player.transform.position).z,Is.LessThan(0f));
                    Place(special.transform.TransformPoint(new Vector3(0,.03f,-2.05f)));
                    testedBlock=true;
                }
                yield return ClearCombat();
                yield return WaitFor(Passable);
                Assert.That(indicator.activeSelf,Is.False);
                Assert.That(hinge.size,Is.EqualTo(size));
                Assert.That(hinge.center,Is.EqualTo(center));
                Assert.That(hinge.transform.localPosition,Is.EqualTo(pivot));
                Place(at);
                yield return WalkTo(special.transform.TransformPoint(new Vector3(0,.03f,.25f)),()=>Current==destination);
                Assert.That(Current,Is.SameAs(destination));
                yield return new WaitForSecondsRealtime(1.3f);
                var reverse=Opening(FloorGrid.Opposite(candidate.side));
                Assert.That(Prop<bool>(reverse,"HasDoor"),Is.True);
                VerifySkin(reverse,Style(layout,destination,source));
                Assert.That(CallPrivate(Prop<Component>(reverse,"Door"),"ClearsArrival",player.transform.position),
                    Is.EqualTo(true),"The actual reverse entrance clears its original swing.");
                Debug.Log($"FP_CAMPAIGN_SHARED_DOOR floor={floor} seed={candidate.seed} kind={kind} side={candidate.side}");
                if(pad!=null) InputSystem.RemoveDevice(pad);
                pad=null;
            }
            Assert.That(testedBlock,Is.True,"At least one actual combat closure on this floor.");
            Assert.That(testedHidden,Is.True,"At least one actual concealed branch on this floor.");
        }
#endif

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [UnityTest, Timeout(60000)]
        public IEnumerator ChildhoodIIApprovedFootprintPhysicallyStopsAdamInLiveRoom()
        {
            SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);yield return OpenPreview(1,false);
            var room=layout.Rooms.First(r=>r.Template.Identifier=="ch2-landing");if(Current!=room){var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>(room.Exits&x)!=0);CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));}yield return new WaitForSecondsRealtime(1.3f);Assert.That(Current,Is.SameAs(room));
            var root=Prop<Component>(run,"CurrentRoom").gameObject;var radiator=root.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Accordion radiator"&&t.Find("Stationary furniture footprint"));var box=radiator.Find("Stationary furniture footprint").GetComponent<BoxCollider>();Assert.That(box&&box.enabled&&!box.isTrigger,Is.True);Physics.SyncTransforms();var body=player.GetComponent<CharacterController>();Assert.That(body,Is.Not.Null);
            var approach=Vector3.back;var at=box.bounds.center+approach*(box.bounds.extents.z+.8f);at.y=player.transform.position.y;Place(at);Physics.SyncTransforms();
            var before=player.transform.position;var hit=body.Move(-approach*1.8f);var after=player.transform.position;Assert.That((hit&CollisionFlags.Sides)!=0,Is.True,"actual Adam controller must hit the new solid body");Assert.That(after.z,Is.LessThan(box.bounds.min.z+.02f),"Adam cannot traverse radiator footprint");Assert.That((after-before).magnitude,Is.LessThan(1.8f));
        }
#endif
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [UnityTest, Timeout(240000)]
        public IEnumerator ChildhoodIIRelocatedSolidPropsBlockActualAdamController()
        {
            // Verify the four authored replacements against the actual player capsule in their real room layouts.
            var variants=new[]{
                (room:"ch2-stretched-hall",shape:false,label:"long-hall",body:"Accordion radiator", next:new Vector3(5.08f,0f,3.55f),nextYaw:0f),
                (room:"ch2-stretched-hall",shape:true,label:"shaped-hall",body:"Accordion radiator", next:new Vector3(4.70f,0f,2.42f),nextYaw:0f),
                (room:"ch2-empty-stage",shape:false,label:"empty-stage",body:"Collapsed row of benches", next:new Vector3(-6.52f,.29f,-5.07f),nextYaw:28f),
                (room:"ch2-crooked-clockwall",shape:false,label:"clock-room",body:"Accordion radiator", next:new Vector3(-5.05f,0f,-5.20f),nextYaw:180f)
            };
            const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance|
                System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
            var config=Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            foreach(var variant in variants)
            {
                int seed=Enumerable.Range(1,512).First(value=>
                {
                    var plan=FloorGenerator.Generate(config,value,t=>t.Identifier is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited",
                        FloorModifier.None,true).WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
                    return plan.Rooms.Any(r=>r.Template.Identifier==variant.room&&
                        plan.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
                });
                SessionState.SetInt("FamilyPortrait.FloorPreview.CampaignFloor",1);
                yield return OpenPreview(seed,false);
                var room=layout.Rooms.First(r=>r.Template.Identifier==variant.room&&
                    layout.SpecialRooms.KindFor(r.Id)==ChildhoodIISpecialRoomKind.None);
                // Review both distinct original variants. Their real selector/shape shell,
                // renderer/collider generation and room-entry path remain in use.
                CallPrivate(session,"DiscardEnvironmentWarmup");
                session.GetType().GetField("roomFormatVersion",f).SetValue(session,
                    variant.shape?RoomFormatPlan.ShapeVersion:RoomFormatPlan.CurrentVersion);
                var formats=(RoomFormat[])session.GetType().GetField("roomFormats",f).GetValue(session);
                formats[room.Id]=RoomFormat.Standard;
                var side=Enumerable.Range(0,4).Select(FloorGrid.Direction).First(x=>
                    layout.TryGetNeighbor(room,x,out var other)&&other.Kind!=RoomKind.Secret);
                CallPrivate(session,"Enter",room,FloorGrid.Opposite(side));
                Assert.That(Current,Is.SameAs(room));
                if(room.Kind==RoomKind.Combat)yield return ClearCombat();
                yield return new WaitForSecondsRealtime(1.35f);
                var current=Prop<Component>(run,"CurrentRoom");
                var prop=current.transform.GetComponentsInChildren<Transform>(true).Single(x=>x.name==variant.body&&
                    (x.localPosition-variant.next).sqrMagnitude<.0001f);
                Assert.That(Quaternion.Angle(prop.localRotation,Quaternion.Euler(0,variant.nextYaw,0)),Is.LessThan(.1f));
                var box=prop.Find("Stationary furniture footprint").GetComponent<BoxCollider>();
                Assert.That(box.enabled&&!box.isTrigger,Is.True);
                var body=player.GetComponent<CharacterController>();
                var initially=player.transform.position;
                int solid=LayerMask.GetMask("EnvironmentSolid");
                Vector2 dimensions=(Vector2)CallPrivate(session,"RoomDimensions",room);
                Physics.SyncTransforms();

                // An arbitrary inward heading can slide along the thin radiator and
                // legitimately round its end. Test a centered normal to each actual
                // oriented collider face, not a dot against its world AABB.
                Vector3 center=box.transform.TransformPoint(box.center);
                Vector3 towardRoom=Vector3.ProjectOnPlane(current.transform.position-center,Vector3.up).normalized;
                if(towardRoom.sqrMagnitude<.01f)towardRoom=Vector3.forward;
                var boxScale=box.transform.lossyScale;
                float hx=Mathf.Abs(box.size.x*boxScale.x)*.5f,hz=Mathf.Abs(box.size.z*boxScale.z)*.5f;
                Assert.That(Vector3.Dot(box.transform.up,Vector3.up),Is.GreaterThan(.999f),variant.label+" upright body");
                Vector3 x=box.transform.right,z=box.transform.forward;
                var faces=new[]{(normal:x,extent:hx,across:hz),(normal:-x,extent:hx,across:hz),
                    (normal:z,extent:hz,across:hx),(normal:-z,extent:hz,across:hx)}
                    .OrderByDescending(face=>Vector3.Dot(face.normal,towardRoom)).ToArray();
                var bodyScale=body.transform.lossyScale;
                float scale=Mathf.Max(Mathf.Abs(bodyScale.x),Mathf.Abs(bodyScale.z));
                float radius=body.radius*scale,height=body.height*Mathf.Abs(bodyScale.y);
                float axis=Mathf.Max(0,height*.5f-radius);
                // Only the controller's documented skin allowance and 12mm
                // query tolerance are removed. A genuine body intersection
                // beyond the skin fails on every step, regardless of heading.
                float coreRadius=radius-body.skinWidth*scale-.012f;
                Assert.That(coreRadius,Is.GreaterThan(.05f));
                bool collisionChecked=false;
                // The last bench is close to a wall and three other benches.
                // Camera-safe .70m margins are not the physical capsule margin;
                // only this tight row needs extra exact face approaches.
                bool tightBench=variant.label=="empty-stage";
                int skippedFree=0,skippedLane=0,skippedHit=0,skippedNormal=0;
                string lastHit="none";
                foreach(var face in faces)
                {
                    Vector3 direction=face.normal;
                    Vector3 tangent=Vector3.Cross(Vector3.up,direction).normalized;
                    var offsets=tightBench?new[]{0f,.20f,-.20f,.45f,-.45f,.60f,-.60f}:new[]{0f};
                    var margins=tightBench?new[]{.72f,.52f,.32f,.18f,.10f,.06f,.035f}:new[]{.72f,.52f,.32f,.18f};
                    foreach(var approach in offsets.SelectMany(fraction=>margins.Select(margin=>
                        (offset:face.across*fraction,margin:margin))))
                    {
                        Vector3 start=center+direction*(face.extent+radius+approach.margin)+tangent*approach.offset;
                        Vector3 offset=body.transform.TransformVector(body.center);
                        start.x-=offset.x;start.z-=offset.z;start.y=initially.y;
                        Vector3 mid=start+offset;
                        if(tightBench)
                        {
                            Vector3 local=current.transform.InverseTransformPoint(start);
                            if(Mathf.Abs(local.x)>dimensions.x*.5f-radius-.035f||
                                Mathf.Abs(local.z)>dimensions.y*.5f-radius-.035f||
                                Physics.CheckCapsule(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.98f,
                                    solid,QueryTriggerInteraction.Ignore))
                            {skippedFree++;continue;}
                            // Prove the starting capsule is connected to open room
                            // space, not teleported into a pocket behind the row.
                            var lanes=new[]{towardRoom,Quaternion.Euler(0,35,0)*towardRoom,
                                Quaternion.Euler(0,-35,0)*towardRoom,direction};
                            if(!lanes.Any(lane=>Vector3.Dot(lane,towardRoom)>.30f&&
                                !Physics.CapsuleCast(mid+Vector3.up*axis,mid-Vector3.up*axis,
                                    radius*.96f,lane,.65f,solid,QueryTriggerInteraction.Ignore)))
                            {skippedLane++;continue;}
                        }
                        else if(!Free(start)){skippedFree++;continue;}
                        var hits=Physics.CapsuleCastAll(mid+Vector3.up*axis,mid-Vector3.up*axis,
                            radius*.95f,-direction,approach.margin+radius+2*face.extent+.55f,
                            solid,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray();
                        if(hits.Length==0||hits[0].collider!=box)
                        {
                            skippedHit++;
                            lastHit=hits.Length==0?"none":hits[0].collider.transform.parent?.name+"/"+hits[0].collider.name;
                            continue;
                        }
                        if(Vector3.Dot(hits[0].normal,direction)<.90f){skippedNormal++;continue;}
                        // First hit must be the exact collider, squarely on this face.
                        Place(start);
                        Physics.SyncTransforms();
                        bool centered=true,contact=false;
                        int contactStep=-1, pushes=0;
                        float largestDrift=0,closestGap=float.PositiveInfinity;
                        for(int step=0;step<40;step++)
                        {
                            var flags=body.Move(-direction*.055f);
                            Physics.SyncTransforms();
                            Vector3 actual=body.transform.TransformPoint(body.center);
                            float gap=Vector3.Dot(actual-center,direction)-face.extent;
                            float drift=Mathf.Abs(Vector3.Dot(actual-center,tangent)-approach.offset);
                            largestDrift=Mathf.Max(largestDrift,drift);
                            closestGap=Mathf.Min(closestGap,gap);
                            Assert.That(Physics.OverlapCapsule(actual+Vector3.up*axis,
                                actual-Vector3.up*axis,coreRadius,solid,QueryTriggerInteraction.Ignore)
                                .Any(hit=>hit==box),Is.False,
                                $"{variant.label} controller penetrated solid body at normal={direction} step={step} gap={gap:F3} drift={drift:F3}");
                            // A legitimate slide around an end cannot provide a
                            // centered face-block proof. Retry another face, but
                            // never ignore the sampled penetration assertion.
                            float centerBand=tightBench?Mathf.Min(.08f,(face.across-Mathf.Abs(approach.offset))*.45f):
                                Mathf.Min(.08f,face.across*.60f);
                            if(drift>centerBand){centered=false;break;}
                            Assert.That(gap,Is.GreaterThanOrEqualTo(coreRadius-.012f),
                                $"{variant.label} crossed the centered collider face at step={step}, gap={gap:F3}, drift={drift:F3}, normal={direction}");
                            if((flags&CollisionFlags.Sides)!=0&&gap<=radius+.09f)
                            {
                                if(!contact){contact=true;contactStep=step;}
                                else pushes++;
                            }
                            if(contact&&pushes>=8)break; // continued direct pushes after first contact
                        }
                        Debug.Log($"FP_CH2_RELOCATION_PHYSICS {variant.label} normal={direction} faceHalf={face.extent:F3} " +
                            $"offset={approach.offset:F3} margin={approach.margin:F3} initialCast={hits[0].distance:F3} contactStep={contactStep} pushes={pushes} " +
                            $"minGap={closestGap:F3} coreRadius={coreRadius:F3} drift={largestDrift:F3}");
                        if(!centered||!contact||pushes<8)continue;
                        collisionChecked=true;break;
                    }
                    if(collisionChecked)break;
                }
                Debug.Log($"FP_CH2_RELOCATION_APPROACHES {variant.label} freeReject={skippedFree} " +
                    $"laneReject={skippedLane} firstHitReject={skippedHit} normalReject={skippedNormal} lastHit={lastHit}");
                Assert.That(collisionChecked,Is.True,variant.label+" no centered physical face contact with eight blocked pushes");
                Debug.Log($"FP_CH2_PROPOSED_RELOCATION {variant.label} seed={seed} physical controller passed");
                if(pad!=null)InputSystem.RemoveDevice(pad);
                pad=null;

                bool Free(Vector3 point)
                {
                    Vector3 local=current.transform.InverseTransformPoint(point);
                    if(Mathf.Abs(local.x)>dimensions.x*.5f-.70f||Mathf.Abs(local.z)>dimensions.y*.5f-.70f)return false;
                    if(variant.shape&&RoomTemplate.IsShapeVoid(local,room.Template.ShapeCutouts,body.radius+.10f))return false;
                    Vector3 mid=point+body.transform.TransformVector(body.center);
                    float axis=Mathf.Max(0,body.height*.5f-body.radius);
                    return !Physics.CheckCapsule(mid+Vector3.up*axis,mid-Vector3.up*axis,
                        body.radius*.95f,solid,QueryTriggerInteraction.Ignore);
                }
            }
        }
#endif

        private IEnumerator OpenPreview(int seed, bool legacy = true, int encounterVersion = -1)
        {
            SessionState.SetInt(EncounterVersionKey, encounterVersion);
            SessionState.SetInt(SeedKey, seed);
            UnityEditor.SessionState.SetInt(FamilyPortrait.Floors.FloorModifierRules.PreviewOverrideKey, 0);
            UnityEditor.SessionState.SetBool(FamilyPortrait.Floors.RoomFormatPlan.PreviewLegacyKey, legacy);
            SessionState.SetBool(HasSeed, true);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Bind();
        }

        private void Bind()
        {
            run = Find("FamilyPortrait.Childhood.Stage02Run");
            session = Prop<Component>(run, "Floor");
            Assert.That(session, Is.Not.Null, "The preview initialized a generated floor.");
            player = Prop<Component>(run, "Player");
            layout = Prop<FloorLayout>(session, "Layout");
        }

        private FloorRoom Current => Prop<FloorRoom>(session, "Current");
        private bool Visible(FloorRoom room) => (bool)Call(session, "IsVisible", room);
        private string Progress(FloorRoom room) => Call(session, "Status", room).ToString();

        private IEnumerable<string> DoorStates() => Prop<Component>(run, "CurrentRoom")
            .GetComponentsInChildren<MonoBehaviour>().Where(source => source.GetType().Name == "RoomDoor")
            .Select(source => source.GetType().GetProperty("State").GetValue(source).ToString());

        private IEnumerator ClearCombat()
        {
            if (Progress(Current) != "Active")
                yield break;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (Progress(Current) == "Active" && Time.realtimeSinceStartup < deadline)
            {
                var combat = Prop<Component>(run, "CurrentRoom");
                foreach (MonoBehaviour enemy in combat.GetComponentsInChildren<MonoBehaviour>()
                    .Where(source => source.GetType().Name == "Stage02Enemy" &&
                        Prop<object>(source, "CurrentState").ToString() != "Death"))
                    Call(Prop<Component>(enemy, "EnemyHealth"), "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
                yield return null;
            }
            Assert.That(Progress(Current), Is.EqualTo("Cleared"));
        }

        private IEnumerator Cross(RoomExits side, FloorRoom expected)
        {
            yield return new WaitForSeconds(.64f);
            MoveToThreshold(side);
            yield return WaitFor(() => Current == expected);
        }

        private void MoveToThreshold(RoomExits side)
        {
            if (Current.Kind == RoomKind.Start)
            {
                Place(new Vector3(8.48f, .02f, -.1f));
                return;
            }

            Vector2Int direction = FloorGrid.Offset(side);
            Vector2 size = Current.Template.RoomSize;
            Vector3 center = Prop<Component>(run, "CurrentRoom").transform.position;
            Place(center + new Vector3(direction.x * (size.x * .5f - .17f), .02f,
                direction.y * (size.y * .5f - .17f)));
        }

        private void Place(Vector3 point)
        {
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position = point;
            capsule.enabled = true;
        }

        private IEnumerator WalkTo(Vector3 point, Func<bool> crossed = null)
        {
            yield return WaitFor(() =>
            {
                Vector3 delta = point - player.transform.position;
                if (crossed?.Invoke() == true || new Vector2(delta.x, delta.z).sqrMagnitude <= .035f)
                    return true;
                var direction = new Vector2(Mathf.Abs(delta.x) > .09f ? Mathf.Sign(delta.x) : 0f,
                    Mathf.Abs(delta.z) > .09f ? Mathf.Sign(delta.z) : 0f);
                Send(new GamepadState { leftStick = direction.normalized });
                return false;
            });
            Send(default);
            yield return null;
        }

        private IEnumerable<(RoomExits side, FloorRoom room)> Path(FloorRoom from, FloorRoom to, bool mandatoryOnly = false)
        {
            var queue = new Queue<FloorRoom>();
            var came = new Dictionary<FloorRoom, (FloorRoom parent, RoomExits side)> { [from] = default };
            queue.Enqueue(from);
            while (!came.ContainsKey(to) && queue.TryDequeue(out var room))
                for (int i = 0; i < 4; i++)
                {
                    RoomExits side = FloorGrid.Direction(i);
                    if (layout.TryGetNeighbor(room, side, out var next) && next.Kind != RoomKind.Secret &&
                        (!mandatoryOnly || layout.Routes.SecretShortcut?.Includes(room.Id, next.Id) != true) &&
                        (!mandatoryOnly || next.Kind is RoomKind.Start or RoomKind.Combat or RoomKind.Treasure or
                            RoomKind.Shop or RoomKind.Boss) &&
                        came.TryAdd(next, (room, side)))
                        queue.Enqueue(next);
                }
            if (mandatoryOnly && !came.ContainsKey(to))
                return Array.Empty<(RoomExits, FloorRoom)>();
            Assert.That(came.ContainsKey(to), Is.True);
            var reversed = new Stack<(RoomExits, FloorRoom)>();
            for (var room = to; room != from; room = came[room].parent)
                reversed.Push((came[room].side, room));
            return reversed;
        }

        private IEnumerator Tap(GamepadButton button)
        {
            Send(new GamepadState(button));
            yield return new WaitForSecondsRealtime(.06f);
            Send(default);
            yield return new WaitForSecondsRealtime(.08f);
        }

        private void Send(GamepadState state)
        {
            pad.MakeCurrent();
            InputSystem.QueueStateEvent(pad, state);
        }

        private static IEnumerator WaitFor(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 6f;
            while (!done() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(done(), Is.True, "Timed out waiting for the preview.");
        }

        private static Component Find(string name) =>
            (Component)Object.FindFirstObjectByType(Type.GetType(name + ", Assembly-CSharp", true));

        private static T Prop<T>(Component target, string name) =>
            (T)target.GetType().GetProperty(name).GetValue(target);

        private static object Call(Component target, string name, params object[] args) =>
            target.GetType().GetMethod(name).Invoke(target, args);
    }
}
#endif

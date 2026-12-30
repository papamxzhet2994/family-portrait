using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
#if UNITY_EDITOR
    // UnityTest resumes between Update (source pose) and LateUpdate (final acting and framing).
    // Only read the camera after both the album and the phone sensor have applied the shot.
    [DefaultExecutionOrder(32000)]
    internal sealed class AlbumFrameRecorder : MonoBehaviour
    {
        internal Action Capture;
        private void LateUpdate()
        {
            var next = Capture;
            Capture = null;
            next?.Invoke();
        }
    }
#endif

    public sealed partial class IntroCinematicPlayModeTests
    {
        private const string SaveOverride = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const string CaptureDirectory = "FP_INTRO_CAPTURE_DIR";
        private const string FullPlayback = "FP_INTRO_FULL_PLAYBACK";
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string directory, previous, priorReleaseOpening;
        private InputSettings.BackgroundBehavior background;
        private Gamepad pad;


#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator AlbumPresentsItsFirstPoseBeforeChildhoodSceneActivation()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            bool sawArrival = false, presented = false;
            void Observe(Scene scene, LoadSceneMode mode)
            {
                if (scene.name!="Childhood" || mode!=LoadSceneMode.Additive) return;
                sawArrival = true;
                var film = Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
                var picture = Find("FamilyPortrait.Cinematics.IntroPicture");
                presented = film && picture && picture.GetComponent<Camera>().isActiveAndEnabled &&
                    !string.IsNullOrEmpty((string)film.GetType().GetProperty("CurrentShot").GetValue(film));
            }
            SceneManager.sceneLoaded += Observe;
            try
            {
                yield return EnterThroughMainMenu();
                Assert.That(sawArrival, Is.True);
                Assert.That(presented, Is.True,
                    "The first shot must already be posed, framed and visible before Childhood activates.");
                var film = Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
                Assert.That(film, Is.Not.Null);
                var lines = (Array)film.GetType().GetField("lines", Instance).GetValue(film);
                int prepared = lines.Cast<UnityEngine.Object>().Count(line=>line);
                Assert.That(prepared, Is.LessThan((int)film.GetType().GetProperty("CueCount").GetValue(film)),
                    "Opening the intro must not decode every dialogue take.");
            }
            finally
            {
                SceneManager.sceneLoaded -= Observe;
            }
        }

        [UnityTest]
        public IEnumerator LegacyPhotoCueDoesNotLeaveTheVisibleFamilyInBindPose()
        {
            yield return EnterThroughMainMenu();
            PlayableDirector director=Director();
            director.timeUpdateMode=DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            director.time=63.05d; // photo.stand_together in Dialogue.ru-RU.json
            director.Evaluate();
            yield return null;
            var scene=director.gameObject.scene;
            var nodes=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach (string role in new[] {"Elena","Viktor","Sonya"})
            {
                Transform visual=nodes.Single(t=>t.name==role+" · visual");
                Assert.That(visual.gameObject.activeInHierarchy, Is.True, role);
                var appearance=visual.parent.GetComponents<Component>()
                    .Single(c=>c.GetType().FullName=="FamilyPortrait.Characters.FamilyAppearance");
                var track=(UnityEngine.Object)appearance.GetType().GetField("performance",Instance).GetValue(appearance);
                Assert.That(director.GetGenericBinding(track),Is.SameAs(visual.GetComponent<Animator>()),role);
                Assert.That(visual.Find($"{role}/{role}_Rig/Root/Hips"),Is.Not.Null,role+" must match the authored clip hierarchy");
                var source=Resources.Load<GameObject>(role=="Sonya" ? "FamilyAlbumCut/Portrait/SonyaPortrait" : "FamilyV42/"+role);
                Assert.That(source, Is.Not.Null, role);
                var rest=source.GetComponentsInChildren<Transform>(true);
                var posed=visual.GetComponentsInChildren<Transform>(true);
                float motion=0;
                foreach (string bone in new[] {"LeftArm","RightArm","LeftForeArm","RightForeArm"})
                    motion=Mathf.Max(motion,Quaternion.Angle(rest.Single(t=>t.name==bone).localRotation,
                        posed.Single(t=>t.name==bone).localRotation));
                Assert.That(motion,Is.GreaterThan(10f),role+" is still in the imported bind pose at the photo cue.");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AdultAdamUsesTheNewSkinAndSpeechShapesInOpeningAndGameplay()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            var filmType=film.GetType();
            filmType.GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=filmType.GetMethod("Seek");
            object Field(object obj,string n)=>obj.GetType().GetField(n,Instance).GetValue(obj);
            var acting=Field(film,"presentActing");
            var speechShapes=new[]{"Viseme_AH","Viseme_EE","Viseme_OH","Viseme_OO","Viseme_MBP","Viseme_FV"};
            SkinnedMeshRenderer Skin(string role)
            {
                var root=(Transform)Field(Field(acting,role),"Root");
                return root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Body");
            }
            var adults=new[]{"Adam","Hall","Room"}.Select(Skin).ToArray();
            foreach(var skin in adults)
            {
                Assert.That(skin.sharedMaterial.name,Is.EqualTo("Adam_Protagonist_Surface"));
                Assert.That(skin.bones.Any(b=>b && b.name=="Hand_RMiddle1"),Is.True,"Finger rig missing");
                Assert.That(speechShapes.All(n=>skin.sharedMesh.GetBlendShapeIndex(n)>=0),Is.True);
            }
            Assert.That(adults[0].sharedMesh,Is.SameAs(adults[1].sharedMesh));
            Assert.That(adults[0].sharedMesh,Is.SameAs(adults[2].sharedMesh));
            var dinner=adults[0];
            float Weight(string n)=>dinner.GetBlendShapeWeight(dinner.sharedMesh.GetBlendShapeIndex(n));
            var animated=new System.Collections.Generic.HashSet<string>();
            // Seek through the table scenes to prove shape changes come from the audio/cue
            // and not from a per-frame sine or a single jaw angle.
            for(float at=0;at<170;at+=.07f)
            {
                seek.Invoke(film,new object[]{at});
                foreach(var n in speechShapes)
                    if(Weight(n)>8f)animated.Add(n);
                if(animated.Count>=4)break;
            }
            Assert.That(animated.Count,Is.GreaterThanOrEqualTo(4));
            seek.Invoke(film,new object[]{0f});
            Assert.That(speechShapes.Sum(Weight),Is.EqualTo(0f).Within(.001f));
            // Exercise the same deterministic pose sampler as the three scenes, including seeks.
            var block = new MaterialPropertyBlock();
            var mapId = Shader.PropertyToID("_BaseMap");
            foreach (var (role, skin) in new[] { ("Adam", adults[0]), ("Hall", adults[1]), ("Room", adults[2]) })
            {
                object rig = Field(acting, role);
                var sampleFace = rig.GetType().GetMethod("Face", Instance);
                object noSpeech = Activator.CreateInstance(sampleFace.GetParameters()[6].ParameterType);
                void Sample(float t) => sampleFace.Invoke(rig, new object[] { t, 0f, .35f, 10f, 0f, 0f, noSpeech });
                Texture ActiveAtlas()
                {
                    skin.GetPropertyBlock(block);
                    return block.GetTexture(mapId) ?? skin.sharedMaterial.GetTexture(mapId);
                }

                Sample(10f);
                Assert.That(ActiveAtlas().name, Is.EqualTo("Closed"), role + " closes both eyes");
                Assert.That(skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex("Scream")), Is.GreaterThan(0f),
                    role + " can move his mouth while blinking");
                Sample(9.96f);
                Assert.That(ActiveAtlas().name, Is.EqualTo("First"), role + " has an intermediate lid pose");
                Sample(10.21f);
                Assert.That(ActiveAtlas(), Is.SameAs(skin.sharedMaterial.GetTexture(mapId)), role + " fully reopens");
            }

            seek.Invoke(film,new object[]{402.52f});
            var player=GameObject.Find("YoungManGameplay");
            Assert.That(player,Is.Not.Null);
            var play=player.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Body");
            Assert.That(play.sharedMaterial,Is.SameAs(adults[0].sharedMaterial));
            // Only the close-up rig has individual finger surfaces joined at the wrists.
            Assert.That(play.sharedMesh.GetIndexCount(0),Is.EqualTo(11816*3));
            Assert.That(adults[0].sharedMesh.GetIndexCount(0),Is.EqualTo(20064*3));
            foreach(var name in new[]{"Forearm_LBase","Forearm_LMid","Forearm_RBase","Forearm_RMid","Forearm_LHinge","Forearm_RHinge"})
                Assert.That(adults[0].bones.Any(b=>b && b.name==name),Is.True,name);
            Assert.That(speechShapes.All(n=>play.sharedMesh.GetBlendShapeIndex(n)>=0), Is.True,
                "Childhood.unity must not override the imported Adam skin");
            var gameplayMesh = play.sharedMesh;
            float duration = (float)filmType.GetProperty("FilmDuration").GetValue(film);
            seek.Invoke(film, new object[]{duration-.62f});
            filmType.GetMethod("SetPaused").Invoke(film,new object[]{false});
            yield return Until(GameplayReady,20f,"first controlled Adam frame");
            Assert.That(GameObject.Find("YoungManGameplay"), Is.SameAs(player));
            Assert.That(play.sharedMesh, Is.SameAs(gameplayMesh));
            Assert.That(play.sharedMaterial.name, Is.EqualTo("Adam_Protagonist_Surface"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator AlbumGripsStayOnPropsThroughLiftsAndSeeks()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            film.GetType().GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=film.GetType().GetMethod("Seek");
            void At(float seconds)=>seek.Invoke(film,new object[]{seconds});
            object Field(object obj,string name)=>obj.GetType().GetField(name,Instance).GetValue(obj);
            var cast=Field(film,"presentActing");
            Transform Prop(string name)=>(Transform)Field(cast,name);
            Transform Knuckle(string role,string arm)=>(Transform)Field(Field(Field(cast,role),arm),"middle");
            // Use metres, since the two imported phone shells have different transform scales.
            Vector3 Offset(Transform hand,Transform prop)=>Quaternion.Inverse(prop.rotation)*(hand.position-prop.position);

            var glasses=(Transform[])Field(cast,"glasses");
            var cup=Prop("Cup");
            var bottle=Prop("bottle");
            void Lift(string role,string arm,Transform prop,float start,float end,float radius,float height)
            {
                var grip=Knuckle(role,arm);
                At(start-.06f);
                var rest=prop.position;
                At(end+.06f);
                Assert.That(Vector3.Distance(rest,prop.position),Is.LessThan(.001f),role+" put down");
                float raised=0;
                for(int frame=Mathf.CeilToInt(start*24);frame<=end*24;frame++)
                {
                    At(frame/24f);
                    Vector3 p=Offset(grip,prop);
                    float gap=new Vector2(p.x,p.z).magnitude-radius;
                    if(gap<.006f || gap>.019f || Mathf.Abs(p.y-height)>.01f)
                        Assert.Fail($"{role} {prop.name} lost grip at frame {frame}: {p:F4}");
                    raised=Mathf.Max(raised,prop.position.y-rest.y);
                }
                Assert.That(raised,Is.GreaterThan(.16f),role+" lift");
            }
            Lift("Viktor","Left",bottle,1.27f,7.22f,.044f,.092f);
            Lift("Viktor","Right",cup,20.56f,26.87f,.036f,.051f);
            Lift("Elena","Left",glasses[0],22.17f,27.47f,.036f,.051f);
            Lift("Sonya","Left",glasses[1],22.54f,27.86f,.036f,.051f);
            Lift("Adam","Left",glasses[2],23.18f,28.26f,.036f,.051f);
            At(4.65f);
            var lip=bottle.position+bottle.up*(.354f*bottle.lossyScale.y);
            Assert.That(Vector3.ProjectOnPlane(lip-cup.position,Vector3.up).magnitude,Is.LessThan(.027f));
            Assert.That(lip.y,Is.GreaterThan(cup.position.y+.096f));
            foreach(var (role,arm,phone,start,end) in new[]{
                ("Adam","Right",Prop("Phone"),10.1f,21.6f),("Room","Left",Prop("Messages"),270.55f,283.2f)})
            {
                Transform joint=Knuckle(role,arm);
                At(start);
                var local=Offset(joint,phone);
                Assert.That(Mathf.Abs(local.z),Is.InRange(.009f,.026f));
                for(int i=0;i<=120;i++)
                {
                    float time=Mathf.Lerp(end,start,i/120f);
                    At(time);
                    if(!phone.gameObject.activeInHierarchy || Vector3.Distance(local,Offset(joint,phone))>.004f)
                        Assert.Fail($"{role} phone slipped at {time:F3}");
                }
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator AlbumDialogueReactsToPartnersAndResetsOnSeek()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            film.GetType().GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=film.GetType().GetMethod("Seek");
            void At(float seconds)=>seek.Invoke(film,new object[]{seconds});
            object Field(object obj,string n)=>obj.GetType().GetField(n,Instance).GetValue(obj);
            var cast=Field(film,"presentActing");
            Transform Bone(string role,string name)=>(Transform)Field(Field(cast,role),name);
            SkinnedMeshRenderer Part(string role,string part)=>Bone(role,"Root")
                .GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name.StartsWith(part));
            float Weight(SkinnedMeshRenderer skin,string key)
            {
                var index=skin.sharedMesh.GetBlendShapeIndex(key);
                Assert.That(index,Is.GreaterThanOrEqualTo(0),skin.name+" / "+key);
                return skin.GetBlendShapeWeight(index);
            }
            var sister=Part("Sonya","Anatomical");
            var brows=Part("Sonya","Eyebrows");
            var mother=Part("Elena","Anatomical");
            var father=Part("Viktor","Anatomical");
            var adam=Part("Adam","Body");
            var teeth=Part("Sonya","Teeth");
            float round=0,spread=0;
            for(int i=0;i<42;i++)
            {
                At(49.18f+i/24f);
                round=Mathf.Max(round,Weight(sister,"Album Round"));
                spread=Mathf.Max(spread,Weight(sister,"Album Spread"));
                Assert.That(Weight(teeth,"MouthOpen"),Is.EqualTo(Weight(sister,"MouthOpen")).Within(.001f));
            }
            Assert.That(round,Is.GreaterThan(4));
            Assert.That(spread,Is.GreaterThan(4));
            At(14.4f);
            Assert.That(Weight(sister,"Album Smile"),Is.GreaterThan(55));
            Assert.That(Weight(brows,"Album Lift"),Is.GreaterThan(50));
            At(17.2f);
            Assert.That(Weight(adam,"Mouth_Smile"),Is.GreaterThan(40),"Adam answers her tease");
            At(75.4f);
            Assert.That(Weight(sister,"Album Smile"),Is.Zero);
            Assert.That(Weight(brows,"Album Knit"),Is.GreaterThan(55));
            At(108.23f);
            Assert.That(Weight(father,"Album Lift"),Is.GreaterThan(60));
            var eye=Bone("Viktor","leftEye");
            var head=Bone("Viktor","Head");
            var contact=eye.up;
            Assert.That(Vector3.Angle(contact,Bone("Adam","Eyes").position-eye.position),Is.LessThan(17));
            At(110.51f);
            var gaze=eye.up;
            var facing=head.forward;
            At(110.69f);
            Assert.That(Vector3.Angle(gaze,eye.up),Is.GreaterThan(Vector3.Angle(facing,head.forward)+4),
                "Eyes leave Adam before the head turns");
            At(111.38f);
            Assert.That(eye.up.y,Is.LessThan(-.25f),"Viktor looks down at the glass");
            Assert.That(Weight(father,"Album Press"),Is.GreaterThan(50));
            At(130.9f);
            Assert.That(Weight(mother,"Album Knit"),Is.GreaterThan(60));
            At(135.85f);
            Assert.That(Weight(brows,"Album Concern"),Is.GreaterThan(60),"Silent listener");
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null &&
               (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic)!=0 &&
               adam.sharedMaterial.GetTexture("_BaseMap").width==2048)
            {
                var block=new MaterialPropertyBlock();
                adam.GetPropertyBlock(block);
                Assert.That(block.GetTexture("_BaseMap")?.name,Is.EqualTo("Adam gaze"));
            }
            At(242.8f);
            Assert.That(Weight(Part("Guest","Anatomical"),"Blink"),Is.GreaterThan(95));
            Assert.That(Weight(Part("Hall","Body"),"Blink"),Is.LessThan(20));
            At(243.6f);
            Assert.That(Weight(Part("Hall","Body"),"Blink"),Is.GreaterThan(95));
            At(108.23f);
            Assert.That(Vector3.Angle(eye.up,contact),Is.LessThan(.15f),"Seek restores fixation");
            Assert.That(Weight(father,"Album Concern"),Is.Zero);
            Assert.That(Weight(adam,"Mouth_Smile"),Is.Zero);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SonyaGlassRestsOnRealTableAndStaysInContactWithTheSkinnedHand()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            film.GetType().GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=film.GetType().GetMethod("Seek");
            void At(float seconds)=>seek.Invoke(film,new object[]{seconds});
            object Field(object obj,string name)=>obj.GetType().GetField(name,Instance).GetValue(obj);
            var cast=Field(film,"presentActing");
            var glasses=(Transform[])Field(cast,"glasses");
            var sonya=Field(cast,"Sonya");
            var left=Field(sonya,"Left");
            var wrist=(Transform)Field(left,"End");
            var skin=((Transform)Field(sonya,"Root")).GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(r=>r.name.StartsWith("Anatomical"));
            var glass=glasses[1];
            var crystal=glass.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name.StartsWith("Crystal__"));
            var table=GameObject.Find("Solid walnut tabletop").GetComponent<Renderer>();
            var cloth=GameObject.Find("Table cloth").GetComponent<MeshFilter>();
            // Test-only raycast of the actual rendered cloth mesh, rather than a
            // hard-coded .812 height or an AABB of the hanging fabric.
            var raySurface=cloth.gameObject.AddComponent<MeshCollider>();
            raySurface.sharedMesh=cloth.sharedMesh;
            var baked=new Mesh();
            try
            {
                At(.6f);
                Vector3 rest=glass.position;
                Bounds support=table.bounds;
                float baseRadius=.031f; // actual authored glass bottom circle, Details.py
                Assert.That(rest.x-baseRadius,Is.GreaterThan(support.min.x+.015f));
                Assert.That(rest.x+baseRadius,Is.LessThan(support.max.x-.015f));
                Assert.That(rest.z-baseRadius,Is.GreaterThan(support.min.z+.015f));
                Assert.That(rest.z+baseRadius,Is.LessThan(support.max.z-.015f));
                foreach(float mark in new[]{.6f,19.5f,22.45f,27.96f,29.4f,22.45f})
                {
                    At(mark);
                    Assert.That(Vector3.Distance(rest,glass.position),Is.LessThan(.001f),"rest / return / reverse seek "+mark);
                    Assert.That(Quaternion.Angle(Quaternion.identity,glass.rotation),Is.LessThan(.1f));
                    Physics.SyncTransforms();
                    float baseY=crystal.bounds.min.y;
                    foreach(Vector3 delta in new[]{Vector3.zero,Vector3.right*.022f,Vector3.left*.022f,Vector3.forward*.022f,Vector3.back*.022f})
                    {
                        var above=new Vector3(glass.position.x,baseY+.2f,glass.position.z)+delta;
                        Assert.That(raySurface.Raycast(new Ray(above,Vector3.down),out var hit,.30f),Is.True,"fabric below base at "+mark);
                        Debug.Log($"FP_SONYA_GLASS_TABLE {mark:F2} base={baseY:F5} cloth={hit.point.y:F5} delta={baseY-hit.point.y:F5}");
                        Assert.That(baseY-hit.point.y,Is.InRange(-.0025f,.004f),"base on actual cloth at "+mark);
                    }
                }
                // The old regression only inspected the middle joint. Sample the
                // actual deformed skin at different lift/hold/lower positions:
                // fingers must run along the glass, not merely pose near it.
                float raised=0;
                foreach(float mark in new[]{22.72f,23.02f,23.4f,24f,24.7f,25.4f,26.2f,26.92f,27.23f,27.6f})
                {
                    At(mark);
                    raised=Mathf.Max(raised,glass.position.y-rest.y);
                    Assert.That(crystal.bounds.min.y,Is.GreaterThan(cloth.GetComponent<Renderer>().bounds.max.y-.003f),"no table penetration at "+mark);
                    skin.BakeMesh(baked);
                    int contacts=0,deep=0;
                    float nearest=float.PositiveInfinity;
                    foreach(Vector3 vertex in baked.vertices)
                    {
                        // BakeMesh includes import scale, just as the threshold
                        // floor-contact regression does for this anatomical skin.
                        Vector3 world=skin.transform.position+skin.transform.rotation*vertex;
                        if(Vector3.Distance(world,wrist.position)>.18f)continue;
                        Vector3 p=Quaternion.Inverse(glass.rotation)*(world-glass.position);
                        if(p.y<.018f||p.y>.076f)continue;
                        float radius=Mathf.Lerp(.033f,.037f,Mathf.InverseLerp(.012f,.074f,p.y));
                        float offset=new Vector2(p.x,p.z).magnitude-radius;
                        nearest=Mathf.Min(nearest,Mathf.Abs(offset));
                        if(Mathf.Abs(offset)<=.0075f)contacts++;
                        if(offset<-.010f)deep++;
                    }
                    Debug.Log($"FP_SONYA_GLASS_SKIN {mark:F2} contacts={contacts} deep={deep} nearest={nearest:F4}");
                    Assert.That(contacts,Is.GreaterThanOrEqualTo(3),"actual skin meets glass side at "+mark);
                    Assert.That(deep,Is.Zero,"no finger/hand surface deeply through glass at "+mark);
                }
                Assert.That(raised,Is.GreaterThan(.16f));
                At(24f);Vector3 held=glass.position;Quaternion rotation=glass.rotation;
                At(29.4f);At(24f);
                Assert.That(Vector3.Distance(glass.position,held),Is.LessThan(.001f),"seek deterministic");
                Assert.That(Quaternion.Angle(glass.rotation,rotation),Is.LessThan(.1f));
            }
            finally { UnityEngine.Object.Destroy(raySurface);UnityEngine.Object.Destroy(baked); }
        }
        [UnityTest, Timeout(120000)]
        public IEnumerator CaptureSonyaGlassAtActualFilmCameraBeats()
        {
            string target=System.Environment.GetEnvironmentVariable("FP_SONYA_GLASS_CAPTURE_DIR");
            if(string.IsNullOrWhiteSpace(target)||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                Assert.Ignore("FP_SONYA_GLASS_CAPTURE_DIR and a real graphics device are required.");
            Directory.CreateDirectory(target);
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            var type=film.GetType();
            type.GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=type.GetMethod("Seek");
            var view=Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
            var cast=type.GetField("presentActing",Instance).GetValue(film);
            var glass=((Transform[])cast.GetType().GetField("glasses",Instance).GetValue(cast))[1];
            var crystal=glass.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name.StartsWith("Crystal__"));
            int visible=0;
            foreach(var (time,key) in new[]{(19.2f,"rest"),(22.2f,"before-lift"),(22.72f,"lift"),(23.4f,"peak"),
                (25.8f,"hold"),(26.65f,"before-lower"),(27.5f,"lower"),(28.05f,"land")})
            {
                seek.Invoke(film,new object[]{time});
                // A seek computes CPU bones immediately, but the animated
                // skin must pass through the normal player frame before GPU capture.
                yield return null;
                bool inView=GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(view),crystal.bounds);
                if(inView)visible++;
                string shot=(string)type.GetProperty("CurrentShot").GetValue(film);
                Debug.Log($"FP_SONYA_GLASS_VIEW {time:F2} {shot} visible={inView}");
                Capture(view,Path.Combine(target,$"{key}-{time.ToString("F2",CultureInfo.InvariantCulture)}.png"),null);
            }
            Assert.That(visible,Is.GreaterThanOrEqualTo(4),"Actual edited movie must show the glass across its toast.");
        }
        [UnityTest, Timeout(300000)]
        public IEnumerator SonyaPhotoHandReachesAdamsActualSleeveWithoutCrossingHerTorso()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            var type=film.GetType();
            type.GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=type.GetMethod("Seek");
            void At(float seconds)=>seek.Invoke(film,new object[]{seconds});
            object Field(object obj,string name)=>obj.GetType().GetField(name,Instance).GetValue(obj);
            var cast=Field(film,"presentActing");
            var sonya=Field(cast,"Sonya"); var adam=Field(cast,"Adam");
            var left=Field(sonya,"Left");var shoulder=Field(adam,"Right");
            Transform Bone(object rig,string n)=>(Transform)Field(rig,n);
            var wrist=Bone(left,"End");var elbow=Bone(left,"B");var upper=Bone(left,"A");
            var metacarpal=(Transform)Field(left,"middle");
            var adamArm=Bone(shoulder,"B");var adamElbow=Bone(shoulder,"End");
            var adamRoot=Bone(adam,"Root");var sonyaRoot=Bone(sonya,"Root");
            var joints=wrist.GetComponentsInChildren<Transform>().Where(b=>b.name.EndsWith("3")).ToArray();
            var feet=new[]{Bone(Field(sonya,"LeftLeg"),"End"),Bone(Field(sonya,"RightLeg"),"End")};
            var hips=Bone(sonya,"Hips");
            var shoes=sonyaRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name.StartsWith("Ivory sneakers"));
            var shoeMesh=new Mesh();
            var body=adamRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Body");
            var photoParts=sonyaRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var skin=sonyaRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name.StartsWith("Anatomical"));
            var hoodie=sonyaRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(r=>r.name.StartsWith("Relaxed zip hoodie")||r.name.StartsWith("Fisherman knit"));
            var rest=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("FamilyAlbumCut/Portrait/SonyaPortrait"));
            var torsoMesh=new Mesh();var skinMesh=new Mesh();var adamMesh=new Mesh();
            int[] torsoTriangles,palmVertices;
            Vector3 World(SkinnedMeshRenderer r,Vector3 v)=>r.transform.position+r.transform.rotation*v;
            try
            {
                // Independent neutral garment topology; select the torso, not the
                // sleeves for collision checks. Follow those same exact indices
                // on the visible deformed hoodie in all film poses.
                var neutralBones=rest.GetComponentsInChildren<Transform>(true).ToDictionary(b=>b.name);
                var neutralHoodie=rest.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name==hoodie.name);
                neutralHoodie.BakeMesh(torsoMesh);
                Vector3 l=neutralBones["LeftArm"].position,r=neutralBones["RightArm"].position;
                Vector3 middle=(l+r)*.5f,side=(r-l).normalized;
                float width=Vector3.Distance(l,r)*.53f;
                var mask=torsoMesh.vertices.Select(v=>World(neutralHoodie,v)).Select(v=>
                    v.y>=neutralBones["Hips"].position.y-.04f&&v.y<middle.y+.10f&&Mathf.Abs(Vector3.Dot(v-middle,side))<width).ToArray();
                var source=torsoMesh.triangles;
                torsoTriangles=Enumerable.Range(0,source.Length/3).Where(i=>mask[source[3*i]]&&mask[source[3*i+1]]&&mask[source[3*i+2]])
                    .SelectMany(i=>new[]{source[3*i],source[3*i+1],source[3*i+2]}).ToArray();
                Assert.That(torsoTriangles.Length,Is.GreaterThan(30));
                var neutralSkin=rest.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name==skin.name);
                neutralSkin.BakeMesh(skinMesh);
                var neutralWrist=neutralBones["LeftHand"];
                var axisHand=neutralBones["LeftHandMiddle3"].position-neutralWrist.position;
                var palm=skinMesh.vertices.Select((v,i)=>(point:World(neutralSkin,v),id:i)).Where(v=>
                    Vector3.Dot(v.point-neutralWrist.position,axisHand.normalized)>.015f&&
                    Vector3.Distance(v.point,neutralWrist.position)<axisHand.magnitude*1.3f).ToArray();
                Assert.That(palm.Length,Is.GreaterThan(15));
                palmVertices=new[]{neutralWrist.right,neutralWrist.up,neutralWrist.forward,axisHand.normalized}
                    .SelectMany(d=>new[]{d,-d}).Select(d=>palm.OrderByDescending(v=>Vector3.Dot(v.point-neutralWrist.position,d)).First().id).Distinct().ToArray();
                UnityEngine.Object.Destroy(rest);rest=null;

                // The visible left arm must approach smoothly, never pass through
                // her own trunk, and return on the release. Check joint angular
                // speed and actual torso triangle crossings throughout the cue.
                var crossings=new System.Collections.Generic.List<string>();
                  var previous=new Quaternion[3];Vector3 previousWrist=default;
                  var planted=new Vector3[2];Vector3 pelvis=default;
                  int maxArmCross=0,maxHandCross=0;float maxArmDepth=0,maxHandDepth=0;
                  float footDrift=0,pelvisDrift=0,minSole=99,maxSole=-99,maxWristAngle=0;
                for(int frame=0;frame<=260;frame++)
                {
                    float clock=193.5f+frame/12f;
                    At(clock);yield return null;
                    var rotations=new[]{upper.localRotation,elbow.localRotation,wrist.localRotation};
                    if(frame>0)
                    {
                        for(int i=0;i<3;i++)if(Quaternion.Angle(previous[i],rotations[i])>=44f)
                        {
                            string message=$"joint snap at {clock:F3} joint={i} angle={Quaternion.Angle(previous[i],rotations[i]):F2}";
                            Debug.Log("FP_SONYA_CROSS "+message);crossings.Add(message);
                        }
                        if(Vector3.Distance(previousWrist,wrist.position)>=.12f)
                        {
                            string message=$"hand teleport at {clock:F3} distance={Vector3.Distance(previousWrist,wrist.position):F3}";
                            Debug.Log("FP_SONYA_CROSS "+message);crossings.Add(message);
                        }
                    }
                    previous=rotations;previousWrist=wrist.position;
                    if(frame%3!=0)continue;
                      if(frame==0){planted[0]=feet[0].position;planted[1]=feet[1].position;pelvis=hips.position;}
                      for(int n=0;n<2;n++)footDrift=Mathf.Max(footDrift,Vector3.Distance(feet[n].position,planted[n]));
                      pelvisDrift=Mathf.Max(pelvisDrift,Vector3.Distance(hips.position,pelvis));
                      shoes.BakeMesh(shoeMesh);
                      float sole=shoeMesh.vertices.Min(v=>World(shoes,v).y);
                      minSole=Mathf.Min(minSole,sole);maxSole=Mathf.Max(maxSole,sole);
                      var inter=ActualPhotoArmCross(body,photoParts);
                      maxArmCross=Mathf.Max(maxArmCross,inter.sleeve);maxHandCross=Mathf.Max(maxHandCross,inter.hand);
                      maxArmDepth=Mathf.Max(maxArmDepth,inter.sleeveDepth);maxHandDepth=Mathf.Max(maxHandDepth,inter.handDepth);
                      if(inter.sleeve>0 || inter.hand>0 || inter.sleeveDepth>.004f || inter.handDepth>.004f)
                      {
                          string message=$"cross-body arm at {clock:F2}: sleeve={inter.sleeve}, hand={inter.hand}, sleeveDepth={inter.sleeveDepth:F4}, handDepth={inter.handDepth:F4}";
                          crossings.Add(message);Debug.Log("FP_PHOTO_FULL_ARM "+message);
                      }
                    hoodie.BakeMesh(torsoMesh);
                    var torso=torsoMesh.vertices.Select(v=>World(hoodie,v)).ToArray();
                    skin.BakeMesh(skinMesh);
                    var bakedSkin=skinMesh.vertices;
                    foreach(var (label,tip) in joints.Select(j=>(j.name,j.position)).Append(("elbow",elbow.position)).Concat(palmVertices.Select(i=>("palm-"+i,World(skin,bakedSkin[i])))))
                    {
                        for(int i=0;i<torsoTriangles.Length;i+=3)
                        {
                            var a=torso[torsoTriangles[i]]; var b=torso[torsoTriangles[i+1]];var c=torso[torsoTriangles[i+2]];
                            if(!PhotoSegmentCrosses(wrist.position,tip,a,b,c))continue;
                            var message=$"own torso crossed at {clock:F2} {label}: wrist={sonyaRoot.InverseTransformPoint(wrist.position).ToString("F3")} tip={sonyaRoot.InverseTransformPoint(tip).ToString("F3")} elbow={sonyaRoot.InverseTransformPoint(elbow.position).ToString("F3")} triangle={sonyaRoot.InverseTransformPoint((a+b+c)/3).ToString("F3")} id={i/3}";
                            Debug.Log("FP_SONYA_CROSS "+message);crossings.Add(message);break;
                        }
                    }
                }


                var holdIssues=new System.Collections.Generic.List<string>();
                Debug.Log($"FP_PHOTO_FULL_SWEEP armCross={maxArmCross} handCross={maxHandCross} armDepth={maxArmDepth:F4} handDepth={maxHandDepth:F4}");
                Debug.Log($"FP_SONYA_STANCE footDrift={footDrift:F4} pelvisDrift={pelvisDrift:F4} sole={minSole:F4}..{maxSole:F4}");
                if(footDrift>.020f||pelvisDrift>.010f||minSole<-.025f||maxSole>.055f)
                    holdIssues.Add("photo stance must retain planted shoes and steady hips");
                foreach(float clock in new[]{199.8f,202f,205f,207.8f,208.04f,209.05f})
                {
                    At(clock);yield return null;
                    body.BakeMesh(adamMesh);skin.BakeMesh(skinMesh);
                    var adamVertices=adamMesh.vertices.Select(v=>World(body,v)).ToArray();
                    var handVertices=skinMesh.vertices.Select(v=>World(skin,v)).Where(v=>
                        Vector3.Distance(v,wrist.position)<.135f&&Vector3.Dot(v-wrist.position,(metacarpal.position-wrist.position).normalized)>.006f).ToArray();
                    Vector3 axis=(adamElbow.position-adamArm.position).normalized;
                    Vector3 outward=Vector3.ProjectOnPlane(-Vector3.Cross(adamRoot.forward,Vector3.up)*.35f-adamRoot.forward*.94f,axis).normalized;
                    var triangles=adamMesh.triangles;
                    var sleeves=new System.Collections.Generic.List<int>();
                    for(int i=0;i<triangles.Length;i+=3)
                    {
                        Vector3 c=(adamVertices[triangles[i]]+adamVertices[triangles[i+1]]+adamVertices[triangles[i+2]])/3f;
                        float h=Vector3.Dot(c-adamArm.position,axis);
                        Vector3 radial=Vector3.ProjectOnPlane(c-adamArm.position,axis);
                        if(h<-.045f||h>.20f||radial.magnitude>.095f)continue;
                        sleeves.Add(triangles[i]);sleeves.Add(triangles[i+1]);sleeves.Add(triangles[i+2]);
                    }
                    Assert.That(sleeves.Count,Is.GreaterThan(12),"real elbow and forearm triangles");
                    float nearest=float.PositiveInfinity,maxDepth=0;int contacts=0;Vector3 nearestSkin=default,nearestCloth=default;
                    foreach(var vertex in handVertices)
                    {
                        Vector3 best=default;float bestDistance=float.PositiveInfinity;
                        for(int i=0;i<sleeves.Count;i+=3)
                        {
                            Vector3 hit=PhotoClosestTriangle(vertex,adamVertices[sleeves[i]],adamVertices[sleeves[i+1]],adamVertices[sleeves[i+2]]);
                            float d=(vertex-hit).sqrMagnitude;if(d<bestDistance){bestDistance=d;best=hit;}
                        }
                        float distance=Mathf.Sqrt(bestDistance);if(distance<nearest){nearest=distance;nearestSkin=vertex;nearestCloth=best;}
                        if(distance<.012f)contacts++;
                        if(distance<.05f)
                        {
                            Vector3 normal=Vector3.ProjectOnPlane(best-adamArm.position,axis).normalized;
                            maxDepth=Mathf.Max(maxDepth,-Vector3.Dot(vertex-best,normal));
                        }
                    }
                    float angle=Vector3.Angle(wrist.position-elbow.position,metacarpal.position-wrist.position);
                    maxWristAngle=Mathf.Max(maxWristAngle,angle);
                    Debug.Log($"FP_SONYA_PHOTO {clock:F2} contacts={contacts} nearest={nearest:F4} penetration={maxDepth:F4} wristAngle={angle:F1}");
                    var clothContact=Field(cast,"photoSleeve");
                    var runtimeOut=Vector3.ProjectOnPlane(-Vector3.Cross(adamRoot.forward,Vector3.up)*.35f-adamRoot.forward*.94f,axis).normalized;
                    var data=new object[]{body,adamArm.position+axis*.085f,runtimeOut,Vector3.zero,Vector3.zero};
                    bool anchorHit=(bool)clothContact.GetType().GetMethod("TryHit",Instance).Invoke(clothContact,data);
                    Vector3 correction=nearestCloth-nearestSkin, clothTarget=(Vector3)data[3];
                    Debug.Log($"FP_SONYA_HOLD {clock:F2} hit={anchorHit} target={clothTarget.ToString("F3")} knuckle={metacarpal.position.ToString("F3")} target-to-knuckle={Vector3.Distance(clothTarget,metacarpal.position):F3} correction={correction.ToString("F3")} along={Vector3.Dot(correction,axis):F3} out={Vector3.Dot(correction,outward):F3}");
                    var actual=ActualPhotoArmCross(body,photoParts);
                    float sideContact=Vector3.Dot(Vector3.ProjectOnPlane(nearestCloth-adamArm.position,axis),outward);
                    if(contacts<4||actual.sleeve>0||actual.hand>0||actual.sleeveDepth>.004f||actual.handDepth>.004f||sideContact<-.005f)
                        holdIssues.Add($"real forearm hold {clock:F2}: {contacts} contacts, actual crosses {actual.sleeve}/{actual.hand}, depth {actual.sleeveDepth:F4}/{actual.handDepth:F4}, side {sideContact:F4}");
                }
                Assert.That(crossings.Concat(holdIssues),Is.Empty,string.Join("\n",crossings.Concat(holdIssues).Take(20)));
                At(208.04f);Vector3 held=wrist.position;Quaternion heldRotation=wrist.rotation;
                At(214.9f);Assert.That(Vector3.Distance(wrist.position,adamArm.position),Is.GreaterThan(.17f),"hand releases forearm");
                At(208.04f);
                Assert.That(Vector3.Distance(held,wrist.position),Is.LessThan(.002f),"reversible seek position");
                Assert.That(Quaternion.Angle(heldRotation,wrist.rotation),Is.LessThan(.3f),"reversible seek orientation");
            }
            finally { if(rest)UnityEngine.Object.Destroy(rest);UnityEngine.Object.Destroy(torsoMesh);UnityEngine.Object.Destroy(skinMesh);UnityEngine.Object.Destroy(adamMesh);UnityEngine.Object.Destroy(shoeMesh); }
        }

        private static bool PhotoSegmentCrosses(Vector3 start,Vector3 end,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 d=end-start,u=b-a,v=c-a,p=Vector3.Cross(d,v);
            float det=Vector3.Dot(u,p);if(Mathf.Abs(det)<1e-10f)return false;
            Vector3 delta=start-a;float s=Vector3.Dot(delta,p)/det;if(s<0||s>1)return false;
            Vector3 q=Vector3.Cross(delta,u);float t=Vector3.Dot(d,q)/det;if(t<0||s+t>1)return false;
            float h=Vector3.Dot(v,q)/det;return h>.005f&&h<.995f;
        }

        private static Vector3 PhotoClosestTriangle(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 ab=b-a,ac=c-a,ap=p-a;float d1=Vector3.Dot(ab,ap),d2=Vector3.Dot(ac,ap);
            if(d1<=0&&d2<=0)return a;
            Vector3 bp=p-b;float d3=Vector3.Dot(ab,bp),d4=Vector3.Dot(ac,bp);
            if(d3>=0&&d4<=d3)return b;
            float vc=d1*d4-d3*d2;if(vc<=0&&d1>=0&&d3<=0)return a+ab*(d1/(d1-d3));
            Vector3 cp=p-c;float d5=Vector3.Dot(ab,cp),d6=Vector3.Dot(ac,cp);
            if(d6>=0&&d5<=d6)return c;
            float vb=d5*d2-d1*d6;if(vb<=0&&d2>=0&&d6<=0)return a+ac*(d2/(d2-d6));
            float va=d3*d6-d5*d4;if(va<=0&&d4-d3>=0&&d5-d6>=0)return b+(c-b)*((d4-d3)/((d4-d3)+(d5-d6)));
            float inv=1/(va+vb+vc);return a+ab*(vb*inv)+ac*(vc*inv);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CaptureSonyaPhotoGestureAtActualFilmCameraBeats()
        {
            string target=System.Environment.GetEnvironmentVariable("FP_SONYA_PHOTO_CAPTURE_DIR");
            if(string.IsNullOrWhiteSpace(target)||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                Assert.Ignore("FP_SONYA_PHOTO_CAPTURE_DIR and a real graphics device are required.");
            Directory.CreateDirectory(target);
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            var type=film.GetType();type.GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=type.GetMethod("Seek");var view=Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
            foreach(var (time,key) in new[]{(194.4f,"before"),(196.4f,"reach"),(199.9f,"contact"),(205.5f,"hold"),(207.8f,"portrait"),(208.04f,"shutter"),(211.5f,"release"),(214.7f,"rest")})
            {
                seek.Invoke(film,new object[]{time});yield return null;
                Capture(view,Path.Combine(target,$"{key}-{time.ToString("F2",CultureInfo.InvariantCulture)}.png"),null);
                var cast=type.GetField("presentActing",Instance).GetValue(film);
                object Field(object obj,string n)=>obj.GetType().GetField(n,Instance).GetValue(obj);
                var centre=(((Transform)Field(Field(Field(cast,"Sonya"),"Left"),"A")).position+
                    ((Transform)Field(Field(Field(cast,"Adam"),"Right"),"A")).position)*.5f+Vector3.down*.14f;
                PhotoDiagnostic(view,centre,new Vector3(-1.3f,.30f,-.85f),
                    Path.Combine(target,$"{key}-side-{time.ToString("F2",CultureInfo.InvariantCulture)}.png"));
                PhotoDiagnostic(view,centre,Vector3.up*.90f,
                    Path.Combine(target,$"{key}-top-{time.ToString("F2",CultureInfo.InvariantCulture)}.png"),true);
                if(key=="hold"||key=="shutter")
                {
                                        var sonyaRig=Field(cast,"Sonya");var adamRig=Field(cast,"Adam");
                    var sArm=Field(sonyaRig,"Left");var aArm=Field(adamRig,"Right");
                    Transform Bone(object limb,string n)=>(Transform)Field(limb,n);
                    Debug.Log($"FP_INNER_BONES {key}: sA={Bone(sArm,"A").position:F3} sB={Bone(sArm,"B").position:F3} sW={Bone(sArm,"End").position:F3} aA={Bone(aArm,"A").position:F3} aB={Bone(aArm,"B").position:F3} aW={Bone(aArm,"End").position:F3}");
                    var adamSkin=Bone(adamRig,"Root").GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Body");
                    var sonyaParts=Bone(sonyaRig,"Root").GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    var inter=ActualPhotoArmCross(adamSkin,sonyaParts);Debug.Log($"FP_INNER_HOLD {key}: sleeve={inter.sleeve} hand={inter.hand} depth={inter.sleeveDepth:F4}/{inter.handDepth:F4} gap={inter.handGap:F4}");
                                        var parentWrists=new System.Collections.Generic.List<Vector3>();
                    foreach(string actor in new[]{"Elena","Viktor"})foreach(string side in new[]{"Left","Right"})
                    {
                        var limb=Field(Field(cast,actor),side);var wristBone=Bone(limb,"End");var elbowBone=Bone(limb,"B");var middleBone=Bone(limb,"middle");
                        float angle=Vector3.Angle(wristBone.position-elbowBone.position,middleBone.position-wristBone.position);
                        Debug.Log($"FP_PARENT_WRIST {key} {actor} {side} angle={angle:F1}");
                        Assert.That(angle,Is.LessThan(15f),$"{actor} {side} wrist follows forearm");parentWrists.Add(wristBone.position);
                    }
                    var parentCentre=parentWrists.Aggregate(Vector3.zero,(a,b)=>a+b)/parentWrists.Count+Vector3.up*.03f;
                    PhotoDiagnostic(view,parentCentre,new Vector3(.10f,.62f,-1.0f),Path.Combine(target,$"{key}-parents-hands.png"),false,1280,720,.44f);
                    var hand=(Transform)Field(Field(Field(cast,"Sonya"),"Left"),"End");
                    var elbow=(Transform)Field(Field(Field(cast,"Adam"),"Right"),"B");
                    var wrist=(Transform)Field(Field(Field(cast,"Adam"),"Right"),"End");
                    var close=(hand.position+Vector3.Lerp(elbow.position,wrist.position,.36f))*.5f;
                    PhotoDiagnostic(view,close,new Vector3(-.65f,.14f,-.65f),Path.Combine(target,$"{key}-hand-side.png"),false,1280,720,.17f);
                    PhotoDiagnostic(view,close,new Vector3(.02f,.10f,-.70f),Path.Combine(target,$"{key}-hand-front.png"),false,1280,720,.17f);
                    PhotoDiagnostic(view,close,new Vector3(.28f,.42f,-.55f),Path.Combine(target,$"{key}-hand-top.png"),false,1280,720,.17f);
                }
            }
        }
        [UnityTest, Timeout(240000)]
        public IEnumerator CaptureSonyaForearmGestureMotion()
        {
            string target=System.Environment.GetEnvironmentVariable("FP_SONYA_FOREARM_VIDEO_DIR");
            if(string.IsNullOrWhiteSpace(target)||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                Assert.Ignore("FP_SONYA_FOREARM_VIDEO_DIR and native graphics required.");
            Directory.CreateDirectory(target);
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            var type=film.GetType();type.GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=type.GetMethod("Seek");var view=Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
            var cast=type.GetField("presentActing",Instance).GetValue(film);
            object Field(object obj,string n)=>obj.GetType().GetField(n,Instance).GetValue(obj);
            int frame=0;
            // Two continuous, real 12fps passages, cut across the motionless hold.
            foreach(var (start,count) in new[]{(195.5f,66),(208.3f,78)})
            for(int i=0;i<count;i++)
            {
                float time=start+i/12f;
                seek.Invoke(film,new object[]{time});yield return null;
                Capture(view,Path.Combine(target,$"film-{frame:D4}.png"),null,640,360);
                var centre=(((Transform)Field(Field(Field(cast,"Sonya"),"Left"),"A")).position+
                    ((Transform)Field(Field(Field(cast,"Adam"),"Right"),"A")).position)*.5f+Vector3.down*.24f;
                PhotoDiagnostic(view,centre,new Vector3(-1.3f,.30f,-.85f),Path.Combine(target,$"side-{frame:D4}.png"),false,640,360);
                frame++;
            }
        }
        // Independent, deformation-space cross-body collision check. Select
        // Sonya's working arm using imported skin weights, including the
        // entire hoodie sleeve/cuff and exposed hand. Test its real triangles
        // against the complete deformed AdultAdam body mesh, not bone lines.
        static (int sleeve,int hand,float sleeveDepth,float handDepth,float handGap) ActualPhotoArmCross(
            SkinnedMeshRenderer adam,SkinnedMeshRenderer[] sonya)
        {
            var bodyMesh=new Mesh();var armMesh=new Mesh();
            int sleeveCross=0,handCross=0;float sleeveDepth=0,handDepth=0,handGap=.075f;
            const float size=.045f;
            Vector3Int Cell(Vector3 p)=>Vector3Int.FloorToInt(p/size);
            Vector3 World(SkinnedMeshRenderer r,Vector3 v)=>r.transform.position+r.transform.rotation*v;
            try
            {
                adam.BakeMesh(bodyMesh);
                var bv=bodyMesh.vertices.Select(v=>World(adam,v)).ToArray();
                var bn=bodyMesh.normals.Select(v=>adam.transform.rotation*v).ToArray();
                var bt=bodyMesh.triangles;
                var grid=new System.Collections.Generic.Dictionary<Vector3Int,System.Collections.Generic.List<int>>();
                var stamp=new int[bt.Length/3];int query=0;
                for(int t=0;t<bt.Length;t+=3)
                {
                    Vector3 a=bv[bt[t]],b=bv[bt[t+1]],c=bv[bt[t+2]];
                    var lo=Cell(Vector3.Min(a,Vector3.Min(b,c)));
                    var hi=Cell(Vector3.Max(a,Vector3.Max(b,c)));
                    for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)for(int z=lo.z;z<=hi.z;z++)
                    {
                        var key=new Vector3Int(x,y,z);
                        if(!grid.TryGetValue(key,out var list))grid.Add(key,list=new System.Collections.Generic.List<int>());
                        list.Add(t/3);
                    }
                }
                // A nearest face normal alone is ambiguous at the open
                // cuffs of a shirt. Confirm any suspect vertex by three
                // independent parity rays through the complete body mesh.
                bool Inside(Vector3 p)
                {
                    var rays=new[]{new Vector3(1,.371f,.211f).normalized,
                        new Vector3(-.38f,.67f,.64f).normalized,new Vector3(.31f,-.23f,-.92f).normalized};
                    int votes=0;
                    foreach(var direction in rays)
                    {
                        var distances=new System.Collections.Generic.List<float>();
                        for(int t=0;t<bt.Length;t+=3)
                        {
                            var a=bv[bt[t]];var u=bv[bt[t+1]]-a;var v=bv[bt[t+2]]-a;
                            var cross=Vector3.Cross(direction,v);float det=Vector3.Dot(u,cross);
                            if(Mathf.Abs(det)<1e-10f)continue;
                            var delta=p-a;float s=Vector3.Dot(delta,cross)/det;
                            if(s<0||s>1)continue;
                            var q=Vector3.Cross(delta,u);float w=Vector3.Dot(direction,q)/det;
                            if(w<0||s+w>1)continue;
                            float d=Vector3.Dot(v,q)/det;if(d>.0005f)distances.Add(d);
                        }
                        distances.Sort();int count=0;float last=-99;
                        foreach(float d in distances)if(d-last>.0005f){count++;last=d;}
                        if((count&1)!=0)votes++;
                    }
                    return votes>=2;
                }
                var suspects=new System.Collections.Generic.List<(Vector3 p,float depth,bool hand)>();
                bool Meets(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 e,Vector3 f)=>
                    PhotoSegmentCrosses(a,b,d,e,f)||PhotoSegmentCrosses(b,c,d,e,f)||PhotoSegmentCrosses(c,a,d,e,f)||
                    PhotoSegmentCrosses(d,e,a,b,c)||PhotoSegmentCrosses(e,f,a,b,c)||PhotoSegmentCrosses(f,d,a,b,c);

                foreach(var part in sonya)
                {
                    bool clothing=part.name.StartsWith("Relaxed zip hoodie")||part.name.StartsWith("Fisherman knit");
                    if(!clothing&&!part.name.StartsWith("Anatomical"))continue;
                    var bones=part.bones;
                    bool ArmBone(string n)=>n.StartsWith("LeftArm")||n.StartsWith("LeftForeArm")||n.StartsWith("LeftHand")||
                        n.StartsWith("LeftElbow")||n.StartsWith("LeftWrist");
                    bool PalmBone(string n)=>n.StartsWith("LeftHand")||n.StartsWith("LeftWrist");
                    var mask=bones.Select(b=>b&&ArmBone(b.name)).ToArray();
                    var palm=bones.Select(b=>b&&PalmBone(b.name)).ToArray();
                    var weights=part.sharedMesh.boneWeights;
                    float Sum(BoneWeight w,bool[] use)=>
                        (use[w.boneIndex0]?w.weight0:0)+(use[w.boneIndex1]?w.weight1:0)+
                        (use[w.boneIndex2]?w.weight2:0)+(use[w.boneIndex3]?w.weight3:0);
                    var selected=weights.Select(w=>Sum(w,mask)>.18f).ToArray();
                    var isHand=weights.Select(w=>!clothing&&Sum(w,palm)>.60f).ToArray();
                    part.BakeMesh(armMesh);
                    var av=armMesh.vertices.Select(v=>World(part,v)).ToArray();
                    var at=armMesh.triangles;
                    for(int t=0;t<at.Length;t+=3)
                    {
                        int i=at[t],j=at[t+1],k=at[t+2];
                        if(!selected[i]&&!selected[j]&&!selected[k])continue;
                        Vector3 a=av[i],b=av[j],c=av[k];
                        var amin=Vector3.Min(a,Vector3.Min(b,c));var amax=Vector3.Max(a,Vector3.Max(b,c));
                        var lo=Cell(amin);var hi=Cell(amax);bool crossed=false;query++;
                        for(int x=lo.x;x<=hi.x&&!crossed;x++)for(int y=lo.y;y<=hi.y&&!crossed;y++)for(int z=lo.z;z<=hi.z&&!crossed;z++)
                        {
                            if(!grid.TryGetValue(new Vector3Int(x,y,z),out var list))continue;
                            foreach(int tri in list)
                            {
                                if(stamp[tri]==query)continue;stamp[tri]=query;
                                int n=tri*3;Vector3 d=bv[bt[n]],e=bv[bt[n+1]],f=bv[bt[n+2]];
                                var bmin=Vector3.Min(d,Vector3.Min(e,f));var bmax=Vector3.Max(d,Vector3.Max(e,f));
                                if(amin.x>bmax.x||amax.x<bmin.x||amin.y>bmax.y||amax.y<bmin.y||amin.z>bmax.z||amax.z<bmin.z)continue;
                                if(Meets(a,b,c,d,e,f)){crossed=true;break;}
                            }
                        }
                        if(crossed)
                        {
                            if(isHand[i]&&isHand[j]&&isHand[k])handCross++;
                            else sleeveCross++;
                        }
                    }
                    // Nearest oriented triangle adds a depth check for vertices
                    // wholly inside cloth, even if a small triangle does not
                    // intersect a surface edge. Limit to nearby geometry.
                    for(int i=0;i<av.Length;i++)
                    {
                        if(!selected[i])continue;
                        Vector3 p=av[i];var cell=Cell(p);float near=.075f*.075f,sign=0;query++;
                        for(int x=cell.x-2;x<=cell.x+2;x++)for(int y=cell.y-2;y<=cell.y+2;y++)for(int z=cell.z-2;z<=cell.z+2;z++)
                        {
                            if(!grid.TryGetValue(new Vector3Int(x,y,z),out var list))continue;
                            foreach(int tri in list)
                            {
                                if(stamp[tri]==query)continue;stamp[tri]=query;
                                int n=tri*3,ia=bt[n],ib=bt[n+1],ic=bt[n+2];
                                var a=bv[ia];var b=bv[ib];var c=bv[ic];
                                var q=PhotoClosestTriangle(p,a,b,c);float d=(q-p).sqrMagnitude;
                                if(d>=near)continue;
                                var normal=Vector3.Cross(b-a,c-a).normalized;
                                if(Vector3.Dot(normal,bn[ia]+bn[ib]+bn[ic])<0)normal=-normal;
                                near=d;sign=-Vector3.Dot(p-q,normal);
                            }
                        }
                        if(isHand[i])handGap=Mathf.Min(handGap,Mathf.Sqrt(near));
                        if(sign>.002f)suspects.Add((p,sign,isHand[i]));
                    }
                }
                // Highest candidate depth first; actual surface intersections
                // have already been checked exhaustively above.
                foreach(var candidate in suspects.Where(x=>!x.hand).OrderByDescending(x=>x.depth).Take(20))
                    if(Inside(candidate.p)){sleeveDepth=candidate.depth;break;}
                foreach(var candidate in suspects.Where(x=>x.hand).OrderByDescending(x=>x.depth).Take(20))
                    if(Inside(candidate.p)){handDepth=candidate.depth;break;}
            }
            finally{UnityEngine.Object.Destroy(bodyMesh);UnityEngine.Object.Destroy(armMesh);}
            return(sleeveCross,handCross,sleeveDepth,handDepth,handGap);
        }

        static void PhotoDiagnostic(Camera view,Vector3 centre,Vector3 from,string filename,bool above=false,int width=1280,int height=720,float sizeOverride=0)
        {
            var oldPosition=view.transform.position;var oldRotation=view.transform.rotation;
            bool oldOrtho=view.orthographic;float oldSize=view.orthographicSize,oldClip=view.nearClipPlane;
            try
            {
                view.transform.SetPositionAndRotation(centre+from,
                    Quaternion.LookRotation(-from,above?Vector3.forward:Vector3.up));
                view.orthographic=true;view.orthographicSize=sizeOverride>0?sizeOverride:above?.72f:.76f;view.nearClipPlane=.015f;
                Capture(view,filename,null,width,height);
            }
            finally
            {
                view.transform.SetPositionAndRotation(oldPosition,oldRotation);
                view.orthographic=oldOrtho;view.orthographicSize=oldSize;view.nearClipPlane=oldClip;
            }
        }

        // Sample the final actor poses, including the transitions between the old clips and IK.
        [UnityTest, Timeout(600000)]
        public IEnumerator AlbumMotionStaysWithinJointLimits()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            var type=film.GetType();
            type.GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=type.GetMethod("Seek");
            object Field(object obj,string n)=>obj.GetType().GetField(n,Instance).GetValue(obj);
            var acting=Field(film,"presentActing");
            var memory=Field(Field(film,"set"),"performance");
            var layers=Field(film,"sounds");
            var clips=(AudioClip[])Field(layers,"audio");
            Assert.That(clips,Has.None.EqualTo(null));
            foreach(string effect in new[]{"Key turns in lock","Lever return","Cup on saucer","Album leaf","Passing car behind glass"})
                Assert.That(clips.Any(c=>c.name==effect),Is.True,effect);
            var actors=new[]{"Adam","Elena","Sonya","Viktor","Hall","Guest","Room","boy","sister"};
            Transform Bone(object obj,string n)=>(Transform)Field(obj,n);
            var rigs=actors.Select(role=>
            {
                object rig=Field(char.IsLower(role[0])?memory:acting,role);
                var head=Bone(rig,"Head");
                var left=Field(rig,"Left");
                var right=Field(rig,"Right");
                var leftLeg=Field(rig,"LeftLeg");
                var rightLeg=Field(rig,"RightLeg");
                var joints=new[]{head,head.parent,Bone(left,"A"),Bone(left,"B"),Bone(left,"End"),
                    Bone(right,"A"),Bone(right,"B"),Bone(right,"End"),
                    Bone(leftLeg,"A"),Bone(leftLeg,"B"),Bone(leftLeg,"End"),
                    Bone(rightLeg,"A"),Bone(rightLeg,"B"),Bone(rightLeg,"End")};
                return (role,joints,leftFinger:Bone(left,"middle"),rightFinger:Bone(right,"middle"),
                    leftRest:(Quaternion)Field(left,"handRest"),rightRest:(Quaternion)Field(right,"handRest"),
                    leftAxis:(Vector3)Field(left,"fingersAxis"),rightAxis:(Vector3)Field(right,"fingersAxis"));
            }).ToArray();
            var elenaHips=Bone(Field(acting,"Elena"),"Hips");
            float memoryFloor=Mathf.Floor(((Vector3)Field(memory,"origin")).y);
            var previous=new Quaternion[actors.Length,rigs[0].joints.Length];
            var priorFrame=Enumerable.Repeat(-2,actors.Length).ToArray();
            float maxNeck=0,maxArm=0,maxLeg=0,maxWrist=0,maxTwist=0;
            float Bend(Transform hand,Transform finger)=>Vector3.Angle(hand.position-hand.parent.position,finger.position-hand.position);
            // Bend alone cannot detect a palm turned over about the forearm.
            float Twist(Transform hand,Transform finger,Quaternion rest,Vector3 fingerAxis)
            {
                var neutral=hand.parent.rotation*rest;
                var swing=Quaternion.FromToRotation(neutral*fingerAxis,finger.position-hand.position);
                return Quaternion.Angle(swing*neutral,hand.rotation);
            }
            var getMemory=type.GetProperty("CurrentMemory");
            for(int frame=0;frame<405*24;frame++)
            {
                float t=frame/24f;
                seek.Invoke(film,new object[]{t});
                int flashback=(int)getMemory.GetValue(film);
                for(int actor=0;actor<rigs.Length;actor++)
                {
                    bool visible=flashback!=0 ? actor==7||actor==8&&flashback==2 :
                        t<216.5f ? actor<4 : t<248.8f ? actor==4||actor==5 : actor==6;
                    if(!visible)continue;
                    var rig=rigs[actor];
                    var joints=rig.joints;
                    if(rig.role=="sister" && t>=248.8f && t<251.7f)
                    {
                        float planted=Mathf.Min(joints[10].position.y,joints[13].position.y)-memoryFloor;
                        if(Mathf.Abs(planted-.066f)>.005f)
                            Assert.Fail($"No planted shoe on the walk to the door at {t:F3}s (ankle {planted:F3}m)");
                    }
                    // Approximate the torso by a capsule and check along both forearms every frame.
                    if(rig.role=="Elena" && ((t>=38f&&t<=50f) || (t>=55f&&t<=60f) || (t>=150f&&t<=155f)))
                    {
                        var shoulders=(joints[2].position+joints[5].position)*.5f;
                        var spine=shoulders-elenaHips.position;
                        for(int arm=3;arm<=6;arm+=3)
                        for(int j=0;j<=4;j++)
                        {
                            var at=Vector3.Lerp(joints[arm].position,joints[arm+1].position,j*.25f);
                            var u=Mathf.Clamp01(Vector3.Dot(at-elenaHips.position,spine)/spine.sqrMagnitude);
                            var gap=Vector3.Distance(at,elenaHips.position+u*spine);
                            if(gap<.175f)
                                Assert.Fail($"Elena's {joints[arm].name} cuts through her torso at {t:F3}s (distance {gap:F3}m)");
                        }
                    }
                    for(int i=0;i<joints.Length;i++)
                    {
                        var q=joints[i].localRotation;
                        if(priorFrame[actor]==frame-1)
                        {
                            float delta=Quaternion.Angle(previous[actor,i],q);
                            if(i<2)maxNeck=Mathf.Max(maxNeck,delta);
                            else if(i<8)maxArm=Mathf.Max(maxArm,delta);
                            else maxLeg=Mathf.Max(maxLeg,delta);
                            if(!float.IsFinite(delta)||delta>(i<2?13:25))
                                Assert.Fail($"{rig.role} {joints[i].name} changed by {delta:F2} degrees at {t:F3}s");
                        }
                        previous[actor,i]=q;
                    }
                    priorFrame[actor]=frame;
                    float angle=Mathf.Max(Bend(joints[4],rig.leftFinger),Bend(joints[7],rig.rightFinger));
                    maxWrist=Mathf.Max(angle,maxWrist);
                    if(!float.IsFinite(angle)||angle>44)
                        Assert.Fail($"{rig.role} wrist bend {angle:F2} degrees at {t:F3}s");
                    float twist=Mathf.Max(Twist(joints[4],rig.leftFinger,rig.leftRest,rig.leftAxis),
                        Twist(joints[7],rig.rightFinger,rig.rightRest,rig.rightAxis));
                    maxTwist=Mathf.Max(twist,maxTwist);
                    if(!float.IsFinite(twist)||twist>18)
                        Assert.Fail($"{rig.role} wrist roll {twist:F2} degrees at {t:F3}s");
                    for(int i=3;i<joints.Length;i+=3)
                    {
                        float flex=Bend(joints[i],joints[i+1]);
                        if(!float.IsFinite(flex)||flex>(i<8?148:135))
                            Assert.Fail($"{rig.role} {joints[i].name} flexion {flex:F2} degrees at {t:F3}s");
                    }
                }
                if(frame%480==0)yield return null;
            }
            Debug.Log(FormattableString.Invariant($"FP_MOTION peak joint change at 24 fps: head/neck {maxNeck:F2}, arms {maxArm:F2}, legs {maxLeg:F2}, absolute wrist bend {maxWrist:F2}, roll {maxTwist:F2}"));
            seek.Invoke(film,new object[]{405.1f});
            type.GetMethod("SetPaused").Invoke(film,new object[]{false});
            yield return Until(GameplayReady,20f,"handoff after pose sampling");
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator AlbumReviewRecording()
        {
            const int Width = 1280, Height = 720, Rate = 24;
            string output = System.Environment.GetEnvironmentVariable("FP_ALBUM_MP4");
            if(string.IsNullOrEmpty(output))Assert.Ignore("Set FP_ALBUM_MP4 to capture the camera and audio mix.");
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film = Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            Assert.That(film, Is.Not.Null);
            var filmType = film.GetType();
            var getTime = filmType.GetProperty("FilmTime");
            var messagePhone = (Transform)filmType.GetField("phone", Instance).GetValue(film);
            float duration = (float)filmType.GetProperty("FilmDuration").GetValue(film);
            Assert.That(duration, Is.EqualTo(405.464f));
            bool tailOnly=System.Environment.GetEnvironmentVariable("FP_ALBUM_TAIL_ONLY")=="1";
            float startAt=tailOnly ? 378.2f : 0f;
            var pause = filmType.GetMethod("SetPaused");
            pause.Invoke(film, new object[] { true });
            filmType.GetMethod("Seek").Invoke(film, new object[] { startAt });

            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null);
            camera.aspect=Width/(float)Height;
            var picture = Find("FamilyPortrait.Cinematics.IntroPicture");
            var title = (CanvasGroup)picture.GetType().GetField("modernTitle", Instance).GetValue(picture);
            var dialogue = Find("FamilyPortrait.Cinematics.IntroDialogueView");
            var caption = (Text)dialogue.GetType().GetField("caption", Instance).GetValue(dialogue);
            var voice = (AudioSource)dialogue.GetType().GetField("voice", Instance).GetValue(dialogue);
            var overlays = new[] { title.GetComponentInParent<Canvas>(true), caption.GetComponentInParent<Canvas>(true), UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(c => c.name.StartsWith("Album ") && c.name.EndsWith("film frame")) }
                .Where(canvas => canvas != null).Select(canvas => canvas.rootCanvas).Distinct()
                .Select(canvas => (canvas, mode: canvas.renderMode, view: canvas.worldCamera, plane: canvas.planeDistance)).ToArray();
            Assert.That(overlays.Length, Is.GreaterThanOrEqualTo(1));
            int priorCapture = Time.captureFramerate;
            var priorTarget = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Width, Height, 24);
            var image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var seen = new System.Collections.Generic.HashSet<string>();
            var vocal = dialogue.GetType().GetField("voice", Instance);
            var otherVocal = dialogue.GetType().GetField("alternate", Instance);
            bool heardOverlap=false;
            bool recording = false;
            bool transferred = false;
            int playableSince = -1;
            Vector3 firstPlayablePosition = default;
            var arrival = Find("FamilyPortrait.Cinematics.ChildhoodArrival");
            Vector3 PlayerPosition() => (Vector3)arrival.GetType().GetProperty("SpawnPoint").GetValue(arrival);
            var recorder = new GameObject("Album review").AddComponent<AlbumFrameRecorder>();
            UnityEngine.Object.DontDestroyOnLoad(recorder.gameObject);
            try
            {
                foreach (var o in overlays)
                {
                    if (o.mode == RenderMode.WorldSpace)
                        continue;
                    o.canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    o.canvas.worldCamera = camera;
                    o.canvas.planeDistance = Mathf.Max(.12f, camera.nearClipPlane + .02f);
                }
                Time.captureFramerate = Rate;
                yield return null;

                var video = new UnityEditor.Media.VideoTrackAttributes
                {
                    width = Width, height = Height, frameRate = new UnityEditor.Media.MediaRational(Rate),
                    bitRateMode = UnityEditor.VideoBitrateMode.High
                };
                int rate = AudioSettings.outputSampleRate;
                int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
                Assert.That(AudioSettings.speakerMode, Is.EqualTo(AudioSpeakerMode.Stereo).Or.EqualTo(AudioSpeakerMode.Mono));
                var audio = new UnityEditor.Media.AudioTrackAttributes
                {
                    sampleRate = new UnityEditor.Media.MediaRational(rate), channelCount = (ushort)channels
                };
                var request = new RenderPipeline.StandardRequest { destination = target };
                using var encoder = new UnityEditor.Media.MediaEncoder(output, video, audio);
                Assert.That(UnityEngine.AudioRenderer.Start(), Is.True);
                recording = true;
                int frames = Mathf.CeilToInt((duration-startAt) * Rate) + Rate*3;
                int captures = 0;
                float seconds = 0;
                Vector3 position = default;
                float lens = 0;
                Vector3 marker = default;
                Vector3 chatTop = default, chatBottom = default;
                Vector3? lastFilmMarker = null;
                float lastFilmHeight = 0f;
                var spawn = PlayerPosition();
                void Capture()
                {
                    if (!camera || !camera.isActiveAndEnabled)
                    {
                        camera = Camera.main;
                        camera.aspect=Width/(float)Height;
                    }
                    seconds = film ? (float)getTime.GetValue(film) : duration;
                    position = camera.transform.position;
                    lens = camera.fieldOfView;
                    marker = camera.WorldToViewportPoint(spawn + Vector3.up);
                    if (!camera.orthographic && seconds >= 404.63f && seconds < duration)
                    {
                        lastFilmMarker = marker;
                        lastFilmHeight = marker.z*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
                    }
                    // Batch Game view can be 4:3. Bind the 16:9 destination before layout
                    // so Unity sizes the screen-space mattes and flash to the actual frame.
                    var previousTarget = camera.targetTexture;
                    try
                    {
                        camera.targetTexture = target;
                        Canvas.ForceUpdateCanvases();
                        // Sample both transforms in the same late pass as the image.
                        // The next Timeline evaluation can already have reset the actor
                        // by the time the test coroutine resumes.
                        if(seconds>=271.1f && seconds<283.15f)
                        {
                            chatTop=camera.WorldToViewportPoint(messagePhone.position+messagePhone.up*.085f);
                            chatBottom=camera.WorldToViewportPoint(messagePhone.position-messagePhone.up*.085f);
                        }
                        RenderPipeline.SubmitRenderRequest(camera, request);
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                        image.Apply(false, false);
                        captures++;
                    }
                    finally
                    {
                        RenderTexture.active = priorTarget;
                        camera.targetTexture = previousTarget;
                    }
                }
                for (int i = 0; i < frames; i++)
                {
                    recorder.Capture = Capture;
                    yield return null;
                    Assert.That(captures, Is.EqualTo(i + 1), "missed late camera pass");
                    if (!transferred && seconds >= duration)
                    {
                        Assert.That(lastFilmMarker.HasValue, Is.True, "missing perspective lead-in");
                        Assert.That(Vector2.Distance(lastFilmMarker.Value, marker), Is.LessThan(.035f),
                            "spawn moved across the screen at handoff");
                        Assert.That(Mathf.Abs(marker.z*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)-lastFilmHeight),Is.LessThan(.15f),
                            "procedural room zoom must not snap on the first gameplay frame");
                        transferred = true;
                    }
                    if (i == 0) pause.Invoke(film, new object[] { false });
                    if (playableSince<0 && transferred && GameplayReady())
                    {
                        playableSince=i;
                        firstPlayablePosition=PlayerPosition();
                        pad=InputSystem.AddDevice<Gamepad>();
                    }
                    if(playableSince>=0 && i==playableSince+14)
                        InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(-.86f,0)});
                    if(playableSince>=0 && i==playableSince+36)
                    {
                        if(Vector3.Distance(PlayerPosition(),firstPlayablePosition)<.07f)
                            InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(.86f,0)});
                        else InputSystem.QueueStateEvent(pad,new GamepadState());
                    }
                    if(playableSince>=0 && i==playableSince+52)
                        InputSystem.QueueStateEvent(pad,new GamepadState());
                    if (seconds >= 395.15f)
                    {
                        float sceneLight=0f;
                        for(int row=1;row<=4;row++)
                        for(int col=1;col<=7;col++)
                            sceneLight=Mathf.Max(sceneLight,image.GetPixel(Width*col/8,Height*row/5).maxColorComponent);
                        Assert.That(sceneLight,Is.GreaterThan(.075f),"the world stays visible across the handoff at "+seconds);
                    }
                    if (seconds >= 91.8f && seconds < 104.4f || seconds >= 248.8f && seconds < 260.8f)
                        Assert.That(position.z, Is.LessThan(-90f), "camera left the memory stage");
                    if (seconds >= 271.1f && seconds < 283.15f)
                    {
                        Assert.That(lens, Is.EqualTo(54).Within(.01f), "missing chat insert");
                        // Leave room for both hands and keep the keyboard and header in frame.
                        Assert.That(chatBottom.z, Is.Positive);
                        Assert.That(chatBottom.y, Is.GreaterThan(.03f));
                        Assert.That(chatTop.y, Is.LessThan(.97f));
                        Assert.That(chatTop.y-chatBottom.y, Is.GreaterThan(.48f));
                    }
                    if (seconds >= 380.14f && seconds < 382.83f)
                        Assert.That(lens, Is.EqualTo(35).Within(.01f), "missing lock insert");
                    Assert.That(encoder.AddFrame(image), Is.True, "video frame " + i);
                    int frameSamples = UnityEngine.AudioRenderer.GetSampleCountForCaptureFrame();
                    if (frameSamples != 0)
                    {
                        using var block = new Unity.Collections.NativeArray<float>(frameSamples * channels, Unity.Collections.Allocator.Temp);
                        Assert.That(UnityEngine.AudioRenderer.Render(block), Is.True, "audio frame " + i);
                        Assert.That(encoder.AddSamples(block), Is.True, "audio encoding frame " + i);
                    }
                    if(dialogue)
                    {
                        voice=(AudioSource)vocal.GetValue(dialogue);
                        var answer=(AudioSource)otherVocal.GetValue(dialogue);
                        if(voice && voice.isPlaying && voice.clip)seen.Add(voice.clip.name);
                        if(answer && answer.isPlaying && answer.clip)
                        {
                            seen.Add(answer.clip.name);
                            heardOverlap|=voice && voice.isPlaying && voice.clip!=answer.clip;
                        }
                    }
                    if (film && i % 240 == 0)
                        Debug.Log($"FP_ALBUM_CAPTURE frame {i}/{frames} timeline {(float)getTime.GetValue(film):F2}");
                }
            }
            finally
            {
                recorder.Capture = null;
                UnityEngine.Object.Destroy(recorder.gameObject);
                if (recording)
                    UnityEngine.AudioRenderer.Stop();
                Time.captureFramerate = priorCapture;
                foreach (var o in overlays)
                {
                    if (o.canvas == null)
                        continue;
                    o.canvas.renderMode = o.mode;
                    o.canvas.worldCamera = o.view;
                    o.canvas.planeDistance = o.plane;
                }
                RenderTexture.active = priorTarget;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }

            Assert.That(Find("FamilyPortrait.Cinematics.IntroAlbumFilm"), Is.Null, "No live film on the first controllable frame");
            yield return Until(() => !SceneManager.GetSceneByName("Intro").IsValid(), 10f, "complete async scene unload");
            yield return null;
            AssertAlbumUnloaded();
            Assert.That(transferred, Is.True, "recording ended before gameplay");
            Assert.That(playableSince, Is.GreaterThanOrEqualTo(0), "capture the actual control handoff");
            Assert.That(Vector3.Distance(PlayerPosition(), firstPlayablePosition), Is.GreaterThan(.07f), "first gameplay movement responds to input");
            Assert.That(seen,Does.Contain("threshold.98"));
            Assert.That(seen,Does.Contain("threshold.99"));
            if(!tailOnly)
            {
                Assert.That(seen,Does.Contain("album.01"));
                Assert.That(seen,Does.Contain("album.29"));
                Assert.That(heardOverlap,Is.True,"the end of the interrupted line must play through the answer");
                foreach(int lineIndex in new[]{20,21,64,66,90})
                    Assert.That(seen,Does.Contain("threshold."+lineIndex));
                Assert.That(seen.Count, Is.EqualTo(97));
            }
            Debug.Log("FP_ALBUM_CAPTURE voice cues: " + string.Join(", ", seen.OrderBy(x => x)));
            yield return Until(GameplayReady, 20f, "actual handoff after final cinematic frame");
            Assert.That(Camera.main.orthographic, Is.False);
            Assert.That(Camera.main.fieldOfView, Is.EqualTo(30f).Within(.01f));
            Assert.That(GameObject.Find("Floor map"), Is.Not.Null);
        }
#endif


        [SetUp]
        public void SetUp()
        {
            priorReleaseOpening = System.Environment.GetEnvironmentVariable("FP_TEST_RELEASE_OPENING");
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", "1");
            previous = System.Environment.GetEnvironmentVariable(SaveOverride);
            directory = Path.Combine(Path.GetTempPath(), "fp-intro-tests-" + Guid.NewGuid().ToString("N"));
            System.Environment.SetEnvironmentVariable(SaveOverride, directory);
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (pad != null)
                InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = background;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", priorReleaseOpening);
            System.Environment.SetEnvironmentVariable(SaveOverride, previous);
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }


        [UnityTest]
        public IEnumerator NewVoiceAndSubtitlesPlayTogetherInTheDinnerScene()
        {
            yield return EnterThroughMainMenu();
            var view = Find("FamilyPortrait.Cinematics.IntroDialogueView");
            Assert.That(view, Is.Not.Null);
            var voice = (AudioSource)view.GetType().GetField("voice", Instance).GetValue(view);
            var caption = (Text)view.GetType().GetField("caption", Instance).GetValue(view);
            var director = Director();
            yield return Until(() => director.time >= 8.8, 20f, "Viktor's new dinner line");
            Assert.That(voice.isPlaying, Is.True);
            Assert.That(voice.clip.name, Is.EqualTo("table.plans"));
            Assert.That(voice.clip.frequency, Is.EqualTo(48000));
            if (caption.text.Length > 0)
                Assert.That(caption.text, Does.Contain("двадцать лет"));

            yield return Until(() => director.time >= 14.2, 20f, "Adam's reply to Viktor");
            Assert.That(voice.isPlaying, Is.True);
            Assert.That(voice.clip.name, Is.EqualTo("table.try"));
            Assert.That(voice.clip.frequency, Is.EqualTo(48000));
            if (caption.text.Length > 0)
                Assert.That(caption.text, Does.Contain("трек закончил"));
        }


        [UnityTest]
        public IEnumerator ScriptCutShowsPutAwayPhoneFalseSmileAndFallingMirror()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var performance = Find("FamilyPortrait.Cinematics.IntroStoryPerformance");
            Assert.That(performance, Is.Not.Null);
            var prop = (Transform)performance.GetType().GetField("phone").GetValue(performance);
            director.time = 44.9;
            director.Evaluate();
            yield return null;
            Assert.That(prop.gameObject.activeInHierarchy, Is.True, "Phone in Adam's hand during argument.");
            director.time = 48.05;
            director.Evaluate();
            yield return null;
            Assert.That(prop.gameObject.activeInHierarchy, Is.False, "Adam put the phone away.");
            var face = (SkinnedMeshRenderer)performance.GetType().GetField("adamFace").GetValue(performance);
            int smile = face.sharedMesh.GetBlendShapeIndex("Photo Smile");
            Assert.That(smile, Is.GreaterThanOrEqualTo(0));
            director.time = 76.13;
            director.Evaluate();
            yield return null;
            yield return null;
            var photo = Find("FamilyPortrait.Cinematics.IntroPhoneCamera");
            Assert.That(photo.GetType().GetProperty("HasPhotograph").GetValue(photo), Is.EqualTo(true));
            Assert.That(face.GetBlendShapeWeight(smile), Is.Zero, "A false smile must not leak into the live actor.");

            director.time = 137.9;
            director.Evaluate();
            yield return null;
            var fragment = GameObject.Find("Cinematic mirror fragment");
            Assert.That(fragment, Is.Not.Null);
            var mirror = fragment.transform.parent;
            Assert.That(mirror.Find("Silvered glass").GetComponent<Renderer>().enabled, Is.False);
            director.time = 137.3;
            director.Evaluate();
            yield return null;
            Assert.That(mirror.Find("Silvered glass").GetComponent<Renderer>().enabled, Is.True,
                "Rewind restores the intact surface.");
        }


        [Test]
        public void AlbumCutParquetSharesRecordedGameStepsOnOneCueTrack()
        {
            var asset = Resources.Load("FamilyAlbumCut/SetAudio");
            var bank = asset.GetType().GetField("bank", Instance).GetValue(asset);
            var get = bank.GetType().GetMethod("Get");
            for(int i=1;i<=3;i++)
            {
                var clip=(AudioClip)get.Invoke(bank,new object[]{i==1?"step":"step"+i});
                Assert.That(clip.name, Is.EqualTo("Step"+i));
                Assert.That(clip.channels, Is.EqualTo(1));
                Assert.That(clip.length, Is.InRange(.17f,.27f));
            }

            var sound=Type.GetType("FamilyPortrait.Cinematics.AlbumApartmentSound, Assembly-CSharp",true);
            var cues=(System.Array)sound.GetField("Cues",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            float last=0f;
            foreach(object cue in cues)
            {
                float at=(float)cue.GetType().GetField("Item1").GetValue(cue);
                Assert.That(at, Is.GreaterThanOrEqualTo(last), "contact cues must stay chronological");
                last=at;
            }
        }

        [Test]
        public void AlbumCutUsesRecordedFoleyInsteadOfTones()
        {
            var asset = Resources.Load("FamilyAlbumCut/SetAudio");
            Assert.That(asset, Is.Not.Null);
            var bank = asset.GetType().GetField("bank", Instance).GetValue(asset);
            var get = bank.GetType().GetMethod("Get");
            AudioClip Clip(string key) => (AudioClip)get.Invoke(bank, new object[] { key });
            foreach (var removed in new[] {"chime", "timer", "clock", "keys", "slide", "fall", "shift"})
                Assert.That(Clip(removed), Is.Null, removed);
            var expected = new[] {
                ("shutter", "Camera shutter"), ("buzz", "Phone on wood buzz"),
                ("chair", "Chair on floor"), ("tap", "Phone muted touch"), ("page", "Album leaf"),
                ("insertion", "Key seats"), ("key", "Key turns in lock"), ("cloth", "Cotton sleeve"),
                ("knock", "Knock on wood"), ("break", "Mirror and chips")
            };
            foreach (var (key, name) in expected)
            {
                var clip = Clip(key);
                Assert.That(clip, Is.Not.Null, key);
                Assert.That(clip.name, Is.EqualTo(name));
                Assert.That(clip.channels, Is.EqualTo(1));
                Assert.That(clip.length, Is.InRange(.12f, 1.5f));
            }
        }

        [UnityTest]
        public IEnumerator AlbumCutUnderscoreSupportsDialogueAndStopsBeforeGameplay()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film = Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            Assert.That(film, Is.Not.Null);
            var type = film.GetType();
            var pause = type.GetMethod("SetPaused");
            var seek = type.GetMethod("Seek");
            var mix = type.GetMethod("MixUnderscore", Instance);
            var source = film.GetComponentsInChildren<AudioSource>()
                .Single(audio => audio.name == "Album underscore");
            Assert.That(source.outputAudioMixerGroup.name, Is.EqualTo("Music"));
            Assert.That(source.loop, Is.False);

            pause.Invoke(film, new object[] { true });
            seek.Invoke(film, new object[] { 7f });
            mix.Invoke(film, new object[] { 0f });
            Assert.That(source.isPlaying, Is.True);
            Assert.That(source.clip.name, Is.EqualTo("Light over the table"));
            float clear = source.volume;
            Assert.That(clear, Is.GreaterThan(.20f));
            for(int i=0;i<24;i++)
            {
                yield return null;
                mix.Invoke(film, new object[] { 1f });
            }
            Assert.That(source.volume, Is.InRange(.07f, clear-.01f));
            foreach(float mark in new[] { 210f, 290f, 385.84f })
            {
                seek.Invoke(film,new object[]{mark});
                mix.Invoke(film,new object[]{0f});
                Assert.That(source.isPlaying, Is.False, "no score on this beat: " + mark);
            }

            seek.Invoke(film, new object[] { 394f });
            mix.Invoke(film, new object[] { 0f });
            Assert.That(source.isPlaying, Is.True);
            Assert.That(source.clip.name, Is.EqualTo("After the mirror"));
            Assert.That(source.volume, Is.GreaterThan(.24f));
            seek.Invoke(film, new object[] { 405.27f });
            mix.Invoke(film, new object[] { 0f });
            Assert.That(source.volume, Is.LessThan(.01f));

#if UNITY_EDITOR
            string excerpt = System.Environment.GetEnvironmentVariable("FP_ALBUM_MUSIC_WAV");
            if(!string.IsNullOrEmpty(excerpt))
            {
                int previousRate=Time.captureFramerate;
                Time.captureFramerate=24;
                var writer=new BinaryWriter(File.Create(excerpt));
                int rate=AudioSettings.outputSampleRate;
                int channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
                void Text(string s)=>writer.Write(System.Text.Encoding.ASCII.GetBytes(s));
                Text("RIFF"); writer.Write(0); Text("WAVE"); Text("fmt "); writer.Write(16);
                writer.Write((short)1); writer.Write((short)channels); writer.Write(rate);
                writer.Write(rate*channels*2); writer.Write((short)(channels*2)); writer.Write((short)16);
                Text("data"); writer.Write(0);

                bool recording=false;
                try
                {
                    Assert.That(UnityEngine.AudioRenderer.Start(),Is.True);
                    recording=true;
                    foreach(var (start,seconds) in new[]{(.06f,12),(385.45f,15)})
                    {
                        pause.Invoke(film,new object[]{true});
                        seek.Invoke(film,new object[]{start});
                        pause.Invoke(film,new object[]{false});
                        for(int i=0;i<seconds*24;i++)
                        {
                            yield return null;
                            int count=UnityEngine.AudioRenderer.GetSampleCountForCaptureFrame();
                            if(count==0)continue;
                            using var samples=new Unity.Collections.NativeArray<float>(count*channels,Unity.Collections.Allocator.Temp);
                            Assert.That(UnityEngine.AudioRenderer.Render(samples),Is.True);
                            foreach(var sample in samples)
                                writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample,-1f,1f)*32767f));
                        }
                        if(start<1f)
                            for(int i=0;i<rate*channels/2;i++)writer.Write((short)0);
                    }
                }
                finally
                {
                    if(recording)UnityEngine.AudioRenderer.Stop();
                    long size=writer.BaseStream.Position;
                    writer.BaseStream.Position=4; writer.Write((int)size-8);
                    writer.BaseStream.Position=40; writer.Write((int)size-44);
                    writer.Dispose();
                    Time.captureFramerate=previousRate;
                }
            }
#endif

            seek.Invoke(film, new object[] { 405.31f });
            pause.Invoke(film, new object[] { false });
            yield return Until(GameplayReady,20f,"gameplay after music fade");
            Assert.That(!source || !source.isPlaying,Is.True);
        }

        [UnityTest]
        public IEnumerator AlbumCutKeepsRoomToneAcrossPausesAndMirror()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film = Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            Assert.That(film, Is.Not.Null);
            var filmType = film.GetType();
            var pause = filmType.GetMethod("SetPaused");
            pause.Invoke(film, new object[] { true });
            var bed = film.GetComponentsInChildren<AudioSource>()
                .Single(source => source.name.EndsWith(" apartment", StringComparison.Ordinal));
            var outside = film.GetComponentsInChildren<AudioSource>()
                .Single(source => source.name.EndsWith(" window", StringComparison.Ordinal));
            var sound = filmType.GetField("apartment", Instance).GetValue(film);
            var mix = sound.GetType().GetMethod("Mix", Instance);
            Assert.That(bed.clip.name, Is.EqualTo("Apartment air"));
            Assert.That(bed.clip.channels, Is.EqualTo(2));
            Assert.That(bed.clip.length, Is.EqualTo(36f).Within(.02f));
            Assert.That(bed.loop, Is.True);
            Assert.That(bed.outputAudioMixerGroup.name, Is.EqualTo("Ambience"));
            Assert.That(outside.loop, Is.False);
            Assert.That(outside.outputAudioMixerGroup.name, Is.EqualTo("Ambience"));

            mix.Invoke(sound, new object[] { .12f, null, 0f });
            Assert.That(outside.clip.name, Is.EqualTo("Passing car behind glass"));
            Assert.That(outside.isPlaying, Is.True);
            Assert.That(outside.volume, Is.InRange(.17f, .22f), "the car should stay outside the dialogue");
            Assert.That(bed.volume, Is.InRange(.16f, .30f), "room tone must sit behind the score");
            Assert.That(bed.GetComponent<AudioLowPassFilter>().cutoffFrequency, Is.EqualTo(1300f));
            yield return new WaitForSecondsRealtime(.18f);
            int beforeCut = bed.timeSamples;
            Assert.That(beforeCut, Is.GreaterThan(0));
            mix.Invoke(sound, new object[] { 91.8f, null, 0f });
            Assert.That(bed.timeSamples, Is.GreaterThanOrEqualTo(beforeCut), "A picture cut must not restart the loop.");
            foreach (float time in new[] { 226f, 287f, 386.70f, 394f, 404f })
            {
                mix.Invoke(sound, new object[] { time, null, 0f });
                Assert.That(bed.isPlaying, Is.True, "film time " + time);
                Assert.That(bed.volume, Is.InRange(.06f, .32f), "film time " + time);
            }
            Assert.That(outside.isPlaying, Is.False, "Stop the apartment details after the mirror.");
            mix.Invoke(sound,new object[]{387.64f,null,0f});
            var hinge=film.GetComponentsInChildren<AudioSource>().Single(source=>
                source.isPlaying && source.clip && source.clip.name=="Wood and springs");
            Assert.That(hinge.outputAudioMixerGroup.name,Is.EqualTo("SFX"));
            filmType.GetMethod("Seek").Invoke(film, new object[] { 405.19f });
            Assert.That(hinge.isPlaying,Is.False,"A seek must cut the hinge tail");
            pause.Invoke(film, new object[] { false });
            yield return Until(GameplayReady, 20f, "gameplay owns the audio after the intro");
            Assert.That(!bed || !bed.isPlaying, Is.True, "Do not leak the cinematic bed into the run.");
        }

        [UnityTest]
        public IEnumerator AlbumCutCoversAllSevenChaptersAndReturnsControl()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film = Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            Assert.That(film, Is.Not.Null);
            var t = film.GetType();
            Assert.That((int)t.GetProperty("CueCount").GetValue(film), Is.EqualTo(99));
            float duration = (float)t.GetProperty("FilmDuration").GetValue(film);
            Assert.That(duration, Is.EqualTo(405.464f));
            var seek = t.GetMethod("Seek");
            var cueStart = t.GetMethod("CueStart");
            var paused = t.GetMethod("SetPaused");
            paused.Invoke(film,new object[]{true});

            var cue = t.GetProperty("CurrentCue");
            float previous=0;
            var audible=t.GetMethod("IsCueAudible");
            foreach (int i in Enumerable.Range(1,99))
            {
                if(!(bool)audible.Invoke(film,new object[]{i})) continue;
                float at = (float)cueStart.Invoke(film,new object[]{i});
                Assert.That(at, Is.GreaterThan(previous), "non-monotonic cue " + i);
                previous=at;
                seek.Invoke(film,new object[]{at+.06f});
                Assert.That((int)cue.GetValue(film),Is.EqualTo(i),"cue "+i);
                if (i%10==0) yield return null;
                string proof = System.Environment.GetEnvironmentVariable("FP_ALBUM_PROOF");
                if (!string.IsNullOrEmpty(proof) && new[]{5,10,13,20,29,46,50,55,64,69,82,94,98,99}.Contains(i))
                {
                    yield return null;
                    Directory.CreateDirectory(proof);
                    var panel = Find("FamilyPortrait.Cinematics.IntroDialogueView");
                    var line = (Text)panel.GetType().GetField("caption", Instance).GetValue(panel);
                    Capture(Camera.main, Path.Combine(proof, $"album-{i:00}.png"), line.canvas.rootCanvas);
                }
            }

            var shots = new (float time,string shot,int memory)[] {
                (4.8f,"parents-across-table",0),(8.2f,"parents-across-table",0),(11.3f,"mother",0),
                (13.7f,"sonya-teases-adam",0),(15.6f,"adam-almost-smiles",0),(18.25f,"siblings",0),
                (21.5f,"father-wont-look-up",0),(24.4f,"parents-across-table",0),(26.92f,"siblings",0),
                (40.8f,"mother-at-sideboard",0),(41.53f,"mother-at-sideboard",0),(42.61f,"bringing-album",0),(44.48f,"bringing-album",0),(45.51f,"album-arrives",0),(46.54f,"album-arrives",0),(47.65f,"album-arrives",0),(50.27f,"school-photo-in-album",0),(57.4f,"school-photo-in-album",0),
                (75.42f,"siblings",0),(90f,"school-photo-in-album",0),
                (92.41f,"child-latch",1),(94.1f,"child-latch",1),(97.9f,"child-latch",1),
                (98.74f,"child-latch",1),(100.28f,"child-latch",1),(101.79f,"child-latch",1),(104.02f,"child-latch",1),
                (105.47f,"adam-reacts-in-silence",0),(112.7f,"glass",0),(125.41f,"father-wont-look-up",0),
                (152.1f,"album-shut",0),(152.8f,"album-shut",0),(153.83f,"album-shut",0),(178.12f,"mother-waits",0),(186.1f,"father-rises",0),
                (189.7f,"stand",0),(193.4f,"collar",0),(197.34f,"closer",0),
                (207.77f,"family-portrait",0),(208.52f,"family-portrait",0),(213f,"picture-verdict",0),
                (225.6f,"hallway-over-shoulder",0),(229.21f,"adam-in-hall",0),(243.7f,"birthday-embrace",0),
                (249.9f,"sonya-beyond-door",2),(251.82f,"sonya-beyond-door",2),(253.76f,"sonya-beyond-door",2),
                (255.33f,"sonya-beyond-door",2),(257.54f,"sonya-beyond-door",2),(258.67f,"sonya-beyond-door",2),
                (266.1f,"quiet",0),(275.2f,"phone-unsent-request",0),(282.66f,"phone-unsent-request",0),
                (284.35f,"adam-bedroom",0),(284.84f,"adam-bedroom",0),(285.71f,"adam-workstation",0),(287.95f,"adam-bedroom",0),(295.98f,"inside-the-music",0),(299.68f,"headphones-coming-off",0),(300.63f,"headphones-coming-off",0),(301.86f,"headphones-coming-off",0),
                (302.24f,"mirror-child",0),(302.7f,"mirror-child",0),(303.38f,"mirror-child",0),
                (307.5f,"door-same-height",0),(313.68f,"behind-door",0),
                (317.36f,"bedroom-latch",0),(333.88f,"behind-door",0),(340.2f,"adam-hears-the-lock",0),(348.47f,"bedroom-latch",0),(363.18f,"behind-door",0),
                (366.55f,"pounding",3),(367.24f,"pounding",3),
                (371.41f,"sonya-beyond-door",2),(373.54f,"mirror-child",0),(374.12f,"mirror-child",0),(375.21f,"mirror-child",0),
                (380.63f,"hand-turns-key",0),(381.99f,"hand-turns-key",0),(385.28f,"adam-hears-the-lock",0),
                (385.92f,"mirror-and-handoff",0),(386.2f,"mirror-and-handoff",0),(396.58f,"mirror-and-handoff",0),(398.3f,"mirror-and-handoff",0),
                (401.45f,"mirror-and-handoff",0),(402.5f,"mirror-and-handoff",0),(403.76f,"mirror-and-handoff",0),(405.1f,"mirror-and-handoff",0)
            };
            var shot = t.GetProperty("CurrentShot"); var memory=t.GetProperty("CurrentMemory");
            string evidence = System.Environment.GetEnvironmentVariable("FP_RECUT_FRAMES");
            Vector3 firstMemoryCamera=Vector3.zero, farMemoryCamera=Vector3.zero;
            foreach(var mark in shots)
            {
                seek.Invoke(film,new object[]{mark.time});
                Assert.That((int)memory.GetValue(film),Is.EqualTo(mark.memory),"memory at "+mark.time);
                Assert.That((string)shot.GetValue(film),Is.EqualTo(mark.shot),"shot at "+mark.time);
                if (mark.shot is "bedroom-latch" or "hand-turns-key")
                {
                    var lockFace = mark.shot == "bedroom-latch" ? "Room escutcheon" : "Hall escutcheon";
                    var escutcheon = GameObject.Find("Bedroom authored / " + lockFace).transform;
                    var viewport = Camera.main.WorldToViewportPoint(escutcheon.position - escutcheon.up*.038f);
                    Assert.That(viewport.z, Is.InRange(.20f,.75f), "lock distance at " + mark.time);
                    Assert.That(viewport.x, Is.InRange(.15f,.85f), "lock must stay in the shot horizontally");
                    Assert.That(viewport.y, Is.InRange(.10f,.85f), "lock must stay in the shot vertically");
                }
                if(mark.time==100.28f)firstMemoryCamera=Camera.main.transform.position;
                if(mark.time==101.79f)farMemoryCamera=Camera.main.transform.position;
                if(!string.IsNullOrEmpty(evidence) && (System.Environment.GetEnvironmentVariable("FP_ALBUM_TAIL_ONLY")!="1" || mark.time>=375f))
                {
                    yield return null;
                    Directory.CreateDirectory(evidence);
                    var panel=Find("FamilyPortrait.Cinematics.IntroDialogueView");
                    var line=(Text)panel.GetType().GetField("caption",Instance).GetValue(panel);
                    Capture(Camera.main, Path.Combine(evidence,$"recut-{mark.time:000.00}-{mark.shot}.png"),line.canvas.rootCanvas);
                }
            }
            Assert.That(Vector3.Distance(firstMemoryCamera,farMemoryCamera),Is.GreaterThan(.3f),"the flashback uses different physical camera setups");

            seek.Invoke(film,new object[]{92.41f});
            var bag=GameObject.Find("School bag with torn strap");
            var pocket=bag.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Patch__Satchel");
            var strap=bag.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Webbing__Torn");
            Assert.That(strap.enabled && pocket.enabled,Is.True);
            Assert.That(bag.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Webbing__Intact").enabled,Is.False);
            Assert.That(Camera.main.WorldToViewportPoint(pocket.bounds.center).x,Is.InRange(.25f,.75f));
            Assert.That(Camera.main.WorldToViewportPoint(strap.bounds.center).x,Is.InRange(.05f,.45f));
            var deskLight=GameObject.Find("Desk lamp · tungsten").GetComponent<Light>();
            Assert.That(deskLight.shadows,Is.EqualTo(LightShadows.None),"off-camera lamp in the memory");

            seek.Invoke(film,new object[]{302.24f});
            var reflection=GameObject.Find("Album • remembered reflection");
            var reflected=reflection.GetComponent<Renderer>().sharedMaterial.mainTexture;
            Vector3 scale=reflection.transform.lossyScale;
            Assert.That((float)reflected.width/reflected.height,Is.EqualTo(scale.x/scale.y).Within(.001f));
            var remembered=film.GetComponentsInChildren<Transform>(true).Single(p=>p.name=="Adam at the threshold");
            var head=remembered.GetComponentsInChildren<Transform>(true).Single(p=>p.name=="Head");
            var lowered=head.rotation;
            seek.Invoke(film,new object[]{303.38f});
            Assert.That(Quaternion.Angle(lowered,head.rotation),Is.GreaterThan(8f),"the child looks up");
            Assert.That(remembered.gameObject.activeInHierarchy,Is.False,"hide the backlot after rendering");
            seek.Invoke(film,new object[]{373.54f});
            var raised=head.rotation;
            seek.Invoke(film,new object[]{375.21f});
            Assert.That(Quaternion.Angle(raised,head.rotation),Is.GreaterThan(8f),"the child looks away");
            seek.Invoke(film,new object[]{385.92f});
            yield return null;
            Assert.That(reflection.activeSelf,Is.False);
            var shards=reflection.transform.parent.GetComponentsInChildren<MeshFilter>()
                .Where(m=>m.name=="Cinematic mirror fragment").ToArray();
            Assert.That(shards.Length,Is.EqualTo(60));
            foreach(var shard in shards)
            {
                var mesh=shard.sharedMesh;
                var vertices=mesh.vertices;
                Assert.That((vertices[0]+vertices[1]+vertices[2]).magnitude,Is.LessThan(.0001f));
                Assert.That(mesh.normals.All(n=>n.sqrMagnitude>.99f),Is.True,"shard lighting normals");
                Assert.That(mesh.bounds.size.z,Is.GreaterThan(.001f));
            }

            seek.Invoke(film,new object[]{286.40f});
            var workstation = GameObject.Find("Bedroom authored / Workstation");
            var keyboard = GameObject.Find("Bedroom authored / KeyboardAndMouse");
            Assert.That(workstation,Is.Not.Null);
            Assert.That(keyboard,Is.Not.Null);
            Assert.That(workstation.scene.name,Is.EqualTo("Childhood"));
            Assert.That(keyboard.scene,Is.EqualTo(workstation.scene));
            foreach(var model in new[]{workstation,keyboard})
            {
                Assert.That(model.GetComponentsInChildren<Collider>(true),Is.Empty,
                    "desk visuals must not create collision");
                Assert.That(model.GetComponentsInChildren<MeshRenderer>().All(r=>r.enabled && r.sharedMaterial),Is.True);
            }
            var panelSurface = workstation.GetComponentsInChildren<MeshRenderer>()
                .Single(r=>r.name.StartsWith("PcScreen__",StringComparison.Ordinal));
            var keyLegends = keyboard.GetComponentsInChildren<MeshRenderer>()
                .Single(r=>r.name.StartsWith("PcMark__",StringComparison.Ordinal));
            foreach(var renderer in new[]{panelSurface,keyLegends})
            {
                var inFrame = Camera.main.WorldToViewportPoint(renderer.bounds.center);
                Assert.That(inFrame.z,Is.GreaterThan(Camera.main.nearClipPlane));
                Assert.That(inFrame.x,Is.InRange(.12f,.88f),"desk prop framed horizontally");
                Assert.That(inFrame.y,Is.InRange(.10f,.90f),"desk prop framed vertically");
            }
            var archive = GameObject.Find("Bedroom authored / DeskArchive");
            var scorebook = GameObject.Find("Bedroom authored / Stationery");
            var mixtape = GameObject.Find("Adam's handwritten mixtape");
            Assert.That(mixtape, Is.Not.Null);
            Assert.That(mixtape.GetComponentsInChildren<Renderer>().Any(r => r.enabled), Is.True);
            Assert.That(archive, Is.Not.Null);
            Assert.That(scorebook, Is.Not.Null);
            Assert.That(archive.GetComponentsInChildren<Collider>(true), Is.Empty);
            Bounds Footprint(GameObject model)
            {
                var meshes = model.GetComponentsInChildren<MeshRenderer>();
                Assert.That(meshes, Is.Not.Empty);
                Bounds footprint = meshes[0].bounds;
                foreach (var mesh in meshes) footprint.Encapsulate(mesh.bounds);
                return footprint;
            }
            var controlBounds = keyboard.GetComponentsInChildren<MeshRenderer>()
                .Single(r => r.name.StartsWith("PcKeys__", StringComparison.Ordinal)).bounds;
            var archiveBounds = Footprint(archive);
            var paperBounds = Footprint(scorebook);
            Assert.That(controlBounds.min.x - archiveBounds.max.x, Is.GreaterThan(.025f), "CD case clears the keyboard");
            Assert.That(paperBounds.min.x - controlBounds.max.x, Is.GreaterThan(.01f), "notebook clears the mouse");
            Assert.That(archiveBounds.min.y, Is.InRange(.857f, .866f), "CD case rests on the desktop");
            Assert.That(paperBounds.min.y, Is.InRange(.857f, .866f), "notebook rests on the desktop");
            string deskProof=System.Environment.GetEnvironmentVariable("FP_ALBUM_DESK_PROOF");
            if(!string.IsNullOrEmpty(deskProof) && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                Directory.CreateDirectory(deskProof);
                Capture(Camera.main, Path.Combine(deskProof,"01-bedroom-intro.png"), null);
            }

            // A single book travels from the cabinet to the dining table. The front
            // leather board, pages and photo share the hinge on both passes.
            object FieldOf(object obj,string n)=>obj.GetType().GetField(n,Instance).GetValue(obj);
            var set=FieldOf(film,"set");
            var album=(Transform)FieldOf(set,"album");
            var board=(Transform)FieldOf(set,"board");
            var cast=FieldOf(film,"presentActing");
            var bookHand=FieldOf(FieldOf(cast,"Elena"),"Right");
            var middle=(Transform)FieldOf(bookHand,"middle");
            seek.Invoke(film,new object[]{40.75f});
            var shelf=album.position;
            Assert.That(album.gameObject.activeInHierarchy,Is.True);
            Assert.That(shelf.z,Is.GreaterThan(2.2f));
            Assert.That(board.right.x,Is.GreaterThan(.94f));
            seek.Invoke(film,new object[]{44.2f});
            Assert.That(album.position.y,Is.GreaterThan(shelf.y+.08f));
            Assert.That(Vector3.Distance(album.position,shelf),Is.GreaterThan(.4f));
            seek.Invoke(film,new object[]{52f});
            Assert.That(album.position.y,Is.LessThan(.85f));
            Assert.That(board.right.x,Is.GreaterThan(.94f));
            var mother=(Transform)FieldOf(FieldOf(cast,"Elena"),"Chest");
            var print=(Transform)FieldOf(set,"firstPhoto");
            void Upright(Transform image)
            {
                var away=(album.position-mother.position).normalized;
                Assert.That(Vector3.Dot(image.forward,away),Is.GreaterThan(.6f),"top of the print must point away from Elena");
                var top=Camera.main.WorldToViewportPoint(image.position+image.forward*.04f);
                var bottom=Camera.main.WorldToViewportPoint(image.position-image.forward*.04f);
                Assert.That(top.y,Is.GreaterThan(bottom.y),"print must read upright in the insert");
            }
            Upright(print);
            Upright(board.Find("School album page/Old print left/Printed emulsion"));
            Assert.That(album.InverseTransformPoint(print.position).x,Is.LessThan(-.10f),"leaf starts on Elena's right");
            seek.Invoke(film,new object[]{58.1f});
            Assert.That(album.InverseTransformPoint(print.position).x,Is.GreaterThan(.10f),"leaf lands on Elena's left");
            seek.Invoke(film,new object[]{90f});
            Upright((Transform)FieldOf(set,"secondPhoto"));
            foreach(float mark in new[]{47.55f,152.8f,153.51f})
            {
                seek.Invoke(film,new object[]{mark});
                var edge=board.TransformPoint(new Vector3(.247f,.015f,.134f));
                Assert.That(Vector3.Distance(middle.position,edge),Is.LessThan(.055f),"hand on binding at "+mark);
            }
            Assert.That(board.right.x,Is.LessThan(-.98f));
            Assert.That(board.Find("Right board").position.y,Is.GreaterThan(album.Find("Left board").position.y+.05f));
            seek.Invoke(film,new object[]{193.2f});
            var chest=(Transform)FieldOf(FieldOf(cast,"Elena"),"Chest");
            var elbow=(Transform)FieldOf(bookHand,"B");
            Assert.That(Vector3.Distance(elbow.position,chest.position),Is.GreaterThan(.19f));
            var lead=FieldOf(cast,"Adam");
            var shoulder=(Transform)FieldOf(FieldOf(lead,"Left"),"A");
            Assert.That(Vector3.Distance(shoulder.position,middle.position),Is.LessThan(.145f),"mother reaches the shoulder");
            var grip=(Transform)FieldOf(FieldOf(lead,"Right"),"middle");
            var headphones=(Transform)FieldOf(cast,"dinnerPhones");
            Assert.That(headphones.GetComponentsInChildren<MeshRenderer>().Length,Is.GreaterThanOrEqualTo(4));
            Assert.That(grip.name,Is.EqualTo("Hand_RMiddle1"));
            // Timeline wakes the bedroom character long after the table shot.
            // There must never be a second pair hidden behind the new headset.
            var roomSet=(Transform)FieldOf(cast,"roomPhones");
            var bedroomRig=FieldOf(cast,"Room");
            var skull=(Transform)FieldOf(bedroomRig,"Head");
            foreach(float mark in new[]{284.35f,285.71f,295.98f,300.63f,333.88f})
            {
                seek.Invoke(film,new object[]{mark});
                Assert.That(roomSet.gameObject.activeInHierarchy,Is.True);
                Assert.That(roomSet.GetComponentsInChildren<MeshRenderer>().Length,Is.GreaterThanOrEqualTo(18));
                foreach(var old in roomSet.parent.GetComponentsInChildren<Transform>().Where(x=>x.name=="Adam · fitted headphones"))
                    Assert.That(old.GetComponentsInChildren<Renderer>().Any(x=>x.enabled && !x.forceRenderingOff),Is.False);
                var lc=roomSet.Find("Left fork/Cup");
                var rc=roomSet.Find("Right fork/Cup");
                if(mark==285.71f || mark==295.98f)
                {
                    Assert.That(Vector3.Distance(roomSet.position,skull.position+skull.up*.095f+skull.forward*.025f),
                        Is.LessThan(.018f),"pads follow ear line");
                    Assert.That(Vector3.Angle(roomSet.right,skull.right),Is.LessThan(5f));
                }
                if(mark==284.35f || mark==300.63f)
                {
                    foreach(var gripSide in new[]{"Left","Right"})
                    {
                        var palm=(Transform)FieldOf(FieldOf(bedroomRig,gripSide),"middle");
                        var target=gripSide=="Left"?lc:rc;
                        Assert.That(Vector3.Distance(palm.position,target.position),Is.LessThan(.078f),gripSide+" grip at "+mark);
                    }
                }
                if(mark==333.88f)
                {
                    Assert.That(Vector3.Dot(rc.right,roomSet.forward),Is.GreaterThan(.71f),"cups swivel out");
                    Assert.That(Vector3.Dot(-lc.right,roomSet.forward),Is.GreaterThan(.71f));
                    Assert.That(Vector3.Distance(roomSet.position,skull.parent.position),Is.LessThan(.115f),"on collar");
                }
            }

            // Imported rigs, prop contacts and the two real sides of the door.
            Assert.That((int)t.GetProperty("RestagedPropCount").GetValue(film),Is.GreaterThanOrEqualTo(12));
            seek.Invoke(film,new object[]{264.9f});
            var desk = GameObject.Find("Bedroom authored / WritingDesk");
            var cabinet = GameObject.Find("Bedroom authored / NightCabinet");
            var wardrobe = GameObject.Find("Bedroom authored / VeneerWardrobe");
            Assert.That(desk,Is.Not.Null);
            Assert.That(cabinet,Is.Not.Null);
            Assert.That(wardrobe,Is.Not.Null);
            var desktop = desk.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.StartsWith("Beech__"));
            Assert.That(desktop.bounds.max.y,Is.EqualTo(.858f).Within(.025f), "desk top must support the TV and keyboard");
            Assert.That(desktop.sharedMaterial.GetTexture("_BumpMap"),Is.Not.Null);
            var paintedDrawers = desk.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.StartsWith("DeskPaint__"));
            var paintedCabinet = cabinet.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.StartsWith("CabinetPaint__"));
            Assert.That(paintedDrawers.sharedMaterial.mainTexture.name,Is.EqualTo("DeskOilPaint"));
            Assert.That(paintedCabinet.sharedMaterial.mainTexture.name,Is.EqualTo("CabinetOilPaint"));
            Assert.That(paintedDrawers.sharedMaterial,Is.Not.SameAs(paintedCabinet.sharedMaterial));
            Assert.That(desk.GetComponentsInChildren<Collider>(),Is.Empty, "retain only the authored scene collision");
            Assert.That(desk.transform.parent.GetComponent<BoxCollider>(),Is.Not.Null);
            var bedroom = desk.transform.parent.parent;
            var newDeskLamp = GameObject.Find("Bedroom authored / DeskLamp");
            Assert.That(newDeskLamp, Is.Not.Null);
            var lampShade = newDeskLamp.GetComponentsInChildren<MeshRenderer>()
                .SelectMany(renderer => renderer.sharedMaterials).Single(m => m.name == "OwnerLampShade");
            Assert.That(lampShade.mainTexture.name, Is.EqualTo("DeskLamp_Color"));
            Assert.That(lampShade.IsKeywordEnabled("_NORMALMAP"), Is.False);
            Assert.That(lampShade.IsKeywordEnabled("_SPECULARHIGHLIGHTS_OFF"), Is.True);
            Assert.That(newDeskLamp.GetComponentsInChildren<Collider>(), Is.Empty);
            var wardrobeRenderer = wardrobe.GetComponentInChildren<MeshRenderer>();
            Assert.That(wardrobeRenderer.sharedMaterial.mainTexture.name, Is.EqualTo("VeneerWardrobe_Color"));
            var wardrobeSolid = wardrobe.transform.parent.GetComponent<BoxCollider>();
            Assert.That(wardrobeSolid, Is.Not.Null);
            Assert.That(wardrobeSolid.bounds.size.x, Is.EqualTo(wardrobeRenderer.bounds.size.x).Within(.035f));
            Assert.That(wardrobeSolid.bounds.size.z, Is.EqualTo(wardrobeRenderer.bounds.size.z).Within(.035f));
            Assert.That(panelSurface.sharedMaterial.GetFloat("_Smoothness"), Is.LessThan(.35f));
            Assert.That(panelSurface.sharedMaterial.IsKeywordEnabled("_SPECULARHIGHLIGHTS_OFF"), Is.True);
            var radiator = GameObject.Find("Bedroom authored / Radiator");
            Assert.That(radiator, Is.Not.Null);
            Assert.That(radiator.scene, Is.EqualTo(workstation.scene));
            Assert.That(radiator.GetComponentsInChildren<Collider>(true), Is.Empty);
            var radiatorMeshes = radiator.GetComponentsInChildren<MeshRenderer>();
            Assert.That(radiatorMeshes.Any(r => r.sharedMaterial.mainTexture.name == "Radiator_Color" &&
                r.bounds.size.y > .58f), Is.True);
            var masonry = bedroom.Cast<Transform>().Single(x => x.name == "Bedroom window / masonry and jambs").GetComponentInChildren<MeshRenderer>();
            Assert.That(masonry.sharedMaterial.mainTexture.name, Is.EqualTo("Wallpaper"));
            Assert.That(masonry.sharedMaterial.GetTexture("_BumpMap").name, Is.EqualTo("WallpaperNormal"));
            var entrance = bedroom.Find("Entrance wall north").GetComponent<Renderer>();
            Assert.That(masonry.sharedMaterial.mainTextureScale.x,
                Is.GreaterThan(2 * entrance.sharedMaterial.mainTextureScale.x),
                "the design should not stretch on the walls around the door");
            var boards = bedroom.Find("Linoleum continuous from the corridor").GetComponent<Renderer>();
            Assert.That(boards.sharedMaterial.name, Does.Contain("Oak strip floor"));
            var courtyard = bedroom.Cast<Transform>().Single(x => x.name == "Bedroom window / blue-hour courtyard");
            var glazing = bedroom.Cast<Transform>().Single(x => x.name == "Bedroom window / glass");
            Assert.That(courtyard,Is.Not.Null);
            Assert.That(glazing,Is.Not.Null);
            Assert.That(courtyard.gameObject.activeInHierarchy && glazing.gameObject.activeInHierarchy,Is.True);
            Assert.That(courtyard.GetComponentsInChildren<Collider>(), Is.Empty);
            var viewLayers = courtyard.GetComponentsInChildren<MeshRenderer>();
            Assert.That(viewLayers.Length, Is.GreaterThanOrEqualTo(2), "distant street and foreground branches");
            Assert.That(viewLayers.Any(r => r.sharedMaterial.name == "Night street / bedroom"));
            if (!string.IsNullOrEmpty(deskProof) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                foreach (float at in new[] { 284.84f, 287.95f, 295.98f, 299.68f, 302.7f, 340.2f, 396.58f })
                {
                    seek.Invoke(film, new object[] { at });
                    Capture(Camera.main, Path.Combine(deskProof, FormattableString.Invariant($"03-bedroom-{at:000.00}.png")), null);
                }
            Assert.That(bedroom.Find("Wall beside bed").GetComponent<Renderer>().enabled,Is.False);
            seek.Invoke(film,new object[]{381.1f});
            Assert.That(GameObject.Find("Bedroom authored / WritingDesk"),Is.SameAs(desk));
            Assert.That(GameObject.Find("Bedroom authored / NightCabinet"),Is.SameAs(cabinet));
            foreach(string role in new[]{"ChildActors/Schoolboy","ChildActors/BigSister","Portrait/AdamPortrait"})
            {
                var asset=Resources.Load<GameObject>("FamilyAlbumCut/"+role);
                Assert.That(asset,Is.Not.Null,role);
                var parts=asset.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.That(parts.Length,Is.GreaterThan(8),role);
                var eyeBones=parts.First(r=>r.name.StartsWith("Irises")).bones.Select(b=>b.name).ToArray();
                Assert.That(eyeBones,Does.Contain("LeftEye"),role);
                Assert.That(eyeBones,Does.Contain("RightEye"),role);
                var brows=parts.First(r=>r.name=="Brow arcs");
                Assert.That(brows.sharedMesh.GetBlendShapeIndex("Concern"),Is.GreaterThanOrEqualTo(0),role);
            }
            var hairMaterial=Resources.Load<Material>("FamilyAlbumCut/Portrait/CombedHair");
            Assert.That(hairMaterial,Is.Not.Null);
            Assert.That(hairMaterial.GetTexture("_BaseMap"),Is.EqualTo(Resources.Load<Texture2D>("FamilyAlbumCut/Portrait/CombedHair")));
            Assert.That(hairMaterial.IsKeywordEnabled("_ALPHATEST_ON"),Is.True);
            foreach(string role in new[]{"ChildActors/Schoolboy","ChildActors/BigSister","Portrait/AdamPortrait","Portrait/SonyaPortrait"})
            {
                var parts=Resources.Load<GameObject>("FamilyAlbumCut/"+role).GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if(role=="Portrait/SonyaPortrait")
                {
                    var hair=parts.Single(r=>r.name=="Sonya soft layered hair");
                    Assert.That(hair.sharedMesh.vertexCount,Is.GreaterThan(500));
                    Assert.That(hair.bones.Any(b=>b && b.name=="Head"),Is.True,role);
                    Assert.That(hair.sharedMaterials.All(m=>m && m.name.StartsWith("SonyaMH_Hair")),Is.True,role);
                    continue;
                }
                foreach(string layer in new[]{"Groom Roots","Groom Drift","Groom Shade","Groom Sun"})
                {
                    var hair=parts.First(r=>r.name==layer);
                    Assert.That(hair.bones.Any(b=>b && b.name=="Head"),Is.True,role+" "+layer);
                }
            }
            Assert.That(Resources.Load<Texture2D>("FamilyAlbumCut/Portrait/AmberIris"),Is.Not.Null);
            Assert.That(Resources.Load<Texture2D>("FamilyAlbumCut/Portrait/HairStrand"),Is.Not.Null);
            seek.Invoke(film,new object[]{13.7f});
            var phone=GameObject.Find("Adam's recording");
            Assert.That(phone,Is.Not.Null);
            Assert.That(Vector3.Distance(phone.transform.position,grip.position),Is.LessThan(.052f));
            Assert.That(phone.transform.position.y,Is.GreaterThan(.68f),"phone must stay on the raised tabletop");
            var glass=phone.GetComponentsInChildren<MeshRenderer>().First(x=>x.name.StartsWith("Glass__"));
            Assert.That(glass.sharedMaterial.name,Does.Contain("Album contact material"));
            var meshBounds=glass.bounds;
            Assert.That(meshBounds.size.magnitude,Is.InRange(.09f,.18f),"phone should be the size of a hand");
            Assert.That(Vector3.Distance(phone.transform.position,GameObject.Find("Герой · за столом")
                .GetComponentsInChildren<Transform>().First(b=>b.name=="Hand_R").position),Is.LessThan(.16f));
            seek.Invoke(film,new object[]{101.15f});
            Assert.That(GameObject.Find("Adam at the threshold"),Is.Not.Null);
            var lever=GameObject.Find("Lever spindle").transform;
            var upright=lever.rotation;
            seek.Invoke(film,new object[]{100.28f});
            Assert.That(Quaternion.Angle(lever.rotation,upright),Is.GreaterThan(9));
            seek.Invoke(film,new object[]{207.76f});
            var performance=Find("FamilyPortrait.Cinematics.IntroStoryPerformance");
            var face=(SkinnedMeshRenderer)performance.GetType().GetField("adamFace").GetValue(performance);
            Assert.That(face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("Photo Smile")),Is.Zero);
            seek.Invoke(film,new object[]{208.03f});
            Assert.That(face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("Photo Smile")),Is.GreaterThan(30));
            seek.Invoke(film,new object[]{208.18f});
            yield return null;
            var sensor=Find("FamilyPortrait.Cinematics.IntroPhoneCamera");
            Assert.That(sensor.GetType().GetProperty("HasPhotograph").GetValue(sensor),Is.EqualTo(true));
            Assert.That(face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("Photo Smile")),Is.Zero);
            seek.Invoke(film,new object[]{255.35f});
            Assert.That(GameObject.Find("Sonya at the threshold"),Is.Not.Null);
            void CheckChild(string role,string skin,string detail)
            {
                var parts=GameObject.Find(role).GetComponentsInChildren<SkinnedMeshRenderer>();
                Assert.That(parts.First(r=>r.name=="Groom Drift").sharedMaterial,Is.EqualTo(hairMaterial));
                Assert.That(parts.Any(r=>r.name==detail && r.enabled),Is.True,role+" "+detail);
                var props=new MaterialPropertyBlock();
                parts.First(r=>r.name.StartsWith("Anatomical")).GetPropertyBlock(props);
                Assert.That(props.GetTexture("_BaseMap").name,Is.EqualTo(skin));
            }
            CheckChild("Sonya at the threshold","SisterSkin","Knit Buttons");
            CheckChild("Adam at the threshold","SchoolboySkin","Knit Brick");
            Vector3 Wrist(string role,string bone)=>GameObject.Find(role).GetComponentsInChildren<Transform>()
                .First(b=>b.name==bone).position;
            seek.Invoke(film,new object[]{251.82f});
            const string seatedGirl="Sonya at the threshold";
            Assert.That(Wrist(seatedGirl,"RightHand").z-Wrist(seatedGirl,"RightUpLeg").z,
                Is.GreaterThan(.12f),"Sonya braces outside her thigh");
            var girlSkin=GameObject.Find(seatedGirl).GetComponentsInChildren<SkinnedMeshRenderer>()
                .First(r=>r.name.StartsWith("Anatomical"));
            var hands=new Mesh();
            try
            {
                girlSkin.BakeMesh(hands);
                // BakeMesh already accounts for the imported model scale.
                var plane=GameObject.Find(seatedGirl).transform.parent.position.y;
                var pose=girlSkin.transform;
                float lowest=hands.vertices.Min(v=>(pose.position+pose.rotation*v).y)-plane;
                Assert.That(lowest,Is.InRange(-.004f,.012f),"fingertips at the floor");
            }
            finally { UnityEngine.Object.Destroy(hands); }
            seek.Invoke(film,new object[]{258.4f});
            var child=Wrist("Adam at the threshold","LeftHand");
            var sister=Wrist("Sonya at the threshold","LeftHand");
            Assert.That(child.z,Is.LessThan(-96));
            Assert.That(sister.z,Is.GreaterThan(-96));
            Assert.That(Vector3.Distance(sister,child),Is.LessThan(.31f));
            seek.Invoke(film,new object[]{275.76f});
            Assert.That(GameObject.Find("Unsent draft").GetComponent<Text>().text,Is.EqualTo("Забери меня отсюда."));
            seek.Invoke(film,new object[]{282.94f});
            Assert.That(GameObject.Find("Sent reply").GetComponent<Text>().text,Is.EqualTo("Спасибо, что приехала."));
            seek.Invoke(film,new object[]{315.35f});
            var leaf=GameObject.Find("Bedroom authored / Door leaf");
            var roomPlate=GameObject.Find("Bedroom authored / Room escutcheon");
            var hallPlate=GameObject.Find("Bedroom authored / Hall escutcheon");
            Assert.That(leaf,Is.Not.Null);
            Assert.That(roomPlate,Is.Not.Null);
            Assert.That(hallPlate,Is.Not.Null);
            Assert.That(hallPlate.transform.IsChildOf(leaf.transform.parent),Is.True);
            Assert.That(roomPlate.transform.parent,Is.EqualTo(hallPlate.transform.parent));
            Assert.That(Vector3.Dot(roomPlate.transform.forward,hallPlate.transform.forward),Is.LessThan(-.99f));
            seek.Invoke(film,new object[]{317.36f});
            Assert.That(GameObject.Find("Bedroom authored / Door leaf"),Is.SameAs(leaf));
            Assert.That(deskLight.shadows,Is.EqualTo(LightShadows.Soft),"restore bedroom shadows");
            Assert.That(roomPlate.activeInHierarchy && hallPlate.activeInHierarchy,Is.True);
            var leverInRoom=GameObject.Find("Bedroom lever spindle").transform;
            var depressed=leverInRoom.localRotation;
            float GripHeight(Transform spindle)=>spindle.GetComponentsInChildren<MeshRenderer>()
                .Single(r=>r.name.Contains("arcing")).bounds.center.y-spindle.position.y;
            var leverInHall=hallPlate.transform.Find("Hall lever spindle");
            float roomDown=GripHeight(leverInRoom), hallDown=GripHeight(leverInHall);
            seek.Invoke(film,new object[]{317.96f});
            Assert.That(Quaternion.Angle(leverInRoom.localRotation,depressed), Is.GreaterThan(18));
            Assert.That(GripHeight(leverInRoom)-roomDown,Is.GreaterThan(.012f));
            Assert.That(GripHeight(leverInHall)-hallDown,Is.GreaterThan(.012f));
            Assert.That(GameObject.Find("Album hero / DoorKey"),Is.Null);
            var title=GameObject.Find("FAMILY PORTRAIT — title").GetComponent<CanvasGroup>();
            seek.Invoke(film,new object[]{390.5f});
            Assert.That(title.alpha,Is.Zero);
            seek.Invoke(film,new object[]{401.45f});
            Assert.That(title.alpha,Is.GreaterThan(.98f));
            seek.Invoke(film,new object[]{380.66f});
            Assert.That(GameObject.Find("Bedroom authored / Door leaf"),Is.SameAs(leaf));
            Assert.That(roomPlate.activeInHierarchy && hallPlate.activeInHierarchy,Is.True);
            var corridorSpindle = hallPlate.transform.Find("Hall lever spindle");
            Assert.That(corridorSpindle, Is.Not.Null);
            var corridorHandle = corridorSpindle.GetComponentsInChildren<MeshRenderer>()
                .Single(r => r.name.Contains("arcing"));
            Assert.That(Vector3.Dot(corridorHandle.bounds.center-corridorSpindle.position,hallPlate.transform.right),
                Is.LessThan(-.02f), "the corridor lever points to the right in the key shot without moving the keyhole");
            var key=GameObject.Find("Album hero / DoorKey");
            var hand=GameObject.Find("Album hero / KeyHand");
            Assert.That(key,Is.Not.Null); Assert.That(hand,Is.Not.Null);
            var articulated = hand.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Where(r => r.sharedMesh && r.sharedMesh.GetBlendShapeIndex("Reach") >= 0
                    && r.sharedMesh.GetBlendShapeIndex("Pressure") >= 0).ToArray();
            var unitedSkin = articulated.Where(r => r.name.StartsWith("Skin__",StringComparison.Ordinal)).ToArray();
            Assert.That(unitedSkin.Length, Is.EqualTo(1), "one continuous hand, not separate finger meshes");
            Assert.That(articulated.Count(r => r.name.StartsWith("Nail__",StringComparison.Ordinal)), Is.EqualTo(5));
            var pinch = unitedSkin[0];
            int reachShape = pinch.sharedMesh.GetBlendShapeIndex("Reach");
            int pressureShape = pinch.sharedMesh.GetBlendShapeIndex("Pressure");
            int liftShape=pinch.sharedMesh.GetBlendShapeIndex("ThumbOff");
            int unfoldShape=pinch.sharedMesh.GetBlendShapeIndex("IndexOff");
            Assert.That(liftShape,Is.GreaterThanOrEqualTo(0));
            Assert.That(unfoldShape,Is.GreaterThanOrEqualTo(0));
            Assert.That(pinch.sharedMaterial.mainTexture.name,Is.EqualTo("ElenaHand"));
            Assert.That(hand.GetComponentsInChildren<Renderer>().Any(r=>r.name.StartsWith("Bordeaux__")),Is.True);
            // Check the rendered skin against both sides of the brass wire.
            // FBX scale lives above the mesh, so measure in world metres.
            void AssertPinch()
            {
                var baked=new Mesh();
                try
                {
                    pinch.BakeMesh(baked);
                    float above=float.PositiveInfinity, below=float.PositiveInfinity;
                    var axes=Quaternion.Inverse(key.transform.rotation);
                    foreach(var vertex in baked.vertices)
                    {
                        var v=axes*(pinch.transform.TransformPoint(vertex)-key.transform.position);
                        if(v.x<.006f || v.y<.046f)continue;
                        float x=v.x/.024f, y=(v.y-.044f)/.028f;
                        float r=Mathf.Sqrt(x*x+y*y);
                        float separation=new Vector3(v.x*(1-1/r),(v.y-.044f)*(1-1/r),v.z).magnitude;
                        if(v.z>.002f)above=Mathf.Min(above,separation);
                        if(v.z<-.002f)below=Mathf.Min(below,separation);
                    }
                    Assert.That(above,Is.InRange(.0038f,.0062f),"thumb on the top of the bow");
                    Assert.That(below,Is.InRange(.0038f,.0062f),"index under the bow");
                }
                finally { UnityEngine.Object.Destroy(baked); }
            }
            seek.Invoke(film,new object[]{380.24f});
            Assert.That(pinch.GetBlendShapeWeight(reachShape), Is.GreaterThan(35f), "the free fingers reach forward");
            AssertPinch();
            seek.Invoke(film,new object[]{380.66f});
            var priorTurn=key.transform.rotation;
            float priorGap=Vector3.Distance(key.transform.position,hand.transform.position);
            seek.Invoke(film,new object[]{381.1f});
            var seatedPosition=key.transform.position;
            AssertPinch();
            seek.Invoke(film,new object[]{381.46f});
            AssertPinch();
            Assert.That(Quaternion.Angle(priorTurn,key.transform.rotation),Is.GreaterThan(40f),
                "The lock sound must land after the wrist visibly turns");
            Assert.That(Vector3.Distance(seatedPosition,key.transform.position),Is.LessThan(.001f),
                "The blade must stay seated in the lock while the wrist turns");
            seek.Invoke(film,new object[]{382.11f});
            Assert.That(Quaternion.Angle(priorTurn,key.transform.rotation),Is.GreaterThan(40f));
            Assert.That(Vector3.Distance(key.transform.position,hand.transform.position),Is.EqualTo(priorGap).Within(.0005f));
            Assert.That(pinch.GetBlendShapeWeight(pressureShape), Is.GreaterThan(35f), "fingers squeeze during torque");
            seek.Invoke(film,new object[]{382.24f});
            Assert.That(pinch.GetBlendShapeWeight(liftShape),Is.GreaterThan(pinch.GetBlendShapeWeight(unfoldShape)+20f));
            seek.Invoke(film,new object[]{382.73f});
            Assert.That(pinch.GetBlendShapeWeight(unfoldShape),Is.GreaterThan(95f));
            Assert.That(pinch.GetBlendShapeWeight(reachShape), Is.GreaterThan(60f), "fingers let go separately");
            Assert.That(Vector3.Distance(key.transform.position,seatedPosition),Is.LessThan(.001f));
            Assert.That(Vector3.Distance(key.transform.position,hand.transform.position),Is.GreaterThan(priorGap+.04f));

            // Start the first recorded voice through the runtime AudioSource.
            float first = (float)cueStart.Invoke(film,new object[]{1});
            seek.Invoke(film,new object[]{first-.02f});
            paused.Invoke(film,new object[]{false});
            var dialogue = Find("FamilyPortrait.Cinematics.IntroDialogueView");
            var voice = (AudioSource)dialogue.GetType().GetField("voice", Instance).GetValue(dialogue);
            yield return Until(() => voice.isPlaying, 6f, "first line in the family album cut");
            Assert.That(voice.clip.name,Is.EqualTo("album.01"));

            paused.Invoke(film,new object[]{true});
            seek.Invoke(film,new object[]{399.18f});
            var peek = GameObject.Find("Album glimpse / room at the end of the hall");
            Assert.That(peek, Is.Not.Null, "the hall opens onto authored room dressing");
            Assert.That(peek.GetComponentsInChildren<Collider>(), Is.Empty, "the glimpse does not add a gameplay room");
            var hallLamp = peek.transform.Find("Lamp from the next room").GetComponent<Light>();
            float fullLight = hallLamp.intensity;
            Assert.That(fullLight, Is.GreaterThan(0f));
            seek.Invoke(film,new object[]{402.52f});
            Assert.That(peek.activeInHierarchy, Is.True, "the room stays visible while its lamp recedes");
            Assert.That(hallLamp.intensity, Is.GreaterThan(0f).And.LessThan(fullLight*.75f));
            seek.Invoke(film,new object[]{403.15f});
            Assert.That(peek.activeSelf, Is.False, "only the cinematic room is hidden for the cutaway");
            seek.Invoke(film,new object[]{399.18f});
            Assert.That(hallLamp.intensity, Is.EqualTo(fullLight).Within(.001f),
                "seeking back restores the authored light");
            var playAdam = GameObject.Find("YoungManGameplay");
            Assert.That(playAdam, Is.Not.Null, "the threshold features the actual gameplay actor");
            Assert.That(GameObject.Find("Bedroom authored / Workstation"),Is.SameAs(workstation));
            Assert.That(GameObject.Find("Bedroom authored / KeyboardAndMouse"),Is.SameAs(keyboard));
            Assert.That(GameObject.Find("Desk insert · childhood television"),Is.Null,
                "the distortion CRT must not occupy the monitor's spot at the reveal");
            var motorControl=Find("FamilyPortrait.Combat.PlayerCombat");
            var canControl=motorControl.GetType().GetProperty("CanControl");
            Assert.That((bool)canControl.GetValue(motorControl), Is.False, "no input before the cut ends");
            Assert.That(Vector3.Dot(playAdam.transform.forward, Vector3.left), Is.GreaterThan(.85f),
                "Adam is looking into the corridor");
            seek.Invoke(film,new object[]{405.29f});
            var outgoingPicture = Camera.main;
            var filmPicture = (Component)t.GetField("arrivalPicture", Instance).GetValue(film);
            var filmVolume = filmPicture.GetType().GetField("apartmentLook", Instance).GetValue(filmPicture);
            var volumeWeight = filmVolume.GetType().GetField("weight");
            Assert.That((float)volumeWeight.GetValue(filmVolume), Is.EqualTo(0f).Within(.0001f), "film-only grade is gone before control");
            var matchedAmbient = RenderSettings.ambientSkyColor;
            var matchedEquator = RenderSettings.ambientEquatorColor;
            var matchedGround = RenderSettings.ambientGroundColor;
            var matchedIntensity = RenderSettings.ambientIntensity;
            if (!string.IsNullOrEmpty(deskProof) && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
                Capture(outgoingPicture, Path.Combine(deskProof, "00-last-intro-frame.png"), null);
            seek.Invoke(film,new object[]{duration-.62f});
            paused.Invoke(film,new object[]{false});
            yield return Until(GameplayReady,20f,"actual end of the family album cut");
            Assert.That(Find("FamilyPortrait.Cinematics.IntroAlbumFilm"), Is.Null, "No live film on the first controllable frame");
            Assert.That(GameObject.Find("Album arrival dissolve"), Is.Null, "no black curtain during the handoff");
            Assert.That(GameObject.Find("YoungManGameplay"), Is.SameAs(playAdam), "no actor swap on the first input frame");
            Assert.That(GameObject.Find("Album glimpse / room at the end of the hall"),Is.Null);
            Assert.That((bool)canControl.GetValue(motorControl), Is.True);
            yield return Until(() => !SceneManager.GetSceneByName("Intro").IsValid(), 10f, "complete async scene unload");
            yield return null;
            AssertAlbumUnloaded();
            Assert.That(Camera.main.orthographic,Is.False);
            Assert.That(Camera.main.fieldOfView,Is.EqualTo(30f).Within(.01f));
            Assert.That(Vector4.Distance(RenderSettings.ambientSkyColor, matchedAmbient), Is.LessThan(.002f));
            Assert.That(Vector4.Distance(RenderSettings.ambientEquatorColor, matchedEquator), Is.LessThan(.002f));
            Assert.That(Vector4.Distance(RenderSettings.ambientGroundColor, matchedGround), Is.LessThan(.002f));
            Assert.That(RenderSettings.ambientIntensity, Is.EqualTo(matchedIntensity).Within(.001f));
            Assert.That(GameObject.Find("Floor map"),Is.Not.Null);
            Assert.That(GameObject.Find("Bedroom authored / Door leaf"),Is.SameAs(leaf));
            Assert.That(GameObject.Find("Bedroom authored / Room escutcheon"),Is.SameAs(roomPlate));
            Assert.That(GameObject.Find("Bedroom authored / WritingDesk"),Is.SameAs(desk));
            Assert.That(GameObject.Find("Bedroom authored / NightCabinet"),Is.SameAs(cabinet));
            Assert.That(GameObject.Find("Bedroom authored / Workstation"),Is.SameAs(workstation));
            Assert.That(GameObject.Find("Bedroom authored / KeyboardAndMouse"),Is.SameAs(keyboard));
            Assert.That(GameObject.Find("Desk insert · childhood television"),Is.Null);
            if(!string.IsNullOrEmpty(deskProof) && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
                Capture(Camera.main, Path.Combine(deskProof,"02-bedroom-gameplay.png"), null);
            Assert.That(GameObject.Find("Bedroom authored / DeskArchive"), Is.SameAs(archive));
            Assert.That(GameObject.Find("Bedroom authored / Stationery"), Is.SameAs(scorebook));
            Assert.That(GameObject.Find("Adam's handwritten mixtape"), Is.SameAs(mixtape));
            Assert.That(leaf.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterial),Is.True);
            Assert.That(Quaternion.Angle(leverInRoom.localRotation,Quaternion.identity),Is.LessThan(.5f));
            Assert.That(courtyard.gameObject.activeSelf,Is.False,"The exterior must not show on the gameplay cutaway");
            Assert.That(glazing.gameObject.activeSelf,Is.False);
            Assert.That(masonry.sharedMaterial.mainTexture.name, Is.EqualTo("Wallpaper"));
            Assert.That(GameObject.Find("Bedroom authored / DeskLamp"), Is.SameAs(newDeskLamp));
            Assert.That(GameObject.Find("Bedroom authored / VeneerWardrobe"), Is.SameAs(wardrobe));
            Assert.That(newDeskLamp.scene.name, Is.EqualTo("Childhood"));
            Assert.That(GameObject.Find("Bedroom authored / Radiator"), Is.SameAs(radiator));
        }

        [UnityTest]
        public IEnumerator AlbumCutCameraLiftKeepsCompositionAcrossAspectRatios()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            Assert.That(film, Is.Not.Null);
            var arrival=Find("FamilyPortrait.Cinematics.ChildhoodArrival");
            Transform actor=((GameObject)arrival.GetType().GetField("player",Instance).GetValue(arrival)).transform;
            Camera live=(Camera)arrival.GetType().GetProperty("GameplayCamera").GetValue(arrival);
            Camera cut=Camera.main;
            var seek=film.GetType().GetMethod("Seek");
            film.GetType().GetMethod("SetPaused").Invoke(film,new object[]{true});
            Vector3 mark=actor.position+Vector3.up*1.1f;
            foreach(float aspect in new[]{4f/3f,16f/9f,21f/9f})
            {
                cut.aspect=aspect;
                seek.Invoke(film,new object[]{387.28f});
                Quaternion hallwayHeading=cut.transform.rotation;
                for(int i=1;i<=16;i++)
                {
                    seek.Invoke(film,new object[]{Mathf.Lerp(387.28f,401.60f,i/16f)});
                    Assert.That(Quaternion.Angle(hallwayHeading,cut.transform.rotation),Is.LessThan(.05f),
                        "corridor reveal holds a single heading until the lift");
                }
                seek.Invoke(film,new object[]{401.62f});
                Vector3 first=cut.WorldToViewportPoint(mark);
                Vector3 last=live.WorldToViewportPoint(mark);
                Vector3 before=first;
                float elevation=cut.transform.position.y;
                for(int i=1;i<=32;i++)
                {
                    seek.Invoke(film,new object[]{Mathf.Lerp(401.62f,404.63f,i/32f)});
                    Vector3 now=cut.WorldToViewportPoint(mark);
                    Assert.That(now.z, Is.GreaterThan(cut.nearClipPlane));
                    Assert.That(now.x, Is.InRange(Mathf.Min(before.x,last.x)-.003f,Mathf.Max(before.x,last.x)+.003f));
                    Assert.That(now.y, Is.InRange(Mathf.Min(before.y,last.y)-.003f,Mathf.Max(before.y,last.y)+.003f));
                    Assert.That(cut.transform.position.y, Is.GreaterThanOrEqualTo(elevation-.001f));
                    Assert.That(Mathf.Abs(Vector3.Dot(cut.transform.right,Vector3.up)),Is.LessThan(.001f));
                    before=now;
                    elevation=cut.transform.position.y;
                }
                Assert.That(cut.orthographic, Is.False);
                Assert.That(live.orthographic, Is.False);
                Assert.That(cut.fieldOfView,Is.EqualTo(live.fieldOfView).Within(.0001f));
                Assert.That(Vector3.Distance(cut.transform.position,live.transform.position),Is.LessThan(.001f));
                Assert.That(Quaternion.Angle(cut.transform.rotation,live.transform.rotation),Is.LessThan(.01f));
            }
        }

        [UnityTest]
        public IEnumerator AlbumCutRemainsSkippable() => SkipAlbumAt(.4f);

        [UnityTest]
        public IEnumerator AlbumCutSkipAtSecondMemory() => SkipAlbumAt(253.7f);

        [UnityTest]
        public IEnumerator AlbumCutSkipAtKey() => SkipAlbumAt(379.82f);

        [UnityTest]
        public IEnumerator AlbumCutSkipDuringCameraLift() => SkipAlbumAt(404.80f, true);

        private IEnumerator SkipAlbumAt(float time, bool duringCameraLift = false)
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            Assert.That(film,Is.Not.Null);
            Transform preludeActor = null;
            Quaternion startFacing = Quaternion.identity;
            if (duringCameraLift)
            {
                var arrival = Find("FamilyPortrait.Cinematics.ChildhoodArrival");
                preludeActor = ((GameObject)arrival.GetType().GetField("player", Instance).GetValue(arrival)).transform;
                startFacing = preludeActor.rotation;
                // Exercise the held-button skip, not the nearby natural Timeline end.
                film.GetType().GetMethod("SetPaused").Invoke(film,new object[]{true});
            }
            film.GetType().GetMethod("Seek").Invoke(film,new object[]{time});
            if (duringCameraLift)
                Assert.That(Quaternion.Angle(preludeActor.rotation,startFacing), Is.GreaterThan(15f),
                    "the shot must actually turn Adam away from the default spawn facing");
            var lighting = Find("FamilyPortrait.Environment.RoomLightRig");
            Assert.That(lighting, Is.Not.Null);
            var leaf=GameObject.Find("Bedroom authored / Door leaf");
            Assert.That(leaf,Is.Not.Null);
            pad = UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,
                new GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.Start));
            yield return Until(GameplayReady, 20f, "held skip from family album cut");
            Assert.That(Find("FamilyPortrait.Cinematics.IntroAlbumFilm"), Is.Null, "No live film on the first controllable frame");
            Assert.That(GameObject.Find("Album arrival dissolve"), Is.Null, "skip does not wait for the natural reveal");
            if (duringCameraLift)
                Assert.That(Quaternion.Angle(preludeActor.rotation,startFacing), Is.LessThan(.5f),
                    "skip must restore the default facing, not keep the look into the corridor");
            yield return Until(() => !SceneManager.GetSceneByName("Intro").IsValid(), 10f, "complete async scene unload");
            yield return null;
            AssertAlbumUnloaded();
            var activeLights = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(component => component.GetType().Name == "RoomLightRig").ToArray();
            Assert.That(activeLights.Length, Is.EqualTo(1));
            if (duringCameraLift) Assert.That(activeLights[0], Is.SameAs(lighting));
            Assert.That(GameObject.Find("Album glimpse / room at the end of the hall"),Is.Null);
            Assert.That(GameObject.Find("Bedroom authored / Door leaf"),Is.SameAs(leaf));
            Assert.That(GameObject.Find("Bedroom authored / Workstation"),Is.Not.Null);
            Assert.That(GameObject.Find("Bedroom authored / KeyboardAndMouse"),Is.Not.Null);
            Assert.That(GameObject.Find("Desk insert · childhood television"),Is.Null);
        }

        private static void AssertAlbumUnloaded()
        {
            Assert.That(Camera.main.orthographic, Is.False);
            Assert.That(Camera.main.fieldOfView, Is.EqualTo(30f).Within(.01f));
            Assert.That(Find("FamilyPortrait.Cinematics.IntroAlbumFilm"), Is.Null);
            var remaining=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            Assert.That(remaining.Any(t=>t.name.StartsWith("Album hero /") ||
                t.name=="Cinematic mirror fragment" || t.name=="Sonya • hallway farewell" ||
                t.name=="Album and childhood memory backlot" || t.name=="Album • film frame"),Is.False);
            Assert.That(UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .Any(a=>a.name.StartsWith("Album •") || a.isPlaying && a.clip && a.clip.name.StartsWith("album.")),Is.False);
        }

        [UnityTest]
        public IEnumerator DinnerBlockingMovesActorsAndChairsBeforeThePhotograph()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var nodes = director.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform sonya = nodes.Single(t => t.name == "Соня · сестра").Find("Aunt");
            Transform elena = nodes.Single(t => t.name == "Елена · мать").Find("Mother");
            Transform chair = nodes.Single(t => t.name == "Walnut dining chair · 4");
            Transform left = sonya.Find("Left hip/Left knee/Foot");
            Transform right = sonya.Find("Right hip/Right knee/Foot");
            director.time = StageTime(17.50);
            director.Evaluate();
            yield return null;
            Vector3 seated = sonya.position;
            Vector3 motherSeated = elena.position;
            const string modelName = "Family dining chair - fitted visual";
            var replacements = nodes.Where(t => t.name == modelName).ToArray();
            Assert.That(replacements.Length, Is.EqualTo(7));
            Transform chairVisual = chair.Find(modelName);
            Assert.That(chairVisual, Is.Not.Null, "The authored chair keeps its matching Timeline target.");
            Assert.That(chairVisual.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
            Assert.That(chair.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled), Is.EqualTo(1));
            Vector3 chairVisualStart = chairVisual.position;
            Vector3 chairStart = chair.position;
            director.time = StageTime(21.67);
            director.Evaluate();
            yield return null;
            Assert.That(sonya.position.y - seated.y, Is.GreaterThan(.26f), "Sonya stands, not just moves her arms.");
            Assert.That(Vector3.Distance(chair.position, chairStart), Is.GreaterThan(.48f), "Her chair moves with the rise.");
            Assert.That(Vector3.Distance(chairVisual.position, chairVisualStart), Is.GreaterThan(.46f), "The new visual follows the chair movement.");
            float span = 0f, floor = float.MaxValue, travel = 0f;
            Vector3 previous = sonya.position;
            for (double t = 21.7; t < 26; t += 1.0 / 24)
            {
                director.time = StageTime(t);
                director.Evaluate();
                yield return null;
                span = Mathf.Max(span, Mathf.Abs(left.position.y - right.position.y));
                floor = Mathf.Min(floor, left.position.y, right.position.y);
                Assert.That(Vector3.Distance(sonya.position, previous), Is.LessThan(.15f), "No teleport during the crossing.");
                travel += Vector3.Distance(sonya.position, previous);
                previous = sonya.position;
            }
            Assert.That(span, Is.GreaterThan(.035f), "Feet lift separately during the actual steps.");
            Assert.That(floor, Is.GreaterThan(-.06f), "Sole contacts must not sink through the floor.");
            Assert.That(Vector3.Distance(sonya.position, seated), Is.GreaterThan(1.15f), "She has moved around the table.");
            Assert.That(travel, Is.GreaterThan(1.0f), "After standing, Sonya walks at least a metre before the invitation.");
            director.time = StageTime(36.68);
            director.Evaluate();
            yield return null;
            Assert.That(elena.position.y - motherSeated.y, Is.GreaterThan(.27f));
            Assert.That(Vector3.Distance(elena.position, motherSeated), Is.GreaterThan(1.4f));
            Vector3 settled = elena.position;
            director.time = StageTime(17.50);
            director.Evaluate();
            yield return null;
            Assert.That(Vector3.Distance(sonya.position, seated), Is.LessThan(.005f));
            director.time = StageTime(36.68);
            director.Evaluate();
            yield return null;
            Assert.That(Vector3.Distance(elena.position, settled), Is.LessThan(.005f));
        }


        [UnityTest]
        public IEnumerator DirectorCutStartsOnMovingCandlesAndOpensOutToTheFamily()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            var camera = Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var cake = GameObject.Find("Birthday cake and candles").transform;
            var flame = cake.Find("Candle flame · film 1");
            Assert.That(flame, Is.Not.Null);

            director.time = StageTime(.61);
            director.Evaluate();
            yield return null;
            float detail = Vector3.Distance(camera.transform.position, cake.position);
            Assert.That(detail, Is.InRange(.35f, 1.60f));
            Assert.That(flame.localScale.x, Is.InRange(.008f, .036f));
            Assert.That(flame.localScale.z, Is.InRange(.008f, .036f));
            var firstFlame = flame.localRotation;

            director.time = StageTime(1.20);
            director.Evaluate();
            yield return null;
            Assert.That(Quaternion.Angle(firstFlame, flame.localRotation), Is.GreaterThan(.3f));

            director.time = StageTime(1.88);
            director.Evaluate();
            yield return null;
            Assert.That(Vector3.Distance(camera.transform.position, cake.position), Is.GreaterThan(detail + 1.7f),
                "Cut from the local candle detail to a composed wide of the family.");
            Assert.That(camera.orthographic, Is.False);
        }

        [UnityTest]
        public IEnumerator QuietActingContinuesThroughDinnerAndBedroom()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var sequence = Find("FamilyPortrait.Cinematics.IntroSequence");
            var actors = director.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();

            foreach (var (name, start, peak) in new[] {
                ("Elena", 3.56, 4.14), ("Viktor", 14.33, 15.20), ("Sonya", 27.98, 28.83),
                ("Elena", 48.70, 49.60) })
            {
                Transform model = actors.Single(t => t.name == name + " · visual");
                Transform head = model.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Head");
                var spine = model.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Spine1");
                director.time = StageTime(start);
                director.Evaluate();
                yield return null;
                Quaternion previousHead = head.localRotation;
                Quaternion previousSpine = spine.localRotation;
                director.time = StageTime(peak);
                director.Evaluate();
                yield return null;
                Assert.That(Quaternion.Angle(previousHead, head.localRotation), Is.GreaterThan(.8f), $"{name} head at {peak}");
                Assert.That(Quaternion.Angle(previousSpine, spine.localRotation), Is.GreaterThan(.25f), $"{name} torso at {peak}");
            }

            foreach (var (name, peak) in new[] { ("seatedAdam", 10.83), ("bedroomAdam", 75.43) })
            {
                var acting = sequence.GetType().GetField(name, Instance).GetValue(sequence);
                Assert.That(acting, Is.Not.Null, name);
                Transform actor = (Transform)acting.GetType().GetField("actor", Instance).GetValue(acting);
                Transform head = (Transform)acting.GetType().GetField("head", Instance).GetValue(acting);
                director.time = StageTime(peak);
                director.Evaluate();
                Assert.That(actor.gameObject.activeInHierarchy, Is.True, name);
                Quaternion authored = head.localRotation;
                yield return null;
                Quaternion performed = head.localRotation;
                Assert.That(Quaternion.Angle(authored, performed), Is.InRange(1f, 9f), name);
                yield return null;
                yield return null;
                Assert.That(Quaternion.Angle(performed, head.localRotation), Is.LessThan(.06f),
                    "A paused pose must not accumulate the acting offset.");
            }
        }

        [UnityTest]
        public IEnumerator PhotographComesFromThePhoneAndAdamLeavesHisChair()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);

            var phone = Find("FamilyPortrait.Cinematics.IntroPhoneCamera");
            Assert.That(phone, Is.Not.Null);
            var camera = (Camera)phone.GetType().GetProperty("Sensor").GetValue(phone);
            var capture = phone.GetType().GetProperty("Photograph");
            var actors = director.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Bone(Transform actor, string name) =>
                actor.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
            Transform seated = actors.Single(t => t.name == "Герой · за столом");
            Transform walking = actors.Single(t => t.name == "Герой · коридор");
            Transform lens = actors.Single(t => t.name == "Elena's timer").Find("Camera lens");
            Assert.That(camera.transform.IsChildOf(lens), Is.True);
            Assert.That(Vector3.Distance(camera.transform.position, lens.position), Is.LessThan(.02f));

            director.time = StageTime(45.4);
            director.Evaluate();
            yield return null;
            Assert.That((RenderTexture)capture.GetValue(phone), Is.Null);
            var viewfinder = lens.parent.GetComponentsInChildren<RawImage>(true).Single();
            var print = actors.Single(t => t.name == "Captured photograph").GetComponent<RawImage>();
            Assert.That(viewfinder.enabled && viewfinder.texture is RenderTexture, Is.True);
            Assert.That(print.enabled, Is.False);
            Assert.That(print.material.shader.name, Is.EqualTo("FamilyPortrait/Intro/Photographic Paper"));
            Assert.That(print.material.shader.isSupported, Is.True);
            Assert.That(viewfinder.material, Is.Not.SameAs(print.material));
            var hips = Bone(seated, "Pelvis");
            Assert.That(hips.position.y, Is.InRange(.40f, .67f));
            var family = actors.Where(t => t.name is "Elena · visual" or "Viktor · visual" or "Sonya · visual").ToArray();
            Assert.That(family.Length, Is.EqualTo(3));
            Assert.That(family.All(t => Bone(t, "Hips").position.z > hips.position.z + .20f), Is.True);

            director.time = StageTime(46.32);
            director.Evaluate();
            yield return null;
            yield return null;
            var portrait = (RenderTexture)capture.GetValue(phone);
            Assert.That(portrait, Is.Not.Null);
            Assert.That(portrait.width, Is.EqualTo(960));
            Assert.That(portrait.IsCreated(), Is.True);
            Assert.That(print.enabled, Is.True);
            Assert.That(print.texture, Is.SameAs(portrait));
            foreach (var actor in family)
            {
                var eyes = (Bone(actor, "LeftEye").position + Bone(actor, "RightEye").position) * .5f;
                CheckFraming(eyes, actor.name);
            }
            var adamHead = seated.Find("Motion/YoungMan").GetComponentsInChildren<Transform>(true)
                .First(t => t.name == "Head");
            CheckFraming(adamHead.position + adamHead.up * .10f, seated.name);

            void CheckFraming(Vector3 point, string actor)
            {
                Vector3 face = camera.WorldToViewportPoint(point);
                Assert.That(face.z, Is.Positive, actor);
                Assert.That(face.x, Is.InRange(.045f, .955f), actor);
                Assert.That(face.y, Is.InRange(.14f, .91f), actor);
            }

            var father = family.Single(t => t.name == "Viktor · visual");
            var leftHand = Bone(father, "LeftHand");
            var rightHand = Bone(father, "RightHand");
            // Test the visible actors, not the hidden rehearsal skeletons.
            var sonya = family.Single(t => t.name.StartsWith("Sonya", StringComparison.Ordinal));
            Vector3 feet = Bone(sonya, "LeftFoot").position - Bone(sonya, "RightFoot").position;
            Assert.That(new Vector2(feet.x, feet.z).magnitude, Is.InRange(.085f, .20f),
                "Sonya should not brace wide for the photograph.");
            Assert.That(Mathf.Abs(feet.y), Is.LessThan(.045f), "Both of Sonya's shoes stay on the floor.");

            Vector3 sonyaLeft = Bone(sonya, "LeftHand").position;
            Vector3 sonyaRight = Bone(sonya, "RightHand").position;
            Assert.That(Vector3.Distance(sonyaLeft, sonyaRight), Is.InRange(.075f, .17f),
                "Sonya brings one hand toward her cuff rather than leaving both arms hanging.");
            float fatherHip = Bone(father, "Hips").position.y;
            Assert.That(rightHand.position.y - fatherHip, Is.InRange(.035f, .14f),
                "Viktor's active hand settles at the jacket hem, not across the chest.");
            Assert.That(Vector3.Distance(leftHand.position, rightHand.position), Is.InRange(.20f, .58f),
                "Viktor's other arm stays loose instead of mirroring the adjusting hand.");
            foreach (string side in new[] { "Left", "Right" })
            {
                Vector3 fingers = Bone(father, side + "HandMiddle3").position - Bone(father, side + "Hand").position;
                Assert.That(fingers.y, Is.LessThan(-.065f), "Viktor's fingers point down, not across the torso.");
                Assert.That(Mathf.Abs(fingers.x), Is.LessThan(.10f), "Viktor's fingers should not stretch across his jacket.");
            }
            var colors = new Texture2D(4,4,TextureFormat.RGB24,false);
            var previous = RenderTexture.active;
            RenderTexture.active = portrait;
            try
            {
                colors.ReadPixels(new Rect(290,270,4,4),0,0,false);
                Assert.That(colors.GetPixels().Any(c => c.maxColorComponent > .08f), Is.True);
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(colors);
            }

            director.time = StageTime(47.41);
            director.Evaluate();
            yield return null;
            Assert.That(capture.GetValue(phone), Is.SameAs(portrait));
            director.time = StageTime(49.50);
            director.Evaluate();
            yield return null;
            Assert.That(seated.gameObject.activeInHierarchy, Is.True);
            float seatedHeight = hips.position.y;

            director.time = StageTime(51.13);
            director.Evaluate();
            yield return null;
            Assert.That(walking.gameObject.activeInHierarchy, Is.True);
            Assert.That(Bone(walking,"Pelvis").position.y - seatedHeight, Is.GreaterThan(.24f));
        }

        [UnityTest]
        public IEnumerator VisibleFamilyHandsClearFacesAndClothesThroughoutDinner()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var nodes = director.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var probes = new System.Collections.Generic.List<VisibleDiningActor>();
            try
            {
                foreach (string name in new[] { "Elena", "Viktor", "Sonya" })
                {
                    Transform visual = nodes.Single(t => t.name == name + " · visual");
                    Assert.That(visual.GetComponent<Animator>().enabled, Is.True, name);
                    probes.Add(new VisibleDiningActor(visual, name));
                }

                // A 60 Hz grid includes the exact 12 Hz mesh samples and 30 Hz authored poses.
                // Check the faster rises, blink response and final settle without baking extra meshes.
                for (int tick = 0; tick <= 53 * 60 + 24; ++tick)
                {
                    double time = tick / 60d;
                    bool checkSurfaces = tick % 5 == 0;
                    bool transition = time is >= 19.0 and <= 22.0 or >= 31.7 and <= 33.9
                        or >= 39.3 and <= 41.6 or >= 46.1 and <= 46.8 or >= 52.8;
                    if (!checkSurfaces && !(transition && tick % 2 == 0))
                        continue;
                    director.time = StageTime(time);
                    director.Evaluate();
                    yield return null;
                    foreach (var actor in probes)
                        try { actor.Check(time, checkSurfaces); }
                        catch(AssertionException)
                        {
                            string capture=System.Environment.GetEnvironmentVariable("FP_SONYA_WALK_CAPTURE_DIR");
                            if(!string.IsNullOrEmpty(capture))
                            {
                                Directory.CreateDirectory(capture);
                                SchoolRoomPresentationPlayModeTests.Capture(Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>(),Path.Combine(capture,"dining-surface-failure.png"));
                            }
                            throw;
                        }
                }

                foreach (var actor in probes)
                {
                    Assert.That(actor.MaximumArmTravel, Is.GreaterThan(.07f), actor.Name);
                    Assert.That(actor.MaximumHeadTurn, Is.GreaterThan(5f), actor.Name);
                    Assert.That(actor.MaximumShoulderTurn, Is.GreaterThan(1f), actor.Name);
                    Assert.That(actor.FlashReaction, Is.GreaterThan(85f), actor.Name);
                }
            }
            finally
            {
                foreach (var actor in probes)
                    actor.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator IntroLimbsMoveContinuouslyAndStayOutOfHeads()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var nodes = director.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Child(string parent, string path) => nodes.Single(t => t.name == parent).Find(path);
            var family = new[]
            {
                Child("Елена · мать", "Mother"),
                Child("Виктор · отец", "Father"),
                Child("Соня · сестра", "Aunt")
            };
            var seated = Child("Герой · за столом", "Motion/YoungMan");
            var walking = Child("Герой · коридор", "Motion/YoungMan");
            var bedroom = Child("Герой · спальня", "Motion/YoungMan");
            var actors = family.Concat(new[] { seated, walking, bedroom }).ToArray();
            var skeletons = actors.ToDictionary(root => root, root => root.GetComponentsInChildren<Transform>(true));
            var windows = new[] { (6.85, 9.40), (23.70, 24.62), (43.62, 46.65),
                (49.22, 52.15), (59.01, 60.27), (70.65, 73.16) };

            foreach (var (from, to) in windows)
            {
                var previous = new System.Collections.Generic.Dictionary<Transform, Quaternion>();
                for (double t = from; t <= to; t += 1d / 24d)
                {
                    director.time = StageTime(t);
                    director.Evaluate();
                    yield return null;
                    var visible = (t < 50.30 ? family.Append(seated) :
                        t < 53.1 ? family.Append(walking) : new[] { t < 56.24 ? walking : bedroom })
                        .Where(root => root.gameObject.activeInHierarchy).ToArray();
                    var heads = visible.Select(root => skeletons[root].First(bone => bone.name == "Head")).ToArray();
                    var poses = new System.Collections.Generic.Dictionary<Transform, Quaternion>();
                    foreach (var root in visible)
                    {
                        if (t >= 45.96 && t <= 46.65 && family.Contains(root))
                        {
                            var feet = skeletons[root].Where(bone => bone.name == "Foot").ToArray();
                            Assert.That(feet.Length, Is.EqualTo(2));
                            var leftShoulder = skeletons[root].Single(bone => bone.name == "Left shoulder");
                            var rightShoulder = skeletons[root].Single(bone => bone.name == "Right shoulder");
                            Vector3 forward = Vector3.Cross(Vector3.up, rightShoulder.position - leftShoulder.position).normalized;
                            foreach (var foot in feet)
                            {
                                Assert.That(foot.position.y, Is.InRange(-.025f, .092f),
                                    $"{root.parent.name}/{foot.name} is off the floor at {t:F3}s");
                                var knee = foot.parent;
                                var hip = knee.parent;
                                Vector3 bow = Vector3.ProjectOnPlane(knee.position - hip.position, foot.position - hip.position);
                                Assert.That(Vector3.Dot(bow, forward), Is.GreaterThan(.010f),
                                    $"{root.parent.name}/{knee.name} bends backward at {t:F3}s");
                            }
                        }
                        foreach (var bone in skeletons[root].Where(IsLimb))
                        {
                            var rotation = bone.localRotation;
                            if (previous.TryGetValue(bone, out var earlier))
                            {
                                Assert.That(Quaternion.Angle(earlier, rotation), Is.LessThan(22f),
                                    $"{root.parent.name}/{bone.name}, {t:F3}s");
                            }
                            poses[bone] = rotation;
                            if (bone.name is not ("Left hand" or "Right hand" or "Hand_L" or "Hand_R"))
                                continue;

                            foreach (var head in heads)
                            {
                                Vector3 center = head.position + head.up * .108f;
                                for (int sample = 1; sample <= 3; sample++)
                                {
                                    var point = Vector3.Lerp(bone.parent.position, bone.position, sample / 3f);
                                    var p = Quaternion.Inverse(head.rotation) * (point - center);
                                    float core = new Vector3(p.x / .066f, p.y / .096f, p.z / .076f).sqrMagnitude;
                                    Assert.That(core, Is.GreaterThan(.82f),
                                        $"{root.parent.name}/{bone.name} near {head.parent.name}, {t:F3}s");
                                }
                            }
                        }
                    }
                    previous = poses;
                }
            }

            var dust = nodes.Single(t => t.name == "Intro · light and dust");
            var systems = dust.GetComponentsInChildren<ParticleSystem>(true);
            Assert.That(systems.Length, Is.EqualTo(2));
            Assert.That(systems.All(system => system.main.maxParticles <= 34), Is.True);

            static bool IsLimb(Transform bone) =>
                bone.name.Contains("shoulder", StringComparison.OrdinalIgnoreCase) ||
                bone.name.Contains("elbow", StringComparison.OrdinalIgnoreCase) ||
                bone.name.Contains("knee", StringComparison.OrdinalIgnoreCase) ||
                bone.name is "Left hip" or "Right hip" or "Left hand" or "Right hand" or "Foot" ||
                bone.name.StartsWith("UpperArm_", StringComparison.Ordinal) ||
                bone.name.StartsWith("Forearm_", StringComparison.Ordinal) ||
                bone.name.StartsWith("Hand_", StringComparison.Ordinal) ||
                bone.name.StartsWith("Thigh_", StringComparison.Ordinal) ||
                bone.name.StartsWith("Shin_", StringComparison.Ordinal) ||
                bone.name.StartsWith("Foot_", StringComparison.Ordinal);
        }

        [UnityTest]
        public IEnumerator ListeningBeatsStayContinuousAndCanBeSought()
        {
            yield return EnterThroughMainMenu();
            var director = Director();
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);

            var cast = director.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Model(string name) => cast.Single(node => node.name == name + " · visual");
            Transform Joint(Transform model, string name) =>
                model.GetComponentsInChildren<Transform>(true).Single(node => node.name == name);
            var sonya = Model("Sonya");
            var elena = Model("Elena");
            var viktor = Model("Viktor");
            var actors = new[] { Joint(sonya, "Head"), Joint(sonya, "RightForeArm"),
                Joint(elena, "Head"), Joint(viktor, "Head") };
            // Measure the full neck and spine turn relative to the performer, excluding the walk.
            var reference = new[] { sonya, actors[1].parent, elena, viktor };
            Quaternion Pose(int index) => Quaternion.Inverse(reference[index].rotation) * actors[index].rotation;

            director.time = StageTime(18.30);
            director.Evaluate();
            yield return null;
            var initial = Enumerable.Range(0, actors.Length).Select(Pose).ToArray();
            var previous = (Quaternion[])initial.Clone();
            var motion = new float[actors.Length];
            Quaternion[] interruption = null;
            for (int i = 1; i <= 105; i++)
            {
                director.time = StageTime(18.30 + i / 30.0);
                director.Evaluate();
                yield return null;
                if (i == 39)
                    interruption = Enumerable.Range(0, actors.Length).Select(Pose).ToArray();
                for (int j = 0; j < actors.Length; j++)
                {
                    Quaternion pose = Pose(j);
                    Assert.That(Quaternion.Angle(previous[j], pose), Is.LessThan(10f), actors[j].name);
                    motion[j] = Mathf.Max(motion[j], Quaternion.Angle(initial[j], pose));
                    previous[j] = pose;
                }
            }

            Assert.That(motion[0], Is.GreaterThan(19f), "Sonya should visibly redirect her attention.");
            Assert.That(motion[1], Is.GreaterThan(12f), "Her interrupted gesture needs real elbow movement.");
            Assert.That(motion[2], Is.GreaterThan(10f), "Elena reacts while Sonya speaks.");
            Assert.That(motion[3], Is.GreaterThan(10f), "Viktor reacts even without a line.");
            director.time = StageTime(19.60);
            director.Evaluate();
            yield return null;
            for (int j = 0; j < actors.Length; j++)
                Assert.That(Quaternion.Angle(interruption[j], Pose(j)), Is.LessThan(.15f),
                    "The pose must come from the film time, not previous animation history.");
        }

        [UnityTest]
        public IEnumerator TimelinePlaybackAndNaturalHandoffRestoreControl()
        {
            yield return EnterThroughMainMenu();
            PlayableDirector director = Director();
            Assert.That(director.duration, Is.EqualTo(147.94).Within(.12),
                "Preserve the accepted duration and the dialogue/pulse timing.");
            Assert.That(Find("FamilyPortrait.Combat.PlayerCombat"), Is.Null,
                "The additively loaded player must not activate during the film.");
            double first = director.time;
            yield return new WaitForSecondsRealtime(.32f);
            Assert.That(director.time, Is.GreaterThan(first));

            bool full = System.Environment.GetEnvironmentVariable(FullPlayback) == "1";
            if (!full)
            {
                // Seek into the camera handoff, then let the actual Timeline end signal perform the transition.
                director.time = director.duration - .55;
                director.Evaluate();
            }
            if (full)
                yield return ObserveContinuousPlayback(director);
            else
                yield return Until(GameplayReady, 20f, "natural Intro-to-Childhood handoff");
            Assert.That(Camera.main.orthographic, Is.False);
            Assert.That(Camera.main.fieldOfView, Is.EqualTo(30f).Within(.01f));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(GameObject.Find("Floor map"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator IntroCanBeReopenedAndHeldSkipDoesNotPauseChildhood()
        {
            pad = InputSystem.AddDevice<Gamepad>();
            yield return EnterThroughMainMenu();
            PlayableDirector first = Director();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Until(() => first == null && !SceneManager.GetSceneByName("Childhood").isLoaded,
                20f, "clean up the first cinema and its preloaded bedroom");
            yield return EnterThroughMainMenu();

            PlayableDirector replay = Director();
            Assert.That(replay.time, Is.LessThan(6.0), "Restart the film instead of resuming its old Timeline time.");
            InputSystem.QueueStateEvent(pad, default(GamepadState));
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.Start));
            yield return Until(GameplayReady, 20f, "hold Start to skip the replay");
            InputSystem.QueueStateEvent(pad, default(GamepadState));
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f), "Skip must not spill into the pause menu.");
            Assert.That(AudioListener.pause, Is.False);
        }

        [UnityTest]
        public IEnumerator CaptureIntroMovieCameraAtAuthoredBeats()
        {
            string target = System.Environment.GetEnvironmentVariable(CaptureDirectory);
            if (string.IsNullOrWhiteSpace(target) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore(CaptureDirectory + " and a graphics device are required for native camera captures.");

            yield return EnterThroughMainMenu();
            var director = Director();
            Camera view = Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
            Directory.CreateDirectory(target);
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            (double time, string key)[] beats =
            {
                (.72, "candle-insert"), (2.27, "dinner"), (5.88, "elena"), (11.8, "viktor"), (15.1, "adam-table"), (20.60, "sonya"),
                (17.31, "comparison"), (18.28, "comparison-adam"), (19.66, "sonya-interrupts"), (21.16, "after-interruption"), (23.12, "elena-answers"), (25.61, "invitation"), (30.65, "reaction"), (32.34, "elena-rises"), (34.70, "elena-crosses"), (40.82, "father-rises"), (43.55, "phone-camera"), (45.20, "family-photo"), (46.29, "photo-flash"), (47.16, "photo-print"), (49.51, "photo-line"), (50.19, "stand-up"), (51.34, "walk-away"), (54.65, "hall"), (58.04, "door-latch"),
                (65.70, "phone"), (71.05, "headphones-voices"), (73.55, "desk-tv-reveal"), (74.24, "desk-tv-signal"), (76.50, "bedroom"), (80.07, "first-knock"), (83.87, "hold-breath"), (89.48, "scream"),
                (92.28, "doorway-title"), (96.50, "game-camera-transition")
            };
            var bedroom = SceneManager.GetSceneByName("Childhood").GetRootGameObjects()
                .Single(root => root.name == "Apartment \u00B7 adult bedroom").transform;
            var bed = bedroom.Find("Adam bedroom bed - authored visual");
            Assert.That(bed, Is.Not.Null);
            Assert.That(bed.gameObject.activeInHierarchy, Is.True);
            Assert.That(bed.GetComponentsInChildren<Renderer>().Length, Is.GreaterThanOrEqualTo(4));
            var seat = bedroom.InverseTransformPoint(bed.Find("SitAnchor").position);
            Assert.That(seat.x, Is.EqualTo(11.24f).Within(.002f));
            Assert.That(seat.z, Is.EqualTo(-.94f).Within(.002f));

            var television = bedroom.Find("Desk insert \u00B7 childhood television/TelevisionScreen")
                .GetComponentInChildren<MeshRenderer>(true);
            Assert.That(television.sharedMaterial.shader.name, Is.EqualTo("FamilyPortrait/Intro Bedroom CRT Signal"));
            bool sawBedroomTelevision = false;
            var index = new StringBuilder("frame\tseconds\n");
            foreach (var (time, key) in beats)
            {
                // Manual time keeps expensive renders from advancing the DSP clock after a seek.
                director.time = StageTime(time);
                director.Evaluate();
                yield return null; // late acting, lighting, and pose constraints evaluate before capture
                Assert.That(director.time, Is.EqualTo(StageTime(time)).Within(.02), key);
                Assert.That(view.isActiveAndEnabled, Is.True, key);
                string name = (time * 100).ToString("00000", CultureInfo.InvariantCulture) + "-" + key + ".png";
                CanvasGroup title = GameObject.Find("FAMILY PORTRAIT — title")?.GetComponent<CanvasGroup>();
                bool titleBeat = time >= 92 && time < 93;
                Assert.That(title, Is.Not.Null, "Intro title must be connected to the active camera pass.");
                Assert.That(title.alpha, titleBeat ? Is.GreaterThan(.1f) : Is.LessThan(.01f), key);
                if (key == "dinner")
                {
                    var model = GameObject.Find("Family CRT - fitted cabinet");
                    Assert.That(model, Is.Not.Null);
                    var cabinet = model.transform.Find("Cabinet").GetComponent<MeshRenderer>();
                    var glass = model.transform.parent.Find("Phosphor glass").GetComponent<MeshRenderer>();
                    Assert.That(cabinet.gameObject.activeInHierarchy && cabinet.enabled, Is.True);
                    Assert.That(glass.gameObject.activeInHierarchy && glass.enabled, Is.True);
                    Assert.That(GameObject.Find("Sideboard \u00B7 original beveled CRT"), Is.Null);
                    Assert.That(GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(view), cabinet.bounds),
                        Is.True, "The Model 21 cabinet must be in the actual intro camera shot.");
                }
                if (television.gameObject.activeInHierarchy && GeometryUtility.TestPlanesAABB(
                    GeometryUtility.CalculateFrustumPlanes(view), television.bounds))
                    sawBedroomTelevision = true;
                Capture(view, Path.Combine(target, name), title.GetComponentInParent<Canvas>());
                index.AppendLine(name + "\t" + time.ToString("F2", CultureInfo.InvariantCulture));
            }
            Assert.That(sawBedroomTelevision, Is.True, "The bedroom CRT must be in at least one authored frame.");
            File.WriteAllText(Path.Combine(target, "intro-frames.tsv"), index.ToString());
#if UNITY_EDITOR
            if (System.Environment.GetEnvironmentVariable("FP_INTRO_DIRECTOR_REEL") == "1")
            {
                var overlay = GameObject.Find("FAMILY PORTRAIT — title").GetComponentInParent<Canvas>();
                yield return ExportDirectorReel(director, view, overlay, Path.Combine(target, "family-portrait-director-reel.mp4"));
            }
#endif
        }


#if UNITY_EDITOR
        private static IEnumerator ExportDirectorReel(PlayableDirector director, Camera camera, Canvas overlay, string output)
        {
            const int Width = 960, Height = 540, Rate = 24;
            var attributes = new UnityEditor.Media.VideoTrackAttributes
            {
                width = Width, height = Height, frameRate = new UnityEditor.Media.MediaRational(Rate),
                    bitRateMode = UnityEditor.VideoBitrateMode.High
            };
            var previousActive = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var priorMode = overlay.renderMode;
            var priorCamera = overlay.worldCamera;
            float priorDistance = overlay.planeDistance;
            var target = RenderTexture.GetTemporary(Width, Height, 24);
            var image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var sections = new[] { (from: 18.35, length: 9.40), (from: 31.52, length: 5.18) };
            try
            {
                overlay.renderMode = RenderMode.ScreenSpaceCamera;
                overlay.worldCamera = camera;
                overlay.planeDistance = Mathf.Max(.12f, camera.nearClipPlane + .02f);
                using var encoder = new UnityEditor.Media.MediaEncoder(output, attributes);
                var request = new RenderPipeline.StandardRequest { destination = target };
                foreach (var section in sections)
                for (int i = 0; i < Mathf.RoundToInt((float)section.length * Rate); i++)
                {
                    director.time = StageTime(section.from + i / (double)Rate);
                    director.Evaluate();
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    image.Apply(false, false);
                    RenderTexture.active = previousActive;
                    Assert.That(encoder.AddFrame(image), Is.True, "Could not encode the current Unity camera frame.");
                }
            }
            finally
            {
                overlay.renderMode = priorMode;
                overlay.worldCamera = priorCamera;
                overlay.planeDistance = priorDistance;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }
        }
#endif

        private static IEnumerator ObserveContinuousPlayback(PlayableDirector director)
        {
            var samples = new System.Collections.Generic.List<float>(8192);
            float deadline = Time.realtimeSinceStartup + 185f;
            while (!GameplayReady() && Time.realtimeSinceStartup < deadline)
            {
                if (director != null && director.time > 2 && director.time < 99)
                    samples.Add(Time.unscaledDeltaTime * 1000f);
                yield return null;
            }
            Assert.That(GameplayReady(), Is.True, "Timed out: full uninterrupted Intro handoff");
            Assert.That(samples.Count, Is.GreaterThan(30));
            samples.Sort();
            string target = System.Environment.GetEnvironmentVariable(CaptureDirectory);
            string measure = FormattableString.Invariant($"editor-batch samples={samples.Count}, p50={samples[samples.Count / 2]:F2}ms, p95={samples[(samples.Count - 1) * 95 / 100]:F2}ms");
            TestContext.WriteLine(measure);
            if (!string.IsNullOrEmpty(target))
            {
                Directory.CreateDirectory(target);
                File.WriteAllText(Path.Combine(target, "intro-editor-frametimes.txt"), measure);
            }
        }

        private static IEnumerator EnterThroughMainMenu()
        {
            if (SceneManager.GetActiveScene().name != "MainMenu")
                yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Until(() => Find("FamilyPortrait.UI.MainMenuController") != null, 20f, "main menu");
            yield return null;
            Component menu = Find("FamilyPortrait.UI.MainMenuController");
            menu.GetType().GetMethod("NewGame", Instance).Invoke(menu, null);
            var normal = GameObject.Find("Normal difficulty option");
            Assert.That(normal, Is.Not.Null, "normal difficulty option after New Game");
            normal.GetComponent<Button>().onClick.Invoke();
            yield return Until(() =>
            {
                if (SceneManager.GetActiveScene().name != "Intro")
                    return false;
                var sequence = Find("FamilyPortrait.Cinematics.IntroSequence");
                return sequence != null && sequence.GetType().GetProperty("Destination", Instance).GetValue(sequence)
                    is Component && sequence.GetComponent<PlayableDirector>().state == PlayState.Playing;
            }, 45f, "Intro scene and the preloaded Childhood room");
        }

        private static Component Find(string name) =>
            UnityEngine.Object.FindFirstObjectByType(Type.GetType(name + ", Assembly-CSharp", true)) as Component;

        private static double StageTime(double old) => (double)Type.GetType(
            "FamilyPortrait.Cinematics.IntroStoryTime, Assembly-CSharp", true)
            .GetMethod("ToCut", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { old });

        private static PlayableDirector Director() =>
            Find("FamilyPortrait.Cinematics.IntroSequence").GetComponent<PlayableDirector>();

        private static bool GameplayReady()
        {
            if (SceneManager.GetActiveScene().name != "Childhood" || SceneManager.GetSceneByName("Intro").isLoaded)
                return false;
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            return player != null && (bool)player.GetType().GetProperty("CanControl", Instance).GetValue(player);
        }

        private static IEnumerator Until(Func<bool> ready, float wait, string step)
        {
            float end = Time.realtimeSinceStartup + wait;
            while (!ready() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.That(ready(), Is.True, "Timed out: " + step);
        }

        private static void Capture(Camera camera, string output, Canvas overlay, int Width=1280, int Height=720)
        {
            RenderTexture target = RenderTexture.GetTemporary(Width, Height, 24);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var priorMode = overlay ? overlay.renderMode : default;
            var priorCamera = overlay ? overlay.worldCamera : null;
            float priorDistance = overlay ? overlay.planeDistance : 0f;
            try
            {
                if(overlay)
                {
                    overlay.renderMode = RenderMode.ScreenSpaceCamera;
                    overlay.worldCamera = camera;
                    overlay.planeDistance = Mathf.Max(.12f, camera.nearClipPlane + .02f);
                }
                Canvas.ForceUpdateCanvases();
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (RenderPipeline.SupportsRenderRequest(camera, request))
                    RenderPipeline.SubmitRenderRequest(camera, request);
                else
                {
                    camera.targetTexture = target;
                    camera.Render();
                }
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                image.Apply();
                Assert.That(image.GetPixels32().Where((_, i) => (i & 511) == 0)
                    .Select(pixel => ((int)pixel.r + pixel.g + pixel.b) / 3).Distinct().Count(),
                    Is.GreaterThan(15), "Blank camera frame: " + output);
                File.WriteAllBytes(output, image.EncodeToPNG());
            }
            finally
            {
                if(overlay)
                {
                    overlay.renderMode = priorMode;
                    overlay.worldCamera = priorCamera;
                    overlay.planeDistance = priorDistance;
                }
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }
        }
    }
}

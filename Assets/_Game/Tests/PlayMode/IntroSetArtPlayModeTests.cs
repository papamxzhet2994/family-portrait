using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
#if UNITY_EDITOR
    public sealed class IntroSetArtPlayModeTests
    {
        private const string SaveOverride="FP_TEST_RUN_CHECKPOINT_ROOT";
        private const BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        private string directory,previous,priorReleaseOpening;
        private InputSettings.BackgroundBehavior background;

        [SetUp]
        public void SetUp()
        {
            priorReleaseOpening=System.Environment.GetEnvironmentVariable("FP_TEST_RELEASE_OPENING");
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",null);
            previous=System.Environment.GetEnvironmentVariable(SaveOverride);
            directory=Path.Combine(Path.GetTempPath(),"fp-intro-set-tests-"+Guid.NewGuid().ToString("N"));
            System.Environment.SetEnvironmentVariable(SaveOverride,directory);
            background=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.settings.backgroundBehavior=background;
            Time.timeScale=1f;
            AudioListener.pause=false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING",priorReleaseOpening);
            System.Environment.SetEnvironmentVariable(SaveOverride,previous);
            if(Directory.Exists(directory))Directory.Delete(directory,true);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FittedIntroSetPropsKeepSupportAndAnimationAnchors()
        {
            Exception photoFailure=null;
            bool observedPhoto=false;
            var observer=Type.GetType("FamilyPortrait.Cinematics.IntroAlbumSetArt, Assembly-CSharp",true)
                .GetField("PhotoBacklotObserver",BindingFlags.Static|BindingFlags.NonPublic);
            observer.SetValue(null,(Action<Transform>)(photoRoot=>
            {
                observedPhoto=true;
                try{CheckPhotoBacklot(photoRoot);}
                catch(Exception e){photoFailure=e;}
            }));
            try
            {
                yield return EnterThroughMainMenu();
                yield return Until(()=>observedPhoto,20f,"photo backlot before its baked print");
            }
            finally{observer.SetValue(null,null);}
            Assert.That(observedPhoto,Is.True,"the live photo stage is inspected before baking/destruction");
            if(photoFailure!=null) throw photoFailure;
            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            Assert.That(film,Is.Not.Null);
            var ft=film.GetType();
            ft.GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=ft.GetMethod("Seek");
            void Seek(float t)=>seek.Invoke(film,new object[]{t});
            Seek(0f);
            yield return null;

            var nodes=film.gameObject.scene.GetRootGameObjects()
                .SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Node(string name)=>nodes.Single(x=>x.name==name);
            var sideboard=Node("Sideboard behind Elena");
            var cabinet=Node("Authored walnut sideboard");
            var shelving=Node("Short childhood shelving");
            var books=Node("Authored childhood bookshelf");

            var table=Node("Birthday table");
            var album=Node("Old brown family album");
            string captureDirectory=System.Environment.GetEnvironmentVariable("FP_INTRO_SET_ART_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(captureDirectory))
            {
                string outputs=Path.Combine(captureDirectory,"PhotoPrints");
                Directory.CreateDirectory(outputs);
                var set=ft.GetField("set",Instance).GetValue(film);
                var owned=(IEnumerable<UnityEngine.Object>)set.GetType().GetField("owned",Instance).GetValue(set);
                foreach(var (title,file) in new[]{
                    ("Sonya and the truck (aged print)","Sonya.png"),
                    ("Wooden truck (aged print)","Truck.png"),
                    ("Builders in the family room (aged print)","Builders.png")})
                {
                    var print=owned.OfType<Texture2D>().Single(x=>x.name==title);
                    Assert.That(print.width,Is.EqualTo(480));Assert.That(print.height,Is.EqualTo(330));
                    File.WriteAllBytes(Path.Combine(outputs,file),print.EncodeToPNG());
                }
            }

            CheckFitted(sideboard,cabinet,
                sideboard.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!r.transform.IsChildOf(cabinet)),
                new Bounds(new Vector3(0,.476f,0),new Vector3(.68f,.952f,.45f)));
            CheckFitted(shelving,books,
                shelving.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!r.transform.IsChildOf(books)));
            var cupboard=BoundsIn(null,Meshes(cabinet));
            Assert.That(cupboard.max.y,Is.EqualTo(.952f).Within(.002f),"album support height");
            Assert.That(cupboard.min.y,Is.EqualTo(0f).Within(.002f),"sideboard floor contact");
            var shelfBounds=BoundsIn(null,Meshes(books));
            Assert.That(shelfBounds.min.y,Is.EqualTo(shelving.position.y).Within(.003f),"shelf floor contact");

            // Actual Intro's visible "Cutlery handle" transforms contain entire
            // old Fork/Knife FBX meshes. Their disabled primitive heads stay hidden.
            var oldHandles=table.Cast<Transform>().Where(x=>x.name=="Cutlery handle"&&x.gameObject.activeSelf)
                .Where(x=>x.GetComponent<MeshFilter>().sharedMesh.name is "Fork" or "Knife").ToArray();
            var oldHeads=table.Cast<Transform>().Where(x=>x.name=="Cutlery head"&&x.gameObject.activeSelf).ToArray();
            var utensils=table.Cast<Transform>().Where(x=>x.name.StartsWith("Authored dinner utensil ",StringComparison.Ordinal)).ToArray();
            Assert.That(oldHandles.Length,Is.EqualTo(6),"six actual authored place settings");
            Assert.That(utensils.Length,Is.EqualTo(oldHandles.Length),"exactly one new utensil per visible whole old mesh");
            Assert.That(oldHeads.All(x=>!x.GetComponent<MeshRenderer>().enabled),Is.True,"obsolete heads remain disabled");
            var used=new HashSet<Transform>();
            foreach(var utensil in utensils)
            {
                var shape=BoundsIn(table,Meshes(utensil));
                var match=oldHandles.Where(h=>!used.Contains(h)).OrderBy(h=>
                    Vector3.Distance(BoundsIn(table,new[]{h.GetComponent<MeshRenderer>()}).center,shape.center)).First();
                used.Add(match);
                var originals=new[]{match.GetComponent<MeshRenderer>()};
                var oldFootprint=BoundsIn(table,originals);
                var surfaces=new[]{"Table cloth","Printed table runner","Solid walnut tabletop"}
                    .Select(name=>table.Find(name)).Where(x=>x&&x.gameObject.activeSelf)
                    .Select(x=>x.GetComponent<MeshRenderer>()).Where(r=>r&&r.enabled)
                    .Select(r=>BoundsIn(table,new[]{r}))
                    .Where(b=>oldFootprint.min.x>=b.min.x-.002f&&oldFootprint.max.x<=b.max.x+.002f&&
                        oldFootprint.min.z>=b.min.z-.002f&&oldFootprint.max.z<=b.max.z+.002f&&
                        Mathf.Abs(b.max.y-oldFootprint.min.y)<.05f).ToArray();
                Assert.That(surfaces.Length,Is.GreaterThan(0),"visible tabletop support must exist under utensil");
                float support=surfaces.Max(b=>b.max.y);
                Assert.That(shape.min.y-support,Is.InRange(-.0006f,.0015f),"actual tabletop contact, not inherited levitation");
                oldFootprint.center=new Vector3(oldFootprint.center.x,support+.0004f+oldFootprint.extents.y,oldFootprint.center.z);
                CheckFitted(table,utensil,originals,oldFootprint);
                var physical=BoundsIn(null,Meshes(utensil));
                Assert.That(physical.min.y,Is.InRange(.785f,.839f),"utensil supported at the tabletop");
                Assert.That(physical.size.y,Is.LessThan(.03f),"not a vertical floating slab");
                Assert.That(physical.size.x,Is.InRange(.015f,.075f),"realistic utensil width");
                Assert.That(physical.size.z,Is.InRange(.12f,.25f),"realistic utensil length");
            }

            var acting=ft.GetField("presentActing",Instance).GetValue(film);
            var glasses=(Transform[])acting.GetType().GetField("glasses",Instance).GetValue(acting);
            var cup=(Transform)acting.GetType().GetField("Cup",Instance).GetValue(acting);
            foreach(var drink in glasses.Append(cup))
            {
                if(!drink.gameObject.activeInHierarchy)continue;
                var drinkBounds=BoundsIn(null,drink.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled&&r.gameObject.activeSelf));
                foreach(var utensil in utensils)
                    Assert.That(SolidOverlapXZ(drinkBounds,BoundsIn(null,Meshes(utensil)),.004f),Is.False,
                        "resting drink must not overlap new cutlery: "+utensil.name);
            }

            // The sideboard and all new meshes remain static as the existing
            // deterministic album pickup/carry/set-down animation is sampled.
            var preserved=new[]{cabinet,books}.Concat(utensils).ToArray();
            var transforms=preserved.Select(x=>(x.position,x.rotation,x.lossyScale)).ToArray();
            Seek(41.45f);
            CheckAlbumRest(album,cupboard);
            var rest=album.position;
            Seek(42.35f);
            Assert.That(Vector3.Distance(album.position,rest),Is.GreaterThan(.10f),"album pickup must still animate");
            Seek(46.27f);
            var bottom=BoundsIn(null,album.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled&&r.gameObject.activeInHierarchy));
            Assert.That(bottom.min.y,Is.InRange(.800f,.846f),"album returns to supported tabletop");
            Seek(41.45f);
            CheckAlbumRest(album,cupboard);
            Assert.That(Vector3.Distance(album.position,rest),Is.LessThan(.003f),"reverse seek restores the same rest pose");
            for(int i=0;i<preserved.Length;i++)
            {
                Assert.That(Vector3.Distance(preserved[i].position,transforms[i].position),Is.LessThan(.0005f));
                Assert.That(Quaternion.Angle(preserved[i].rotation,transforms[i].rotation),Is.LessThan(.05f));
                Assert.That(Vector3.Distance(preserved[i].lossyScale,transforms[i].lossyScale),Is.LessThan(.0005f));
            }

            string captures=System.Environment.GetEnvironmentVariable("FP_INTRO_SET_ART_CAPTURE_DIR");
            if(!string.IsNullOrEmpty(captures)&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                Directory.CreateDirectory(captures);
                var camera=Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
                foreach(var (time,name) in new[]{(3.8f,"dinner"),(24.1f,"toast-table"),(40.65f,"cabinet"),
                    (41.45f,"album-supported"),(42.35f,"album-lifted"),(55.2f,"photo"),
                    (58.5f,"photo-turned"),(96.3f,"memory")})
                {
                    Seek(time);
                    yield return null;
                    Capture(camera,Path.Combine(captures,name+".png"));
                }
            }

            TestContext.WriteLine("FP_INTRO_SET_ART: sideboard, shelf, truck and "+utensils.Length+
                " fitted utensils; existing envelopes, supporting heights, hand/prop clearance and animated album seek validated.");
        }

        private static void CheckPhotoBacklot(Transform photoRoot)
        {
            var blocks=photoRoot.GetComponentsInChildren<Transform>(true).Single(x=>x.name=="Wooden constructor with deliberately missing blocks");
            var truck=blocks.Find("Authored photograph toy truck");
            Assert.That(truck,Is.Not.Null);
            CheckFitted(blocks,truck,
                blocks.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r=>r.name.StartsWith("Toy truck",StringComparison.Ordinal) && !r.transform.IsChildOf(truck)));
            // The real photo backlot, including inactive nodes after its snapshots,
            // still contains the original fourteen bricks and both actors.
            var oldBricks=blocks.Cast<Transform>().Where(x=>x.name=="Scattered painted toy brick").ToArray();
            Assert.That(oldBricks.Length,Is.EqualTo(14));
            Assert.That(oldBricks.All(x=>x.GetComponent<MeshRenderer>().enabled),Is.True);

            var rug=photoRoot.Find("Woven rug");
            Assert.That(rug,Is.Not.Null);
            var rugBounds=BoundsIn(null,Meshes(rug));
            var truckBounds=BoundsIn(null,Meshes(truck));
            Assert.That(truckBounds.min.y-rugBounds.max.y,Is.InRange(-.004f,.007f),"truck wheels touch rug");
            // The authors' untouched hand target positions are projected onto the
            // actual fitted envelope, and the two cast anchors are not moved.
            foreach(var p in new[]{new Vector3(-.191f,.124f,.261f),new Vector3(.091f,.124f,.261f)})
                Assert.That(Vector3.Distance(photoRoot.TransformPoint(p),truckBounds.ClosestPoint(photoRoot.TransformPoint(p))),
                    Is.GreaterThan(.010f),"truck cannot move onto the child's separate construction block");
            foreach(var (name,hand,alt) in new[]{
                ("Young Adam in the old photograph","RightHand","Hand_R"),
                ("Young Sonya in the old photograph","LeftHand","Hand_L")})
            {
                var kid=photoRoot.GetComponentsInChildren<Transform>(true).Single(x=>x.name==name);
                var wrist=kid.GetComponentsInChildren<Transform>(true).FirstOrDefault(x=>x.name==hand||x.name==alt);
                Assert.That(wrist,Is.Not.Null,name+" wrist");
                var oldTruck=BoundsIn(null,blocks.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r=>r.name.StartsWith("Toy truck",StringComparison.Ordinal) && !r.transform.IsChildOf(truck)));
                float oldDistance=Vector3.Distance(wrist.position,oldTruck.ClosestPoint(wrist.position));
                float newDistance=Vector3.Distance(wrist.position,truckBounds.ClosestPoint(wrist.position));
                Assert.That(newDistance,Is.EqualTo(oldDistance).Within(.002f),name+" wrist clearance unchanged");
            }

        }

        private static void Capture(Camera camera,string output)
        {
            const int w=960,h=540;
            var target=RenderTexture.GetTemporary(w,h,24);
            var prior=RenderTexture.active;
            var texture=new Texture2D(w,h,TextureFormat.RGB24,false);
            var priorTarget=camera.targetTexture;
            try
            {
                var request=new RenderPipeline.StandardRequest{destination=target};
                if(RenderPipeline.SupportsRenderRequest(camera,request))RenderPipeline.SubmitRenderRequest(camera,request);
                else{camera.targetTexture=target;camera.Render();}
                RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,w,h),0,0);
                texture.Apply();
                File.WriteAllBytes(output,texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=priorTarget;
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(texture);
            }
        }

        private static bool SolidOverlapXZ(Bounds a,Bounds b,float margin)
        {
            return Mathf.Min(a.max.x,b.max.x)-Mathf.Max(a.min.x,b.min.x)>margin &&
                Mathf.Min(a.max.z,b.max.z)-Mathf.Max(a.min.z,b.min.z)>margin;
        }

        private static void CheckAlbumRest(Transform album,Bounds cabinet)
        {
            Assert.That(album.gameObject.activeInHierarchy,Is.True);
            var b=BoundsIn(null,album.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled&&r.gameObject.activeInHierarchy));
            Assert.That(b.min.y-cabinet.max.y,Is.InRange(-.006f,.020f),"album must neither sink into nor levitate above the sideboard");
            Assert.That(SolidOverlapXZ(b,cabinet,.08f),Is.True,"album footprint supported by cabinet");
        }

        private static IEnumerable<MeshRenderer> Meshes(Transform root)=>root.GetComponentsInChildren<MeshRenderer>(true);

        private static void CheckFitted(Transform basis,Transform replacement,IEnumerable<MeshRenderer> old,Bounds? exact=null)
        {
            var originals=old.ToArray();
            Assert.That(originals.Length,Is.GreaterThan(0),replacement.name+" old geometry");
            Assert.That(originals.All(r=>!r.enabled),Is.True,replacement.name+" old visuals hidden");
            var meshes=Meshes(replacement).ToArray();
            Assert.That(meshes.Length,Is.GreaterThan(0),replacement.name+" new geometry");
            Assert.That(meshes.All(r=>r.enabled&&r.sharedMaterial&&r.GetComponent<MeshFilter>().sharedMesh),Is.True);
            Assert.That(replacement.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled),Is.False);
            var target=exact??BoundsIn(basis,originals);
            var actual=BoundsIn(basis,meshes);
            Assert.That(Vector3.Distance(actual.min,target.min),Is.LessThan(.002f),replacement.name+" min previously authored envelope");
            Assert.That(Vector3.Distance(actual.max,target.max),Is.LessThan(.002f),replacement.name+" max previously authored envelope");
        }

        // Works for inactive snapshot backlots and nonreadable FBX meshes. No
        // changes to import Read/Write settings or test colliders are needed.
        private static Bounds BoundsIn(Transform basis,IEnumerable<MeshRenderer> meshes)
        {
            Bounds b=default;
            bool first=true;
            foreach(var r in meshes)
            {
                if(!r || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh)continue;
                var mb=f.sharedMesh.bounds;
                var matrix=basis?basis.worldToLocalMatrix*r.transform.localToWorldMatrix:r.transform.localToWorldMatrix;
                for(int i=0;i<8;i++)
                {
                    var q=matrix.MultiplyPoint3x4(new Vector3(
                        (i&1)==0?mb.min.x:mb.max.x,(i&2)==0?mb.min.y:mb.max.y,(i&4)==0?mb.min.z:mb.max.z));
                    if(first){b=new Bounds(q,Vector3.zero);first=false;}else b.Encapsulate(q);
                }
            }
            Assert.That(first,Is.False,"geometry not available");
            return b;
        }

        private static Component Find(string name)=>
            UnityEngine.Object.FindFirstObjectByType(Type.GetType(name+", Assembly-CSharp",true)) as Component;
        private static IEnumerator Until(Func<bool> ready,float wait,string step)
        {
            float end=Time.realtimeSinceStartup+wait;
            while(!ready()&&Time.realtimeSinceStartup<end)yield return null;
            Assert.That(ready(),Is.True,"Timed out: "+step);
        }
        private static IEnumerator EnterThroughMainMenu()
        {
            if(SceneManager.GetActiveScene().name!="MainMenu")
                yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Until(()=>Find("FamilyPortrait.UI.MainMenuController")!=null,20f,"main menu");
            yield return null;
            var menu=Find("FamilyPortrait.UI.MainMenuController");
            menu.GetType().GetMethod("NewGame",Instance).Invoke(menu,null);
            var normal=GameObject.Find("Normal difficulty option");
            Assert.That(normal,Is.Not.Null);
            normal.GetComponent<Button>().onClick.Invoke();
            yield return Until(()=>
            {
                if(SceneManager.GetActiveScene().name!="Intro")return false;
                var sequence=Find("FamilyPortrait.Cinematics.IntroSequence");
                return sequence!=null&&sequence.GetType().GetProperty("Destination",Instance).GetValue(sequence)
                    is Component&&sequence.GetComponent<PlayableDirector>().state==PlayState.Playing;
            },45f,"Intro and preloaded Childhood room");
        }
    }
#endif
}
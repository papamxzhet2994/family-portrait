using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class AdamMutationPlayModeTests
    {
        private static Type GameType(string name) => Type.GetType(name+", Assembly-CSharp",true);
        private static Component Find(string name) => (Component)UnityEngine.Object.FindFirstObjectByType(GameType(name));
        private static object Read(object obj,string name) => obj.GetType().GetProperty(name).GetValue(obj);
        private static object Call(object obj,string name,params object[] args) => obj.GetType().GetMethod(name).Invoke(obj,args);

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale=1f;
            AudioListener.pause=false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator AdamKeepsHisBaseModelAndAppliesAndClearsItemVisuals()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return null;
            var player=Find("FamilyPortrait.Combat.PlayerCombat");
            var hero=player.GetComponentInChildren(GameType("FamilyPortrait.Characters.HeroRig"),true);
            var face=(SkinnedMeshRenderer)Read(hero,"Face");
            var baseMesh=face.sharedMesh;
            int throat=Shape(face,"Mutation_ThroatTension");
            int jaw=Shape(face,"Mutation_JawDistention");
            int scream=Shape(face,"Scream");
            Assert.That(scream,Is.GreaterThanOrEqualTo(0));
            TestContext.WriteLine("Live mesh: "+baseMesh.name+"; optional throat/jaw keys: "+throat+"/"+jaw);
            WeightIfPresent(face,throat,0f);
            WeightIfPresent(face,jaw,0f);
            Assert.That(player.GetComponentsInChildren<MeshRenderer>().Any(x=>x.transform.IsChildOf(Mount(player,"Chest"))),
                Is.False,"A new run does not have item equipment attached.");
            Capture(player,"adam-mutations-before.png");

            var mesh=new Mesh();
            face.BakeMesh(mesh);
            Vector3[] before=mesh.vertices;
            Assert.That(Call(player,"EquipBrokenMicrophone"),Is.EqualTo(true));
            Assert.That(Call(player,"EquipItem","distortion"),Is.EqualTo(true));
            Assert.That(Call(player,"EquipItem","sister_gift"),Is.EqualTo(true));
            Assert.That(Call(player,"EquipBrokenMicrophone"),Is.EqualTo(false));
            Assert.That(face.sharedMesh,Is.SameAs(baseMesh));
            WeightIfPresent(face,throat,26f);
            WeightIfPresent(face,jaw,34f);
            Assert.That(Mount(player,"Chest").Cast<Transform>().Count(t=>t.name.StartsWith("MicResonator")),Is.EqualTo(1));
            Assert.That(Mount(player,"Face").Find("DistortionJawTape(Clone)"),Is.Not.Null);
            Transform charm=Mount(player,"Waist").Find("SonyaKnot(Clone)");
            Assert.That(charm,Is.Not.Null);
            Assert.That(charm.GetComponentsInChildren<Collider>(),Is.Empty,"Visuals do not change hitboxes.");

            face.BakeMesh(mesh);
            Vector3[] after=mesh.vertices;
            float highest=0f;
            for(int i=0;i<before.Length;i++)
                highest=Mathf.Max(highest,Vector3.Distance(before[i],after[i]));
            if (throat >= 0 || jaw >= 0)
                Assert.That(highest,Is.GreaterThan(.0001f).And.LessThan(.08f),
                    "Optional item morphs visibly move vertices but do not stretch the current pose.");
            else
                Assert.That(highest,Is.LessThan(.0001f),"Legacy skin remains untouched; only socket accessories are applied.");
            Capture(player,"adam-mutations-after.png");

            Call(hero,"PlayImpulse");
            float deadline=Time.realtimeSinceStartup+2f;
            while(face.GetBlendShapeWeight(scream)<25f && Time.realtimeSinceStartup<deadline)
                yield return null;
            Assert.That(face.GetBlendShapeWeight(scream),Is.GreaterThanOrEqualTo(25f));
            WeightIfPresent(face,throat,26f);
            WeightIfPresent(face,jaw,34f);
            UnityEngine.Object.Destroy(mesh);

            Assert.That(Call(Read(player,"Health"),"ApplyDamage",999f,Vector3.zero,null),Is.EqualTo(true));
            Assert.That(charm.gameObject.activeSelf,Is.False);
            Assert.That(Mount(player,"Chest").Find("MicResonator(Clone)"),Is.Not.Null);
            WeightIfPresent(face,throat,26f);
            WeightIfPresent(face,jaw,34f);

            yield return SceneManager.LoadSceneAsync("Childhood");
            player=Find("FamilyPortrait.Combat.PlayerCombat");
            hero=player.GetComponentInChildren(GameType("FamilyPortrait.Characters.HeroRig"),true);
            face=(SkinnedMeshRenderer)Read(hero,"Face");
            Assert.That(Mount(player,"Chest").Find("MicResonator(Clone)"),Is.Null);
            Assert.That(Mount(player,"Waist").Find("SonyaKnot(Clone)"),Is.Null);
            Assert.That(Mount(player,"Face").Find("DistortionJawTape(Clone)"),Is.Null);
            WeightIfPresent(face,Shape(face,"Mutation_ThroatTension"),0f);
            WeightIfPresent(face,Shape(face,"Mutation_JawDistention"),0f);
        }

        [UnityTest]
        public IEnumerator StackedExpansionAccessoriesKeepFixedSocketBasisAndDoNotReplaceAdam()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return null;
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            var hero = player.GetComponentInChildren(GameType("FamilyPortrait.Characters.HeroRig"), true);
            var face = (SkinnedMeshRenderer)Read(hero, "Face");
            Mesh original = face.sharedMesh;
            var mounts = player.GetComponentInChildren(GameType("FamilyPortrait.Characters.AdamMutationMounts"), true);
            var basis = mounts.GetType().GetMethod("TryGetRestBasis", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(Call(player, "EquipBrokenMicrophone"), Is.EqualTo(true));
            Assert.That(Call(player, "EquipItem", "distortion"), Is.EqualTo(true));
            Assert.That(Call(player, "EquipItem", "delay"), Is.EqualTo(true));
            foreach (var (id, name) in new[]
            {
                ("damaged_eardrum", "Head"), ("pressure_point", "Neck"),
                ("dead_channel", "Back"), ("aftershock", "LeftHand")
            })
            {
                Transform socket = Mount(player, name);
                object[] lookup = { Enum.Parse(GameType("FamilyPortrait.Characters.AdamMutationSlot"), name), null, null };
                Assert.That(basis.Invoke(mounts, lookup), Is.True);
                Quaternion rotation = socket.localRotation;
                socket.localRotation *= Quaternion.Euler(23f, -39f, 18f);
                try
                {
                    Assert.That(Call(player, "EquipItem", id), Is.EqualTo(true));
                    Transform overlay = socket.Find("Adam mutation · " + id);
                    Assert.That(overlay, Is.Not.Null);
                    Assert.That(Quaternion.Angle(overlay.localRotation, (Quaternion)lookup[1]), Is.LessThan(.05f));
                    Assert.That(overlay.localScale, Is.EqualTo((Vector3)lookup[2]));
                    Assert.That(overlay.GetComponentsInChildren<Collider>(), Is.Empty);
                    Assert.That(overlay.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(2));
                }
                finally
                {
                    socket.localRotation = rotation;
                }
            }

            Assert.That(face.sharedMesh, Is.SameAs(original));
            Assert.That(Mount(player, "Chest").Find("MicResonator(Clone)"), Is.Not.Null);
            Assert.That(Mount(player, "Face").Find("DistortionJawTape(Clone)"), Is.Not.Null);
        }

        private static int Shape(SkinnedMeshRenderer face,string name)
        {
            Mesh mesh=face.sharedMesh;
            for(int i=0;i<mesh.blendShapeCount;i++)
            {
                string key=mesh.GetBlendShapeName(i);
                if(key==name || key.EndsWith("."+name,StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private static void WeightIfPresent(SkinnedMeshRenderer face,int index,float weight)
        {
            if(index>=0)
                Assert.That(face.GetBlendShapeWeight(index),Is.EqualTo(weight));
        }

        private static Transform Mount(Component player,string slot)
        {
            var mounts=player.GetComponentInChildren(GameType("FamilyPortrait.Characters.AdamMutationMounts"),true);
            object[] args={Enum.Parse(GameType("FamilyPortrait.Characters.AdamMutationSlot"),slot),null};
            Assert.That(mounts.GetType().GetMethod("TryGetMount",BindingFlags.Public|BindingFlags.Instance).Invoke(mounts,args),
                Is.EqualTo(true));
            return (Transform)args[1];
        }

        private static void Capture(Component actor,string name)
        {
            string dir=System.Environment.GetEnvironmentVariable("FP_ITEM_CAPTURE_DIR");
            Camera camera=Camera.main;
            if(string.IsNullOrEmpty(dir) || camera==null)
                return;
            Vector3 pos=camera.transform.position;
            Quaternion rot=camera.transform.rotation;
            float size=camera.orthographicSize;
            bool orthographic=camera.orthographic;
            var rt=RenderTexture.GetTemporary(900,900,24);
            var oldTarget=camera.targetTexture;
            var oldActive=RenderTexture.active;
            var image=new Texture2D(900,900,TextureFormat.RGB24,false);
            try
            {
                Vector3 target=actor.transform.position+Vector3.up*1.24f;
                camera.transform.position=target+actor.transform.forward*3.1f+
                    actor.transform.right*.86f+Vector3.up*.68f;
                camera.transform.LookAt(target);
                // Detail-only QA capture uses a deliberate orthographic product shot.
                camera.orthographic=true;
                camera.orthographicSize=.72f;
                camera.ResetProjectionMatrix();
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,900,900),0,0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(dir,name),image.EncodeToPNG());
            }
            catch(Exception ex){Debug.LogWarning("Optional mutation capture: "+ex.Message);}
            finally
            {
                camera.transform.SetPositionAndRotation(pos,rot);
                camera.orthographic=orthographic;
                camera.orthographicSize=size;
                camera.ResetProjectionMatrix();
                camera.targetTexture=oldTarget;
                RenderTexture.active=oldActive;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(image);
            }
        }
    }
}
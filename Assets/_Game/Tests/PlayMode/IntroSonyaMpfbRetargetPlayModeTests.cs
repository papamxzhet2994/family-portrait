using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed partial class IntroCinematicPlayModeTests
    {
#if UNITY_EDITOR
        [UnityTest, Timeout(240000)]
        public IEnumerator MpbfSonyaRetargetKeepsActualDiningAndFarewellContacts()
        {
            System.Environment.SetEnvironmentVariable("FP_TEST_RELEASE_OPENING", null);
            yield return EnterThroughMainMenu();
            var director=Director();
            // The test asmdef does not reference Unity.Timeline. Inspect the
            // actual director's clip bindings by the public reflected API.
            object timeline=director.playableAsset;
            var found=new List<AnimationClip>();
            void ReadTrack(object track)
            {
                foreach(object clip in (IEnumerable)track.GetType().GetMethod("GetClips").Invoke(track,null))
                {
                    object asset=clip.GetType().GetProperty("asset").GetValue(clip);
                    if(asset?.GetType().GetProperty("clip")?.GetValue(asset) is AnimationClip animation)
                        found.Add(animation);
                }
                foreach(object child in (IEnumerable)track.GetType().GetMethod("GetChildTracks").Invoke(track,null))
                    ReadTrack(child);
            }
            foreach(object track in (IEnumerable)timeline.GetType().GetMethod("GetRootTracks").Invoke(timeline,null))
                ReadTrack(track);
            Assert.That(found.Count(x=>x.name=="Sonya Dining Performance MPFB retarget"),Is.EqualTo(1));
            Assert.That(found.Any(x=>x.name=="Sonya Dining Performance"),Is.False,
                "The old absolute local dining animation must not drive the new anatomical skeleton.");

            var film=Find("FamilyPortrait.Cinematics.IntroAlbumFilm");
            film.GetType().GetMethod("SetPaused").Invoke(film,new object[]{true});
            var seek=film.GetType().GetMethod("Seek");
            object Field(object obj,string name)=>obj.GetType().GetField(name,Instance).GetValue(obj);
            Transform Bone(object obj,string name)=>(Transform)Field(obj,name);
            var acting=Field(film,"presentActing");
            var sonya=Field(acting,"Sonya");
            var guest=Field(acting,"Guest");
            var hall=Field(acting,"Hall");
            Transform Limb(object rig,string limb,string bone)=>Bone(Field(rig,limb),bone);
            SkinnedMeshRenderer AssertNewRig(object rig)
            {
                Transform root=Bone(rig,"Root");
                var names=root.GetComponentsInChildren<Transform>(true).Select(x=>x.name).ToArray();
                foreach(string added in new[]{"LeftBreast","RightBreast","LeftButtock","RightButtock","LeftOrbicularisTop","RightOrbicularisBottom"})
                    Assert.That(names,Does.Contain(added),"Actual new MPFB bind, not fallback.");
                var renders=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.That(renders.Any(x=>x.name.Contains("Ivory sneakers",StringComparison.OrdinalIgnoreCase)),Is.True);
                var body=renders.Single(x=>x.name.Contains("Anatomical head",StringComparison.OrdinalIgnoreCase));
                Assert.That(body.sharedMesh.GetBlendShapeIndex("MouthOpen"),Is.GreaterThanOrEqualTo(0));
                Assert.That(body.sharedMesh.GetBlendShapeIndex("Blink"),Is.GreaterThanOrEqualTo(0));
                Assert.That(body.sharedMesh.boneWeights.Length,Is.EqualTo(body.sharedMesh.vertexCount));
                Assert.That(body.sharedMesh.boneWeights.All(w=>w.weight0+w.weight1+w.weight2+w.weight3>.99f));
                return body;
            }
            AssertNewRig(sonya);
            var hallBody=AssertNewRig(guest);
            string capture=System.Environment.GetEnvironmentVariable("FP_SONYA_WALK_CAPTURE_DIR");
            void At(float seconds,string label=null)
            {
                seek.Invoke(film,new object[]{seconds});
                if(label!=null&&!string.IsNullOrEmpty(capture))
                {
                    Directory.CreateDirectory(capture);
                    var picture=Find("FamilyPortrait.Cinematics.IntroPicture").GetComponent<Camera>();
                    SchoolRoomPresentationPlayModeTests.Capture(picture,Path.Combine(capture,label+".png"));
                }
            }

            // Existing glass coordinate from the actual Cylinder/Grip cue; no
            // changes to its position/radius just to make a new hand fit.
            At(23.39f,"mpfb-sonya-real-glass");
            var glasses=(Transform[])Field(acting,"glasses");
            var glass=glasses[1];var knuckle=Bone(Field(sonya,"Left"),"middle");
            Vector3 local=Quaternion.Inverse(glass.rotation)*(knuckle.position-glass.position);
            Assert.That(new Vector2(local.x,local.z).magnitude-.036f,Is.InRange(.006f,.019f));
            Assert.That(Mathf.Abs(local.y-.051f),Is.LessThan(.012f));
            At(208.03f,"mpfb-sonya-portrait");
            At(217.88f,"mpfb-sonya-real-walk");
            // Body mask must be baked into the actual imported skin, not merely
            // enabled as a Blender viewport modifier. A hall torso/head/hands
            // renderer must have no bare foot/leg geometry deep below the hips.
            using var baked=new TemporaryShoeMesh();
            hallBody.BakeMesh(baked.Mesh);
            float hipY=Bone(guest,"Hips").position.y;
            Assert.That(baked.Mesh.vertices.Count(v=>hallBody.transform.TransformPoint(v).y<hipY-.30f),Is.Zero,
                "Hidden body under jeans/shoes is not leaking into the exported skin.");
            At(225.75f,"mpfb-sonya-reach");
            Vector3 reach=Limb(hall,"Right","A").position+Vector3.left*.158f-Vector3.up*.092f;
            Assert.That(Vector3.Distance(Limb(guest,"Left","End").position,reach),Is.LessThan(.045f),
                "New anatomical arm still reaches the original Adam shoulder mark.");

            At(244.0f,"mpfb-sonya-actual-hug");
            Vector3 Shoulder(object rig)=>(Vector3)(rig.GetType().GetProperty("Shoulder",Instance).GetValue(rig));
            Vector3 handTarget=Shoulder(hall)+Vector3.right*.094f+Vector3.forward*.16f+Vector3.down*.026f;
            Assert.That(Vector3.Distance(Limb(guest,"Left","End").position,handTarget),Is.LessThan(.045f));
            Vector3 adamLeft=Shoulder(guest)+Vector3.left*.115f+Vector3.back*.13f+Vector3.down*.081f;
            Vector3 adamRight=Shoulder(guest)+Vector3.left*.061f+Vector3.forward*.155f+Vector3.down*.216f;
            Assert.That(Vector3.Distance(Limb(hall,"Left","End").position,adamLeft),Is.LessThan(.055f));
            Assert.That(Vector3.Distance(Limb(hall,"Right","End").position,adamRight),Is.LessThan(.055f));
            Vector3 hugWrist=Limb(guest,"Left","End").position;
            At(217.88f);At(244.0f);
            Assert.That(Vector3.Distance(hugWrist,Limb(guest,"Left","End").position),Is.LessThan(.002f),
                "Late retarget pose must be deterministic after a backwards seek.");
            Debug.Log("FP_SONYA_MPFB actual clip, imported skin mask, existing glass, reach and embrace tested.");
        }
#endif
    }
}
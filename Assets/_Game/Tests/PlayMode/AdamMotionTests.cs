#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class AdamMotionTests
    {
        private GameObject actor;
        private Animator animator;
        private SkinnedMeshRenderer body;
        private Component rig;
        private int rate;

        [SetUp]
        public void SetUp()
        {
            rate = Time.captureFramerate;
            Time.captureFramerate = 60;
            actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/Characters/YoungManGameplay.prefab"));
            animator = actor.GetComponent<Animator>();
            // This fixture drives the animation directly. A live motor would overwrite
            // the requested speed with the physical input every Update.
            ((Behaviour)actor.GetComponent("GameplayHeroMotor")).enabled = false;
            rig = actor.GetComponent("HeroRig");
            body = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Body");
            Call("EnableGameplayPresentation");
        }

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = rate;
            Object.DestroyImmediate(actor);
        }

        private void Call(string method, params object[] args) =>
            rig.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic |
                BindingFlags.Public).Invoke(rig, args);

        private Transform Bone(string name) => body.bones.First(b => b.name == name);

        [TestCase("Walk")]
        [TestCase("Run")]
        public void BothFeetCycleContinuouslyAndAlternateContact(string name)
        {
            var clip = animator.runtimeAnimatorController.animationClips.Single(c => c.name == name);
            Assert.That(clip.isLooping, Is.True);
            Assert.That(clip.frameRate, Is.EqualTo(60));
            var right = Bone("Foot_R");
            var left = Bone("Foot_L");
            clip.SampleAnimation(actor, 0f);
            var first = body.bones.Select(b => b.localRotation).ToArray();
            Assert.That(right.position.z - left.position.z, Is.GreaterThan(.45f));
            Assert.That(right.position.y, Is.InRange(.12f, .17f));
            clip.SampleAnimation(actor, clip.length * .5f);
            Assert.That(left.position.z - right.position.z, Is.GreaterThan(.45f));
            Assert.That(left.position.y, Is.InRange(.12f, .17f));
            clip.SampleAnimation(actor, clip.length);
            for (int i = 0; i < first.Length; i++)
                Assert.That(Quaternion.Angle(first[i], body.bones[i].localRotation), Is.LessThan(.1f));
        }

        [UnityTest]
        public IEnumerator RetreatReversesTheStrideWithoutTurningTheShooter()
        {
            Call("SetGait", 1f, 1f);
            var right = Bone("Foot_R");
            var left = Bone("Foot_L");
            bool sampled = false;
            for (int i = 0; i < 80; i++)
            {
                Call("SetTravel", Vector3.back * .05f, 1f);
                yield return null;
                float phase = Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
                if (i < 25 || phase > .04f)
                    continue;
                Assert.That(right.position.z, Is.LessThan(left.position.z - .3f));
                Assert.That(actor.transform.forward, Is.EqualTo(Vector3.forward));
                sampled = true;
            }
            Assert.That(sampled, Is.True);
        }

        [UnityTest]
        public IEnumerator RepeatedShotsKeepStrideAndYieldToDeath()
        {
            Call("SetGait", 1f, 1f);
            yield return null;
            int mouth = body.sharedMesh.GetBlendShapeIndex("Scream");
            float start = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            for (int i = 0; i < 36; i++)
            {
                if (i % 6 == 0)
                    Call("BeginImpulse", .048f);
                yield return null;
                if (i > 5)
                    Assert.That(body.GetBlendShapeWeight(mouth), Is.GreaterThan(50f));
            }
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).normalizedTime - start, Is.GreaterThan(.65f));
            Assert.That(animator.GetLayerWeight(1), Is.GreaterThan(.6f));
            Call("PlayDeath");
            Call("PlayImpulse");
            for (int i = 0; i < 60; i++)
                yield return null;
            Assert.That(animator.GetLayerWeight(1), Is.LessThan(.01f));
            Assert.That(body.GetBlendShapeWeight(mouth), Is.LessThan(1f));
            Assert.That(Bone("Head").position.y, Is.InRange(.09f, .23f));
            Assert.That(Bone("Pelvis").position.y, Is.InRange(.13f, .21f));
            Assert.That(actor.transform.position, Is.EqualTo(Vector3.zero));
        }
    }
}
#endif

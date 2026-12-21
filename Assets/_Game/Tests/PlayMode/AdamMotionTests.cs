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

        [Test]
        public void RunningKneesStaySoftThroughLandingAndLoopSeam()
        {
            var run = animator.runtimeAnimatorController.animationClips.Single(c => c.name == "Run");
            int frames = Mathf.RoundToInt(run.length * run.frameRate);
            foreach (var knee in new[] { Bone("Shin_R"), Bone("Shin_L") })
            {
                var samples = new Vector3[frames];
                for (int i = 0; i < frames; i++)
                {
                    run.SampleAnimation(actor, i / run.frameRate);
                    samples[i] = knee.position;
                }
                for (int i = 0; i < frames; i++)
                {
                    Vector3 before = samples[i] - samples[(i + frames - 1) % frames];
                    Vector3 after = samples[(i + 1) % frames] - samples[i];
                    // Limit the change in travel per 60 Hz frame, including toe-off and the seam.
                    Assert.That((after - before).magnitude, Is.LessThan(.022f), $"{knee.name}, frame {i}");
                }
            }
        }

        [UnityTest]
        public IEnumerator VolleyBlendsIntoBothArmSwingsAndFreezesOnPause()
        {
            Call("SetGait", 1f, 1f);
            var hands = new[] { Bone("Hand_R"), Bone("Hand_L") };
            var previous = hands.Select(b => b.position).ToArray();
            float peak = 0f;
            for (int i = 0; i < 145; i++)
            {
                if (i % 28 == 14)
                    Call("BeginImpulse", .048f);
                yield return null;
                for (int j = 0; j < hands.Length; j++)
                {
                    if (i >= 12)
                        peak = Mathf.Max(peak, Vector3.Distance(previous[j], hands[j].position));
                    previous[j] = hands[j].position;
                }
            }
            Assert.That(peak, Is.InRange(.025f, .14f), "One-frame hand travel at 60 Hz");
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                yield return null;
                var paused = hands.Select(b => b.position).ToArray();
                for (int i = 0; i < 4; i++)
                    yield return null;
                for (int j = 0; j < hands.Length; j++)
                    Assert.That(Vector3.Distance(paused[j], hands[j].position), Is.LessThan(.0001f));
            }
            finally
            {
                Time.timeScale = scale;
            }
            yield return null;
            yield return null;
            for (int j = 0; j < hands.Length; j++)
                Assert.That(Vector3.Distance(previous[j], hands[j].position), Is.LessThan(.19f));
        }

        [Test]
        public void WaitingShiftsWeightAndLooksAroundWithPlantedShoes()
        {
            var idle = animator.runtimeAnimatorController.animationClips.Single(c =>
                AssetDatabase.GetAssetPath(c).EndsWith("/AdamPlayable/Idle.anim"));
            Assert.That(idle.isLooping, Is.True);
            Assert.That(idle.length, Is.GreaterThan(6f));
            var head = Bone("Head");
            var hip = Bone("Pelvis");
            var feet = new[] { Bone("Foot_L"), Bone("Foot_R") };
            idle.SampleAnimation(actor, 0f);
            var anchors = feet.Select(f => f.position).ToArray();
            Quaternion first = head.rotation;
            float look = 0f, min = hip.position.x, max = min;
            for (int i = 1; i <= 160; i++)
            {
                idle.SampleAnimation(actor, idle.length * i / 160f);
                look = Mathf.Max(look, Quaternion.Angle(first, head.rotation));
                min = Mathf.Min(min, hip.position.x);
                max = Mathf.Max(max, hip.position.x);
                for (int leg = 0; leg < 2; leg++)
                    Assert.That(Vector3.Distance(anchors[leg], feet[leg].position), Is.LessThan(.004f));
            }
            Assert.That(max - min, Is.GreaterThan(.05f));
            Assert.That(look, Is.GreaterThan(15f));
            Assert.That(Quaternion.Angle(first, head.rotation), Is.LessThan(.1f));
        }

        [UnityTest]
        public IEnumerator IdleYieldsToRunningAndHitsFollowLocalDirection()
        {
            actor.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            for (int i = 0; i < 48; i++)
            {
                Call("SetGait", 0f, 1f);
                yield return null;
            }
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);
            Call("SetGait", 1f, 1f);
            for (int i = 0; i < 14; i++)
                yield return null;
            int layer = animator.GetLayerIndex("Impact");
            Assert.That(layer, Is.GreaterThan(1));
            foreach (var hit in new[] { (Vector3.left, "HurtLeft"), (Vector3.right, "HurtRight"),
                                        (Vector3.forward, "HurtFront"), (Vector3.back, "HurtBack") })
            {
                float phase = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                Call("ReactToHit", actor.transform.TransformDirection(-hit.Item1));
                for (int i = 0; i < 8; i++)
                    yield return null;
                Assert.That(animator.GetCurrentAnimatorStateInfo(layer).IsName(hit.Item2), Is.True);
                Assert.That(animator.GetLayerWeight(layer), Is.GreaterThan(.8f));
                Assert.That(body.GetBlendShapeWeight(body.sharedMesh.GetBlendShapeIndex("Hurt")),
                    Is.GreaterThan(65f));
                Call("BeginImpulse", .048f);
                for (int i = 0; i < 10; i++)
                    yield return null;
                Assert.That(animator.GetLayerWeight(1), Is.GreaterThan(.45f));
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(phase + .3f));
                for (int i = 0; i < 28; i++)
                    yield return null;
                Assert.That(animator.GetLayerWeight(layer), Is.LessThan(.01f));
            }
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

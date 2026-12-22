using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    // Use real legacy animation states and sample an animated transform, not just
    // animation-speed fields. No physics/AI/private damage injection is required.
    public sealed class EnemyAnimationClockTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Type Presentation = Type.GetType("FamilyPortrait.Enemies.EnemyPresentation, Assembly-CSharp", true);
        private static readonly Type Actor = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
        private readonly List<AnimationClip> clips = new();
        private GameObject root;
        private Transform visual, foot;
        private Animation rig;
        private object presentation;
        private object State(string name) => Enum.Parse(Actor.GetNestedType("State"), name);

        private void Create(string kind = "Whisper", bool toyPose = false)
        {
            root = new GameObject("Enemy animation clock test");
            visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            foot = new GameObject("Foot").transform;
            foot.SetParent(visual, false);
            rig = visual.gameObject.AddComponent<Animation>();
            rig.cullingType = AnimationCullingType.AlwaysAnimate;
            rig.playAutomatically = false;
            foreach (string key in new[] { "Chase", "Reposition", "Hurt" })
            {
                var clip = new AnimationClip { legacy = true, name = key };
                clip.SetCurve("Foot", typeof(Transform), "localPosition.y", AnimationCurve.Linear(0f, 0f, .8f, 1f));
                rig.AddClip(clip, key);
                clips.Add(clip);
            }
            presentation = Activator.CreateInstance(Presentation, new object[] { root.transform, visual, null, rig, 0f,
                Enum.Parse(Actor.GetNestedType("Archetype"), kind), Color.clear, !toyPose, toyPose });
        }

        private void StartAt(float phase) => Presentation.GetMethod("SetStartingPhase", Instance)
            .Invoke(presentation, new object[] { phase });
        private void Enter(string key, float duration = .4f) => Presentation.GetMethod("Enter", Instance)
            .Invoke(presentation, new object[] { State(key), duration, 2f, true });
        private void Step(string key, float age, float dt, float speed) => Presentation.GetMethod("Pose", Instance)
            .Invoke(presentation, new object[] { State(key), age, .35f, dt, Vector3.forward * speed, .4f, 1f });

        [TearDown]
        public void Clear()
        {
            if (root) UnityEngine.Object.DestroyImmediate(root);
            foreach (var clip in clips) UnityEngine.Object.DestroyImmediate(clip);
            clips.Clear();
        }

        [UnityTest]
        public IEnumerator FootPlantsOnFirstBlockedFrameWithoutDriftingOnEngineClock()
        {
            Create();
            StartAt(.23f);
            Enter("Chase");
            yield return new WaitForSeconds(.19f); // let the legacy blend reach full weight
            Step("Chase", .15f, .15f, 2f);
            rig.Sample();
            float phase = rig["Chase"].normalizedTime;
            float y = foot.localPosition.y;
            Assert.That(y, Is.EqualTo(phase).Within(.014f), "Live bone is sampling the stride");
            Assert.That(y, Is.GreaterThan(.3f));
            Step("Chase", .17f, .02f, 0f);
            yield return new WaitForSeconds(.12f); // no extra simulation step/travel
            rig.Sample();
            Assert.That(foot.localPosition.y, Is.EqualTo(y).Within(.002f), "Stopped foot slid after collision");
            Enter("Hurt", .21f);
            Step("Hurt", .105f, .03f, 0f);
            Assert.That(rig["Hurt"].normalizedTime, Is.EqualTo(.5f).Within(.002f));
            Enter("Reposition");
            Assert.That(rig["Reposition"].normalizedTime, Is.EqualTo(phase).Within(.002f), "Lost foot across interruption");
        }

        [Test]
        public void SameTravelHasSameGaitAtDifferentSimulationStepSizes()
        {
            Create();
            float At(int steps, float dt)
            {
                StartAt(.73f);
                Enter("Chase");
                for (int i = 0; i < steps; i++) Step("Chase", i * dt, dt, 2f);
                return rig["Chase"].normalizedTime;
            }
            float coarse = At(12, 1f / 30f);
            float fine = At(96, 1f / 240f);
            Assert.That(coarse, Is.EqualTo(.22f).Within(.002f), "Authored .8s clip must wrap at the correct distance");
            Assert.That(fine, Is.EqualTo(coarse).Within(.002f));
        }

        [TestCase(true, 0f)]
        [TestCase(false, 19f)]
        public void ToyStrikeHasOnlyOneBodyPitchWhenModelWasLoaded(bool loaded, float expected)
        {
            Create("ButtonEye", loaded);
            Enter("Attack");
            for (int i = 0; i < 30; i++) Step("Attack", i / 60f, 1f / 60f, 0f);
            Assert.That(Mathf.DeltaAngle(0f, visual.localEulerAngles.x), Is.EqualTo(expected).Within(.03f));
        }
    }
}

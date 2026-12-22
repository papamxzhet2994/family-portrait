using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    // Intentionally opt-in: the reference is an actual second FBX import (not a
    // mock pose function). The temporary assets are never saved in a scene.
    public class ClassicPoseImportTests
    {
        private const string Art = "Assets/_Game/Floors/ChildhoodI/ClassicArt/";
        private static readonly string[] Edited = { "Idle", "Chase", "Reposition", "Telegraph", "Attack", "Recovery", "Hurt" };

        [TestCase("Whisper"), TestCase("Watcher"), TestCase("Toy")]
        [TestCase("Crawler"), TestCase("Mockery"), TestCase("Tantrum")]
        [Explicit("Reimports a reference FBX. Run when reviewing classic enemy animation changes.")]
        public void ImportedPrefabContainsPosesAndKeepsCombatClock(string name)
        {
            string model = Art + name + ".fbx";
            string reference = AssetDatabase.GenerateUniqueAssetPath(Art + "PoseReference_" + name + ".fbx");
            GameObject actor = null;
            bool copied = false;
            try
            {
                copied = AssetDatabase.CopyAsset(model, reference);
                Assert.That(copied, Is.True, "Could not create independent stock FBX import");
                AssetDatabase.ImportAsset(reference, ImportAssetOptions.ForceSynchronousImport);
                var actual = Clips(model);
                var stock = Clips(reference);
                var prefab = Resources.Load<GameObject>("ChildhoodIClassic/" + name);
                Assert.IsNotNull(prefab);
                var player = prefab.GetComponentInChildren<Animation>(true);
                Assert.IsNotNull(player, "Classic prefab has no legacy animation player");
                foreach (string state in Edited)
                    Assert.AreEqual(actual[state], player.GetClip(state), "Gameplay is not using the examined clip: " + state);

                actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
                var bones = actor.GetComponentsInChildren<Transform>(true);
                var prior = new Quaternion[bones.Length];
                var beforePos = new Vector3[bones.Length];
                var beforeScale = new Vector3[bones.Length];
                foreach (var item in actual)
                {
                    if (!stock.TryGetValue(item.Key, out var baseline)) { Assert.Fail("Lost stock take " + item.Key); return; }
                    var result = item.Value;
                    Assert.AreEqual(baseline.length, result.length, .0001f, item.Key + " duration");
                    Assert.AreEqual(baseline.frameRate, result.frameRate, .0001f);
                    Assert.AreEqual(baseline.wrapMode, result.wrapMode);
                    Assert.AreEqual(AnimationUtility.GetAnimationEvents(baseline).Length, AnimationUtility.GetAnimationEvents(result).Length);
                    bool affected = Array.IndexOf(Edited, item.Key) >= 0;
                    float max = 0f;
                    for (int tick = 0; tick <= 16; tick++)
                    {
                        float time = result.length * tick / 16f;
                        baseline.SampleAnimation(actor, time);
                        for (int i = 0; i < bones.Length; i++)
                        {
                            prior[i] = bones[i].localRotation;
                            beforePos[i] = bones[i].localPosition;
                            beforeScale[i] = bones[i].localScale;
                        }
                        result.SampleAnimation(actor, time);
                        for (int i = 0; i < bones.Length; i++)
                        {
                            var bone = bones[i];
                            float angle = Quaternion.Angle(prior[i], bone.localRotation);
                            max = Mathf.Max(max, angle);
                            Assert.Less((beforePos[i] - bone.localPosition).sqrMagnitude, 1e-8f, name + "/" + item.Key + " position " + bone.name);
                            Assert.Less((beforeScale[i] - bone.localScale).sqrMagnitude, 1e-8f);
                            // The character controller and the Watcher's eye-line/muzzle are not animation targets.
                            if (bone == actor.transform || bone.name == "Root" || bone.name == "Hips" ||
                                name == "Watcher" && (bone.name == "Head" || bone.name == "Chest"))
                                Assert.Less(angle, .15f, item.Key + " changed protected bone " + bone.name);
                        }
                    }
                    if (affected)
                        Assert.Greater(max, item.Key == "Recovery" ? .75f : 2f, item.Key + " unchanged on " + name);
                    else
                        Assert.Less(max, .15f, "Spawn, death and frenzy are not part of this pass: " + item.Key);
                }
            }
            finally
            {
                if (actor) UnityEngine.Object.DestroyImmediate(actor);
                if (copied) AssetDatabase.DeleteAsset(reference);
            }
        }

        private static Dictionary<string, AnimationClip> Clips(string path) => AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
            .ToDictionary(c => c.name);
    }
}

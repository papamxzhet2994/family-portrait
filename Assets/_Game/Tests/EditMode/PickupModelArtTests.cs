using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class PickupModelArtTests
    {
        private const BindingFlags Methods = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type Art => Type.GetType("FamilyPortrait.Childhood.RewardModelArt, Assembly-CSharp", true);
        private static Type Motion => Type.GetType("FamilyPortrait.Childhood.PickupModelMotion, Assembly-CSharp", true);

        [TestCase("loose_tooth", "LooseTooth", "Plywood pickup marker")]
        [TestCase("broken_glasses", "BrokenGlasses", "Plywood pickup marker")]
        [TestCase("broken_speaker", "BrokenSpeaker", "Plywood pickup marker")]
        [TestCase("mothers_sweater", "MothersSweater", "Plywood pickup marker")]
        [TestCase("old_backpack", "OldBackpack", "Plywood pickup marker")]
        [TestCase("last_cookie", "LastCookie", "Worn display mat")]
        [TestCase("distortion", "Distortion", "Plywood pickup marker")]
        [TestCase("broken_jaw", "BrokenJaw", "Plywood pickup marker")]
        [TestCase("empty_chair", "EmptyChair", "Plywood pickup marker")]
        [TestCase("family_portrait", "FamilyPortrait", "Plywood pickup marker")]
        [TestCase("childhood_photograph", "ChildhoodPhotograph", "Plywood pickup marker")]
        [TestCase("sister_gift", "SisterGift", "Worn display mat")]
        [TestCase("chorus", "Chorus", "Tape-marked pedestal")]
        [TestCase("delay", "Delay", "Dark tin floor marker")]
        [TestCase("fuzz", "Fuzz", "Plywood pickup marker")]
        [TestCase("overdrive", "Overdrive", "Plywood pickup marker")]
        [TestCase("feedback", "Feedback", "Dark tin floor marker")]
        [TestCase("octaver", "Octaver", "Plywood pickup marker")]
        [TestCase("resonance", "Resonance", "Plywood pickup marker")]
        [TestCase("tinnitus", "Tinnitus", "Plywood pickup marker")]
        [TestCase("second_voice", "SecondVoice", "Tape-marked pedestal")]
        [TestCase("white_noise", "WhiteNoise", "Plywood pickup marker")]
        [TestCase("happy_birthday", "HappyBirthday", "Plywood pickup marker")]
        [TestCase("independence", "Independence", "Plywood pickup marker")]
        [TestCase("perfect_child", "PerfectChild", "Plywood pickup marker")]
        [TestCase("unsent_message", "UnsentMessage", "Plywood pickup marker")]
        [TestCase("not_good_enough", "NotGoodEnough", "Plywood pickup marker")]
        [TestCase("mute", "Mute", "Plywood pickup marker")]
        [TestCase("screaming_inside", "ScreamingInside", "Plywood pickup marker")]
        [TestCase("unstable_frequency", "UnstableFrequency", "Plywood pickup marker")]
        public void ActualRewardKeepsItsIdentityAndReplacesOnlyTheDisplayModel(string id, string name, string boardName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Art/Models/ChildhoodRewards/" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var item = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var pickup = item.GetComponent(Type.GetType("FamilyPortrait.Childhood.CatalogPickup, Assembly-CSharp", true));
                var state = new SerializedObject(pickup);
                Assert.That(state.FindProperty("itemId").stringValue, Is.EqualTo(id));
                float radius = state.FindProperty("interactionRadius").floatValue;
                var pivot = (Transform)state.FindProperty("visual").objectReferenceValue;
                // Some runners invoke Awake during Instantiate. In that case the
                // authored child may already exist; only legacy renderers belong
                // in the old-art assertion.
                var installed = pivot.Find("Authored pickup model");
                var old = new List<Renderer>();
                foreach (var renderer in pivot.GetComponentsInChildren<Renderer>(true))
                    if (installed == null ||
                        (renderer.transform != installed && !renderer.transform.IsChildOf(installed)))
                        old.Add(renderer);
                Assert.That(old.Count, Is.GreaterThan(0));
                var board = item.transform.Find(boardName);
                Assert.That(board, Is.Not.Null);
                var method = Art.GetMethod("TryInstall", Methods);
                Assert.That(method.Invoke(null, new object[] { id, pivot }), Is.EqualTo(true));
                var model = pivot.Find("Authored pickup model");
                Assert.That(model, Is.Not.Null);
                Assert.That(model.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(model.localScale, Is.EqualTo(Vector3.one));
                foreach (Renderer r in old)
                    Assert.That(r.enabled, Is.False);
                Assert.That(board.GetComponent<Renderer>().enabled, Is.True);
                int verts = 0;
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh != null) verts += filter.sharedMesh.vertexCount;
                Assert.That(verts, Is.GreaterThan(80), "A genuine authored mesh is required.");
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var mat in r.sharedMaterials)
                        Assert.That(mat, Is.Not.Null);
                foreach (var collider in model.GetComponentsInChildren<Collider>(true))
                    Assert.That(collider.enabled, Is.False);
                int children = pivot.childCount;
                Assert.That(method.Invoke(null, new object[] { id, pivot }), Is.EqualTo(true));
                Assert.That(pivot.childCount, Is.EqualTo(children), "No duplicate art on a cloned/awakened pickup.");
                state.Update();
                Assert.That(state.FindProperty("interactionRadius").floatValue, Is.EqualTo(radius));
                Assert.That(state.FindProperty("itemId").stringValue, Is.EqualTo(id));
            }
            finally { UnityEngine.Object.DestroyImmediate(item); }
        }

        [Test]
        public void AllThirtyOriginalCatalogEntriesHaveDistinctLoadableArt()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                "Assets/_Game/Resources/ChildhoodRewards/ItemRewardCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            var baseEntries = catalog.GetType().GetMethod("BaseEntries",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(baseEntries, Is.Not.Null);
            var paths = new HashSet<string>();
            var ids = new HashSet<string>();
            var pathMethod = Art.GetMethod("ModelPath", Methods);
            foreach (var entry in (IEnumerable)baseEntries.Invoke(catalog, null))
            {
                Assert.That(entry, Is.Not.Null, "A base catalogue prefab reference is missing.");
                var data = new SerializedObject((UnityEngine.Object)entry);
                string id = data.FindProperty("itemId").stringValue;
                Assert.That(ids.Add(id), Is.True, id);
                string path = (string)pathMethod.Invoke(null, new object[] { id });
                Assert.That(path, Is.Not.Null.And.Not.Empty, id);
                Assert.That(paths.Add(path), Is.True, id);
                var model = Resources.Load<GameObject>(path);
                Assert.That(model, Is.Not.Null, id);
                Assert.That(model.GetComponentsInChildren<MeshRenderer>(true).Length, Is.GreaterThan(0), id);
            }
            Assert.That(ids.Count, Is.EqualTo(30));
            Assert.That(paths.Count, Is.EqualTo(30));
        }

        [Test]
        public void ImportScaleGuardRejectsLostUnitsOrRemotePivots()
        {
            var method = Art.GetMethod("ReasonableFootprint", Methods);
            bool Valid(Bounds value) => (bool)method.Invoke(null, new object[] { value });
            Assert.That(Valid(new Bounds(Vector3.zero, new Vector3(.62f,.60f,.10f))), Is.True);
            Assert.That(Valid(new Bounds(Vector3.zero, Vector3.one * .006f)), Is.False);
            Assert.That(Valid(new Bounds(Vector3.zero, Vector3.one * 62f)), Is.False);
            Assert.That(Valid(new Bounds(new Vector3(3f,0f,0f), Vector3.one * .52f)), Is.False);
        }

        [Test]
        public void MotionStaysBoundedAndTransferEndsAtTheActor()
        {
            var sample = Motion.GetMethod("Sample", Methods);
            var position = Motion.GetMethod("TransferPosition", Methods);
            var scale = Motion.GetMethod("TransferScale", Methods);
            Vector3 from = new(0, .52f, 0), to = new(1, .86f, .8f);
            float last = 1f;
            for (int i = 0; i <= 100; ++i)
            {
                float t = i / 100f;
                object pose = sample.Invoke(null, new object[] { t * 80f, 2f, 1f, true });
                float Read(string name) => (float)pose.GetType().GetField(name).GetValue(pose);
                Assert.That(Read("Height"), Is.InRange(-.033f, .128f));
                Assert.That(Read("Yaw"), Is.InRange(-13.01f, 13.01f));
                float size = (float)scale.Invoke(null, new object[] { t });
                Assert.That(size, Is.InRange(0f, last + .0001f));
                last = size;
            }
            Assert.That((Vector3)position.Invoke(null, new object[] { from, to, 0f }), Is.EqualTo(from));
            Assert.That(Vector3.Distance((Vector3)position.Invoke(null, new object[] { from, to, 1f }), to), Is.LessThan(.0001f));
            Assert.That(last, Is.Zero);
        }
    }
}

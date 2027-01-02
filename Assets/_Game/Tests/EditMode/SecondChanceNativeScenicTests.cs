using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class SecondChanceNativeScenicTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject host, authored;
        private object art;
        private Type scenic;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Native scenery test");
            authored = new GameObject("Existing authored room");
            var floor = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            scenic = floor.GetNestedType("SpecialInterior", BindingFlags.NonPublic);
            var ctor = scenic.GetConstructors(Flags)[0];
            var kind = Enum.Parse(ctor.GetParameters()[7].ParameterType, "SecondChance");
            art = ctor.Invoke(new object[] { host.transform, authored.transform, new Vector2(6f, 4f),
                42, Array.Empty<Vector3>(), Vector3.zero, null, kind });
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(host);
            UnityEngine.Object.DestroyImmediate(authored);
        }

        [Test]
        public void ApprovedNativeSceneryReplacesOnlyTheTwoOriginalStaticVisuals()
        {
            Vector3 p = new(3f, 0f, 2f);
            Vector3 q = new(-3f, 0f, -2f);
            scenic.GetMethod("RewindBench", Flags).Invoke(art, new object[] { p });
            scenic.GetMethod("LooseTape", Flags).Invoke(art, new object[] { q });
            Assert.That(host.transform.childCount, Is.EqualTo(2), "Native visual must replace, not duplicate, procedural artwork.");
            Check("RewindBench", p, 1.9350f, 0.9290f, 0.7230f, 0.0000f, new[] { "FP_TapeEditingConsole", "FP_RewindBench_WornWalnut", "FP_RewindBench_PaintedMetal", "FP_RewindBench_BrushedAlloy", "FP_RewindBench_OxideRed", "FP_RewindBench_FadedInk", "FP_RewindBench_OldIvory", "FP_RewindBench_Bakelite", "FP_RewindBench_OldMagneticTape" });
            Check("LooseTape", q, 1.0698f, 0.0655f, 0.5011f, 0.0005f, new[] { "FP_RewindBench_OldMagneticTape", "FP_RewindBench_BrushedAlloy", "FP_RewindBench_Bakelite", "FP_RewindBench_OldIvory", "FP_RewindBench_FadedInk" });
        }

        private void Check(string name, Vector3 position, float width, float height, float depth, float bottom, string[] materials)
        {
            Transform child = host.transform.Find(name);
            Assert.That(child, Is.Not.Null);
            Assert.That(child.localPosition, Is.EqualTo(position));
            Assert.That(child.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(child.localScale, Is.EqualTo(Vector3.one));
            if (name == "RewindBench")
            {
                var box = child.GetComponent<BoxCollider>();
                Assert.That(box, Is.Not.Null);
                Assert.That(child.GetComponentsInChildren<Collider>(true), Has.Length.EqualTo(1));
                Assert.That(box.enabled && !box.isTrigger, Is.True);
                Assert.That(child.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                Physics.SyncTransforms();
                Vector3 center = child.TransformPoint(box.center);
                Assert.That(box.Raycast(new Ray(center + Vector3.back * 2f, Vector3.forward), out _, 3f), Is.True);
            }
            else Assert.That(child.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(child.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            var filter = child.GetComponent<MeshFilter>();
            var render = child.GetComponent<MeshRenderer>();
            Assert.That(filter.sharedMesh, Is.SameAs(Resources.Load<Mesh>("ChildhoodIISpecialArt/RewindBenchLooseTape/" + name + "Native")));
            Assert.That(filter.sharedMesh.subMeshCount, Is.EqualTo(materials.Length));
            Assert.That(render.sharedMaterials, Has.Length.EqualTo(materials.Length));
            for (int i = 0; i < materials.Length; i++)
            {
                Assert.That(render.sharedMaterials[i], Is.Not.Null);
                Assert.That(render.sharedMaterials[i].name, Is.EqualTo(materials[i]));
            }
            Assert.That(render.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(render.receiveShadows, Is.False);
            Assert.That(filter.sharedMesh.bounds.size.x, Is.EqualTo(width).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.size.y, Is.EqualTo(height).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.size.z, Is.EqualTo(depth).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.min.y, Is.EqualTo(bottom).Within(.003f));
        }
    }
}

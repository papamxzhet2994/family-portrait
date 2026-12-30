using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class DoubleTroubleNativeScenicTests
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
            var kind = Enum.Parse(ctor.GetParameters()[7].ParameterType, "DoubleTrouble");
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
        public void ApprovedNativeSceneryReplacesOnlyTheThreeOriginalStaticVisuals()
        {
            Vector3 p = new(3f, 0f, 2f);
            Vector3 q = new(-3f, 0f, -2f);
            Vector3 r = new(0f, 0f, -3f);
            scenic.GetMethod("TwinStand", Flags).Invoke(art, new object[] { p, -1 });
            scenic.GetMethod("TwinStand", Flags).Invoke(art, new object[] { q, 1 });
            scenic.GetMethod("TapePractice", Flags).Invoke(art, new object[] { r });
            Assert.That(host.transform.childCount, Is.EqualTo(3), "Native visual must replace, not duplicate, procedural artwork.");
            Check("TwinStandLeft", p, 1.3100f, 1.2222f, 0.8200f, 0.0000f, new[] { "FPR_PuppetBooth", "FP_TwinStand_AgedIron", "FP_TwinStand_OldCord", "FP_TwinStand_FadedPracticeCream" });
            Check("TwinStandRight", q, 1.3100f, 1.2222f, 0.8200f, 0.0000f, new[] { "FPR_PuppetBooth", "FP_TwinStand_AgedIron", "FP_TwinStand_WornSlateCloth", "FP_TwinStand_OldCord", "FP_TwinStand_FadedPracticeCream" });
            Check("TapePractice", r, 0.8194f, 0.0045f, 0.7213f, 0.0024f, new[] { "FP_TwinStand_FadedTapeBlue", "FP_TwinStand_FadedTapeRust" });
        }

        private void Check(string name, Vector3 position, float width, float height, float depth, float bottom, string[] materials)
        {
            Transform child = host.transform.Find(name);
            Assert.That(child, Is.Not.Null);
            Assert.That(child.localPosition, Is.EqualTo(position));
            Assert.That(child.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(child.localScale, Is.EqualTo(Vector3.one));
            Assert.That(child.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(child.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            var filter = child.GetComponent<MeshFilter>();
            var render = child.GetComponent<MeshRenderer>();
            Assert.That(filter.sharedMesh, Is.SameAs(Resources.Load<Mesh>("ChildhoodIISpecialArt/TwinStandTapePractice/" + name + "Native")));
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

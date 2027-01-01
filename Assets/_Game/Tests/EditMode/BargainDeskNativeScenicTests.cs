using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class BargainDeskNativeScenicTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject host, authored;
        private object art;
        private Type scenic;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Bargain native scenery test");
            authored = new GameObject("Existing authored room");
            var floor = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            scenic = floor.GetNestedType("SpecialInterior", BindingFlags.NonPublic);
            var ctor = scenic.GetConstructors(Flags)[0];
            var kind = Enum.Parse(ctor.GetParameters()[7].ParameterType, "TheBargain");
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
        public void ApprovedNativeBargainSceneryIsStaticAndResourcesRemainShared()
        {
            Vector3 p = new(3f, 0f, 2f);
            Vector3 q = new(-3f, 0f, -2f);
            scenic.GetMethod("BargainDesk", Flags).Invoke(art, new object[] { p });
            scenic.GetMethod("PaymentTray", Flags).Invoke(art, new object[] { q });
            Assert.That(host.transform.childCount, Is.EqualTo(2), "Native visual must replace, not duplicate, procedural artwork.");
            Check("BargainDesk", p, 2.01f, 1.342f, .903f, 8);
            Check("PaymentTray", q, .94f, .223f, .702f, 8);
        }

        [Test]
        public void MissingOrMismatchedScenicAssetsLeaveHostUntouchedForFallback()
        {
            var method = scenic.GetMethod("TryNativeScenicProp", Flags);
            Assert.That(method.Invoke(art, new object[] { Vector3.zero, "missing", "ChildhoodIISpecialArt/no-such-mesh", new[] { "missing" } }), Is.False);
            Assert.That(method.Invoke(art, new object[] { Vector3.zero, "wrong", "ChildhoodIISpecialArt/BargainDeskPaymentTray/BargainDeskNative", new[] { "missing" } }), Is.False);
            Assert.That(method.Invoke(art, new object[] { Vector3.zero, "missingMaterial", "ChildhoodIISpecialArt/BargainDeskPaymentTray/BargainDeskNative", new[] { "missing", "missing", "missing", "missing", "missing", "missing", "missing", "missing" } }), Is.False);
            Assert.That(host.transform.childCount, Is.Zero);
        }

        private void Check(string name, Vector3 position, float width, float height, float depth, int slots)
        {
            Transform child = host.transform.Find(name);
            Assert.That(child, Is.Not.Null);
            Assert.That(child.localPosition, Is.EqualTo(position));
            Assert.That(child.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(child.localScale, Is.EqualTo(Vector3.one));
            if (name == "BargainDesk")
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
            Assert.That(filter.sharedMesh, Is.SameAs(Resources.Load<Mesh>("ChildhoodIISpecialArt/BargainDeskPaymentTray/" + name + "Native")));
            Assert.That(filter.sharedMesh.subMeshCount, Is.EqualTo(slots));
            Assert.That(render.sharedMaterials, Has.Length.EqualTo(slots));
            foreach (Material material in render.sharedMaterials) Assert.That(material, Is.Not.Null);
            Assert.That(render.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(render.receiveShadows, Is.False);
            Assert.That(filter.sharedMesh.bounds.size.x, Is.EqualTo(width).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.size.y, Is.EqualTo(height).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.size.z, Is.EqualTo(depth).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.min.y, Is.EqualTo(0f).Within(.002f));
        }
    }
}

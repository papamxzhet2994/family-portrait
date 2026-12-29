using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class OrdinaryChildhoodIPropsTests
    {
        private static Type Art => Type.GetType("FamilyPortrait.Environment.ChildhoodIFurnitureArt, Assembly-CSharp", true);
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private static GameObject Load(string room) => AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");

        [TestCase("wardrobes")]
        [TestCase("lost-corner")]
        [TestCase("curse-faded-mirror")]
        [TestCase("dinner-arena")]
        [TestCase("no-signal-arena")]
        [TestCase("mr-cuddles-arena")]
        public void OrdinarySconceKeepsSlotSiblingLightAndAllColliders(string room)
        {
            var prefab = Load(room);
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Inactive room fixture");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                var type = Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing", true);
                var dressing = layout.GetComponentInChildren(type, true);
                type.GetMethod("Apply").Invoke(dressing, new object[] { 42, null });
                var sconce = layout.GetComponentsInChildren<Transform>(true).Single(t => t.name == "BentSconce");
                var original = sconce.GetComponentsInChildren<MeshRenderer>(true);
                var lights = layout.GetComponentsInChildren<Light>(true);
                var values = lights.Select(l => (l.transform.position, l.intensity, l.color, l.enabled)).ToArray();
                var colliders = layout.GetComponentsInChildren<Collider>(true);
                var pose = (sconce.localPosition, sconce.localRotation, sconce.localScale);
                var method = type.GetMethod("InstallOrdinaryChildhoodISconces", Internal);
                method.Invoke(dressing, null);
                method.Invoke(dressing, null);
                var visual = sconce.Find("Ordinary wall sconce visual");
                Assert.That(visual, Is.Not.Null, room);
                Assert.That(sconce.GetComponentsInChildren<Transform>(true)
                    .Count(t => t.name == "Ordinary wall sconce visual"), Is.EqualTo(1));
                Assert.That(original.All(r => !r.enabled), Is.True);
                Assert.That(visual.GetComponentsInChildren<MeshRenderer>(true), Is.Not.Empty);
                Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That((sconce.localPosition, sconce.localRotation, sconce.localScale), Is.EqualTo(pose));
                Assert.That(layout.GetComponentsInChildren<Collider>(true), Is.EqualTo(colliders));
                Assert.That(layout.GetComponentsInChildren<Light>(true), Is.EqualTo(lights));
                Assert.That(lights.Select(l => (l.transform.position, l.intensity, l.color, l.enabled)).ToArray(), Is.EqualTo(values));
                // No legacy prefab mutation. A second instance (e.g. legacy floor II arena)
                // remains visually original when the floor-I-only installer is not invoked.
                var untouched = Object.Instantiate(prefab, holder.transform);
                var old = untouched.GetComponentsInChildren<Transform>(true).Single(t => t.name == "BentSconce");
                Assert.That(old.Find("Ordinary wall sconce visual"), Is.Null);
                Assert.That(old.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.enabled), Is.True);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [Test]
        public void BedUsesExistingIronArtAndKeepsRabbitAtMattressSurface()
        {
            var instance = Object.Instantiate(Load("wardrobes"));
            try
            {
                var bed = instance.GetComponentsInChildren<Transform>(true).Single(t => t.name == "TwistedChildBed");
                var rabbit = instance.GetComponentsInChildren<Transform>(true).Single(t => t.name == "OpenSeamRabbit");
                var box = bed.GetComponent<BoxCollider>();
                var before = (box.center, box.size, bed.localPosition, bed.localScale, bed.localRotation, rabbit.position);
                var install = Art.GetMethod("TryInstall", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(install.Invoke(null, new object[] { bed.gameObject }), Is.EqualTo(true));
                var visual = bed.Find("Authored furniture visual");
                Assert.That(visual, Is.Not.Null);
                Assert.That(visual.GetComponentsInChildren<Renderer>(true).All(r =>
                    r.sharedMaterials.All(m => m.name.Contains("IronChildBed"))), Is.True);
                Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That((box.center, box.size, bed.localPosition, bed.localScale, bed.localRotation, rabbit.position),
                    Is.EqualTo(before));
                // Probe actual mattress triangles at rabbit's feet without changing the shipped collision geometry.
                float rabbitBottom = rabbit.GetComponentsInChildren<Renderer>(true).Min(r => r.bounds.min.y);
                var contact = new Vector3(rabbit.position.x, rabbitBottom, rabbit.position.z);
                float best = float.NegativeInfinity;
                foreach (var filter in visual.GetComponentsInChildren<MeshFilter>(true))
                {
                    var probe = filter.gameObject.AddComponent<MeshCollider>();
                    probe.sharedMesh = filter.sharedMesh;
                    Physics.SyncTransforms();
                    if (probe.Raycast(new Ray(contact + Vector3.up * .25f, Vector3.down), out RaycastHit hit, .5f))
                        best = Mathf.Max(best, hit.point.y);
                    Object.DestroyImmediate(probe);
                }
                Assert.That(best, Is.GreaterThan(float.NegativeInfinity), "Rabbit must have a real mattress below.");
                Assert.That(Mathf.Abs(best - rabbitBottom), Is.LessThan(.025f), "Rabbit must rest on the mattress, not float or sink.");
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}

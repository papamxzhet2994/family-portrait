using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodWallSconceTests
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        [TestCase("wardrobes")]
        [TestCase("lost-corner")]
        [TestCase("curse-faded-mirror")]
        [TestCase("hall-shoes")]
        [TestCase("playroom-truck")]
        [TestCase("photographs-wall")]
        [TestCase("gift-room")]
        [TestCase("exchange")]
        [TestCase("photo-event")]
        [TestCase("challenge-rehearsal")]
        [TestCase("dinner-arena")]
        [TestCase("no-signal-arena")]
        [TestCase("mr-cuddles-arena")]
        public void VisibleSconceReusesExactAuthoredLightWithoutNewPhysics(string room)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var holder = new GameObject("Sconce fixture");
            holder.SetActive(false);
            try
            {
                var layout = Object.Instantiate(prefab, holder.transform);
                var type = Type.GetType("FamilyPortrait.Environment.RoomDressing, Assembly-CSharp", true);
                var dressing = layout.GetComponentInChildren(type, true);
                type.GetMethod("Apply").Invoke(dressing, new object[] { 42, null });
                type.GetMethod("InstallOrdinaryChildhoodISconces", Internal).Invoke(dressing,null);
                var prop = layout.GetComponentsInChildren<Transform>(true).Single(t =>
                    t.name is "HallSconce" or "BentSconce");
                var original = prop.GetComponentsInChildren<MeshRenderer>(true);
                var light = layout.GetComponentsInChildren<Light>(true).Single(l =>
                    l.name.StartsWith(prop.name + " ", StringComparison.Ordinal));
                var before = (light.name, light.enabled, light.intensity, light.range, light.color, light.shadows);
                var pose = (prop.localPosition, prop.localRotation, prop.localScale);
                var originalLights = layout.GetComponentsInChildren<Light>(true);
                var colliders = layout.GetComponentsInChildren<Collider>(true);
                var method = type.GetMethod("InstallVisibleChildhoodISconces", Internal);
                method.Invoke(dressing,new object[]{layout.transform,room,new Vector2(16,12)});
                method.Invoke(dressing,new object[]{layout.transform,room,new Vector2(16,12)});
                var practical = prop.Find("Childhood wall sconce practical");
                Assert.That(practical,Is.Not.Null,room);
                Assert.That(prop.GetComponentsInChildren<Transform>(true).Count(t=>t.name==practical.name),Is.EqualTo(1));
                Assert.That(original.All(r=>!r.enabled),Is.True);
                Assert.That(practical.GetComponentsInChildren<MeshRenderer>(true).Length,Is.EqualTo(3));
                Assert.That(practical.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(practical.GetComponentsInChildren<Light>(true),Is.Empty);
                Assert.That(layout.GetComponentsInChildren<Light>(true),Is.EqualTo(originalLights));
                Assert.That(layout.GetComponentsInChildren<Collider>(true),Is.EqualTo(colliders));
                Assert.That((prop.localPosition,prop.localRotation,prop.localScale),Is.EqualTo(pose));
                Assert.That((light.name,light.enabled,light.intensity,light.range,light.color,light.shadows),Is.EqualTo(before));
                Assert.That(Vector3.Distance(light.transform.position,practical.TransformPoint(new Vector3(0,.25f,-.34f))),Is.LessThan(.001f));
                var component = practical.GetComponents<MonoBehaviour>().Single(c=>c.GetType().Name=="ChildhoodWallSconce");
                var refresh = component.GetType().GetMethod("Refresh",Internal);
                var shade = practical.Find("Opal glass illuminated shade").GetComponent<MeshRenderer>();
                var halo = practical.Find("Soft sconce halo").GetComponent<MeshRenderer>();
                var block = new MaterialPropertyBlock();
                // Inactive prewarm must not glow.
                refresh.Invoke(component,new object[]{true});
                shade.GetPropertyBlock(block);
                Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.EqualTo(0f));
                Assert.That(halo.enabled,Is.False);
                holder.SetActive(true);
                light.enabled = true;
                refresh.Invoke(component,new object[]{true});
                shade.GetPropertyBlock(block);
                Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.GreaterThan(.5f));
                Assert.That(halo.enabled,Is.True);
                light.enabled = false;
                refresh.Invoke(component,new object[]{true});
                shade.GetPropertyBlock(block);
                Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.EqualTo(0f));
                Assert.That(halo.enabled,Is.False);
            }
            finally { Object.DestroyImmediate(holder); }
        }
    }
}

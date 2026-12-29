using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIServiceRiserTests
    {
        private delegate void BuildRelief(Mesh mesh, Vector2 size, ReadOnlySpan<Vector4> cutouts, int seed, int floor);
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type Rig => Type.GetType("FamilyPortrait.Environment.RoomLightRig, Assembly-CSharp",true);

        [TestCase("playroom-rabbit",true)]
        [TestCase("playroom-truck",false)]
        [TestCase("gift-room",false)]
        [TestCase("school1-reading-room",false)]
        public void ScopeIsOneRoom(string id,bool expected)
        {
            Assert.That(Rig.GetMethod("UsesServiceRiserPilot",Static).Invoke(null,new object[]{id}), Is.EqualTo(expected));
        }

        [Test]
        public void ExactPilotPositionAndGroundedPhysicalPrefab()
        {
            var type=Type.GetType("FamilyPortrait.Environment.RoomRelief, Assembly-CSharp",true);
            var target=Activator.CreateInstance(type,true);
            var build=(BuildRelief)type.GetMethod("Build",Instance).CreateDelegate(typeof(BuildRelief),target);
            var mesh=new Mesh();
            var holder=new GameObject("Inactive pilot");
            holder.SetActive(false);
            try
            {
                int seed=17;unchecked{foreach(char c in "playroom-rabbit")seed=seed*31+c;}
                build(mesh,new Vector2(16,12),Array.Empty<Vector4>(),seed,1);
                int old=mesh.vertexCount;
                type.GetProperty("ReplaceChildhoodServiceRiser",Instance).SetValue(target,true);
                build(mesh,new Vector2(16,12),Array.Empty<Vector4>(),seed,1);
                var position=(Vector3)type.GetProperty("ServiceRiserPosition",Instance).GetValue(target);
                Assert.That(position.x,Is.EqualTo(-1.68f).Within(.0001f));
                Assert.That(position.z,Is.EqualTo(5.6325f).Within(.0001f));
                Assert.That(mesh.vertexCount,Is.LessThan(old));
                var asset=Resources.Load<GameObject>("ChildhoodIServiceRiser/Model");
                Assert.That(asset,Is.Not.Null);
                var group=(GameObject)Rig.GetMethod("CreateServiceRiser",Static).Invoke(null,new object[]{holder.transform,asset,position});
                var collision=group.GetComponents<BoxCollider>();
                Assert.That(collision.Length,Is.EqualTo(3));
                Assert.That(group.layer,Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                Assert.That(collision.All(c=>c.enabled&&!c.isTrigger),Is.True);
                Assert.That(collision.Select(c=>c.center.y-c.size.y*.5f).Min(),Is.EqualTo(0f).Within(.0001f));
                foreach(var c in collision)
                    Assert.That(Mathf.Abs(position.x+c.center.x)-c.size.x*.5f,Is.GreaterThan(1.1f));
                Assert.That(group.GetComponentsInChildren<MeshRenderer>(true).Length,Is.EqualTo(1));
                Assert.That(group.GetComponentsInChildren<Light>(true),Is.Empty);
                // Disabling the optional obstacle must disable both geometry and colliders.
                holder.SetActive(true);group.SetActive(false);
                Assert.That(group.GetComponentsInChildren<MeshRenderer>(true).All(r=>!r.gameObject.activeInHierarchy),Is.True);
                Assert.That(collision.All(c=>!c.gameObject.activeInHierarchy),Is.True);
                // Even if replacement were requested accidentally on another floor, retain the original.
                build(mesh,new Vector2(16,12),Array.Empty<Vector4>(),seed,2);
                Assert.That(type.GetProperty("ServiceRiserPosition",Instance).GetValue(target),Is.Null);
            }
            finally {Object.DestroyImmediate(holder);Object.DestroyImmediate(mesh);}
        }
    }
}
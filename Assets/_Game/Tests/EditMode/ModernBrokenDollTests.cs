using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ModernBrokenDollTests
    {
        private const string Actor = "Assets/_Game/Floors/ChildhoodII/EnemyActors/BrokenDoll.prefab";
        private const string AssetRoot = "Assets/_Game/Floors/ChildhoodII/EnemyArt/ModernBrokenDoll/";
        [Test]
        public void NewArtRetainsSpringDollCombatRigAndEveryClipPath()
        {
            var actor = AssetDatabase.LoadAssetAtPath<GameObject>(Actor);
            Assert.That(actor,Is.Not.Null);
            var enemy=actor.GetComponents<MonoBehaviour>().Single(x=>x.GetType().Name=="Stage02Enemy");
            var kind=enemy.GetType().GetProperty("EnemyType",System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); Assert.That(kind,Is.Not.Null); Assert.That(kind.GetValue(enemy).ToString(),Is.EqualTo("BrokenDoll"));
            var controller=actor.GetComponent<CharacterController>();
            Assert.That(controller.height,Is.EqualTo(1.34f).Within(.0001f));
            Assert.That(controller.radius,Is.EqualTo(.30f).Within(.0001f));
            var visual=actor.transform.Find("Visual");
            var model=visual.Find("Acting root/BrokenDoll");
            Assert.That(model,Is.Not.Null);
            Assert.That(actor.transform.Find("Attack origin"),Is.Not.Null);
            Assert.That(model.GetComponentsInChildren<Collider>(true),Is.Empty);
            var animation=visual.GetComponent<Animation>();
            Assert.That(animation,Is.Not.Null);
            foreach(string clip in new[]{"Idle","Chase","Reposition","Spawn","Telegraph","Attack","Recovery","Hurt","Death","Body accent"})
            {
                var state=animation[clip];
                Assert.That(state,Is.Not.Null,clip);
                foreach(var binding in AnimationUtility.GetCurveBindings(state.clip))
                    Assert.That(visual.Find(binding.path),Is.Not.Null,clip+" "+binding.path);
            }
            Assert.That(model.Find("Torso/Wind-up key"),Is.Not.Null);
        }

        [Test]
        public void NewArtUsesSmoothTexturedVolumeAndNoFlatWarningsOrGlow()
        {
            var actor=AssetDatabase.LoadAssetAtPath<GameObject>(Actor);
            var model=actor.transform.Find("Visual/Acting root/BrokenDoll");
            var renderers=model.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers.Length,Is.EqualTo(5));
            Bounds bounds=renderers[0].bounds;
            int vertices=0, tris=0;
            foreach(var r in renderers)
            {
                var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(AssetDatabase.GetAssetPath(mesh),Does.StartWith(AssetRoot));
                Assert.That(mesh.vertexCount,Is.GreaterThan(16));
                Assert.That(mesh.normals.Any(n=>n.sqrMagnitude<.8f),Is.False);
                vertices+=mesh.vertexCount;tris+=mesh.triangles.Length/3;
                bounds.Encapsulate(r.bounds);
                Assert.That(r.sharedMaterials.Length,Is.EqualTo(mesh.subMeshCount));
                foreach(var m in r.sharedMaterials)
                {
                    Assert.That(m.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));
                    Assert.That(m.IsKeywordEnabled("_EMISSION"),Is.False);
                    Assert.That(m.GetTexture("_BaseMap").width,Is.GreaterThanOrEqualTo(512));
                    Assert.That(m.GetTexture("_BumpMap").width,Is.GreaterThanOrEqualTo(512));
                    Assert.That(m.renderQueue,Is.LessThan(2500));
                }
            }
            Assert.That(vertices,Is.InRange(9000,23000));
            Assert.That(tris,Is.InRange(16500,32000));
            Assert.That(bounds.size.y,Is.InRange(1.1f,1.8f));
            Assert.That(bounds.size.x,Is.InRange(.65f,1.25f));
        }
    }
}
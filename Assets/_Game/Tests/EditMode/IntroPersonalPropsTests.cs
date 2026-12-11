using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class IntroPersonalPropsTests
    {
        [TestCase("Intro", "Spent matches by the birthday cake", "BirthdayMatchbox", "Birthday table")]
        [TestCase("Intro", "Hall - worn bakelite rocker", "HallBakeliteSwitch", "Apartment \u00B7 interior dressing")]
        [TestCase("Childhood", "Adam's handwritten mixtape", "AdamsMixtape", "Compact discs and notebook")]
        public void PropIsAnImportedMeshAtRealScaleWithoutPhysics(string level, string name, string model, string parent)
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/_Game/Scenes/{level}.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var prop = nodes.Single(t => t.name == name);
                Assert.That(prop.parent.name, Is.EqualTo(parent));
                Assert.That(prop.gameObject.activeInHierarchy, Is.True);
                Assert.That(prop.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(prop.GetComponentsInChildren<Light>(true), Is.Empty);
                var renderers = prop.GetComponentsInChildren<MeshRenderer>();
                Assert.That(renderers.Length, Is.GreaterThanOrEqualTo(6));
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    Assert.That(renderer.enabled, Is.True);
                    Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                    Assert.That(AssetDatabase.GetAssetPath(renderer.GetComponent<MeshFilter>().sharedMesh), Does.EndWith("/" + model + ".fbx"));
                    bounds.Encapsulate(renderer.bounds);
                }
                Assert.That(bounds.size.magnitude, Is.InRange(.085f, .19f));
                if (model == "HallBakeliteSwitch")
                    Assert.That(nodes.Single(t => t.name == "Hall \u00B7 old switch plate").GetComponent<Renderer>().enabled, Is.False);
                if (model == "AdamsMixtape")
                {
                    var notebook = prop.parent.Find("Marked notebook cover").GetComponent<Renderer>().bounds;
                    Assert.That(Mathf.Abs(bounds.min.y - notebook.max.y), Is.LessThan(.012f));
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}

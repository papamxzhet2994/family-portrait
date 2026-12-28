#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ServiceRoomLookTests
    {
        [UnityTest]
        public IEnumerator ServiceRoomUsesOneGradeAndReleasesGeneratedMesh()
        {
            yield return SceneManager.LoadSceneAsync("GameplayPrototype");
            yield return null;
            var rig = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Single(c => c && c.GetType().Name == "RoomLightRig");
            var volume = rig.GetComponents<Behaviour>().Single(c => c.GetType().Name == "Volume");
            Assert.That(volume.enabled, Is.False);
            var mesh = rig.transform.Find("Loose pages").GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.Positive);
            foreach (string name in new[] { "Window air", "Suspended dust" })
            {
                var layer = rig.transform.Find(name).GetComponent<MeshRenderer>();
                Assert.That(ShaderUtil.ShaderHasError(layer.sharedMaterial.shader), Is.False);
                var block = new MaterialPropertyBlock();
                layer.GetPropertyBlock(block);
                if (layer.enabled)
                    Assert.That(block.GetVector("_AirFlow").w, Is.EqualTo(1));
            }
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(!mesh, Is.True);
            var lamp = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/AfterDinner/AlbumLamp.mat");
            Assert.That(ShaderUtil.ShaderHasError(lamp.shader), Is.False);
            Assert.That(Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None)
                .Any(image => image.material && image.material.shader == lamp.shader), Is.True);
        }
    }
}
#endif

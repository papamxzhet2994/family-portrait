using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class IntroFilmSetTests
    {
        private const string Settings = "Assets/Settings/";
        private const string Game = "Assets/_Game/";

        [Test]
        public void FilmRendererDoesNotReplaceEitherGameplayRenderer()
        {
            foreach(var platform in new[]{"PC","Mobile"})
            {
                var pipeline=AssetDatabase.LoadMainAssetAtPath(Settings+platform+"_RPAsset.asset");
                var original=AssetDatabase.LoadMainAssetAtPath(Settings+platform+"_Renderer.asset");
                var film=AssetDatabase.LoadMainAssetAtPath(Settings+"Intro_Film_Renderer.asset");
                var data=new SerializedObject(pipeline);
                var renderers=data.FindProperty("m_RendererDataList");
                Assert.That(data.FindProperty("m_DefaultRendererIndex").intValue,Is.Zero);
                Assert.That(renderers.GetArrayElementAtIndex(0).objectReferenceValue,Is.EqualTo(original));
                Assert.That(renderers.GetArrayElementAtIndex(1).objectReferenceValue,Is.EqualTo(film));
            }
        }

        [Test]
        public void TheOpeningUsesItsOwnDetailedFurnitureAndTextures()
        {
            var scene=EditorSceneManager.OpenPreviewScene(Game+"Scenes/Intro.unity");
            try
            {
                var nodes=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var camera=nodes.Single(t=>t.name=="Opening camera");
                var additional=camera.GetComponent("UniversalAdditionalCameraData");
                Assert.That(new SerializedObject(additional).FindProperty("m_RendererIndex").intValue,Is.EqualTo(1));
                MeshFilter Part(string name)=>nodes.First(t=>t.name==name).GetComponent<MeshFilter>();
                Assert.That(Part("Solid walnut tabletop").sharedMesh.vertexCount,Is.GreaterThan(150));
                Assert.That(Part("Phosphor glass").sharedMesh.vertexCount,Is.GreaterThan(1000));
                Assert.That(Part("Amber fabric shade").sharedMesh.vertexCount,Is.GreaterThan(1800));
                Assert.That(Part("Creased birthday pennant").sharedMesh.vertexCount,Is.GreaterThan(200));
                Assert.That(nodes.Count(t=>t.name=="Creased birthday pennant"),Is.EqualTo(11));
                foreach(var name in new[]{"Solid walnut tabletop","Table cloth","Far wallpaper","Worn linoleum"})
                {
                    var renderer=Part(name).GetComponent<MeshRenderer>();
                    foreach(var property in new[]{"_BaseMap","_BumpMap"})
                    {
                        var tex=renderer.sharedMaterial.GetTexture(property);
                        Assert.That(AssetDatabase.GetAssetPath(tex),Does.Contain("/Film Detail/"),name+property);
                        var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
                        Assert.That(importer.mipmapEnabled,Is.True);
                        if(property=="_BumpMap") Assert.That(importer.textureType,Is.EqualTo(TextureImporterType.NormalMap));
                    }
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}

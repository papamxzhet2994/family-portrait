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
        public void BirthdayTableUsesNewSculptedModelsWithoutMovingAnimatedCandles()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Game+"Scenes/Intro.unity");
            try
            {
                var cake=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
                    .Single(t=>t.name=="Birthday cake and candles");
                var hero=cake.Find("Hand-decorated birthday cake");
                Assert.That(hero,Is.Not.Null);
                var model=hero.Find("Adam Birthday Cake - Blender");
                Assert.That(model,Is.Not.Null);
                var geometry=model.GetComponentsInChildren<MeshFilter>();
                Assert.That(geometry.Length,Is.EqualTo(6));
                Assert.That(hero.childCount,Is.EqualTo(1));
                var bounds=new Bounds();
                for(int i=0;i<geometry.Length;i++)
                {
                    var filter=geometry[i];
                    Assert.That(AssetDatabase.GetAssetPath(filter.sharedMesh),Does.EndWith("/BlenderBirthday/AdamBirthdayCake.fbx"));
                    Assert.That(filter.sharedMesh.vertexCount,Is.GreaterThan(500));
                    var renderer=filter.GetComponent<MeshRenderer>();
                    if(i==0) bounds=renderer.bounds; else bounds.Encapsulate(renderer.bounds);
                    foreach(var property in new[]{"_BaseMap","_BumpMap"})
                    {
                        var tex=renderer.sharedMaterial.GetTexture(property);
                        Assert.That(AssetDatabase.GetAssetPath(tex),Does.Contain("/BlenderBirthday/"),filter.name+property);
                        var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
                        Assert.That(importer.mipmapEnabled,Is.True);
                        if(property=="_BumpMap") Assert.That(importer.textureType,Is.EqualTo(TextureImporterType.NormalMap));
                    }
                }
                Assert.That(bounds.size.y/hero.lossyScale.y,Is.InRange(.17f,.27f));
                Assert.That(cake.Find("Layer cake").gameObject.activeSelf,Is.False);
                Assert.That(cake.Find("Icing top").gameObject.activeSelf,Is.False);
                Assert.That(Enumerable.Range(1,5).All(i=>cake.Find("Candle flame \u00B7 film "+i)!=null),Is.True);
                var plate=cake.Find("Cake stand").GetComponent<MeshFilter>().sharedMesh;
                Assert.That(plate.subMeshCount,Is.EqualTo(2));
                Assert.That(cake.parent.Find("Chipped plate").GetComponent<MeshFilter>().sharedMesh.name,
                    Is.EqualTo("Scalloped porcelain side plate"));
                Assert.That(cake.parent.Find("Folded paper napkin").GetComponent<MeshFilter>().sharedMesh.name,
                    Is.EqualTo("Folded napkin sheets and ridges"));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }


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
                var screen=Part("Phosphor glass");
                Assert.That(screen.sharedMesh.vertexCount,Is.GreaterThan(200));
                Assert.That(AssetDatabase.GetAssetPath(screen.sharedMesh),Does.EndWith("/VintageCRT/FamilyCRT.fbx"));
                var television=screen.transform.parent;
                var visual=television.Find("Family CRT - fitted cabinet");
                Assert.That(visual,Is.Not.Null);
                Assert.That(visual.gameObject.activeInHierarchy,Is.True);
                Assert.That(screen.gameObject.activeInHierarchy,Is.True);
                var legacy=nodes.Single(t=>t.name=="Sideboard \u00B7 original beveled CRT");
                Assert.That(legacy.gameObject.activeInHierarchy,Is.False);
                var visibleCrt=television.GetComponentsInChildren<MeshRenderer>()
                    .Where(renderer=>renderer.enabled).Select(renderer=>renderer.name);
                Assert.That(visibleCrt,Is.EquivalentTo(new[]{"Cabinet","Phosphor glass"}));
                Assert.That(AssetDatabase.GetAssetPath(visual.Find("Cabinet").GetComponent<MeshFilter>().sharedMesh),
                    Does.EndWith("/VintageCRT/FamilyCRT.fbx"));
                Assert.That(visual.Find("ScreenGlass").GetComponent<Renderer>().enabled,Is.False);
                Assert.That(visual.Find("Cabinet").GetComponent<Renderer>().enabled,Is.True);
                Assert.That(screen.GetComponent<Renderer>().enabled,Is.True);
                Assert.That(Vector3.Distance(visual.Find("ScreenGlass").position,screen.transform.position),Is.LessThan(.0001f));
                var glass=screen.GetComponent<Renderer>();
                Assert.That(glass.sharedMaterial.name,Is.EqualTo("FamilyCRT_ScreenGlass"));
                Assert.That(glass.reflectionProbeUsage,Is.EqualTo(UnityEngine.Rendering.ReflectionProbeUsage.Simple));
                var reflection=nodes.Single(t=>t.name=="Dining CRT - glass reflection").GetComponent<ReflectionProbe>();
                Assert.That(reflection.mode,Is.EqualTo(UnityEngine.Rendering.ReflectionProbeMode.Custom));
                Assert.That(reflection.customBakedTexture,Is.Not.Null);
                Assert.That(reflection.bounds.Contains(glass.bounds.center),Is.True);
                Assert.That(glass.sharedMaterial.HasProperty("_SignalStrength"),Is.False);
                Assert.That(nodes.Single(t=>t.name=="Television spill").GetComponent<Light>().enabled,Is.True);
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

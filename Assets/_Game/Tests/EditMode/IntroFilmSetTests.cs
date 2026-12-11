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
                var cake = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Single(t => t.name == "Birthday cake and candles");
                var hero = cake.Find("Hand-decorated birthday cake");
                Assert.That(hero.childCount, Is.EqualTo(1));
                var model = hero.Find("Home honey cake");
                Assert.That(model, Is.Not.Null);
                var geometry = model.GetComponent<MeshFilter>();
                Assert.That(AssetDatabase.GetAssetPath(geometry.sharedMesh), Does.EndWith("/DiningCloseup/DiningCloseup.fbx"));
                Assert.That(geometry.sharedMesh.bounds.size.y, Is.InRange(.17f, .27f));
                Assert.That(cake.Find("Layer cake").gameObject.activeSelf, Is.False);
                Assert.That(cake.Find("Icing top").gameObject.activeSelf, Is.False);

                var candles = cake.Cast<Transform>().Where(child => child.name == "Birthday candle")
                    .OrderBy(child => child.localPosition.x).ToArray();
                Assert.That(candles.Length, Is.EqualTo(5));
                for (int i = 0; i < candles.Length; i++)
                {
                    var wax = candles[i];
                    var flame = cake.Find("Candle flame \u00B7 film " + (i + 1));
                    Assert.That(flame, Is.Not.Null);
                    Assert.That(wax.GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("CandleWax"));
                    Assert.That(flame.GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("CandleFlame"));
                    Assert.That(flame.GetComponent<MeshRenderer>().sharedMaterial.shader.name,
                        Is.EqualTo("FamilyPortrait/Intro/Candle Flame"));
                    Assert.That(flame.localPosition.x, Is.EqualTo(wax.localPosition.x).Within(.0001f));
                    Assert.That(flame.localPosition.z, Is.EqualTo(wax.localPosition.z).Within(.0001f));
                    Assert.That(flame.localPosition.y - wax.localPosition.y - wax.localScale.y,
                        Is.EqualTo(.021f).Within(.0001f));
                }
                Assert.That(cake.Find("Candle light").GetComponent<Light>().enabled, Is.True);
                Assert.That(cake.Find("Cake stand").GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("CakeStand"));

                var table = cake.parent;
                var parts = table.Cast<Transform>().ToArray();
                Assert.That(table.Find("Printed table runner").GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("Runner"));
                Assert.That(parts.Count(part => part.name == "Chipped plate" &&
                    part.GetComponent<MeshFilter>().sharedMesh.name == "Plate"), Is.EqualTo(6));
                Assert.That(parts.Count(part => part.name == "Faceted glass" &&
                    part.GetComponent<MeshFilter>().sharedMesh.name == "Tumbler"), Is.EqualTo(6));
                Assert.That(parts.Count(part => part.name == "Cutlery handle" &&
                    part.GetComponent<MeshFilter>().sharedMesh.name == "Fork"), Is.EqualTo(6));
                Assert.That(parts.Count(part => part.name == "Place setting \u00B7 dinner knife" &&
                    part.GetComponent<MeshFilter>().sharedMesh.name == "Knife"), Is.EqualTo(6));
                Assert.That(table.Find("Folded paper napkin").GetComponent<MeshFilter>().sharedMesh.name,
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
                Assert.That(AssetDatabase.GetAssetPath(Part("Amber fabric shade").sharedMesh),
                    Does.EndWith("/DiningInterior/DiningInterior.fbx"));
                var shade = Part("Amber fabric shade").GetComponent<MeshRenderer>();
                Assert.That(shade.sharedMaterial.GetTexture("_EmissionMap"), Is.Not.Null);
                Assert.That(shade.transform.parent.Find("Lamp key").GetComponent<Light>().enabled, Is.True);
                Assert.That(shade.transform.parent.Find("Frosted bulb"), Is.Not.Null);

                foreach (var name in new[] { "Sideboard carcass", "Window trim", "Curtain rod",
                             "Gathered drape left", "Gathered drape right", "Radiator Mesh", "Door frame near jamb",
                             "Birthday pennant cord", "Outlet Mesh", "PlasterPeel Mesh" })
                {
                    Assert.That(AssetDatabase.GetAssetPath(Part(name).sharedMesh),
                        Does.EndWith("/DiningInterior/DiningInterior.fbx"), name);
                }

                var prints = nodes.Where(n => n.name == "Sepia print" && n.parent.name == "Family photograph").ToArray();
                Assert.That(prints.Length, Is.EqualTo(5));
                Assert.That(prints.All(n => n.GetComponent<MeshFilter>().sharedMesh.name == "PhotoPrint" &&
                    n.GetComponent<MeshRenderer>().sharedMaterial.name.StartsWith("Family Photograph")), Is.True);
                Assert.That(Part("Creased birthday pennant").sharedMesh.vertexCount,Is.GreaterThan(200));
                Assert.That(nodes.Count(t=>t.name=="Creased birthday pennant"),Is.EqualTo(11));
                foreach(var name in new[]{"Solid walnut tabletop","Table cloth","Far wallpaper","Worn linoleum"})
                {
                    var renderer=Part(name).GetComponent<MeshRenderer>();
                    foreach(var property in new[]{"_BaseMap","_BumpMap"})
                    {
                        var tex=renderer.sharedMaterial.GetTexture(property);
                        var textureFolder = name is "Solid walnut tabletop" or "Table cloth" ? "/DiningCloseup/" : "/Film Detail/";
                        Assert.That(AssetDatabase.GetAssetPath(tex),Does.Contain(textureFolder),name+property);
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

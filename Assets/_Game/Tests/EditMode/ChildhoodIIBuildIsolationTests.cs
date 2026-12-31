using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIBuildIsolationTests
    {
        private const string SecondFloor = "Assets/_Game/Floors/ChildhoodII/";

        [Test]
        public void DemoUsesOnlyFirstFloorScenesAndBuildLocalDefine()
        {
            var options = (BuildPlayerOptions)InvokeBuilder("CreatePlayerOptions", "demo.exe");
            Assert.That(options.scenes, Is.EqualTo(new[]
            {
                "Assets/_Game/Scenes/MainMenu.unity",
                "Assets/_Game/Scenes/Intro.unity",
                "Assets/_Game/Scenes/Childhood.unity"
            }));
            Assert.That(options.extraScriptingDefines, Is.EqualTo(new[] { "FAMILY_PORTRAIT_CHILDHOOD_DEMO" }));
            Assert.That(options.target, Is.EqualTo(BuildTarget.StandaloneWindows64));
            Assert.That(options.options.HasFlag(BuildOptions.Development), Is.False);
            Assert.That(options.options.HasFlag(BuildOptions.DetailedBuildReport), Is.True);
            Assert.That(PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Standalone),
                Does.Not.Contain("FAMILY_PORTRAIT_CHILDHOOD_DEMO"),
                "Normal builds must not inherit the demo define.");
        }

        [TestCase(SecondFloor)]
        [TestCase("Assets/_Game/Floors/SchoolI/")]
        public void LaterFloorResourcesAreOmittedAndRestoredWithTheirOriginalGuids(string floorFolder)
        {
            var roots = AssetDatabase.GetAllAssetPaths().Where(path => path.StartsWith(floorFolder, StringComparison.Ordinal) &&
                path.EndsWith("/Resources", StringComparison.Ordinal) && AssetDatabase.IsValidFolder(path))
                .ToDictionary(path => path, AssetDatabase.AssetPathToGUID);
            Assert.That(roots, Is.Not.Empty, "Each later floor should have its own Resources roots.");
            Assert.That(roots.Values.All(guid => !string.IsNullOrEmpty(guid)), Is.True);
            string[] resourceFiles = AssetDatabase.GetAllAssetPaths().Where(path =>
                roots.Keys.Any(root => path.StartsWith(root + "/", StringComparison.Ordinal)) &&
                !AssetDatabase.IsValidFolder(path)).ToArray();
            Assert.That(resourceFiles, Is.Not.Empty);
            var assets = resourceFiles.ToDictionary(path => path, AssetDatabase.AssetPathToGUID);
            using ((IDisposable)InvokeBuilder("ExcludeLaterFloorResources"))
            {
                Assert.That(roots.Keys.All(path => !AssetDatabase.IsValidFolder(path)), Is.True);
                foreach (string guid in assets.Values)
                    Assert.That(AssetDatabase.GUIDToAssetPath(guid), Does.Not.Contain("/Resources/"), guid);
                InvokeBuilder("VerifyDemoDependencies");
            }
            foreach (var pair in roots.Concat(assets))
                Assert.That(AssetDatabase.GUIDToAssetPath(pair.Value), Is.EqualTo(pair.Key));
        }

        // Preserve the actual import GUID and Resources.Load key (not merely the asset name).
        [TestCase("ChildhoodIISpecialArt/LostRegister/Model", "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt/LostRegister/Model.prefab", "cfa79dd480eaa3ac7d037016f7ce9f0c")]
        [TestCase("ChildhoodIISpecialArt/CollectorShelf/Model", "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt/CollectorShelf/Model.prefab", "d5b75ea05e0ac8ae80befba2a6f7412a")]
        [TestCase("ChildhoodIISpecialArt/ReversedDoor/Model", "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt/ReversedDoor/Model.prefab", "05687fb7f7928f9ade2a7a7f9d32278a")]
        [TestCase("ChildhoodIISpecialArt/BargainDeskPaymentTray/BargainDeskNative", "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt/BargainDeskPaymentTray/BargainDeskNative.asset", "17735efeec26a0b4fab5f2a2d16a13fe")]
        [TestCase("ChildhoodIIMinors/Actors/JackSpring", "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Actors/JackSpring.prefab", "d70091505a1c506e833f2b95d2378dbe")]
        [TestCase("ChildhoodIIBossFoley/OtherMe-Breakup", "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIBossFoley/OtherMe-Breakup.wav", "3b49962f75085305b5f2dc0d1eac0f69")]
        [TestCase("PuppetFoley/Blades", "Assets/_Game/Floors/ChildhoodII/Resources/PuppetFoley/Blades.wav", "03e71b4ab68c4179b661e1935d8ee781")]
        [TestCase("Clockmaker/Clockmaker", "Assets/_Game/Floors/ChildhoodII/Resources/Clockmaker/Clockmaker.fbx", "132dc5442ca84c8fae84d2bc89391d9a")]
        [TestCase("SchoolI/LightCookies/Lab shutters", "Assets/_Game/Floors/SchoolI/Resources/SchoolI/LightCookies/Lab shutters.png", "45db91dabecc84843884bc9fee25f50a")]
        [TestCase("SchoolI/LightCookies/Gym panes", "Assets/_Game/Floors/SchoolI/Resources/SchoolI/LightCookies/Gym panes.png", "428b69779747dc64992174e721070b1e")]
        public void LaterFloorArtRetainsCanonicalFullGameResource(string key, string path, string guid)
        {
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(path));
            var asset = UnityEngine.Resources.Load(key);
            Assert.That(asset, Is.Not.Null, key);
            Assert.That(AssetDatabase.GetAssetPath(asset), Is.EqualTo(path));
        }

        [Test]
        public void FloorOnlyResourceBanksNeverReappearUnderGlobalRoots()
        {
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Resources/ChildhoodIISpecialArt"), Is.False);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Resources/ChildhoodIIBossArt"), Is.False);
            Assert.That(AssetDatabase.IsValidFolder(SecondFloor + "Resources/ChildhoodIIBossArt"), Is.True);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Resources/ChildhoodIIMinors"), Is.False);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Audio/Boss/Resources/ChildhoodIIBossFoley"), Is.False);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Audio/Boss/Resources/PuppetFoley"), Is.False);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Art/Bosses/PuppetMaster/Resources/Clockmaker"), Is.False);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt"), Is.True);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors"), Is.True);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIBossFoley"), Is.True);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Floors/ChildhoodII/Resources/PuppetFoley"), Is.True);
            Assert.That(AssetDatabase.IsValidFolder("Assets/_Game/Floors/ChildhoodII/Resources/Clockmaker"), Is.True);
            var commonLook = AssetDatabase.GetDependencies("Assets/_Game/Art/Environment/Apartment/Evening.asset", true);
            Assert.That(commonLook.Any(p => p.StartsWith(SecondFloor, StringComparison.Ordinal) ||
                p.StartsWith("Assets/_Game/Floors/SchoolI/", StringComparison.Ordinal)), Is.False);
        }

        [Test]
        public void SharedTimberUsesTheSameTextureOnBothFloors()
        {
            const string assetPath = "Assets/_Game/Art/Environment/Apartment/Washed ash veneer.png";
            const string guid = "427675947a4b56c992518f51b2256ba9";
            Assert.That(AssetDatabase.AssetPathToGUID(assetPath), Is.EqualTo(guid));
            var expected = AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(assetPath);
            Assert.That(expected, Is.Not.Null);
            foreach (string materialPath in new[]
            {
                "Assets/_Game/Art/Environment/Apartment/Flaking veneer.mat",
                "Assets/_Game/Floors/ChildhoodII/RoomSurfaces/Washed ash veneer.mat"
            })
            {
                var material = AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(materialPath);
                Assert.That(material, Is.Not.Null, materialPath);
                Assert.That(material.GetTexture("_BaseMap"), Is.SameAs(expected));
            }
        }

        private static object InvokeBuilder(string methodName, params object[] arguments) =>
            Type.GetType("FamilyPortrait.Editor.WindowsDemoBuild, Assembly-CSharp-Editor", throwOnError: true)
                .GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, arguments);
    }
}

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

        private static object InvokeBuilder(string methodName, params object[] arguments) =>
            Type.GetType("FamilyPortrait.Editor.WindowsDemoBuild, Assembly-CSharp-Editor", throwOnError: true)
                .GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, arguments);
    }
}

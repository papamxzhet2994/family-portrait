using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class WindowsDemoBuild
    {
        private const string Product = "FAMILY PORTRAIT — CHILDHOOD Demo";
        private const string FileName = "FAMILY PORTRAIT - CHILDHOOD Demo.exe";
        private const string IconPath = "Assets/_Game/Art/Brand/ChildhoodDemoIcon.png";
        private const string PersonalScore = "Assets/_Game/LocalScore";
        private const string SecondFloor = "Assets/_Game/Floors/ChildhoodII";
        private const string SchoolFloor = "Assets/_Game/Floors/SchoolI";
        private const string HeldResourcesName = "__ChildhoodDemoHeldResources";
        private const string RestoreMenu = "Family Portrait/CHILDHOOD I/Восстановить ресурсы следующих этажей после сборки";
        private static readonly string[] Scenes =
        {
            "Assets/_Game/Scenes/MainMenu.unity",
            "Assets/_Game/Scenes/Intro.unity",
            "Assets/_Game/Scenes/Childhood.unity"
        };

        private static readonly (string path, string name)[] Notices =
        {
            ("SourceAssets/Licenses/DemoThirdPartyNotices.txt", "THIRD-PARTY-NOTICES.txt"),
            ("SourceAssets/UI/FamilyAlbum/Caveat-OFL.txt", "Caveat-OFL.txt"),
            ("Assets/_Game/Scripts/Combat/ThirdPartyLightning/LICENSE.txt", "Lightning-MIT.txt"),
            ("SourceAssets/Environment/ClutterPass/EverydayClutter-LICENSE.txt", "EverydayClutter-LICENSE.txt")
        };

        [MenuItem("Family Portrait/CHILDHOOD I/Собрать демо для проверки автора (Windows x64)")]
        private static void AuthorBuild()
        {
            string folder = EditorUtility.SaveFolderPanel("Новая пустая папка для Windows-сборки", "", "");
            if (!string.IsNullOrEmpty(folder))
                BuildAt(folder, false);
        }

        // -executeMethod FamilyPortrait.Editor.WindowsDemoBuild.Build -fp-demo-output <empty directory>
        public static void Build()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int output = Array.IndexOf(args, "-fp-demo-output");
            if (output < 0 || output == args.Length - 1 || args[output + 1].StartsWith("-", StringComparison.Ordinal))
                throw new BuildFailedException("Expected -fp-demo-output followed by an empty output directory.");
            BuildAt(args[output + 1], Array.IndexOf(args, "-fp-demo-distribution-approved") >= 0);
        }

        private static void BuildAt(string folder, bool distributionApproved)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                throw new BuildFailedException("Stop Play Mode or the active build before building the demo.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Unity Windows x64 Build Support for the selected scripting backend is required.");
            string version = PlayerSettings.bundleVersion;
            if (string.IsNullOrWhiteSpace(version))
                throw new BuildFailedException("Set an explicit version in Player Settings before building the demo.");

            string project = Directory.GetParent(Application.dataPath).FullName;
            string directory = Path.GetFullPath(folder);
            foreach (string protectedFolder in new[] { "Assets", "Packages", "ProjectSettings", "Library" })
                if (Within(directory, Path.Combine(project, protectedFolder)))
                    throw new BuildFailedException("The demo output cannot be written into " + protectedFolder + ".");
            if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any())
                throw new BuildFailedException("Choose a new, empty output folder so old binaries cannot be shipped.");

            foreach (string scene in Scenes)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                    throw new BuildFailedException("The demo scene is missing: " + scene);
            string localScoreDirectory = Path.Combine(project, PersonalScore);
            if ((Directory.Exists(localScoreDirectory) &&
                    Directory.EnumerateFiles(localScoreDirectory, "*", SearchOption.AllDirectories)
                        .Any(path => !string.Equals(Path.GetExtension(path), ".meta", StringComparison.OrdinalIgnoreCase))) ||
                AssetDatabase.GetDependencies(Scenes, true).Any(path =>
                    path.StartsWith(PersonalScore + "/", StringComparison.OrdinalIgnoreCase)))
                throw new BuildFailedException("Use a clean checkout without the personal-use LocalScore assets.");
            foreach (var notice in Notices)
                if (!File.Exists(Path.Combine(project, notice.path)))
                    throw new BuildFailedException("A third-party notice is missing: " + notice.path);

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            var iconImporter = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (icon == null || iconImporter == null)
                throw new BuildFailedException("The demo icon did not import as a texture.");
            iconImporter.GetSourceTextureWidthAndHeight(out int iconWidth, out int iconHeight);
            if (iconWidth != iconHeight || iconWidth < 256)
                throw new BuildFailedException("The demo icon must be a square texture of at least 256 pixels.");

            var target = NamedBuildTarget.Standalone;
            var oldIcons = PlayerSettings.GetIcons(target, IconKind.Application);
            int iconCount = PlayerSettings.GetIconSizes(target, IconKind.Application).Length;
            if (iconCount == 0)
                throw new BuildFailedException("Windows icon slots are unavailable in the selected Unity editor.");
            var icons = Enumerable.Repeat(icon, iconCount).ToArray();
            string originalName = PlayerSettings.productName;
            bool originalFrameStats = PlayerSettings.enableFrameTimingStats;
            string executable = Path.Combine(directory, FileName);
            string staging = Path.Combine(Path.GetDirectoryName(directory.TrimEnd(Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar)), ".fp-demo-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (ExcludeLaterFloorResources())
                {
                    VerifyDemoDependencies();
                    Directory.CreateDirectory(staging);
                    PlayerSettings.productName = Product;
                    PlayerSettings.enableFrameTimingStats = false;
                    PlayerSettings.SetIcons(target, icons, IconKind.Application);
                    string stagedExecutable = Path.Combine(staging, FileName);
                    BuildReport report = BuildPipeline.BuildPlayer(CreatePlayerOptions(stagedExecutable));
                    if (report.summary.result != BuildResult.Succeeded)
                        throw new BuildFailedException("Windows demo build: " + report.summary.result);
                    VerifyPackedAssets(report);
                    if (!File.Exists(stagedExecutable) || !File.Exists(Path.Combine(staging, "UnityPlayer.dll")) ||
                        !Directory.Exists(Path.Combine(staging, Path.GetFileNameWithoutExtension(stagedExecutable) + "_Data")))
                        throw new BuildFailedException("Expected .exe, UnityPlayer.dll and matching _Data folder.");
                    foreach (var notice in Notices)
                        File.Copy(Path.Combine(project, notice.path), Path.Combine(staging, notice.name), overwrite: false);
                    File.WriteAllText(Path.Combine(staging, "DEMO-README.txt"),
                        Product + " · " + version + "\n" +
                        (distributionApproved ? "Закрытая демонстрация. Не выкладывать публично.\n" :
                            "Сборка для проверки автором. Не передавать третьим лицам до подтверждения прав.\n") +
                        "Распакуйте все файлы в одну папку и запустите " + FileName + ".\n" +
                        "Не переносите .exe отдельно от UnityPlayer.dll и папки _Data.\n" +
                        "Сохранения демоверсии хранятся отдельно от редакторского прототипа.\n" +
                        "Лицензии сторонних ассетов находятся в THIRD-PARTY-NOTICES.txt и соседних файлах.\n");
                }
                PublishVerifiedPackage(staging, directory);
                Debug.Log($"Windows x64, Release, {Product} {version}: {executable}");
            }
            finally
            {
                PlayerSettings.productName = originalName;
                PlayerSettings.enableFrameTimingStats = originalFrameStats;
                PlayerSettings.SetIcons(target, oldIcons != null && oldIcons.Length == iconCount
                    ? oldIcons : new Texture2D[iconCount], IconKind.Application);
                if (Directory.Exists(staging))
                    Debug.LogWarning("The temporary demo output was not published. Inspect or remove: " + staging);
            }
        }

        private static void PublishVerifiedPackage(string staging, string directory)
        {
            if (!Directory.Exists(directory))
            {
                Directory.Move(staging, directory);
                return;
            }
            if (Directory.EnumerateFileSystemEntries(directory).Any())
                throw new BuildFailedException("The selected output directory is no longer empty.");
            foreach (string entry in Directory.GetFileSystemEntries(staging))
            {
                string destination = Path.Combine(directory, Path.GetFileName(entry));
                if (Directory.Exists(entry))
                    Directory.Move(entry, destination);
                else
                    File.Move(entry, destination);
            }
            Directory.Delete(staging, recursive: false);
        }

        private static BuildPlayerOptions CreatePlayerOptions(string executable) => new()
        {
            scenes = Scenes,
            locationPathName = executable,
            target = BuildTarget.StandaloneWindows64,
            extraScriptingDefines = new[] { "FAMILY_PORTRAIT_CHILDHOOD_DEMO" },
            options = BuildOptions.StrictMode | BuildOptions.DetailedBuildReport
        };

        private static bool InAssetFolder(string path, string folder) =>
            !string.IsNullOrEmpty(path) && path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);

        private static bool ExcludedAsset(string path) =>
            LaterFloorAsset(path) || InAssetFolder(path, PersonalScore);

        private static bool LaterFloorAsset(string path) =>
            InAssetFolder(path, SecondFloor) || InAssetFolder(path, SchoolFloor);

        private static void VerifyDemoDependencies()
        {
            // Everything below a Resources directory is a build-entry asset, even if a scene does not reference it.
            string[] resourceRoots = AssetDatabase.GetAllAssetPaths().Where(path =>
                path.StartsWith("Assets/", StringComparison.Ordinal) &&
                path.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) >= 0 &&
                !AssetDatabase.IsValidFolder(path)).ToArray();
            string[] preloaded = PlayerSettings.GetPreloadedAssets().Where(asset => asset != null)
                .Select(AssetDatabase.GetAssetPath).Where(path => !string.IsNullOrEmpty(path)).ToArray();
            string leak = AssetDatabase.GetDependencies(Scenes.Concat(resourceRoots).Concat(preloaded).Distinct().ToArray(), true)
                .FirstOrDefault(ExcludedAsset);
            if (leak != null)
                throw new BuildFailedException("First-floor content references a demo-excluded asset: " + leak);
        }

        private static void VerifyPackedAssets(BuildReport report)
        {
            var packed = report.packedAssets;
            if (packed == null || packed.Length == 0)
                throw new BuildFailedException("The detailed build report did not list packed assets.");
            string leak = packed.SelectMany(file => file.contents)
                .Select(asset => asset.sourceAssetPath).FirstOrDefault(ExcludedAsset);
            if (leak != null)
                throw new BuildFailedException("A demo-excluded asset was packed. Do not distribute this build: " + leak);
        }

        private static IEnumerable<string> LaterFloorFolders(string name) =>
            AssetDatabase.GetAllAssetPaths().Where(path => LaterFloorAsset(path) &&
                string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase) &&
                AssetDatabase.IsValidFolder(path))
                .OrderByDescending(path => path.Count(c => c == '/'));

        private static string Sibling(string path, string newName) =>
            path.Substring(0, path.LastIndexOf('/') + 1) + newName;

        private static void MoveAsset(string source, string destination)
        {
            // MoveAsset keeps the folder's .meta and the GUIDs of its descendants intact.
            string error = AssetDatabase.MoveAsset(source, destination);
            if (!string.IsNullOrEmpty(error))
                throw new BuildFailedException($"Could not move {source} to {destination}: {error}");
        }

        private static IDisposable ExcludeLaterFloorResources()
        {
            if (LaterFloorFolders(HeldResourcesName).Any())
                throw new BuildFailedException("A previous demo build was interrupted. Restore the later-floor resources via " + RestoreMenu + ".");

            var scope = new DemoResourcesScope();
            try
            {
                foreach (string source in LaterFloorFolders("Resources").ToArray())
                {
                    string destination = Sibling(source, HeldResourcesName);
                    MoveAsset(source, destination);
                    scope.Record(source, destination);
                }
                return scope;
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }

        [MenuItem(RestoreMenu)]
        private static void RestoreLaterFloorResources()
        {
            if (BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BuildFailedException("Stop the build or Play Mode before restoring demo resources.");
            foreach (string held in LaterFloorFolders(HeldResourcesName).ToArray())
                MoveAsset(held, Sibling(held, "Resources"));
        }

        private sealed class DemoResourcesScope : IDisposable
        {
            private readonly List<(string Source, string Held)> moves = new();

            public void Record(string source, string held) => moves.Add((source, held));

            public void Dispose()
            {
                // In the event of nested Resources roots, undo the parent move before its child.
                for (int i = moves.Count - 1; i >= 0; i--)
                {
                    var (source, held) = moves[i];
                    MoveAsset(held, source);
                    moves.RemoveAt(i);
                }
            }
        }

        private static bool Within(string path, string parent)
        {
            path = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(path, parent, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}

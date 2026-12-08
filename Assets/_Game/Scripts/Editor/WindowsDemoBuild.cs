using System;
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
            if (Directory.Exists(Path.Combine(project, PersonalScore)) ||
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
            try
            {
                Directory.CreateDirectory(directory);
                PlayerSettings.productName = Product;
                PlayerSettings.enableFrameTimingStats = false;
                PlayerSettings.SetIcons(target, icons, IconKind.Application);
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Scenes,
                    locationPathName = executable,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Windows demo build: " + report.summary.result);
                if (!File.Exists(executable) || !File.Exists(Path.Combine(directory, "UnityPlayer.dll")) ||
                    !Directory.Exists(Path.Combine(directory, Path.GetFileNameWithoutExtension(executable) + "_Data")))
                    throw new BuildFailedException("Expected .exe, UnityPlayer.dll and matching _Data folder.");
                foreach (var notice in Notices)
                    File.Copy(Path.Combine(project, notice.path), Path.Combine(directory, notice.name), overwrite: false);
                File.WriteAllText(Path.Combine(directory, "DEMO-README.txt"),
                    Product + " · " + version + "\n" +
                    (distributionApproved ? "Закрытая демонстрация. Не выкладывать публично.\n" :
                        "Сборка для проверки автором. Не передавать третьим лицам до подтверждения прав.\n") +
                    "Распакуйте все файлы в одну папку и запустите " + FileName + ".\n" +
                    "Не переносите .exe отдельно от UnityPlayer.dll и папки _Data.\n" +
                    "Сохранения демоверсии хранятся отдельно от редакторского прототипа.\n" +
                    "Лицензии сторонних ассетов находятся в THIRD-PARTY-NOTICES.txt и соседних файлах.\n");
                Debug.Log($"Windows x64, Release, {Product} {version}: {executable}");
            }
            finally
            {
                PlayerSettings.productName = originalName;
                PlayerSettings.enableFrameTimingStats = originalFrameStats;
                PlayerSettings.SetIcons(target, oldIcons != null && oldIcons.Length == iconCount
                    ? oldIcons : new Texture2D[iconCount], IconKind.Application);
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

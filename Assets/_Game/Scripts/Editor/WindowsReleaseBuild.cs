using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class WindowsReleaseBuild
    {
        private const string DemoDefine = "FAMILY_PORTRAIT_CHILDHOOD_DEMO";
        private const string SecondFloor = "Assets/_Game/Floors/ChildhoodII/Resources/";
        private const string VideoRoot = SecondFloor + "FloorTransitions/";
        private const string ChildhoodIIScoreRoot = "Assets/_Game/Floors/ChildhoodII/Score/Resources/ChildhoodIIScore/";
        private const string SchoolScoreRoot = "Assets/_Game/Floors/SchoolI/Score/Resources/SchoolIScore/";
        private const string FileName = "FamilyPortrait.exe";
        private static readonly string[] Scenes =
        {
            "Assets/_Game/Scenes/MainMenu.unity",
            "Assets/_Game/Scenes/Intro.unity",
            "Assets/_Game/Scenes/Childhood.unity"
        };

        private static readonly (string path, string name)[] Notices =
        {
            ("SourceAssets/Licenses/DemoThirdPartyNotices.txt", "THIRD-PARTY-NOTICES.txt"),
            ("SourceAssets/Licenses/SchoolMusicNotices.txt", "SCHOOL-MUSIC-NOTICES.txt"),
            ("SourceAssets/Licenses/ChildhoodIIMusicNotices.txt", "CHILDHOOD-II-MUSIC-NOTICES.txt"),
            ("SourceAssets/UI/FamilyAlbum/Caveat-OFL.txt", "Caveat-OFL.txt"),
            ("Assets/_Game/Scripts/Combat/ThirdPartyLightning/LICENSE.txt", "Lightning-MIT.txt"),
            ("SourceAssets/Environment/ClutterPass/EverydayClutter-LICENSE.txt", "EverydayClutter-LICENSE.txt")
        };

        [MenuItem("Family Portrait/Собрать кампанию (Windows x64 Release)")]
        private static void FromMenu()
        {
            string path = EditorUtility.SaveFolderPanel("Новая пустая папка для Windows x64", "", "");
            if (!string.IsNullOrEmpty(path))
                BuildAt(path);
        }

        public static void Build()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int output = Array.IndexOf(args, "-fp-release-output");
            if (output < 0 || output + 1 >= args.Length || args[output + 1].StartsWith("-", StringComparison.Ordinal))
                throw new BuildFailedException("Expected -fp-release-output followed by an empty output directory.");
            BuildAt(args[output + 1]);
        }

        private static void BuildAt(string path)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                throw new BuildFailedException("Stop Play Mode or the active build.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Windows x64 Build Support for the selected scripting backend is required.");
            if (PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone).Split(';')
                .Any(symbol => symbol.Trim() == DemoDefine))
                throw new BuildFailedException("Disable the demo define for the campaign Release.");
            if (string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion))
                throw new BuildFailedException("Set an explicit version in Unity Player Settings.");

            string project = Normalize(Directory.GetParent(Application.dataPath).FullName);
            string directory = Normalize(Path.GetFullPath(path));
            if (project.StartsWith(directory, StringComparison.OrdinalIgnoreCase) ||
                new[] { "Assets", "Packages", "ProjectSettings", "Library" }
                    .Any(folder => directory.StartsWith(Normalize(Path.Combine(project, folder)), StringComparison.OrdinalIgnoreCase)))
                throw new BuildFailedException("Choose a separate output directory, not the project or a protected project folder.");
            if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any())
                throw new BuildFailedException("Choose an empty directory; never reuse an old release package.");

            // This QA package is for the tracked soundtrack. Personal tracks remain untouched locally.
            if (Directory.Exists(Path.Combine(project, "Assets/_Game/LocalScore")))
                throw new BuildFailedException("Use a clean checkout without the optional LocalScore folder.");
            if (Scenes.Any(scene => AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null))
                throw new BuildFailedException("A scene on the campaign route is missing.");

            foreach (var notice in Notices)
                if (!File.Exists(Path.Combine(project, notice.path)))
                    throw new BuildFailedException("Missing third-party notice: " + notice.path);

            Directory.CreateDirectory(directory);
            string executable = Path.Combine(directory, FileName);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes, target = BuildTarget.StandaloneWindows64,
                locationPathName = executable, options = BuildOptions.StrictMode | BuildOptions.DetailedBuildReport
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows x64 Release build: " + report.summary.result);

            string data = Path.Combine(directory, Path.GetFileNameWithoutExtension(FileName) + "_Data");
            if (!IsWindowsX64(executable) || !IsWindowsX64(Path.Combine(directory, "UnityPlayer.dll")) ||
                !File.Exists(Path.Combine(data, "globalgamemanagers")))
                throw new BuildFailedException("The Release output is not a complete Windows x64 player.");
            var packed = report.packedAssets.SelectMany(file => file.contents)
                .Select(asset => asset.sourceAssetPath).ToHashSet(StringComparer.Ordinal);
            var expected = new[]
            {
                SecondFloor + "ChildhoodII/ChildhoodIIFloor.asset",
                "Assets/_Game/Floors/SchoolI/Resources/SchoolI/SchoolIFloor.asset",
                ChildhoodIIScoreRoot + "Vengeance.ogg",
                SchoolScoreRoot + "EmptyClassroom.ogg", SchoolScoreRoot + "BetweenDesks.ogg",
                SchoolScoreRoot + "LastBell.ogg",
                VideoRoot + "Catalog.json", VideoRoot + "TheSpaceBetween.wav",
                VideoRoot + "dont-leave.mp4", VideoRoot + "happy-birthday.mp4", VideoRoot + "grow-up.mp4",
                VideoRoot + "the-promise.mp4", VideoRoot + "family-portrait.mp4", VideoRoot + "first-day.mp4",
                VideoRoot + "dog.mp4", VideoRoot + "the-joke.mp4"
            };
            var missing = expected.Where(asset => !packed.Contains(asset)).ToArray();
            if (missing.Length != 0)
                throw new BuildFailedException("Missing from the detailed build report: " + string.Join(", ", missing));
            foreach (var notice in Notices)
                File.Copy(Path.Combine(project, notice.path), Path.Combine(directory, notice.name), overwrite: false);
            File.WriteAllText(Path.Combine(directory, "BUILD-VERIFIED.txt"),
                $"FAMILY PORTRAIT {PlayerSettings.bundleVersion}\nUnity {Application.unityVersion}\nWindows x64 Release\n" +
                "Состав пакета проверен. Игровое тестирование в Windows выполняется отдельно.\n");
            Debug.Log("Windows x64 Release package: " + executable);
        }

        private static string Normalize(string path) =>
            path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        private static bool IsWindowsX64(string path)
        {
            if (!File.Exists(path))
                return false;
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);
            if (stream.Length < 64 || reader.ReadUInt16() != 0x5A4D)
                return false;
            stream.Position = 0x3c;
            int pe = reader.ReadInt32();
            if (pe < 64 || pe > stream.Length - 6)
                return false;
            stream.Position = pe;
            return reader.ReadUInt32() == 0x4550 && reader.ReadUInt16() == 0x8664;
        }
    }
}

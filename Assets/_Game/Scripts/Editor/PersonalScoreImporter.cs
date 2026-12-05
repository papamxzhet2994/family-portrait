using System;
using System.IO;
using FamilyPortrait.Audio;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class PersonalScoreImporter
    {
        private const string Target = "Assets/_Game/LocalScore/Resources/" + PersonalScore.ResourceFolder;

        [MenuItem("Family Portrait/Audio/Import Personal Score")]
        private static void Import()
        {
            string folder = EditorUtility.OpenFolderPanel("Папка с петлями OGG", "", "");
            if (string.IsNullOrEmpty(folder))
                return;

            string[] names = { PersonalScore.Menu, PersonalScore.Calm, PersonalScore.Combat };
            foreach (string name in names)
            {
                if (File.Exists(Path.Combine(folder, name + ".ogg")))
                    continue;
                EditorUtility.DisplayDialog("Музыка не импортирована", "В папке нет " + name + ".ogg", "OK");
                return;
            }

            var importNames = new System.Collections.Generic.List<string>(names);
            if (File.Exists(Path.Combine(folder, PersonalScore.Boss + ".ogg")))
                importNames.Add(PersonalScore.Boss);
            ImportFiles(folder, importNames);
        }

        [MenuItem("Family Portrait/Audio/Import Boss Theme")]
        private static void ImportBossTheme()
        {
            string file = EditorUtility.OpenFilePanel("Выбрать ChildhoodBoss.ogg", "", "ogg");
            if (string.IsNullOrEmpty(file))
                return;
            if (!string.Equals(Path.GetFileName(file), PersonalScore.Boss + ".ogg", StringComparison.Ordinal))
            {
                EditorUtility.DisplayDialog("Музыка не импортирована", "Выбери файл ChildhoodBoss.ogg с исходным именем.", "OK");
                return;
            }

            ImportFiles(Path.GetDirectoryName(file), new[] { PersonalScore.Boss });
        }

        private static void ImportFiles(string folder, System.Collections.Generic.IEnumerable<string> importNames)
        {
            try
            {
                Directory.CreateDirectory(Target);
                foreach (string name in importNames)
                {
                    string path = Target + "/" + name + ".ogg";
                    string source = Path.Combine(folder, name + ".ogg");
                    if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                        File.Copy(source, path, overwrite: true);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    if (AssetImporter.GetAtPath(path) is AudioImporter importer)
                    {
                        var settings = importer.defaultSampleSettings;
                        settings.loadType = AudioClipLoadType.CompressedInMemory;
                        settings.compressionFormat = AudioCompressionFormat.Vorbis;
                        settings.quality = .90f;
                        importer.defaultSampleSettings = settings;
                        importer.SaveAndReimport();
                    }
                    if (AssetDatabase.LoadAssetAtPath<AudioClip>(path) == null)
                        throw new IOException("Unity не удалось импортировать " + name + ".ogg");
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                EditorUtility.DisplayDialog("Ошибка импорта музыки", e.Message, "OK");
                return;
            }

            EditorUtility.DisplayDialog("Музыка подключена", "Треки добавлены только в эту копию проекта. Запусти игру с MainMenu.", "OK");
        }
    }
}

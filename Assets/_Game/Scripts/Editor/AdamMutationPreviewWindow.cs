using System;
using System.Collections.Generic;
using FamilyPortrait.Characters;
using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal sealed class AdamMutationPreviewWindow : EditorWindow
    {
        private readonly HashSet<string> chosen = new(StringComparer.Ordinal);
        private bool baseLook, showMouth = true, previewEnabled = true;
        private PlayerCombat currentPlayer;
        private AdamMutationCatalog catalog;
        private Vector2 scroll;

        [MenuItem("Family Portrait/CHILDHOOD I/Галерея мутаций Адама")]
        private static void Open() => GetWindow<AdamMutationPreviewWindow>("Мутации Адама");

        private void OnEnable()
        {
            catalog = Resources.Load<AdamMutationCatalog>(AdamMutationCatalog.ResourcePath);
            SceneView.duringSceneGui += DrawMouthMarker;
            EditorApplication.playModeStateChanged += OnPlayState;
        }

        private void OnDisable()
        {
            RestorePlayer();
            SceneView.duringSceneGui -= DrawMouthMarker;
            EditorApplication.playModeStateChanged -= OnPlayState;
        }

        private void OnPlayState(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
                RestorePlayer();
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Предпросмотр внешности", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Меняется только внешний вид. Предметы, характеристики и сохранение не затрагиваются.",
                MessageType.Info);
            if (!EditorApplication.isPlaying)
            {
                if (GUILayout.Button("Открыть и запустить витрину CHILDHOOD I"))
                    LaunchPreview();
                return;
            }

            var run = FindFirstObjectByType<Stage02Run>();
            var player = run != null && run.gameObject.scene.path == ChildhoodFloorPreview.ScenePath ? run.Player : null;
            if (currentPlayer != player)
            {
                RestorePlayer();
                currentPlayer = player;
                Apply();
            }
            if (currentPlayer == null)
            {
                EditorGUILayout.HelpBox("Запусти именно витрину CHILDHOOD I. Инструмент не изменяет текущую обычную игру.",
                    MessageType.Warning);
                return;
            }
            if (catalog == null)
                catalog = Resources.Load<AdamMutationCatalog>(AdamMutationCatalog.ResourcePath);
            if (catalog == null)
            {
                EditorGUILayout.HelpBox("Не найден RunMutationCatalog.", MessageType.Error);
                return;
            }

            EditorGUI.BeginChangeCheck();
            previewEnabled = EditorGUILayout.ToggleLeft("Подменять внешность для предпросмотра", previewEnabled);
            using (new EditorGUI.DisabledScope(!previewEnabled))
                baseLook = EditorGUILayout.ToggleLeft("Сравнить с базовым Адамом", baseLook);
            showMouth = EditorGUILayout.ToggleLeft("Показать точку выхода крика в Scene", showMouth);
            if (EditorGUI.EndChangeCheck())
                Apply();

            EditorGUILayout.Space();
            var data = new SerializedObject(catalog);
            var entries = data.FindProperty("entries");
            using (new EditorGUI.DisabledScope(!previewEnabled))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Все сразу"))
                    {
                        ReadAllIds(entries);
                        baseLook = false;
                        Apply();
                    }
                    if (GUILayout.Button("Очистить выбор"))
                    {
                        chosen.Clear();
                        baseLook = false;
                        Apply();
                    }
                }
                scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.MinHeight(105));
                for (int i = 0; i < entries.arraySize; i++)
                {
                    var item = entries.GetArrayElementAtIndex(i);
                    string id = item.FindPropertyRelative("itemId").stringValue;
                    if (string.IsNullOrEmpty(id))
                        continue;
                    var slot = (AdamMutationSlot)item.FindPropertyRelative("slot").enumValueIndex;
                    int priority = item.FindPropertyRelative("priority").intValue;
                    string detail = item.FindPropertyRelative("skinMarks").intValue != 0
                        ? "кожа" : $"{SlotTitle(slot)}  ·  {priority}";
                    bool active = chosen.Contains(id);
                    bool next = EditorGUILayout.ToggleLeft($"{Name(id)}  ·  {detail}", active);
                    if (next == active)
                        continue;
                    if (next) chosen.Add(id); else chosen.Remove(id);
                    baseLook = false;
                    Apply();
                }
                EditorGUILayout.EndScrollView();
            }
            EditorGUILayout.HelpBox("При конфликте показывается накладка с большим приоритетом. " +
                "Разные крепления сочетаются. Для сравнения открой Game, для точной посадки — Scene.", MessageType.None);

            var rig = currentPlayer.GetComponentInChildren<HeroRig>(true);
            using (new EditorGUI.DisabledScope(rig == null || run.Paused || run.Dead))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Анимация крика")) rig.PlayImpulse();
                if (GUILayout.Button("Реакция на удар")) rig.PlayHurt();
            }
            if (GUILayout.Button("Выбрать Адама в Hierarchy"))
                Selection.activeGameObject = currentPlayer.gameObject;
        }

        private static void LaunchPreview()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ChildhoodFloorPreview.ScenePath) == null)
            {
                EditorUtility.DisplayDialog("Витрина не найдена",
                    "Сначала подготовь Preview Childhood I через существующий инструмент этажа.", "ОК");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(ChildhoodFloorPreview.ScenePath);
            EditorApplication.isPlaying = true;
        }

        private void ReadAllIds(SerializedProperty entries)
        {
            chosen.Clear();
            for (int i = 0; i < entries.arraySize; i++)
            {
                string id = entries.GetArrayElementAtIndex(i).FindPropertyRelative("itemId").stringValue;
                if (!string.IsNullOrEmpty(id))
                    chosen.Add(id);
            }
        }

        private void Apply()
        {
            if (currentPlayer != null)
            {
                IEnumerable<string> ids = !previewEnabled ? null :
                    baseLook ? (IEnumerable<string>)Array.Empty<string>() : chosen;
                currentPlayer.PreviewMutationLook(ids);
            }
            SceneView.RepaintAll();
        }

        private void RestorePlayer()
        {
            if (currentPlayer != null)
                currentPlayer.PreviewMutationLook(null);
            currentPlayer = null;
        }

        private void DrawMouthMarker(SceneView view)
        {
            if (!showMouth || currentPlayer == null || !EditorApplication.isPlaying)
                return;
            Vector3 at = currentPlayer.PreviewMouthOrigin;
            Vector3 aim = currentPlayer.TryGetAim(out var direction) ? direction : currentPlayer.transform.forward;
            using (new Handles.DrawingScope(new Color(1f, .73f, .27f)))
            {
                Handles.DrawWireDisc(at, Vector3.up, .045f);
                Handles.DrawLine(at, at + aim * .47f);
                Handles.Label(at + Vector3.up * .08f, "Выход крика");
            }
        }

        private static string Name(string id) => id switch
        {
            "broken_microphone" => "Сломанный микрофон",
            "distortion" => "Искажение",
            "sister_gift" => "Подарок Сони",
            "fuzz" => "Фузз",
            "broken_jaw" => "Сломанная челюсть",
            "delay" => "Эхо",
            "mute" => "Мьют",
            "screaming_inside" => "Крик внутри",
            _ => id
        };

        private static string SlotTitle(AdamMutationSlot slot) => slot switch
        {
            AdamMutationSlot.Head => "голова",
            AdamMutationSlot.Face => "лицо",
            AdamMutationSlot.Chest => "грудь",
            AdamMutationSlot.Waist => "пояс",
            AdamMutationSlot.Back => "спина",
            _ => slot.ToString()
        };
    }
}

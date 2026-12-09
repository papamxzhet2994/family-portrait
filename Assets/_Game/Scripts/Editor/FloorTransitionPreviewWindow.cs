#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using FamilyPortrait.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal sealed class FloorTransitionPreviewWindow : EditorWindow
    {
        private const string MainMenuPath = "Assets/_Game/Scenes/MainMenu.unity";
        [SerializeField] private bool showFloorMarks = true;
        private string error;

        [MenuItem("Family Portrait/Stage 04/Preview Floor Transitions")]
        private static void Open()
        {
            var window = GetWindow<FloorTransitionPreviewWindow>("Заставки этажей");
            window.minSize = new Vector2(365, 285);
        }

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Заставки между этажами", EditorStyles.boldLabel);
            var menu = EditorApplication.isPlaying ? FindFirstObjectByType<MainMenuController>() : null;
            bool available = menu != null && menu.CanPreviewFloorTransitions && !EditorApplication.isPaused;

            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Открой MainMenu и нажми Play. Забег запускать не нужно.", MessageType.Info);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorSceneManager.GetActiveScene().path == MainMenuPath))
                {
                    if (GUILayout.Button("Открыть MainMenu") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    {
                        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath) != null)
                        {
                            EditorSceneManager.OpenScene(MainMenuPath);
                            error = null;
                        }
                        else
                            error = $"Не найдена сцена {MainMenuPath}.";
                    }
                }
            }
            else if (EditorApplication.isPaused)
                EditorGUILayout.HelpBox("Сними паузу в редакторе, чтобы запустить заставку.", MessageType.Info);
            else if (!available)
                EditorGUILayout.HelpBox("Для запуска оставь открытым главный экран меню и дождись конца предыдущей заставки.",
                    MessageType.Info);

            showFloorMarks = EditorGUILayout.ToggleLeft("Показать маршрут CHILDHOOD I → CHILDHOOD II", showFloorMarks);
            EditorGUILayout.Space();
            var titles = MainMenuController.FloorTransitionPreviewTitles();
            if (titles.Count == 0)
                EditorGUILayout.HelpBox("Каталог не загрузился. Дождись импорта видеороликов и музыки.", MessageType.Warning);

            using (new EditorGUI.DisabledScope(!available))
            {
                for (int i = 0; i < titles.Count; i++)
                {
                    if (!GUILayout.Button(titles[i], GUILayout.MinHeight(24)))
                        continue;
                    if (menu.TryPreviewFloorTransition(i, showFloorMarks, out error))
                        EditorApplication.ExecuteMenuItem("Window/General/Game");
                    break;
                }
            }

            if (!string.IsNullOrEmpty(error))
                EditorGUILayout.HelpBox(error, MessageType.Warning);
        }
    }
}
#endif

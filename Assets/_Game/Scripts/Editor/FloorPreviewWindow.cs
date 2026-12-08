using System;
using System.Linq;
using System.Text;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    public sealed class FloorPreviewWindow : EditorWindow
    {
        [SerializeField] private FloorConfiguration configuration;
        [SerializeField] private int seed;
        [SerializeField] private ChildhoodBossUnlocks bossUnlocks;
        private ChildhoodBossUnlocks builtWithUnlocks;
        private FloorConfiguration builtWithConfiguration;
        private FloorLayout layout;
        private FloorRoom selected;
        private string error;

        [MenuItem("Family Portrait/Stage 03/Preview Childhood I")]
        private static void Open() => GetWindow<FloorPreviewWindow>("План CHILDHOOD I");

        private void OnEnable()
        {
            if (configuration == null)
                configuration = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ChildhoodFloorCatalog.ConfigPath);
            minSize = new Vector2(365, 340);
        }

        private void OnGUI()
        {
            configuration = (FloorConfiguration)EditorGUILayout.ObjectField("Конфигурация", configuration,
                typeof(FloorConfiguration), false);
            seed = EditorGUILayout.IntField("Seed", seed);
            bossUnlocks = (ChildhoodBossUnlocks)EditorGUILayout.EnumFlagsField("Открытые боссы", bossUnlocks);
            using (new EditorGUI.DisabledScope(configuration == null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Построить"))
                    Generate();
                if (GUILayout.Button("Случайный seed"))
                {
                    seed = FloorGenerator.NewSeed();
                    Generate();
                }
            }

            if (!string.IsNullOrEmpty(error))
                EditorGUILayout.HelpBox(error, MessageType.Error);
            if (layout == null)
                return;

            bool stale = seed != layout.Seed || configuration != builtWithConfiguration || bossUnlocks != builtWithUnlocks;
            if (stale)
                EditorGUILayout.HelpBox("Нажмите «Построить», чтобы применить изменения.", MessageType.Info);
            string status = layout.UsedFallback ? "резервная схема" : "основная схема";
            EditorGUILayout.LabelField($"Seed {layout.Seed} · версия {FloorGenerator.Version} · {layout.Rooms.Count} комнат · {status}");
            FloorRoom boss = layout.Rooms.FirstOrDefault(r => r.Kind == RoomKind.Boss);
            if (boss != null)
                EditorGUILayout.LabelField("Босс этой схемы", boss.Template.Identifier switch
                {
                    "dinner-arena" => "Большой Рот",
                    "no-signal-arena" => "Нет сигнала",
                    "mr-cuddles-arena" => "Мистер Обнимашка",
                    _ => boss.Template.Title
                });
            using (new EditorGUI.DisabledScope(stale))
                if (GUILayout.Button("Скопировать схему"))
                    EditorGUIUtility.systemCopyBuffer = LayoutText();

            using (new EditorGUI.DisabledScope(stale || EditorApplication.isPlaying ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(ChildhoodFloorPreview.ScenePath) == null))
                if (GUILayout.Button("Играть по этому seed"))
                    PlaySeed();

            Rect area = GUILayoutUtility.GetRect(320f, 230f, GUILayout.ExpandHeight(true));
            DrawMap(area);
            if (selected == null)
                return;
            EditorGUILayout.LabelField($"{selected.Template.Title} · {Role(selected.Kind)} · шаг {selected.Depth}");
            EditorGUILayout.ObjectField("Шаблон", selected.Template, typeof(RoomTemplate), false);
        }

        private void Generate()
        {
            error = null;
            selected = null;
            try
            {
                builtWithUnlocks = bossUnlocks;
                builtWithConfiguration = configuration;
                layout = FloorGenerator.Generate(configuration, seed, template => builtWithUnlocks.Allows(template));
                if (layout.UsedFallback)
                    Debug.LogWarning($"CHILDHOOD I: reserve layout for seed {seed}, generator v{FloorGenerator.Version}.");
            }
            catch (FloorGenerationException exception)
            {
                layout = null;
                error = $"Не удалось построить этаж для seed {exception.Seed}. Проверьте конфигурацию и журнал Unity.";
                Debug.LogError(exception.Message);
            }
        }

        private void PlaySeed()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(ChildhoodFloorPreview.ScenePath);
            SessionState.SetInt("FamilyPortrait.FloorPreview.Seed", layout.Seed);
            SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey, (int)builtWithUnlocks);
            SessionState.SetBool("FamilyPortrait.FloorPreview.HasSeed", true);
            EditorApplication.isPlaying = true;
        }

        private void DrawMap(Rect area)
        {
            if (Event.current.type == EventType.Layout)
                return;
            EditorGUI.DrawRect(area, new Color(.15f, .13f, .115f));

            var rooms = layout.Rooms;
            var low = new Vector2Int(rooms.Min(r => r.Cell.x), rooms.Min(r => r.Cell.y));
            var high = new Vector2Int(rooms.Max(r => r.Cell.x), rooms.Max(r => r.Cell.y));
            float step = Mathf.Min(70f, (area.width - 18f) / (high.x - low.x + 1),
                (area.height - 18f) / (high.y - low.y + 1));
            Vector2 origin = area.center - new Vector2(low.x + high.x, -(low.y + high.y)) * (step * .5f);
            Vector2 Center(FloorRoom room) => origin + new Vector2(room.Cell.x, -room.Cell.y) * step;

            foreach (FloorRoom room in rooms)
            foreach (RoomExits side in new[] { RoomExits.North, RoomExits.East })
            {
                if (!layout.TryGetNeighbor(room, side, out var neighbor))
                    continue;
                Vector2 a = Center(room);
                Vector2 b = Center(neighbor);
                Color ink = neighbor.Kind == RoomKind.Secret || room.Kind == RoomKind.Secret
                    ? new Color(.52f, .40f, .29f) : new Color(.83f, .73f, .57f);
                EditorGUI.DrawRect(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 1, Mathf.Min(a.y, b.y) - 1,
                    Mathf.Max(a.x, b.x) + 1, Mathf.Max(a.y, b.y) + 1), ink);
            }

            foreach (FloorRoom room in rooms)
            {
                var rect = new Rect(Center(room) - new Vector2(.42f, .28f) * step, new Vector2(.84f, .56f) * step);
                Color saved = GUI.backgroundColor;
                GUI.backgroundColor = room == selected ? Color.white : room.Template.FillColor;
                if (GUI.Button(rect, step >= 42 ? Role(room.Kind) : room.Id.ToString()))
                    selected = room;
                GUI.backgroundColor = saved;
            }
        }

        private string LayoutText()
        {
            var report = new StringBuilder($"Seed {layout.Seed} · v{FloorGenerator.Version} · резерв: {layout.UsedFallback}\n");
            foreach (FloorRoom room in layout.Rooms)
                report.AppendLine($"{room.Id}\t{room.Cell.x},{room.Cell.y}\t{Role(room.Kind)}\t{room.Exits}\t" +
                    $"{room.Template.Identifier}\t{room.ContentSeed}");
            return report.ToString();
        }

        private static string Role(RoomKind kind) => kind switch
        {
            RoomKind.Start => "Вход",
            RoomKind.Combat => "Бой",
            RoomKind.Treasure => "Находка",
            RoomKind.Shop => "Обмен",
            RoomKind.Secret => "Тайник",
            RoomKind.Event => "Событие",
            RoomKind.Choice => "Выбор",
            RoomKind.Sonya => "Комната Сони",
            RoomKind.Abandoned => "Заброшенная",
            RoomKind.Curse => "Сделка",
            RoomKind.Challenge => "Испытание",
            RoomKind.Boss => "Босс",
            _ => "?"
        };
    }
}

using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal sealed class CombatPreviewWindow : EditorWindow
    {
        private Stage02Enemy enemyPrefab;
        private Stage02Enemy spawned;
        private BigMouthAttack pattern;
        private float health = 6f;
        private int fxSample;
        private static readonly string[] FxOptions =
        {
            "Приземление Игрушки", "Залп «Нет сигнала»", "Кабель «Нет сигнала»", "Вопль Большого Рта",
            "Рывок Шептуна", "Когти Ползуна", "Выпад Истерика",
            "Удар Большого Рта о пол", "Топот Мистера Обнимашки",
            "Осколок Наблюдателя в полёте", "Снаряд «Нет сигнала» в полёте",
            "Крик Адама", "Крик Адама с перегрузом",
            "CHILDHOOD II: струны Марионетки", "CHILDHOOD II: фарфоровое эхо",
            "CHILDHOOD II: шов Близнеца", "CHILDHOOD II: двойной раструб",
            "CHILDHOOD II: щебень Злопамятного", "CHILDHOOD II: зеркальные осколки",
            "CHILDHOOD II: пружина Куклы", "CHILDHOOD II: активация отметки"
        };
        private StatModifiers playerModifiers;

        [MenuItem("Family Portrait/CHILDHOOD I/Испытание боя")]
        private static void Open() => GetWindow<CombatPreviewWindow>("Испытание боя");

        private void OnEnable() => Stage02Run.EditorCombatPreviewOpen = true;

        private void OnDisable() => Stage02Run.EditorCombatPreviewOpen = false;

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying)
            {
                if (GUILayout.Button("Открыть витрину этажа и запустить"))
                {
                    if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        return;
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ChildhoodFloorPreview.ScenePath);
                    EditorApplication.isPlaying = true;
                }
                return;
            }

            var run = FindFirstObjectByType<Stage02Run>();
            if (run == null || run.Floor == null)
            {
                EditorGUILayout.HelpBox("Нужен запущенный этаж CHILDHOOD I.", MessageType.Info);
                return;
            }

            if (run.Paused && !run.Dead && GUILayout.Button("Продолжить игру"))
            {
                run.SetPaused(false);
                // The next repaint shows the active controls without changing layout mid-event.
                GUIUtility.ExitGUI();
            }

            using (new EditorGUI.DisabledScope(run.Dead || run.Paused))
            {
                if (GUILayout.Button("Перейти на арену босса забега"))
                    run.Floor.PreviewEnterBoss();
                if (GUILayout.Button("Начать бой с боссом заново"))
                    run.Floor.PreviewEnterBoss(true);
                if (GUILayout.Button("Открыть ближайшую боевую комнату"))
                    run.Floor.PreviewEnterCombat();

                enemyPrefab = (Stage02Enemy)EditorGUILayout.ObjectField("Префаб противника",
                    enemyPrefab, typeof(Stage02Enemy), false);
                using (new EditorGUI.DisabledScope(enemyPrefab == null || run.CurrentRoom == null))
                    if (GUILayout.Button("Создать у игрока"))
                        Spawn(run);
                if (spawned != null && GUILayout.Button("Убрать созданного противника"))
                    Destroy(spawned.gameObject);

                var boss = (run.CurrentRoom?.Boss as BigMouthEncounter)?.Boss;
                if (boss != null)
                {
                    EditorGUILayout.LabelField($"Фаза {boss.Phase} · {boss.Health.Current:0.#} ОЗ");
                    pattern = (BigMouthAttack)EditorGUILayout.EnumPopup("Атака", pattern);
                    if (GUILayout.Button("Проверить выбранную атаку"))
                        boss.PreviewAttack(pattern);
                    if (GUILayout.Button("Опустить здоровье до фазы 2"))
                        boss.PreviewPhase(2);
                    if (GUILayout.Button("Опустить здоровье до фазы 3"))
                        boss.PreviewPhase(3);
                }
                var signal = run.CurrentRoom?.Boss is NoSignalEncounter encounter ?
                    encounter.GetComponentInChildren<NoSignalBoss>() : null;
                if (signal != null)
                {
                    EditorGUILayout.LabelField($"НЕТ СИГНАЛА · канал {signal.Channel} · {signal.Health.Current:0.#} ОЗ");
                    using (new EditorGUI.DisabledScope(!signal.PreviewCanSetChannel || signal.Channel >= 3))
                        if (GUILayout.Button("Перейти к третьему каналу"))
                            signal.PreviewSetChannel(3);
                    using (new EditorGUI.DisabledScope(!signal.PreviewCanStartRaster))
                        if (GUILayout.Button("Повторить «Срыв эфира» (с уроном)"))
                            signal.PreviewRaster();
                }
                PreviewEffects(run);
                EditPlayer(run);
            }
            if (GUILayout.Button("Новый забег"))
                run.Restart();
        }

        private void PreviewEffects(Stage02Run run)
        {
            EditorGUILayout.Space();
            fxSample = EditorGUILayout.Popup("3D-эффект", fxSample, FxOptions);
            if (run.CurrentRoom == null || !GUILayout.Button("Показать эффект без урона"))
                return;
            var pool = FindFirstObjectByType<ProjectilePool>();
            if (pool == null)
                return;
            Vector3 player = run.Player.transform.position;
            Bounds room = run.CurrentRoom.CameraBounds;
            Vector3 center = room.center;
            center.y = player.y;
            Vector3 forward = center - player;
            if (forward.sqrMagnitude < .04f)
                forward = run.Player.transform.forward;
            Vector3 direction = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (direction.sqrMagnitude < .01f)
                direction = Vector3.forward;
            Vector3 start = room.ClosestPoint(player + direction * 2f);
            start.y = player.y;
            Vector3 end = room.ClosestPoint(start + direction * 4.5f);
            end.y = start.y;
            Vector3 cable = end - start;
            if (fxSample is 9 or 10)
            {
                pool.PreviewHostileFlight(start, direction, cable.magnitude, run.Player.gameObject, fxSample == 10);
                return;
            }
            if (fxSample is 11 or 12)
            {
                pool.PreviewPlayerFlight(start, direction, cable.magnitude, run.Player.gameObject,
                    run.Player.Stats.Radius, fxSample == 12);
                return;
            }
            pool.PreviewCombatFx(start, fxSample == 2 ? cable : direction, fxSample, cable.magnitude);
        }

        private void Spawn(Stage02Run run)
        {
            if (spawned != null)
                Destroy(spawned.gameObject);
            Vector3 at = run.Player.transform.position + run.Player.transform.forward * 3f;
            Vector3 point = run.CurrentRoom.CameraBounds.ClosestPoint(at);
            point.y = run.Player.transform.position.y;
            spawned = Instantiate(enemyPrefab, point, Quaternion.identity, run.CurrentRoom.transform);
            var projectiles = FindFirstObjectByType<ProjectilePool>();
            spawned.ConfigurePreview(run.Player.transform, projectiles);
        }

        private void EditPlayer(Stage02Run run)
        {
            health = EditorGUILayout.Slider("Здоровье Адама", health, 1f, run.Health.Max);
            if (GUILayout.Button("Установить здоровье"))
            {
                run.Health.Configure(run.Player.Stats.MaxHealth, run.Player.Stats.Invulnerability);
                run.Health.ApplyDamage(run.Health.Max - health, Vector3.zero);
            }
            playerModifiers.FireRateRatio = EditorGUILayout.Slider("Темп · множитель", playerModifiers.FireRateRatio, 0f, 4f);
            playerModifiers.RadiusRatio = EditorGUILayout.Slider("Радиус · множитель", playerModifiers.RadiusRatio, 0f, 1f);
            playerModifiers.ExtraImpulses = EditorGUILayout.IntSlider("Доп. импульсы", playerModifiers.ExtraImpulses, 0, 5);
            playerModifiers.DamageRatio = EditorGUILayout.Slider("Урон · множитель", playerModifiers.DamageRatio, 0f, 2f);
            if (GUILayout.Button("Применить модификаторы"))
                run.Player.SetTemporaryModifiers(playerModifiers);
            if (GUILayout.Button("Подобрать «Сломанный микрофон»"))
                run.Player.EquipBrokenMicrophone();
            if (GUILayout.Button("Подобрать «Тишину»"))
                run.Player.EquipSilenced();
        }
    }
}

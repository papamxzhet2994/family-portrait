#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FamilyPortrait.Childhood
{
    // An isolated development scene. It instantiates real encounter prefabs but has
    // no campaign run, progress ledger, checkpoint, rewards or build-list entry.
    [DisallowMultipleComponent]
    public sealed class BossAttackLab : MonoBehaviour
    {
        public const string ScenePath = "Assets/_Game/Scenes/Development/BossAttackLab.unity";
        private const string FloorRoot = "Assets/_Game/Floors/";
        private static readonly string[] BossNames = {
            "Большой Рот", "Нет сигнала", "Мистер Обнимашка",
            "Кукловод", "Другое Я", "Незваный"
        };
        private static readonly string[] ArenaPaths = {
            "ChildhoodI/Rooms/dinner-arena", "ChildhoodI/Rooms/no-signal-arena",
            "ChildhoodI/Rooms/mr-cuddles-arena", "ChildhoodII/Rooms/ch2-puppet-master",
            "ChildhoodII/Rooms/ch2-other-me", "ChildhoodII/Rooms/ch2-uninvited"
        };
        private static readonly string[][] MoveNames = {
            new[] { "Вопль", "Плевок", "Укус", "Насмешка", "Истерика", "Молочные зубы", "Последний звон", "Вдох / воронка" },
            new[] { "Под паркетом", "Ламповый залп", "Хлыст", "Обратный ход", "Срыв эфира",
                "Удар экраном", "Смотка" },
            new[] { "Объятие", "Прыжок", "Топот", "Перекрёстные стежки", "Пуговица на привязи",
                "Клубки вразлёт", "Карусель" },
            new[] { "Три когтя", "Двойная режущая нить", "Портновские ножницы", "Куклы на взмахе", "Рывок с подхватом",
                "Маятник", "Срыв с подвеса" },
            new[] { "Ответный крик", "Веер осколков", "Ложные отражения", "Рывок и удар", "Зеркальный ответ" },
            new[] { "С плеча", "За шиворот", "Шествие рук", "Ползучие гости",
                "Хлопок", "Три стука", "Дверная цепочка" }
        };
        private static readonly int[][] EarliestPhase = {
            new[] {1,1,1,2,3,2,2,2}, new[] {1,1,2,2,3,1,2}, new[] {1,1,2,2,3,1,2},
            new[] {1,1,1,1,3,2,3}, new[] {1,1,1,1,3}, new[] {1,1,1,1,3,2,3}
        };

        private GameObject instanceRoot;
        private BossEncounter encounter;
        private BigMouth mouth;
        private NoSignalBoss signal;
        private MrCuddlesBoss bear;
        private Stage04BossEncounter childhood;
        private ProjectilePool pool;
        private Health target;
        private Camera labCamera;
        private RoomCameraFrame frame;
        private Bounds arena;
        private float floorY;
        private float oldTimeScale, rate = 1f;
        private bool phaseRequested, paused, close, hard;
        private bool oldClockSaved, oldAudioPause;
        private int selectedBoss, selectedPhase = 1, lastMove = -1, queuedMove = -1;
        private Vector2 scroll;
        private string error;
        private float lastPanelWidth = -1, lastScreenHeight = -1;
        private Material targetMaterial;

        public int SelectedBoss => selectedBoss;
        public int SelectedPhase => selectedPhase;
        public int CurrentPhase => mouth != null ? mouth.Phase : signal != null ? signal.Channel :
            bear != null ? bear.Phase : childhood != null ? childhood.Phase + 1 : 0;
        public bool Ready => encounter != null && !encounter.IntroActive && !encounter.Cleared &&
            CurrentPhase == selectedPhase && (mouth != null ? mouth.PreviewLabReady :
            signal != null ? signal.PreviewLabReady : bear != null ? bear.PreviewLabReady :
            childhood != null && childhood.PreviewLabReady);
        public static int BossCount => BossNames.Length;
        public static int AttackCount(int boss) => MoveNames[boss].Length;
        public static bool Available(int boss, int move, int phase) =>
            boss >= 0 && boss < BossCount && move >= 0 && move < MoveNames[boss].Length &&
            phase >= EarliestPhase[boss][move] && phase <= 3;

        [MenuItem("Family Portrait/Лаборатория боссов")]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Лаборатория боссов", "Сначала останови текущий Play Mode.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        private void Awake()
        {
            oldTimeScale = Time.timeScale;
            oldAudioPause = AudioListener.pause;
            oldClockSaved = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.32f, .29f, .28f);
            var cameraObject = new GameObject("Boss Lab · camera");
            cameraObject.transform.SetParent(transform);
            labCamera = cameraObject.AddComponent<Camera>();
            labCamera.clearFlags = CameraClearFlags.SolidColor;
            labCamera.backgroundColor = new Color(.035f, .038f, .043f);
            labCamera.orthographic = false;
            labCamera.fieldOfView = RoomCameraFrame.GameplayFieldOfView;
            labCamera.nearClipPlane = .1f;
            labCamera.farClipPlane = 100f;
            cameraObject.AddComponent<AudioListener>();
            frame = cameraObject.AddComponent<RoomCameraFrame>();
            var key = new GameObject("Lab · neutral key light", typeof(Light));
            key.transform.SetParent(transform);
            key.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            var light = key.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, .89f, .76f);
            light.intensity = .85f;
            light.shadows = LightShadows.Soft;
            SelectBoss(0, 1);
        }

        public void SelectBoss(int boss, int phase)
        {
            selectedBoss = Mathf.Clamp(boss, 0, BossCount - 1);
            selectedPhase = Mathf.Clamp(phase, 1, 3);
            lastMove = queuedMove = -1;
            SpawnArena();
        }

        private void SpawnArena()
        {
            error = null;
            phaseRequested = false;
            if (encounter != null) encounter.Abort();
            if (instanceRoot != null)
            {
                instanceRoot.SetActive(false);
                Destroy(instanceRoot);
            }
            encounter = null; mouth = null; signal = null; bear = null; childhood = null;
            target = null; pool = null;
            paused = false;
            Time.timeScale = rate;
            AudioListener.pause = false;

            try
            {
                instanceRoot = new GameObject("Isolated encounter · " + BossNames[selectedBoss]);
                instanceRoot.transform.SetParent(transform, false);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FloorRoot + ArenaPaths[selectedBoss] + ".prefab");
                if (prefab == null) throw new InvalidOperationException("Не найден префаб арены: " + ArenaPaths[selectedBoss]);
                var room = Instantiate(prefab, instanceRoot.transform);
                room.SetActive(true);
                encounter = room.GetComponentInChildren<BossEncounter>(true);
                if (encounter == null) throw new InvalidOperationException("На арене нет контроллера босса.");
                encounter.gameObject.SetActive(true);
                mouth = room.GetComponentInChildren<BigMouth>(true);
                signal = room.GetComponentInChildren<NoSignalBoss>(true);
                bear = room.GetComponentInChildren<MrCuddlesBoss>(true);
                childhood = encounter as Stage04BossEncounter;
                if (mouth != null) { mouth.gameObject.SetActive(true); mouth.PreviewLabHold = true; }
                if (signal != null) { signal.gameObject.SetActive(true); signal.PreviewLabHold = true; }
                if (bear != null) { bear.gameObject.SetActive(true); bear.PreviewLabHold = true; }
                if (childhood != null) childhood.PreviewLabHold = true;
                if (mouth == null && signal == null && bear == null && childhood == null)
                    throw new InvalidOperationException("Не найден поддерживаемый контроллер босса.");

                var authored = room.GetComponentInChildren<Stage02Room>(true);
                Vector3 center = authored != null ? authored.CameraBounds.center : room.transform.position;
                Vector3 size = authored != null ? authored.CameraBounds.size : new Vector3(16f, 5f, 12f);
                if (size.x < 8f || size.z < 7f) { center = room.transform.position; size = new Vector3(16f, 5f, 12f); }
                floorY = room.transform.position.y;
                center.y = floorY + 1.65f;
                size.y = Mathf.Max(3.3f, size.y);
                arena = new Bounds(center, size);

                var audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Audio/Stage02/Stage02Audio.prefab");
                if (audioPrefab != null)
                {
                    var audio = Instantiate(audioPrefab, instanceRoot.transform).GetComponent<Stage02Audio>();
                    // Only live game SFX for auditioning; don't modify the prefab or the music settings.
                    var serialized = new SerializedObject(audio);
                    serialized.FindProperty("musicGain").floatValue = 0f;
                    serialized.FindProperty("ambienceGain").floatValue = 0f;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    audio.Begin();
                }

                var poolObject = new GameObject("Boss Lab · projectiles");
                poolObject.transform.SetParent(instanceRoot.transform, false);
                pool = poolObject.AddComponent<ProjectilePool>();
                BuildTarget();
                encounter.SetHardPatterns(hard);
                encounter.SetCameraFeedback(frame);
                encounter.Begin(target.transform, pool, arena, 7632);
                Reframe();
            }
            catch (Exception ex)
            {
                error = ex.Message;
                if (instanceRoot != null)
                {
                    instanceRoot.SetActive(false);
                    Destroy(instanceRoot);
                }
                encounter = null; mouth = null; signal = null; bear = null; childhood = null;
                target = null; pool = null;
                Debug.LogException(ex, this);
            }
        }

        private void BuildTarget()
        {
            var actor = new GameObject("Adam · movable training dummy", typeof(CapsuleCollider), typeof(Health));
            actor.transform.SetParent(instanceRoot.transform, false);
            var collider = actor.GetComponent<CapsuleCollider>();
            collider.height = 1.7f;
            collider.center = Vector3.up * .86f;
            collider.radius = .28f;
            target = actor.GetComponent<Health>();
            target.Configure(100f, .24f);
            var hero = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/YoungMan.prefab");
            if (hero != null)
            {
                var art = Instantiate(hero, actor.transform, false);
                foreach (var c in art.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
            else
            {
                var art = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                art.transform.SetParent(actor.transform, false);
                art.transform.localPosition = Vector3.up * .86f;
                art.transform.localScale = new Vector3(.56f, .85f, .56f);
                art.GetComponent<Collider>().enabled = false;
                if (targetMaterial == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (shader != null) targetMaterial = new Material(shader) { color = new Color(.38f, .62f, .73f) };
                }
                if (targetMaterial != null) art.GetComponent<Renderer>().sharedMaterial = targetMaterial;
            }
            ResetTarget();
        }

        private void ResetTarget()
        {
            if (target == null) return;
            target.Configure(100f, .24f);
            Vector3 p = arena.center + Vector3.back * Mathf.Min(3.6f, arena.extents.z * .64f);
            p.y = floorY + .025f;
            target.transform.SetPositionAndRotation(p, Quaternion.identity);
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (encounter == null || error != null) return;
            if (encounter.IntroActive)
            {
                encounter.FinishIntro();
                return;
            }
            if (!phaseRequested && encounter.Health != null && encounter.Health.DamageEnabled)
            {
                // Pick the real phase by a real health threshold. The boss's own
                // phase transition animation, wound visuals and audio still play.
                phaseRequested = true;
                if (selectedPhase > 1)
                {
                    float wanted = encounter.Health.Max * (selectedPhase == 2 ? .55f : .24f);
                    encounter.Health.ApplyDamage(encounter.Health.Current - wanted, Vector3.zero);
                }
            }
            if (queuedMove >= 0 && Ready)
            {
                int next = queuedMove;
                queuedMove = -1;
                PlayAttack(next);
            }
            if (Mathf.Abs(lastPanelWidth - PanelWidth) > 2f || lastScreenHeight != Screen.height)
                Reframe();
        }

        public bool PlayAttack(int move)
        {
            if (!Ready || !Available(selectedBoss, move, CurrentPhase)) return false;
            pool.Clear(hostileOnly: true);
            bool started = mouth != null ? mouth.PreviewAttack((BigMouthAttack)move) :
                signal != null ? (move == 4 ? signal.PreviewRaster() : signal.PreviewLabAttack((NoSignalAttack)move)) :
                bear != null ? bear.PreviewLabAttack((CuddlesAttack)move) :
                childhood != null && childhood.PreviewLabAttack(move);
            if (started) lastMove = move;
            return started;
        }

        private float PanelWidth => Mathf.Min(Mathf.Clamp(Screen.width * .28f, 275f, 390f), Screen.width * .56f);

        private void Reframe()
        {
            if (labCamera == null || frame == null) return;
            lastPanelWidth = PanelWidth;
            lastScreenHeight = Screen.height;
            float fraction = lastPanelWidth / Mathf.Max(1f, Screen.width);
            labCamera.rect = new Rect(fraction, 0, 1f - fraction, 1f);
            Bounds b = arena;
            if (close && encounter?.Health != null)
            {
                Vector3 pos = encounter.Health.transform.position + Vector3.up * 1.1f;
                b = new Bounds(pos, new Vector3(7.7f, 3.2f, 6.1f));
            }
            frame.FrameRoom(b, .35f, false, pitchOverride: close ? 46f : 60f);
        }

        private void MoveTarget(Vector2 guiPoint)
        {
            if (target == null || labCamera == null) return;
            Ray ray = labCamera.ScreenPointToRay(new Vector3(guiPoint.x, Screen.height - guiPoint.y, 0f));
            var plane = new Plane(Vector3.up, new Vector3(0f, floorY + .025f, 0f));
            if (!plane.Raycast(ray, out float distance)) return;
            Vector3 p = ray.GetPoint(distance);
            p.x = Mathf.Clamp(p.x, arena.min.x + .72f, arena.max.x - .72f);
            p.z = Mathf.Clamp(p.z, arena.min.z + .72f, arena.max.z - .72f);
            target.transform.position = p;
            Physics.SyncTransforms();
        }

        private void OnGUI()
        {
            Rect panelRect = new(0f, 0f, PanelWidth, Screen.height);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                !panelRect.Contains(Event.current.mousePosition))
            {
                MoveTarget(Event.current.mousePosition);
                Event.current.Use();
            }

            GUI.Box(panelRect, GUIContent.none);
            GUILayout.BeginArea(new Rect(10f, 8f, panelRect.width - 20f, panelRect.height - 16f));
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("FAMILY PORTRAIT", EditorStyles.boldLabel);
            GUILayout.Label("ЛАБОРАТОРИЯ БОССОВ", EditorStyles.largeLabel);
            GUILayout.Space(6);
            int nextBoss = GUILayout.SelectionGrid(selectedBoss, BossNames, 2, GUILayout.MinHeight(86f));
            GUILayout.Label("Фаза");
            int nextPhase = GUILayout.SelectionGrid(selectedPhase - 1, new[] { "I", "II", "III" }, 3) + 1;
            bool nextHard = GUILayout.Toggle(hard, "Hard · сложные варианты");
            if (nextBoss != selectedBoss || nextPhase != selectedPhase || nextHard != hard)
            {
                hard = nextHard;
                SelectBoss(nextBoss, nextPhase);
                GUIUtility.ExitGUI(); // The selected boss changes the number of IMGUI controls.
            }
            GUILayout.Space(8);
            if (error != null) GUILayout.Label("Ошибка: " + error, EditorStyles.wordWrappedLabel);
            else if (encounter != null)
            {
                GUILayout.Label(encounter.IntroActive ? "Вступление…" : encounter.Cleared ? "Босс побеждён" :
                    Ready ? "Готов к выбранной атаке" : "Атака / переход / восстановление", EditorStyles.wordWrappedLabel);
                GUILayout.Label($"Фаза {CurrentPhase} · Босс {encounter.Health.Current:0.#}/{encounter.Health.Max:0.#} ОЗ");
                if (target != null) GUILayout.Label($"Манекен: {target.Current:0.#} ОЗ");
            }
            GUILayout.Label("АТАКИ", EditorStyles.boldLabel);
            for (int i = 0; i < MoveNames[selectedBoss].Length; i++)
            {
                bool allowed = Available(selectedBoss, i, selectedPhase);
                using (new EditorGUI.DisabledScope(!Ready || !allowed))
                    if (GUILayout.Button(MoveNames[selectedBoss][i] +
                        (allowed ? "" : $" · фаза {EarliestPhase[selectedBoss][i]}"), GUILayout.Height(26f)))
                    {
                        paused = false; Time.timeScale = rate; AudioListener.pause = false;
                        PlayAttack(i);
                    }
            }
            GUILayout.Space(5);
            using (new EditorGUI.DisabledScope(lastMove < 0))
                if (GUILayout.Button("Повторить с начала"))
                {
                    queuedMove = lastMove;
                    SpawnArena();
                }
            if (GUILayout.Button("Сбросить арену")) { queuedMove = lastMove = -1; SpawnArena(); }
            using (new EditorGUI.DisabledScope(encounter == null || encounter.IntroActive || encounter.Cleared ||
                !encounter.Health.DamageEnabled))
                if (GUILayout.Button("Просмотреть гибель босса"))
                {
                    paused = false; Time.timeScale = rate; AudioListener.pause = false;
                    encounter.Health.ApplyDamage(encounter.Health.Max * 2f, Vector3.zero);
                }
            GUILayout.Space(6);
            GUILayout.Label("ПРОСМОТР", EditorStyles.boldLabel);
            if (GUILayout.Button(paused ? "Продолжить" : "Пауза"))
            {
                paused = !paused;
                Time.timeScale = paused ? 0f : rate;
                AudioListener.pause = paused;
            }
            int rateIndex = rate < .4f ? 0 : rate < .8f ? 1 : 2;
            int pickedRate = GUILayout.SelectionGrid(rateIndex, new[] { "×0.25", "×0.5", "×1" }, 3);
            if (pickedRate != rateIndex)
            {
                rate = pickedRate == 0 ? .25f : pickedRate == 1 ? .5f : 1f;
                if (!paused) Time.timeScale = rate;
            }
            if (GUILayout.Button(close ? "Камера: вся арена" : "Камера: ближе"))
            {
                close = !close; Reframe();
            }
            if (GUILayout.Button("Вернуть манекен на старт")) ResetTarget();
            GUILayout.Label("Клик по полу переносит манекен. Атаки и эффекты настоящие, но манекен не управляется как Адам. Прогресс забега не сохраняется.", EditorStyles.wordWrappedLabel);
            if (GUILayout.Button("Выйти из лаборатории")) EditorApplication.isPlaying = false;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            if (oldClockSaved)
            {
                Time.timeScale = oldTimeScale;
                AudioListener.pause = oldAudioPause;
            }
            if (targetMaterial != null) Destroy(targetMaterial);
        }
    }
}
#endif

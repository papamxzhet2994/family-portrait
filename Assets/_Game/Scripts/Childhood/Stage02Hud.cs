using FamilyPortrait.Audio;
using FamilyPortrait.Characters;
using FamilyPortrait.Combat;
using FamilyPortrait.Floors;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.EventSystems;
using FamilyPortrait.Controls;
using FamilyPortrait.UI;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed partial class Stage02Hud : MonoBehaviour
    {
        [SerializeField] private Stage02Run run;
        [SerializeField] private Texture2D photograph;
        [SerializeField] private bool debugView;
        [SerializeField] private Stage02HudView viewPrefab;
        [SerializeField] private AudioPreferences preferences;

        private Stage02HudView view;
        private Health health;
        private float until, noticeDuration, nextSample;
        private float averageFrame = 1f / 60f;
        private Stage02Room previousRoom;
        private int previousEnemyCount = -1;
        private bool previousUnclaimed;
        private RectTransform hudArea;
        private Vector2 hudHostSize;
        private float hudScale = -1f;
        private AccessibilityColorMode appliedColorMode = (AccessibilityColorMode)(-1);
        private bool cardVisible;
        private Image[] stitches;
        private FloorMapGraphic map;
        private Text seedLabel;
        private Text completionLabel, endingNote, chapterLabel;
        private Text overlayHint, challengeStatus;
        private AdamDossierPreview resultPortrait;
        private Text pickupAction, bossCaption;
        private BossIntroduction bossIntro;
        private BossHealthGraphic bossHealth;
        private MemoryExitGuidance exitGuidance;
        private PauseItemPanel items;
        private PauseJournalView pauseJournal;
        private ActiveItemHud activeItemHud;
        internal void ShowActiveItemNotice(ActiveItemDefinition item, string reason) => activeItemHud?.ShowNotice(item, reason);
        internal void ClearActiveItemNotice() => activeItemHud?.ClearNotice();
        private FloorModifierHud modifierHud;
        private Image noticeIcon;
        private ScreamChargeRing chargeRing;
        private Text achievementToast, autoAttackLabel;
        private readonly System.Collections.Generic.Queue<string> achievements = new();
        private float achievementUntil;

        private void Awake()
        {
            view = Instantiate(viewPrefab, transform, false);
            hudArea = (RectTransform)view.gameplay.transform;
            activeItemHud = new ActiveItemHud(view.gameplay.transform);
            modifierHud = new FloorModifierHud(view.gameplay.transform);
            stitches = new Image[view.pulseFill.Length];
            for (int i = 0; i < stitches.Length; i++)
                stitches[i] = view.pulseFill[i].GetComponent<Image>();
            view.photograph.texture = photograph;
            PrepareAlbum();
            MakeOverlayHint();
            if (run.RunModeStatus != null)
                MakeChallengeStatus();
            pickupAction = view.pickupPrompt.transform.Find("Action")?.GetComponent<Text>();
            chapterLabel = view.overlayCard.transform.Find("Chapter")?.GetComponent<Text>();
            if (view.resume.GetComponentInChildren<Text>(true) is Text resumeCaption)
                resumeCaption.text = "Продолжить";
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            view.debugReadout.transform.parent.gameObject.SetActive(false);
#endif
            if (run.Floor != null)
            {
                AddFloorDisplay();
                AddBossDisplay();
                if (run.Challenge == null)
                    MakeDifficultyBadge();
            }
            view.resume.onClick.AddListener(() => Act(() => run.SetPaused(false)));
            view.retry.onClick.AddListener(() => Act(run.Restart));
            view.menu.onClick.AddListener(() => Act(run.ReturnToMenu));
            if (view.settings != null && view.openSettings != null && preferences != null)
            {
                view.openSettings.onClick.AddListener(() => Act(OpenSettings));
                view.settings.Back.onClick.AddListener(() => Act(() => CloseSettings()));
            }
        }

        private void OnEnable()
        {
            ProfileProgress.AchievementUnlocked += OnAchievement;
            health = run.Health;
            if (health == null)
                return;
            health.Changed += DrawVitals;
            DrawVitals(health);
        }

        private void OnDisable()
        {
            bossIntro?.Hide();
            ProfileProgress.AchievementUnlocked -= OnAchievement;
            resultPortrait?.Dispose();
            resultPortrait = null;
            if (view?.photograph != null)
                view.photograph.texture = photograph;
            achievements.Clear();
            if (achievementToast != null)
                achievementToast.gameObject.SetActive(false);
            if (health != null)
                health.Changed -= DrawVitals;
            CloseSettings();
            pauseJournal?.Hide();
        }

        public void Announce(string title, string body, float seconds, Sprite icon = null) =>
            Reward(title, body, seconds, icon, Mood.Everyday);

        private CatalogPickup psychePreview;
        private bool showingPsychePreview;

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (GameControls.Pressed(ControlAction.Debug))
                debugView = !debugView;
#endif

            ApplyHudComfort();
            bool covered = run.Paused || run.Dead || run.Completed;
            var boss = run.CurrentRoom?.Boss;
            bool presenting = bossIntro != null && boss != null && boss.IntroActive && !covered;
            view.gameplay.SetActive(!covered && !presenting);
            if (!presenting) bossIntro?.Hide();
            if (covered)
            {
                view.overlay.gameObject.SetActive(true);
                DrawOverlay();
                if (AccessibilitySettingsPanel.IsOpen)
                    AccessibilitySettingsPanel.Tick();
                else if (ControlSettingsPanel.IsOpen)
                    UiNavigation.Tick(null);
                else if (view.settings != null && view.settings.gameObject.activeSelf)
                    UiNavigation.Tick(view.settings.transform, view.settings.First);
                else if (pauseJournal != null && pauseJournal.Visible)
                {
                    UiNavigation.Tick(pauseJournal.Root, pauseJournal.First);
                    pauseJournal.Scroll(InventoryScrollAxis());
                }
                else if (cardVisible)
                {
                    UiNavigation.Tick(view.overlayCard.transform, OverlayFirst());
                    items?.Scroll(InventoryScrollAxis());
                }
                return;
            }

            pauseJournal?.Hide();
            items?.Show(false, null);
            if (view.overlay.gameObject.activeSelf)
            {
                view.overlay.gameObject.SetActive(false);
                EventSystem.current?.SetSelectedGameObject(null);
                cardVisible = false;
            }
            if (presenting)
            {
                bossIntro.Draw(boss, BossIndex(boss.EncounterId) - 16, BossName(boss));
                return;
            }
            UpdateMap();

            if (challengeStatus != null)
            {
                string status = run.RunModeStatus;
                if (challengeStatus.text != status) challengeStatus.text = status;
            }
            activeItemHud.Draw(run.Player);
            margin.Draw(run.Player, map != null && map.Expanded);
            modifierHud.Draw(run.Floor?.ActiveModifiers ?? FloorModifier.None);
            LayoutHeader();
            DrawAutoAttack();
            bool canTake = run.CanTakeItem;
            bool canFinish = run.CanFinishFloor && run.PointerCanAim && (map == null || !map.Expanded);
            string propAction = canTake || canFinish ? string.Empty : run.NearbyPropAction;
            if (exitGuidance == null && run.CurrentRoom?.Boss?.MemoryExit != null)
                exitGuidance = new MemoryExitGuidance(hudArea);
            exitGuidance?.Draw(run, map != null && map.Expanded);
            bool showAction = canTake || canFinish || !string.IsNullOrEmpty(propAction);
            view.pickupPrompt.SetActive(showAction);
            if (showAction && view.pickupKey != null)
                view.pickupKey.text = GameControls.Prompt(ControlAction.Interact);
            if (showAction && pickupAction != null)
            {
                string nearby = canTake ? run.NearbyItemName : string.Empty;
                pickupAction.text = canTake ? (string.IsNullOrEmpty(nearby) ? "Подобрать" : nearby) : canFinish
                    ? (run.AdvancesToSecondFloor ? "ПЕРЕЙТИ В CHILDHOOD II" :
                        run.AdvancesToThirdFloor ? "ПЕРЕЙТИ В SCHOOL I" :
                        run.Challenge == null && run.IsDemoCampaign ? "ЗАВЕРШИТЬ ДЕМО" : "ЗАВЕРШИТЬ ЗАБЕГ") : propAction;
                pickupAction.resizeTextForBestFit = true;
                pickupAction.resizeTextMinSize = 10;
                pickupAction.resizeTextMaxSize = pickupAction.fontSize;
            }
            var preview = !string.IsNullOrEmpty(propAction) ? run.Floor?.NearbyPsycheItem : null;
            if (preview != psychePreview)
            {
                psychePreview = preview;
                if (preview != null)
                {
                    Reward(preview.ItemName, run.Player.PickupEffect(preview.ItemId, preview.Effect), 6f, preview.Icon,
                        run.Floor.CurrentSpecialRoom == ChildhoodIISpecialRoomKind.Consolation ? Mood.Memory : Mood.Curse);
                    showingPsychePreview = true;
                }
                else if (showingPsychePreview)
                {
                    showingPsychePreview = false;
                    until = 0f;
                }
            }
            DrawRoom();
            DrawBoss(boss);
            DrawNotice();
            DrawAchievement();
            DrawDebug();
        }

        private void OnAchievement(string id)
        {
            foreach (var achievement in ProfileAlbumEntries.Achievements)
                if (achievement.Id == id && achievements.Count < 6)
                {
                    achievements.Enqueue(achievement.Title);
                    break;
                }
        }

        private void DrawAchievement()
        {
            if (Time.unscaledTime < achievementUntil)
                return;
            if (achievements.Count == 0)
            {
                if (achievementToast != null)
                    achievementToast.gameObject.SetActive(false);
                return;
            }
            if (achievementToast == null)
            {
                achievementToast = new GameObject("Новая запись", typeof(RectTransform)).AddComponent<Text>();
                achievementToast.transform.SetParent(view.gameplay.transform, false);
                achievementToast.font = view.roomName.font;
                achievementToast.fontSize = 17;
                achievementToast.alignment = TextAnchor.MiddleRight;
                achievementToast.color = new Color(.93f, .8f, .64f);
                achievementToast.raycastTarget = false;
                var shadow = achievementToast.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, .85f);
                shadow.effectDistance = new Vector2(1f, -1f);
                RectTransform box = achievementToast.rectTransform;
                box.anchorMin = box.anchorMax = Vector2.right;
                box.pivot = Vector2.right;
                box.anchoredPosition = new Vector2(-32f, 32f);
                box.sizeDelta = new Vector2(330f, 30f);
            }
            achievementToast.text = "Запись в альбоме: " + achievements.Dequeue();
            achievementToast.gameObject.SetActive(true);
            achievementUntil = Time.unscaledTime + 2.8f;
        }

        private void DrawVitals(Health value)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(value.Max));
            // Some challenge rules exceed the twelve cells in the authored prefab.
            if (count > stitches.Length)
            {
                int first = stitches.Length;
                System.Array.Resize(ref stitches, count);
                for (int i = first; i < count; ++i)
                {
                    var copy = Instantiate(stitches[0].transform.parent, stitches[0].transform.parent.parent, false);
                    copy.name = "Pulse cell " + (i + 1);
                    stitches[i] = copy.Find("Fill").GetComponent<Image>();
                }
            }
            float filled = Mathf.Max(0, value.Current);
            // Avoid drawing an extra sliver from floating-point noise after damage or healing.
            float whole = Mathf.Round(filled);
            if (whole > 0f && Mathf.Approximately(filled, whole))
                filled = whole;
            float step = Mathf.Min(30f, 225f / count);
            var plate = (RectTransform)view.healthCount.transform.parent;
            plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, count * step);
            view.healthCount.text = $"{value.Current:0.#} / {value.Max:0.#}";
            for (int i = 0; i < stitches.Length; i++)
            {
                var cell = (RectTransform)stitches[i].transform.parent;
                cell.gameObject.SetActive(i < count);
                if (i >= count) continue;
                cell.anchoredPosition = new Vector2(i * step, -(40 - step) * .5f - i % 2);
                cell.sizeDelta = Vector2.one * (step - 1);
                float fraction = Mathf.Clamp01(filled - i);
                // In Marks.png the paper margin and outline hide small horizontal fills.
                // Clip partial hearts inside the ink, keeping empty and full sprites intact.
                if (fraction > 0f && fraction < 1f)
                    fraction = Mathf.Lerp(.22f, .78f, fraction);
                Image stitch = stitches[i];
                if (!Mathf.Approximately(stitch.fillAmount, fraction))
                    InkPulse.Play(cell, fraction < stitch.fillAmount);
                stitch.fillAmount = fraction;
            }
        }

        private int previousChallengeWave;
        private bool previousBetweenWaves;

        private void DrawRoom()
        {
            Stage02Room room = run.CurrentRoom;
            // Scene transitions can briefly leave the HUD alive without a room.
            if (room == null)
            {
                if (!ReferenceEquals(previousRoom, null))
                {
                    previousRoom = null;
                    view.roomName.text = string.Empty;
                    view.roomState.text = string.Empty;
                }
                return;
            }
            bool unclaimed = run.Floor?.HasUnclaimedReward(run.Floor.Current) == true;
            if (room == previousRoom && run.EnemyCount == previousEnemyCount && previousUnclaimed == unclaimed &&
                previousChallengeWave == room.ChallengeWave && previousBetweenWaves == room.BetweenWaves)
                return;
            previousRoom = room;
            previousEnemyCount = run.EnemyCount;
            previousUnclaimed = unclaimed;
            previousChallengeWave = room.ChallengeWave;
            previousBetweenWaves = room.BetweenWaves;
            view.roomName.text = room.Title;
            bool ordinaryChoice = run.Floor?.Current?.Kind == RoomKind.Choice &&
                run.Floor.CurrentSpecialRoom == ChildhoodIISpecialRoomKind.None;
            view.roomState.text = unclaimed && run.Floor.CurrentSpecialRoom == ChildhoodIISpecialRoomKind.Consolation
                ? "Один подарок на память" : unclaimed && run.Floor.CurrentSpecialRoom == ChildhoodIISpecialRoomKind.Breakdown
                ? "Одна сделка. Можно уйти." : ordinaryChoice && unclaimed ? "Можно взять только один предмет" :
                room.ChallengePending ? (room.WaveCount == 1 ? "Два противника за награду. Дверь закроется." :
                    "Две волны за предмет. Дверь закроется.") :
                room.AmbushPending ? "Засада" :
                room.BetweenWaves ? "Следующая волна" :
                room.WaveCount > 1 && room.ChallengeWave > 0 && previousEnemyCount > 0 ?
                    $"Волна {room.ChallengeWave}/{room.WaveCount} · Врагов: {previousEnemyCount}" :
                room.Boss != null && previousEnemyCount > 0 ? string.Empty :
                previousEnemyCount > 0 ? $"ВРАГИ: {previousEnemyCount}" :
                unclaimed ? "Награда в комнате" : room.HasCombat ? "ЗАЧИЩЕНО" : string.Empty;
            DrawRoomInk(room);
        }

        private void DrawRoomInk(Stage02Room room)
        {
            bool danger = run.EnemyCount > 0 || room.BetweenWaves;
            Color32 ink = danger ? new Color32(136, 44, 43, 255) : new Color32(65, 75, 55, 255);
            view.roomState.color = FloorMapGraphic.SemanticInk(ink, danger);
        }

        private void ApplyHudComfort()
        {
            float value = AccessibilitySettings.HudScale;
            Vector2 size = ((RectTransform)hudArea.parent).rect.size;
            if (value != hudScale || size != hudHostSize)
            {
                hudScale = value;
                hudHostSize = size;
                // Scale the HUD coordinate system, not the canvas, paused menus or input raycasters.
                // Match the visible viewport after scaling so edge anchors stay on screen.
                hudArea.sizeDelta = size * (1f / value - 1f);
                hudArea.localScale = new Vector3(value, value, 1f);
            }

            var mode = AccessibilitySettings.ColorMode;
            if (mode == appliedColorMode) return;
            appliedColorMode = mode;
            map?.RefreshPalette();
            if (run.CurrentRoom != null)
                DrawRoomInk(run.CurrentRoom);
        }

        private void DrawAutoAttack()
        {
            bool armed = run.Player.IsAutoAttackArmed;
            if (armed && autoAttackLabel == null)
            {
                autoAttackLabel = new GameObject("Auto attack status", typeof(RectTransform)).AddComponent<Text>();
                autoAttackLabel.transform.SetParent(hudArea, false);
                autoAttackLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                autoAttackLabel.fontSize = 14;
                autoAttackLabel.fontStyle = FontStyle.Bold;
                autoAttackLabel.alignment = TextAnchor.MiddleLeft;
                autoAttackLabel.color = new Color32(239, 213, 166, 255);
                autoAttackLabel.raycastTarget = false;
                RectTransform box = autoAttackLabel.rectTransform;
                box.anchorMin = box.anchorMax = Vector2.up;
                box.pivot = new Vector2(0f, .5f);
                box.anchoredPosition = new Vector2(158f, -87f);
                box.sizeDelta = new Vector2(128f, 26f);
                var shadow = autoAttackLabel.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(.13f, .06f, .06f, .9f);
            }
            if (armed)
                autoAttackLabel.text = run.Player.HasDeepBreath ? "Вдох" : "Автоатака";
            if (autoAttackLabel != null && autoAttackLabel.gameObject.activeSelf != armed)
                autoAttackLabel.gameObject.SetActive(armed);
        }

        private void LayoutHeader()
        {
            float x = 17f + (run.Player.ActiveItem != null ? ActiveItemHud.HeartInset : 0f);
            if (vitalStrip.anchoredPosition.x != x)
                vitalStrip.anchoredPosition = new Vector2(x, -17f);
        }

        private void LateUpdate()
        {
            if (view == null || hudArea == null || !view.gameplay.activeInHierarchy ||
                !run.PointerCanAim || (map != null && map.Expanded))
            {
                if (chargeRing != null) chargeRing.gameObject.SetActive(false);
                return;
            }
            DrawCharge();
        }

        private void DrawCharge()
        {
            var player = run.Player;
            if (!player) return;
            bool silence = player.BreathCharge <= 0f && player.HasUnsentMessage && (player.UnsentCharge >= 1f || !player.IsScreamHeld);
            float value = silence ? player.UnsentCharge : player.HasDeepBreath ? player.BreathCharge : player.OverdriveCharge;
            bool stored = value <= 0f && player.StoredScreamCharge > 0f;
            bool noise = value <= 0f && !stored && player.WhiteNoiseCharge > 0f;
            if (stored || noise)
                value = stored ? player.StoredScreamCharge : player.WhiteNoiseCharge;

            if (value <= 0f || !TryChargePosition(player, out Vector2 position))
            {
                if (chargeRing != null) chargeRing.gameObject.SetActive(false);
                return;
            }
            if (chargeRing == null)
            {
                chargeRing = new GameObject("Adam circular charge", typeof(RectTransform), typeof(CanvasRenderer))
                    .AddComponent<ScreamChargeRing>();
                chargeRing.raycastTarget = false;
                var rect = chargeRing.rectTransform;
                rect.SetParent(hudArea, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
                rect.sizeDelta = Vector2.one * ScreamChargeRing.Diameter;
            }
            chargeRing.rectTransform.anchoredPosition = position - hudArea.rect.center;
            chargeRing.gameObject.SetActive(true);
            Color32 tint = stored
                ? new Color32(206, 132, 140, 250)
                : noise
                ? (value >= 1f ? new Color32(245, 249, 253, 255) : new Color32(160, 186, 208, 245))
                : silence
                ? (value >= 1f ? new Color32(185, 218, 204, 255) : new Color32(119, 183, 170, 245))
                : (value >= 1f ? new Color32(255, 218, 142, 255) : new Color32(222, 155, 80, 250));
            chargeRing.Draw(value, tint);
        }

        private bool TryChargePosition(PlayerCombat player, out Vector2 position)
        {
            position = default;
            Camera worldCamera = run.MemoryExitCamera;
            if (!worldCamera || !worldCamera.isActiveAndEnabled) return false;
            Canvas canvas = hudArea.GetComponentInParent<Canvas>().rootCanvas;
            if (!canvas) return false;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var controller = player.GetComponent<CharacterController>();
            Vector3 body = controller ? controller.bounds.center : player.transform.position + Vector3.up * .8f;
            Vector3 screenPoint = worldCamera.WorldToScreenPoint(body);
            if (screenPoint.z <= 0f || !worldCamera.pixelRect.Contains(screenPoint)) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hudArea, screenPoint, uiCamera, out Vector2 anchor))
                return false;
            float bodyRadius = controller ? Mathf.Max(controller.bounds.extents.x, controller.bounds.extents.z) : .35f;
            Vector3 edge = worldCamera.WorldToScreenPoint(body + worldCamera.transform.right * bodyRadius);
            float separation = 34f;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hudArea, edge, uiCamera, out Vector2 side))
                separation = Mathf.Clamp(Mathf.Abs(side.x - anchor.x) + 22f, 32f, 57f);
            Rect bounds = hudArea.rect;
            Rect header = Rect.MinMaxRect(bounds.xMin, bounds.yMax - 105f,
                bounds.xMin + Mathf.Max(160f, vitalStrip.anchoredPosition.x + vitalStrip.rect.width), bounds.yMax);
            return ScreamChargeRing.Place(anchor, separation, bounds, header, out position);
        }

        private void DrawDebug()
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            debugView = false;
#endif
            view.debugReadout.transform.parent.gameObject.SetActive(debugView);
            if (!debugView)
                return;
            averageFrame = Mathf.Lerp(averageFrame, Mathf.Max(.0001f, Time.unscaledDeltaTime), .09f);
            if (Time.unscaledTime < nextSample)
                return;
            nextSample = Time.unscaledTime + .28f;
            view.debugReadout.text = run.Player.DebugText + $"  ·  {1f / averageFrame:0} FPS  ·  Врагов {run.EnemyCount}";
        }

        // Match the Russian bestiary without changing encounter identifiers or save data.
        private static string BossName(BossEncounter encounter) => encounter.EncounterId switch
        {
            "puppet_master" => "КУКЛОВОД",
            "other_me" => "ДРУГОЙ Я",
            "uninvited" => "НЕЗВАНЫЙ",
            _ => encounter.EncounterName
        };

        private void DrawBoss(BossEncounter encounter)
        {
            if (bossHealth == null)
                return;
            if (encounter != null)
            {
                bossCaption.text = BossName(encounter);
                bossStamp.sprite = AlbumKit.Mark(BossIndex(encounter.EncounterId));
                bossHealth.SetInk(encounter.EncounterId);
            }
            bool showHealth = encounter != null && !encounter.IntroActive && !encounter.Cleared;
            bossHealth.gameObject.SetActive(showHealth);
            if (showHealth)
                bossHealth.Draw(Mathf.Clamp01(encounter.Health.Current / encounter.Health.Max));
        }

        private void AddBossDisplay()
        {
            bossHealth = new GameObject("Полоса здоровья босса", typeof(RectTransform), typeof(CanvasRenderer))
                .AddComponent<BossHealthGraphic>();
            bossHealth.transform.SetParent(view.gameplay.transform, false);
            bossHealth.raycastTarget = false;
            var bar = bossHealth.rectTransform;
            bar.anchorMin = new Vector2(.29f, 0f);
            bar.anchorMax = new Vector2(.71f, 0f);
            bar.anchoredPosition = new Vector2(0f, 32f);
            bar.sizeDelta = new Vector2(0f, 17f);

            bossCaption = BossLabel(bar, 25, new Vector2(.5f, 1f), new Vector2(0f, 20f));
            bossCaption.text = BigMouthEncounter.DisplayName;
            bossStamp = AlbumKit.Paste(bar, "Boss stamp", AlbumKit.Mark(16), -22, 8, 58, 58, 9);
            bossStamp.rectTransform.anchorMin = bossStamp.rectTransform.anchorMax = new Vector2(0, .5f);
            bossIntro = new BossIntroduction((RectTransform)view.transform);
            bossHealth.gameObject.SetActive(false);
        }

        private Text BossLabel(Transform parent, int size, Vector2 anchor, Vector2 offset)
        {
            var label = new GameObject("Имя босса", typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = AlbumKit.Art.hand;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = new Color32(239, 213, 166, 255);
            label.raycastTarget = false;
            var box = label.rectTransform;
            box.anchorMin = box.anchorMax = anchor;
            box.anchoredPosition = offset;
            box.sizeDelta = new Vector2(410f, size * 1.4f);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.13f, .06f, .06f, .9f);
            shadow.effectDistance = new Vector2(1.35f, -1.35f);
            return label;
        }

        private static float InventoryScrollAxis()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            return GameControls.UsingGamepad ? GameControls.Pad?.rightStick.ReadValue().y ?? 0 :
                keys?.pageUpKey.isPressed == true ? 1 : keys?.pageDownKey.isPressed == true ? -1 : 0;
        }

        private void DrawOverlay()
        {
            bool completed = run.Completed;
            view.overlay.alpha = completed ? run.CompletionFade : run.Dead ? run.DeathFade : 1f;
            bool pausedInRun = run.Paused && !run.Dead && !completed;
            bool settingsOpen = view.settings != null && view.settings.gameObject.activeSelf;
            if (pausedInRun && !settingsOpen)
            {
                view.overlayCard.SetActive(false);
                items?.Show(false, null);
                cardVisible = false;
                pauseJournal ??= new PauseJournalView(view);
                pauseJournal.Show(run, view.settings != null && view.openSettings != null && preferences != null);
                return;
            }
            pauseJournal?.Hide();
            bool showCard = (run.Paused || run.ShowDeath || run.ShowCompletion) &&
                (view.settings == null || !view.settings.gameObject.activeSelf);
            view.overlayCard.SetActive(showCard);
            if (showCard && items == null)
                items = new PauseItemPanel(view);
            items?.Show(showCard, run.Player, run.Floor?.ActiveModifiers ?? FloorModifier.None);
            if (showCard && overlayHint != null)
            {
                string hint = UiNavigation.Hint(run.Paused && !run.Dead);
                if (hint != overlayHint.text) overlayHint.text = hint;
            }
            if (cardVisible == showCard)
                return;
            cardVisible = showCard;
            if (!showCard)
                return;

            ResultSketch(completed);
            view.overlayTitle.text = completed ? (run.DailyRecipe != null ? "Забег дня пройден" :
                run.Challenge != null ? "Испытание пройдено" :
                run.IsDemoCampaign ? "Демоверсия пройдена" : "Забег пройден") :
                run.Dead ? run.ChallengeFailure ?? "Адам погиб" : "Пауза";
            Texture faces = photograph;
            if ((completed || run.Dead) && run.ResultReport != null)
            {
                resultPortrait ??= new AdamDossierPreview();
                faces = resultPortrait.GetTexture(run.ResultReport) ?? photograph;
            }
            view.photograph.texture = faces;
            if (endingSketch) endingSketch.transform.SetAsLastSibling();
            view.photograph.transform.parent.gameObject.SetActive((completed || run.Dead) && faces != null);
            view.resume.gameObject.SetActive(!completed && !run.Dead);
            view.retry.gameObject.SetActive(!run.RankedDaily || completed || run.Dead);
            if (view.openSettings != null)
                view.openSettings.gameObject.SetActive(!completed && !run.Dead && preferences != null);
            if (seedLabel != null)
            {
                seedLabel.gameObject.SetActive(!completed && !run.Dead);
                seedLabel.text = (run.DailyHeading != null ? run.DailyHeading + " · " :
                    run.Challenge == null ? DifficultyMenuView.Name(run.Difficulty) + " · " : "") +
                    $"Сид: {run.CampaignSeed}";
                if (run.Player.Coins > 0)
                    seedLabel.text += $" · Монеты: {run.Player.Coins}";
            }
            if (seedLabel != null && (completed || run.Dead && run.ResultReport != null))
            {
                if (completionLabel == null)
                {
                    completionLabel = Instantiate(seedLabel, view.overlayCard.transform, false);
                    completionLabel.name = "Floor completion summary";
                    completionLabel.transform.SetSiblingIndex(seedLabel.transform.GetSiblingIndex() + 1);
                    completionLabel.supportRichText = false;
                    completionLabel.fontSize = 15;
                    completionLabel.resizeTextForBestFit = true;
                    completionLabel.resizeTextMinSize = 12;
                    completionLabel.resizeTextMaxSize = 15;
                }
                completionLabel.GetComponent<LayoutElement>().preferredHeight = run.ResultReport != null ? 98f : 59f;
                string summary = run.ResultReport != null ?
                    RunReportPresentation.Summary(run.ResultReport, run.ResultReward) : run.CompletionSummary;
                completionLabel.text = run.Challenge == null
                    ? DifficultyMenuView.Name(run.Difficulty) + "\n" + summary : summary;
                completionLabel.gameObject.SetActive(true);
            }
            else if (completionLabel != null)
                completionLabel.gameObject.SetActive(false);

            view.retryLabel.text = run.DailyRecipe != null
                ? "Повтор вне зачёта" : completed ? "Новый забег" : "Начать заново";
            DrawEnding(completed);
            EventSystem.current?.SetSelectedGameObject(OverlayFirst().gameObject);
        }

        private void DrawEnding(bool completed)
        {
            if (chapterLabel != null)
                chapterLabel.text = completed ? $"FAMILY PORTRAIT · {run.FloorTitle}" : run.FloorTitle;
            if (!completed || !run.IsDemoCampaign || run.Challenge != null)
            {
                if (endingNote != null)
                    endingNote.gameObject.SetActive(false);
                return;
            }

            if (endingNote == null)
            {
                endingNote = new GameObject("Demo completion note", typeof(RectTransform), typeof(LayoutElement))
                    .AddComponent<Text>();
                endingNote.transform.SetParent(view.overlayCard.transform, false);
                endingNote.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                endingNote.fontSize = 14;
                endingNote.alignment = TextAnchor.MiddleCenter;
                endingNote.color = MenuPaper.Muted;
                endingNote.raycastTarget = false;
                endingNote.GetComponent<LayoutElement>().preferredHeight = 24f;
                endingNote.text = "Спасибо, что сыграли в закрытую демоверсию.";
            }
            endingNote.gameObject.SetActive(true);

            int row = 0;
            view.overlayTitle.transform.SetSiblingIndex(row++);
            if (chapterLabel != null)
                chapterLabel.transform.SetSiblingIndex(row++);
            view.overlayCard.transform.Find("Divider")?.SetSiblingIndex(row++);
            view.photograph.transform.parent.SetSiblingIndex(row++);
            if (completionLabel != null)
                completionLabel.transform.SetSiblingIndex(row++);
            endingNote.transform.SetSiblingIndex(row++);
            view.menu.transform.SetSiblingIndex(row++);
            view.retry.transform.SetSiblingIndex(row);
            MenuPaper.Button(view.menu, view.menu.GetComponentInChildren<Text>(true), true);
            MenuPaper.Button(view.retry, view.retryLabel);

            // The authored pause controls are disabled at this point. Only these two actions remain.
            MenuPaper.Link(view.retry, up: view.menu, down: view.menu);
            MenuPaper.Link(view.menu, up: view.retry, down: view.retry);
        }

        private Selectable OverlayFirst() => run.Completed ? view.menu : run.Dead ? view.retry : view.resume;

        private void MakeDifficultyBadge()
        {
            var badge = new GameObject("Run difficulty badge", typeof(RectTransform)).AddComponent<Image>();
            badge.transform.SetParent(view.gameplay.transform, false);
            difficultyBadge = badge.gameObject;
            difficultyBadge.SetActive(false);
            var anchor = badge.rectTransform;
            anchor.anchorMin = anchor.anchorMax = anchor.pivot = Vector2.one;
            // Sit left of the room tab, not on top of the map below it.
            anchor.anchoredPosition = new Vector2(-270f, -23f);
            anchor.sizeDelta = new Vector2(82f, 27f);
            badge.sprite = view.roomName.transform.parent.GetComponent<Image>()?.sprite;
            bool hard = run.Difficulty == RunDifficulty.Hard;
            badge.color = hard ? new Color32(193, 139, 103, 250) : new Color32(209, 185, 143, 242);
            badge.raycastTarget = false;
            var caption = new GameObject("Run difficulty", typeof(RectTransform)).AddComponent<Text>();
            caption.transform.SetParent(badge.transform, false);
            var frame = caption.rectTransform;
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.offsetMin = frame.offsetMax = Vector2.zero;
            caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption.fontSize = 15;
            caption.fontStyle = hard ? FontStyle.Bold : FontStyle.Normal;
            caption.alignment = TextAnchor.MiddleCenter;
            caption.color = hard ? new Color32(83, 24, 21, 255) : new Color32(76, 57, 34, 255);
            caption.raycastTarget = false;
            caption.text = DifficultyMenuView.Name(run.Difficulty);
        }

        private void MakeChallengeStatus()
        {
            challengeStatus = new GameObject("Challenge title and timer", typeof(RectTransform)).AddComponent<Text>();
            challengeStatus.transform.SetParent(view.gameplay.transform, false);
            var rect = challengeStatus.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
            rect.pivot = new Vector2(.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 85f);
            rect.sizeDelta = new Vector2(435f, 29f);
            challengeStatus.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            challengeStatus.fontSize = 17;
            challengeStatus.alignment = TextAnchor.MiddleCenter;
            challengeStatus.color = new Color32(231, 211, 171, 235);
            challengeStatus.raycastTarget = false;
            challengeStatus.text = run.RunModeStatus;
        }

        private void MakeOverlayHint()
        {
            overlayHint = new GameObject("Подсказки паузы", typeof(RectTransform), typeof(LayoutElement)).AddComponent<Text>();
            overlayHint.transform.SetParent(view.overlayCard.transform, false);
            overlayHint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            overlayHint.fontSize = 13;
            overlayHint.alignment = TextAnchor.MiddleCenter;
            overlayHint.color = new Color32(102, 80, 67, 255);
            overlayHint.raycastTarget = false;
            overlayHint.resizeTextForBestFit = true;
            overlayHint.resizeTextMinSize = 10;
            overlayHint.resizeTextMaxSize = 13;
            overlayHint.GetComponent<LayoutElement>().preferredHeight = 22f;
        }

        private void AddFloorDisplay()
        {
            var roomTab = (RectTransform)view.roomName.transform.parent;
            roomTab.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 236f);
            view.roomName.resizeTextForBestFit = true;
            view.roomName.resizeTextMinSize = 12;
            view.roomName.resizeTextMaxSize = view.roomName.fontSize;

            map = new GameObject("Floor map", typeof(RectTransform), typeof(CanvasRenderer))
                .AddComponent<FloorMapGraphic>();
            map.transform.SetParent(view.gameplay.transform, false);
            map.Bind(run.Floor, view.roomName.font, run.IsSecondFloor || run.IsThirdFloor ? run.FloorTitle : null);

            seedLabel = new GameObject("Run seed", typeof(RectTransform), typeof(LayoutElement)).AddComponent<Text>();
            seedLabel.transform.SetParent(view.overlayCard.transform, false);
            seedLabel.transform.SetSiblingIndex(3);
            seedLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            seedLabel.fontSize = 14;
            seedLabel.resizeTextForBestFit = true;
            seedLabel.resizeTextMinSize = 11;
            seedLabel.resizeTextMaxSize = 14;
            seedLabel.color = new Color32(102, 80, 67, 255);
            seedLabel.alignment = TextAnchor.MiddleCenter;
            seedLabel.raycastTarget = false;
            seedLabel.GetComponent<LayoutElement>().preferredHeight = 24f;
            seedLabel.text = $"Сид: {run.CampaignSeed}";
        }

        private void OpenSettings()
        {
            if (!run.Paused)
                return;
            view.overlayCard.SetActive(false);
            pauseJournal?.Hide();
            items?.Show(false, null);
            cardVisible = false;
            view.settings.Open(preferences);
        }

        public bool CloseSettings()
        {
            if (AccessibilitySettingsPanel.TryClose() || ControlSettingsPanel.IsCapturing || ControlSettingsPanel.TryClose())
                return true;
            if (view == null || view.settings == null || !view.settings.Close())
                return false;
            if (isActiveAndEnabled && run.Paused)
            {
                DrawOverlay();
                var target = pauseJournal?.Settings;
                if (target != null && target.IsActive())
                    EventSystem.current?.SetSelectedGameObject(target.gameObject);
                else if (view.openSettings != null && view.openSettings.IsActive())
                    EventSystem.current?.SetSelectedGameObject(view.openSettings.gameObject);
            }
            return true;
        }

        private static void Act(System.Action action)
        {
            Stage02Audio.Active?.PlayUi();
            action();
        }
    }

    // Only the offscreen exit needs a pointer. In reach, use the normal
    // interaction prompt with its current binding and destination.
    internal sealed class MemoryExitGuidance
    {
        private static readonly Color Warm = new Color32(252, 225, 175, 255);
        private static readonly Vector2 CardSize = new(72f, 28f);
        private readonly RectTransform area, card, arrow;
        private readonly Canvas parentCanvas;
        private Camera worldCamera;

        internal MemoryExitGuidance(RectTransform area)
        {
            this.area = area;
            var canvas = area.GetComponentInParent<Canvas>();
            parentCanvas = canvas != null ? canvas.rootCanvas : null;
            card = Box(area, "Memory exit · guidance", CardSize, Vector2.zero);
            Font regular = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font hand = AlbumKit.Art.hand != null ? AlbumKit.Art.hand : regular;
            var title = Label(card, "Destination", hand, 22, Warm, Vector2.zero, CardSize);
            title.text = "Выход";
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .9f);
            shadow.effectDistance = new Vector2(1f, -2f);
            arrow = Box(card, "Direction", new Vector2(17f, 13f), new Vector2(0, -31f));
            Fill(Box(arrow, "Left stroke", new Vector2(10, 2.7f), new Vector2(-3.3f, 0), -42f), Warm);
            Fill(Box(arrow, "Right stroke", new Vector2(10, 2.7f), new Vector2(3.3f, 0), 42f), Warm);
            card.gameObject.SetActive(false);
        }

        internal void Draw(Stage02Run run, bool mapExpanded)
        {
            bool show = PositionPointer(run, mapExpanded);
            if (card.gameObject.activeSelf != show) card.gameObject.SetActive(show);
        }

        private bool PositionPointer(Stage02Run run, bool mapExpanded)
        {
            var boss = run.CurrentRoom?.Boss;
            var exit = boss?.MemoryExit;
            if (mapExpanded || !run.PointerCanAim || boss == null || !boss.Cleared || boss.NearExit ||
                exit == null || !exit.isActiveAndEnabled)
                return false;
            if (!worldCamera) worldCamera = run.MemoryExitCamera;
            if (!worldCamera || !parentCanvas) return false;

            Vector3 screenPoint = worldCamera.WorldToScreenPoint(exit.GuidanceAnchor);
            if (screenPoint.z <= 0f || worldCamera.pixelRect.Contains(screenPoint)) return false;
            Camera uiCamera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, uiCamera, out Vector2 point))
                return false;

            Vector2 size = area.rect.size;
            if (size.x < CardSize.x + 48f || size.y < CardSize.y + 100f) return false;
            Vector2 placement = Place(point, area.rect);
            // RectTransform anchoring is relative to the parent's centre;
            // screen conversion uses the parent's local pivot.
            card.anchoredPosition = placement - area.rect.center;
            Vector2 direction = point - placement;
            if (direction.sqrMagnitude < 1f) direction = Vector2.down;
            direction.Normalize();
            float edge = Mathf.Min(CardSize.x * .5f / Mathf.Max(.001f, Mathf.Abs(direction.x)),
                CardSize.y * .5f / Mathf.Max(.001f, Mathf.Abs(direction.y)));
            arrow.anchoredPosition = direction * (edge + 7f);
            arrow.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.down, direction));

            return true;
        }

        internal static Vector2 Place(Vector2 target, Rect rect)
        {
            float halfW = CardSize.x * .5f, halfH = CardSize.y * .5f;
            float left = rect.xMin + halfW + 19f, right = rect.xMax - halfW - 19f;
            float bottom = rect.yMin + halfH + 19f;
            // Keep the central upper area available for the exit cue. When the
            // tracking camera leaves the exit outside view, retain the pointer.
            float top = rect.yMax - halfH - 19f;
            float x = Mathf.Clamp(target.x, left, right);
            if (target.y >= rect.yMax)
            {
                float margin = Mathf.Min(rect.width * .42f, 245f + halfW);
                x = Mathf.Clamp(x, rect.xMin + margin, rect.xMax - margin);
            }
            else if (x + halfW > rect.xMax - 245f || x - halfW < rect.xMin + 235f)
                top -= Mathf.Min(rect.height * .35f, 210f);
            return new Vector2(x, Mathf.Clamp(target.y, bottom, top));
        }

        private static RectTransform Box(Transform parent, string name, Vector2 size, Vector2 position, float angle = 0f)
        {
            var box = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = Vector2.one * .5f;
            box.sizeDelta = size;
            box.anchoredPosition = position;
            box.localRotation = Quaternion.Euler(0, 0, angle);
            return box;
        }

        private static void Fill(RectTransform box, Color color)
        {
            var image = box.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static Text Label(Transform parent, string name, Font font, int size, Color color, Vector2 position, Vector2 dimensions)
        {
            var text = Box(parent, name, dimensions, position).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
            return text;
        }
    }
}

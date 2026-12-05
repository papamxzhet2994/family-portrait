using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class Stage02Hud : MonoBehaviour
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
        private Color pulseColor;
        private bool cardVisible;
        private Image[] stitches;
        private FloorMapGraphic map;
        private Text seedLabel;

        private void Awake()
        {
            view = Instantiate(viewPrefab, transform, false);
            pulseColor = view.pulseAccent.color;
            stitches = new Image[view.pulseFill.Length];
            for (int i = 0; i < stitches.Length; i++)
                stitches[i] = view.pulseFill[i].GetComponent<Image>();
            view.photograph.texture = photograph;
            if (run.Floor != null)
                AddFloorDisplay();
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
            health = run.Health;
            if (health == null)
                return;
            health.Changed += DrawVitals;
            DrawVitals(health);
        }

        private void OnDisable()
        {
            if (health != null)
                health.Changed -= DrawVitals;
            CloseSettings();
        }

        public void Announce(string title, string body, float seconds)
        {
            view.noticeTitle.text = title;
            view.noticeDetail.text = body;
            view.noticeDetail.gameObject.SetActive(!string.IsNullOrEmpty(body));
            noticeDuration = seconds;
            until = Time.time + seconds;
        }

        private void Update()
        {
            if (Keyboard.current?.f3Key.wasPressedThisFrame == true)
                debugView = !debugView;

            bool covered = run.Paused || run.Dead;
            view.gameplay.SetActive(!covered);
            if (covered)
            {
                view.overlay.gameObject.SetActive(true);
                DrawOverlay();
                return;
            }

            if (view.overlay.gameObject.activeSelf)
            {
                view.overlay.gameObject.SetActive(false);
                EventSystem.current?.SetSelectedGameObject(null);
                cardVisible = false;
            }
            if (map != null && (Keyboard.current?.tabKey.wasPressedThisFrame == true ||
                Gamepad.current?.selectButton.wasPressedThisFrame == true))
                map.ToggleSize();

            view.itemSlot.SetActive(run.Player.Overloaded);
            view.pulseAccent.color = health.Invulnerable ? Color.Lerp(pulseColor, Color.white, .45f) : pulseColor;
            bool canTake = run.CanTakeItem;
            view.pickupPrompt.SetActive(canTake);
            if (canTake && view.pickupKey != null)
                view.pickupKey.text = run.UsingGamepad ? "A / ×" : "E";
            DrawRoom();
            DrawNotice();
            DrawDebug();
        }

        private void DrawVitals(Health value)
        {
            int count = Mathf.Clamp(Mathf.CeilToInt(value.Max), 1, view.pulseFill.Length);
            float filled = value.Max > 0 ? value.Current / value.Max * count : 0;
            var plate = (RectTransform)view.healthCount.transform.parent;
            plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(170f, 26f + count * 20f));
            view.healthCount.text = $"{value.Current:0.#} / {value.Max:0.#}";
            for (int i = 0; i < view.pulseFill.Length; i++)
            {
                RectTransform fill = view.pulseFill[i];
                fill.parent.gameObject.SetActive(i < count);
                float fraction = Mathf.Clamp01(filled - i);
                Image stitch = stitches[i];
                if (stitch != null && stitch.type == Image.Type.Filled && stitch.sprite != null)
                    stitch.fillAmount = fraction;
                else
                    fill.anchorMax = new Vector2(fraction, 1f);
            }
        }

        private void DrawRoom()
        {
            Stage02Room room = run.CurrentRoom;
            if (room == previousRoom && run.EnemyCount == previousEnemyCount)
                return;
            previousRoom = room;
            previousEnemyCount = run.EnemyCount;
            view.roomName.text = room.Title;
            view.roomState.text = previousEnemyCount > 0 ? $"УГРОЗЫ  {previousEnemyCount:00}" :
                room.HasCombat ? "ЗАЧИЩЕНО" : "МОЖНО ВЫДОХНУТЬ";
            view.roomState.color = previousEnemyCount > 0
                ? new Color32(136, 44, 43, 255)
                : new Color32(65, 75, 55, 255);
        }

        private void DrawNotice()
        {
            float left = until - Time.time;
            view.notice.gameObject.SetActive(left > 0f);
            if (left > 0f)
                view.notice.alpha = Mathf.Min(Mathf.Clamp01((noticeDuration - left) * 7f), Mathf.Clamp01(left * 3f));
        }

        private void DrawDebug()
        {
            view.debugReadout.transform.parent.gameObject.SetActive(debugView);
            if (!debugView)
                return;
            averageFrame = Mathf.Lerp(averageFrame, Mathf.Max(.0001f, Time.unscaledDeltaTime), .09f);
            if (Time.unscaledTime < nextSample)
                return;
            nextSample = Time.unscaledTime + .28f;
            view.debugReadout.text = run.Player.DebugText + $"  ·  {1f / averageFrame:0} FPS  ·  Врагов {run.EnemyCount}";
        }

        private void DrawOverlay()
        {
            view.overlay.alpha = run.Dead ? run.DeathFade : 1f;
            bool showCard = (run.Paused || run.ShowDeath) &&
                (view.settings == null || !view.settings.gameObject.activeSelf);
            view.overlayCard.SetActive(showCard);
            if (cardVisible == showCard)
                return;
            cardVisible = showCard;
            if (!showCard)
                return;

            view.overlayTitle.text = run.Dead ? "Запись оборвалась" : "Запись на паузе";
            view.photograph.transform.parent.gameObject.SetActive(run.Dead && photograph != null);
            view.resume.gameObject.SetActive(!run.Dead);
            if (view.openSettings != null)
                view.openSettings.gameObject.SetActive(!run.Dead && preferences != null);
            if (seedLabel != null)
                seedLabel.gameObject.SetActive(!run.Dead);
            view.retryLabel.text = "Начать заново";
            EventSystem.current?.SetSelectedGameObject(run.Dead ? view.retry.gameObject : view.resume.gameObject);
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
            map.Bind(run.Floor, view.roomName.font);

            seedLabel = new GameObject("Run seed", typeof(RectTransform), typeof(LayoutElement)).AddComponent<Text>();
            seedLabel.transform.SetParent(view.overlayCard.transform, false);
            seedLabel.transform.SetSiblingIndex(3);
            seedLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            seedLabel.fontSize = 14;
            seedLabel.color = new Color32(102, 80, 67, 255);
            seedLabel.alignment = TextAnchor.MiddleCenter;
            seedLabel.raycastTarget = false;
            seedLabel.GetComponent<LayoutElement>().preferredHeight = 24f;
            seedLabel.text = $"Номер записи  /  {run.Floor.Layout.Seed}";
        }

        private void OpenSettings()
        {
            if (!run.Paused)
                return;
            view.overlayCard.SetActive(false);
            cardVisible = false;
            view.settings.Open(preferences);
        }

        public bool CloseSettings()
        {
            if (view == null || view.settings == null || !view.settings.Close())
                return false;
            if (isActiveAndEnabled && run.Paused)
            {
                DrawOverlay();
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
}

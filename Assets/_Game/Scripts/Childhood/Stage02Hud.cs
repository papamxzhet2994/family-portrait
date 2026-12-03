using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class Stage02Hud : MonoBehaviour
    {
        [SerializeField] private Stage02Run run;
        [SerializeField] private Texture2D photograph;
        [SerializeField] private bool debugView;
        [SerializeField] private Stage02HudView viewPrefab;

        private Stage02HudView view;
        private Health health;
        private float until, noticeDuration, nextSample;
        private float averageFrame = 1f / 60f;
        private Stage02Room previousRoom;
        private int previousEnemyCount = -1;
        private Color pulseColor;

        private void Awake()
        {
            view = Instantiate(viewPrefab, transform, false);
            pulseColor = view.pulseAccent.color;
            view.photograph.texture = photograph;
            view.resume.onClick.AddListener(() => run.SetPaused(false));
            view.retry.onClick.AddListener(run.Restart);
            view.menu.onClick.AddListener(run.ReturnToMenu);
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
            view.overlay.gameObject.SetActive(covered);
            if (covered)
            {
                DrawOverlay();
                return;
            }

            view.itemSlot.SetActive(run.Player.Overloaded);
            view.pulseAccent.color = health.Invulnerable ? Color.Lerp(pulseColor, Color.white, .45f) : pulseColor;
            view.pickupPrompt.SetActive(run.CanTakeItem);
            DrawRoom();
            DrawNotice();
            DrawDebug();
        }

        private void DrawVitals(Health value)
        {
            int count = Mathf.Clamp(Mathf.CeilToInt(value.Max), 1, view.pulseFill.Length);
            float filled = value.Current / value.Max * count;
            var plate = (RectTransform)view.healthCount.transform.parent;
            plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(170f, 26f + count * 20f));
            view.healthCount.text = $"{value.Current:0.#} / {value.Max:0.#}";
            for (int i = 0; i < view.pulseFill.Length; i++)
            {
                RectTransform fill = view.pulseFill[i];
                fill.parent.gameObject.SetActive(i < count);
                fill.anchorMax = new Vector2(Mathf.Clamp01(filled - i), 1f);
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
                room.HasCombat ? "ЗАЧИЩЕНО" : "БЕЗОПАСНАЯ ЗОНА";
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
            view.overlayCard.SetActive(run.Paused || run.ShowDeath);
            view.overlayTitle.text = run.Dead ? "ГОЛОС СТИХ" : "ПАУЗА";
            view.photograph.transform.parent.gameObject.SetActive(run.Dead && photograph != null);
            view.resume.gameObject.SetActive(!run.Dead);
            view.retryLabel.text = run.Dead ? "Начать заново  [Enter]" : "Начать заново";
        }
    }
}

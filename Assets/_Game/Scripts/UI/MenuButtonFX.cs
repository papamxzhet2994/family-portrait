using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    /// <summary>
    /// Hover / selection animation for a main-menu button. Mouse hover moves the selection,
    /// so mouse and gamepad share one highlighted state. Does not touch MainMenuController.
    /// Set the Button's Transition to None, otherwise it fights this script over colors.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Selectable))]
    public sealed class MenuButtonFX : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler,
        IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        [Header("Parts")]
        [SerializeField] private Graphic background;
        [SerializeField] private Graphic accent;
        [SerializeField] private Graphic caption;

        [Header("Motion")]
        [SerializeField, Min(0.01f)] private float duration = 0.22f;
        [SerializeField] private float captionShift = 22f;
        [SerializeField, Range(0.05f, 1f)] private float idleAccentHeight = 0.3f;
        [SerializeField, Min(1f)] private float activeAccentWidth = 1.6f;

        [Header("Colors")]
        [SerializeField] private Color backgroundIdle = new Color(0.07f, 0.06f, 0.05f, 0f);
        [SerializeField] private Color backgroundActive = new Color(0.07f, 0.06f, 0.05f, 0.72f);
        [SerializeField] private Color captionIdle = new Color(0.93f, 0.87f, 0.76f, 0.62f);
        [SerializeField] private Color captionActive = new Color(0.96f, 0.91f, 0.80f, 1f);
        [SerializeField] private Color accentIdle = new Color(0.80f, 0.30f, 0.20f, 0.55f);
        [SerializeField] private Color accentActive = new Color(0.88f, 0.35f, 0.22f, 1f);

        [Header("Sound (optional)")]
        [SerializeField] private AudioSource hoverSource;
        [SerializeField] private AudioClip hoverClip;
        [SerializeField, Range(0f, 1f)] private float hoverGain = .3f;

        private Selectable selectable;
        private RectTransform accentRect;
        private RectTransform captionRect;
        private Vector2 captionBase;
        private float amount;
        private float pressAmount, submitUntil;
        private bool pointerDown;
        private bool highlighted;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            accentRect = accent != null ? accent.rectTransform : null;
            captionRect = caption != null ? caption.rectTransform : null;
            if (captionRect != null)
                captionBase = captionRect.anchoredPosition;
        }

        private void OnEnable()
        {
            highlighted = EventSystem.current != null &&
                          EventSystem.current.currentSelectedGameObject == gameObject;
            amount = highlighted ? 1f : 0f;
            pointerDown = false;
            pressAmount = submitUntil = 0f;
            Apply();
        }

        private void Update()
        {
            float target = highlighted ? 1f : 0f;
            bool pressed = pointerDown || Time.unscaledTime < submitUntil;
            float pressTarget = pressed ? 1f : 0f;
            if (Mathf.Approximately(amount, target) && Mathf.Approximately(pressAmount, pressTarget))
                return;

            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime / duration);
            pressAmount = Mathf.MoveTowards(pressAmount, pressTarget, Time.unscaledDeltaTime * 18f);
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!selectable.IsInteractable() || EventSystem.current == null)
                return;

            if (EventSystem.current.currentSelectedGameObject != gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject, eventData);
        }

        public void OnSelect(BaseEventData eventData)
        {
            highlighted = true;
            // Skip the sound for the automatic selection right after the scene loads.
            if (hoverSource != null && hoverClip != null && Time.timeSinceLevelLoad > 0.5f)
                hoverSource.PlayOneShot(hoverClip, hoverGain);
        }

        public void OnDeselect(BaseEventData eventData) => highlighted = false;

        public void OnPointerDown(PointerEventData eventData) =>
            pointerDown = selectable.IsInteractable() && eventData.button == PointerEventData.InputButton.Left;

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                pointerDown = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (selectable.IsInteractable())
                submitUntil = Time.unscaledTime + .12f;
        }

        private void Apply()
        {
            float e = amount * amount * (3f - 2f * amount);

            if (background != null)
                background.color = Color.Lerp(Color.Lerp(backgroundIdle, backgroundActive, e),
                    new Color(backgroundActive.r * .72f, backgroundActive.g * .68f,
                        backgroundActive.b * .64f, Mathf.Min(1f, backgroundActive.a + .18f)), pressAmount);
            if (caption != null)
                caption.color = Color.Lerp(captionIdle, captionActive, e);
            if (accent != null)
                accent.color = Color.Lerp(accentIdle, accentActive, e);
            if (accentRect != null)
                accentRect.localScale = new Vector3(
                    Mathf.Lerp(1f, activeAccentWidth, e),
                    Mathf.Lerp(idleAccentHeight, 1f, e),
                    1f);
            if (captionRect != null)
                captionRect.anchoredPosition = captionBase + new Vector2(captionShift * e - 5f * pressAmount, 0f);
        }

        // Called by the editor when the component is added: wires the parts by name.
        private void Reset()
        {
            background = GetComponent<Graphic>();
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith("Inset"))
                    accent = child.GetComponent<Graphic>();
                else if (child.name.StartsWith("Caption"))
                    caption = child.GetComponent<Graphic>();
            }

            GetComponent<Selectable>().transition = Selectable.Transition.None;
        }
    }
}

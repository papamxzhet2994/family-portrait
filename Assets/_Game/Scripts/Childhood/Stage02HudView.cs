using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas))]
    public sealed class Stage02HudView : MonoBehaviour
    {
        [SerializeField] internal GameObject gameplay;
        [SerializeField] internal Text healthCount;
        [SerializeField] internal Image pulseAccent;
        [SerializeField] internal RectTransform[] pulseFill;
        [SerializeField] internal GameObject itemSlot;
        [SerializeField] internal Text roomName;
        [SerializeField] internal Text roomState;
        [SerializeField] internal GameObject pickupPrompt;
        [SerializeField] internal Text pickupKey;
        [SerializeField] internal CanvasGroup notice;
        [SerializeField] internal Text noticeTitle;
        [SerializeField] internal Text noticeDetail;
        [SerializeField] internal Text debugReadout;

        [SerializeField] internal CanvasGroup overlay;
        [SerializeField] internal GameObject overlayCard;
        [SerializeField] internal Text overlayTitle;
        [SerializeField] internal RawImage photograph;
        [SerializeField] internal Button resume;
        [SerializeField] internal Button retry;
        [SerializeField] internal Button menu;
        [SerializeField] internal Text retryLabel;
        [SerializeField] internal Button openSettings;
        [SerializeField] internal Stage02SettingsPanel settings;
    }
}

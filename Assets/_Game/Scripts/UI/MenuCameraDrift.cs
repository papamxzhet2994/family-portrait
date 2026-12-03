using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.UI
{
    /// <summary>
    /// Puts depth between the overlay UI and the 3D background: the camera slightly follows the mouse
    /// and slowly "breathes" even when there is no mouse (gamepad).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float yawDegrees = 2.2f;
        [SerializeField, Min(0f)] private float pitchDegrees = 1.2f;
        [SerializeField, Min(0f)] private float shiftMeters = 0.06f;
        [SerializeField, Min(0f)] private float breathDegrees = 0.25f;
        [SerializeField, Min(0.1f)] private float follow = 3.5f;

        private Vector3 basePosition;
        private Quaternion baseRotation;
        private Vector2 smoothed;

        private void Awake()
        {
            basePosition = transform.localPosition;
            baseRotation = transform.localRotation;
        }

        private void Update()
        {
            Vector2 target = Vector2.zero;
            Mouse mouse = Mouse.current;
            if (mouse != null && Screen.width > 0 && Screen.height > 0)
            {
                Vector2 p = mouse.position.ReadValue();
                target.x = Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f);
                target.y = Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f);
            }

            smoothed = Vector2.Lerp(smoothed, target, 1f - Mathf.Exp(-follow * Time.unscaledDeltaTime));

            float t = Time.unscaledTime;
            float breathYaw = Mathf.Sin(t * 0.31f) * breathDegrees;
            float breathPitch = Mathf.Sin(t * 0.23f + 1.7f) * breathDegrees * 0.7f;

            transform.localRotation = baseRotation * Quaternion.Euler(
                -smoothed.y * pitchDegrees + breathPitch,
                smoothed.x * yawDegrees + breathYaw,
                0f);
            transform.localPosition = basePosition +
                baseRotation * new Vector3(smoothed.x * shiftMeters, smoothed.y * shiftMeters, 0f);
        }
    }
}

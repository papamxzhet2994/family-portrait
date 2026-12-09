using UnityEngine;

namespace FamilyPortrait.Environment
{
    // One small cosmetic source per selected room. Never touches colliders, combat or the camera.
    [DisallowMultipleComponent]
    public sealed class ChildhoodIIRoomMotion : MonoBehaviour
    {
        [SerializeField] private Transform movingDetail;
        [SerializeField] private Vector3 swingEuler = new(0f, 0f, 2.4f);
        [SerializeField] private float swingSeconds = 3.2f;
        [SerializeField] private AudioSource localSource;
        [SerializeField] private float cuePeriod = 9f;
        private Quaternion rest;
        private float timeInRoom, nextCue;
        private int sequence;

        private void Awake()
        {
            if (movingDetail != null)
                rest = movingDetail.localRotation;
        }

        private void OnEnable()
        {
            timeInRoom = 0f;
            nextCue = 1.25f;
            sequence = 0;
        }

        private void OnDisable()
        {
            if (movingDetail != null)
                movingDetail.localRotation = rest;
            if (localSource != null)
                localSource.Stop();
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;
            timeInRoom += delta;
            if (movingDetail != null)
            {
                float phase = timeInRoom * (2f * Mathf.PI / Mathf.Max(.25f, swingSeconds));
                movingDetail.localRotation = rest * Quaternion.Euler(swingEuler * Mathf.Sin(phase));
            }
            if (localSource == null || localSource.clip == null || timeInRoom < nextCue)
                return;
            localSource.Play();
            nextCue += Mathf.Max(1f, cuePeriod) + (sequence++ % 3) * .41f;
        }
    }
}
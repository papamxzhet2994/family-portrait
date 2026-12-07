using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent]
    public sealed class ChildhoodTelevision : MonoBehaviour
    {
        [SerializeField] private GameObject picture;
        [SerializeField] private Light spill;
        [SerializeField] private AudioClip switchClick;
        [SerializeField, Min(.1f)] private float reach = 1.95f;

        public bool IsOn { get; private set; }
        internal string ActionLabel => IsOn ? "Выключить ТВ" : "Включить ТВ";

        internal bool InRange(Vector3 position, out float distance)
        {
            Vector3 offset = Vector3.ProjectOnPlane(position - transform.position, Vector3.up);
            distance = offset.sqrMagnitude;
            // Face is local -Z; allow access from the sides, not through the back or the wall.
            return isActiveAndEnabled && picture != null && distance <= reach * reach &&
                Vector3.Dot(offset, transform.forward) <= .12f;
        }

        internal void Toggle()
        {
            RestoreCheckpointState(!IsOn);
            Stage02Audio.Active?.PlayPropCue(switchClick, transform.position);
        }

        internal void RestoreCheckpointState(bool value)
        {
            IsOn = value;
            if (picture != null)
                picture.SetActive(value);
            if (spill != null)
                spill.enabled = value;
        }
    }
}
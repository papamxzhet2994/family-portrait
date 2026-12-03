using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class BrokenMicrophone : MonoBehaviour
    {
        [SerializeField, Min(.5f)] private float interactionRadius = 1.4f;
        [SerializeField] private Transform visual;
        private Vector3 restPosition;
        private Quaternion restRotation;

        private void Awake()
        {
            if (visual == null)
                return;
            restPosition = visual.localPosition;
            restRotation = visual.localRotation;
        }

        private void Update()
        {
            if (visual == null)
                return;
            visual.localPosition = restPosition + Vector3.up * (.045f * Mathf.Sin(Time.time * 2.5f));
            visual.localRotation = restRotation * Quaternion.Euler(0f, Time.time * 19f, 0f);
        }

        public bool InRange(Transform actor)
        {
            if (!gameObject.activeInHierarchy)
                return false;
            Vector3 delta = actor.position - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= interactionRadius * interactionRadius;
        }

        public bool Take(PlayerCombat player)
        {
            if (!InRange(player.transform) || player.Overloaded)
                return false;
            player.EquipBrokenMicrophone();
            Stage02Audio.Active?.PlayPickup(transform.position);
            gameObject.SetActive(false);
            return true;
        }
    }
}

using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public abstract class RunPickup : MonoBehaviour
    {
        [SerializeField, Min(.5f)] private float interactionRadius = 1.4f;
        [SerializeField] private Transform visual;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float arrivedAt;

        protected float PresentationAge => Mathf.Max(0f, Time.time - arrivedAt);

        public abstract string ItemName { get; }
        public abstract string Effect { get; }
        public virtual Sprite Icon => null;

        protected virtual void Awake()
        {
            if (visual == null)
                return;
            restPosition = visual.localPosition;
            restRotation = visual.localRotation;
        }

        protected virtual void OnEnable() => arrivedAt = Time.time;

        protected virtual void Update()
        {
            if (visual == null)
                return;
            visual.localPosition = restPosition + Vector3.up *
                (.045f * Mathf.Sin(Time.time * 2.5f) + RoomInteractionAccent.ArrivalOffset(PresentationAge, .09f));
            visual.localRotation = restRotation * Quaternion.Euler(0f, Time.time * 19f, 0f);
        }

        internal static bool Within(Transform actor, Vector3 point, float radius)
        {
            Vector3 delta = actor.position - point;
            delta.y = 0f;
            return delta.sqrMagnitude <= radius * radius;
        }

        public bool InRange(Transform actor) =>
            gameObject.activeInHierarchy && Within(actor, transform.position, interactionRadius);

        public bool Take(PlayerCombat player)
        {
            if (!InRange(player.transform) || !Equip(player))
                return false;
            Stage02Audio.Active?.PlayPickup(transform.position);
            gameObject.SetActive(false);
            return true;
        }

        protected abstract bool Equip(PlayerCombat player);
    }
}

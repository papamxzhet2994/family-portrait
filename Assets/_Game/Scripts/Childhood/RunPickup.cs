using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public abstract class RunPickup : MonoBehaviour
    {
        [SerializeField, Min(.5f)] private float interactionRadius = 1.4f;
        [SerializeField] private Transform visual;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float arrivedAt, phase;
        private bool arrived;
        protected bool StableVisual { get; set; }
        protected Transform Visual => visual;
        internal bool TransferredVisual { get; private set; }

        protected float PresentationAge => Mathf.Max(0f, Time.time - arrivedAt);

        public abstract string ItemName { get; }
        public abstract string Effect { get; }
        public virtual Sprite Icon => null;

        protected virtual void Awake() => BindVisual(visual);

        protected void BindVisual(Transform target)
        {
            visual = target;
            if (visual == null)
                return;
            restPosition = visual.localPosition;
            restRotation = visual.localRotation;
        }

        protected virtual void OnEnable()
        {
            if (arrived)
                return;
            arrived = true;
            arrivedAt = Time.time;
            phase = PickupModelMotion.Phase(transform.position);
        }

        protected virtual void Update() =>
            PickupModelMotion.Apply(visual, restPosition, restRotation, PresentationAge, phase, StableVisual);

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
            TransferredVisual = PickupModelTransfer.TryPlay(visual, transform.parent, player.transform);
            gameObject.SetActive(false);
            return true;
        }

        protected abstract bool Equip(PlayerCombat player);
    }
}

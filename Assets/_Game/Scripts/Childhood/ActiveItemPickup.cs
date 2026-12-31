using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal sealed class ActiveItemPickup : MonoBehaviour
    {
        private GameObject model;
        private float arrivedAt, phase;
        private Quaternion restRotation;
        private bool waitForReveal;
        public ActiveItemDefinition Definition { get; private set; }
        public int Charges { get; private set; }
        public int Price { get; private set; }

        internal void Place(ActiveItemDefinition item, int charges, int price, bool visible)
        {
            if (model != null)
            {
                model.SetActive(false);
                Destroy(model);
            }
            Definition = item;
            Charges = charges;
            Price = price;
            if (item?.IsExpansion == true)
                model = ExpansionItemArt.Model(item.Id, transform)?.gameObject;
            else if (item?.Model != null)
                model = Instantiate(item.Model, transform, false);
            else
                model = null;
            if (model != null)
            {
                model.transform.localPosition = Vector3.up * .32f;
                model.transform.localScale = Vector3.one * .72f;
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
                // The two approved expansion actives have a readable front face.
                if (item != null && (item.Id is "dead_pixels" or "memory_loss") &&
                    model.TryGetComponent(out MeshFilter mesh) &&
                    Resources.Load<GameObject>("ExpansionItemModels/" + item.Id)?.GetComponent<MeshFilter>()?.sharedMesh == mesh.sharedMesh)
                    model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
#endif
                restRotation = model.transform.localRotation;
            }
            arrivedAt = Time.time;
            phase = PickupModelMotion.Phase(transform.position);
            waitForReveal = item != null && (!visible || !gameObject.activeInHierarchy);
            gameObject.SetActive(visible && item != null);
        }

        internal bool InRange(Transform actor)
        {
            if (!gameObject.activeInHierarchy || actor == null)
                return false;
            Vector3 offset = actor.position - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude < 1.18f * 1.18f;
        }

        internal bool TransferVisual(Transform hero) =>
            model != null && PickupModelTransfer.TryPlay(model.transform, transform.parent, hero);

        private void OnEnable()
        {
            if (!waitForReveal)
                return;
            waitForReveal = false;
            arrivedAt = Time.time;
        }

        private void Update()
        {
            if (model == null)
                return;
            float age = Mathf.Max(0f, Time.time - arrivedAt);
            PickupModelMotion.Apply(model.transform, Vector3.up * .32f, restRotation, age, phase, false);
        }
    }
}

using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal sealed class ActiveItemPickup : MonoBehaviour
    {
        private GameObject model;
        private float arrivedAt;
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
            }
            arrivedAt = Time.time;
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

        private void OnEnable() => arrivedAt = Time.time;

        private void Update()
        {
            if (model == null)
                return;
            float age = Mathf.Max(0f, Time.time - arrivedAt);
            model.transform.localPosition = Vector3.up * (.32f + .034f * Mathf.Sin(age * 2.5f) +
                RoomInteractionAccent.ArrivalOffset(age, .12f));
            model.transform.Rotate(Vector3.up, Time.deltaTime * 28f, Space.Self);
        }
    }
}

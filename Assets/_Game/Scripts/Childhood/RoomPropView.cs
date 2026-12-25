using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal static class RoomPropView
    {
        // Both views share an authored pivot. Only presentation changes:
        // the original scene colliders and floor navigation stay intact.
        internal static void ShowAlternate(Transform original, string resource)
        {
            if (original == null || original.Find(resource) != null)
                return;
            if (ChildhoodIFurnitureArt.TryShowAlternate(original, resource))
                return;
            var prefab = Resources.Load<GameObject>(resource);
            if (prefab == null)
                return;

            var view = Object.Instantiate(prefab, original, false);
            view.name = resource;
            view.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            view.transform.localScale = Vector3.one;
            foreach (Transform node in view.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer = original.gameObject.layer;
            foreach (var renderer in original.GetComponentsInChildren<Renderer>(true))
                if (!renderer.transform.IsChildOf(view.transform))
                    renderer.enabled = false;
        }
    }
}

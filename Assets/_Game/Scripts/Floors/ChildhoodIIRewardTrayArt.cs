using System.Linq;
using FamilyPortrait.Childhood;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Floors
{
    // Floor-local rendering only. The original catalogue prefab, pickup pivot,
    // radius, checkpoint and floor-one presentation are left untouched.
    internal static class ChildhoodIIRewardTrayArt
    {
        internal const string ResourcePath = "ChildhoodII/RewardTray/RewardTray";
        internal const string InstalledName = "Childhood II worn reward tray";

        private static readonly (string Base, string Cover)[] Markers =
        {
            ("Plywood pickup marker", "Faded paper mat"),
            ("Worn display mat", "Scrap of pale paper"),
            ("Dark tin floor marker", "Faded paper on marker"),
            ("Tape-marked pedestal", "Worn wrapping")
        };

        internal static bool Install(CatalogPickup pickup)
        {
            if (!pickup || pickup.GetComponentInParent<FloorSession>(true) is not FloorSession floor ||
                !floor.IsSecondFloor)
                return false;

            var root = pickup.transform;
            if (root.Find(InstalledName)) return true;

            foreach (var names in Markers)
            {
                var oldBase = root.Find(names.Base);
                var oldCover = root.Find(names.Cover);
                if (!oldBase || !oldCover) continue;
                if (!oldBase.TryGetComponent<Renderer>(out var baseRenderer) ||
                    !oldCover.TryGetComponent<Renderer>(out var coverRenderer) ||
                    !baseRenderer.enabled || !coverRenderer.enabled)
                    continue;

                var prefab = Resources.Load<GameObject>(ResourcePath);
                if (!prefab) return false;
                var art = Object.Instantiate(prefab, root, false);
                art.name = InstalledName;
                art.transform.localPosition = Vector3.zero;
                // The FBX stores its thickness on native -Z after the importer axis bake;
                // rotate into Unity floor coordinates before applying the old footprint.
                art.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                // The authored tray measures .84 x .64m. Retain the former
                // base's exact X/Z extent; never extend its navigable footprint.
                art.transform.localScale = new Vector3(oldBase.localScale.x / .84f,
                    oldBase.localScale.z / .64f, 1f);

                var renderers = art.GetComponentsInChildren<MeshRenderer>(true);
                bool valid = renderers.Length > 0 && renderers.All(r =>
                    r.enabled && r.TryGetComponent<MeshFilter>(out var mesh) && mesh.sharedMesh &&
                    r.sharedMaterials.Length >= mesh.sharedMesh.subMeshCount &&
                    r.sharedMaterials.All(m => m && m.shader && m.mainTexture));
                if (!valid)
                {
                    art.SetActive(false);
                    if (Application.isPlaying) Object.Destroy(art);
                    else Object.DestroyImmediate(art);
                    return false;
                }
                foreach (var collider in art.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
                baseRenderer.enabled = coverRenderer.enabled = false;
                // A restrained local warm pool, attached to the pickup rather
                // than the rotated FBX. No emission plate, shadows or animation.
                var glow = new GameObject("Reward tray soft glow");
                glow.transform.SetParent(root, false);
                glow.transform.localPosition = new Vector3(0f, .43f, 0f);
                var light = glow.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, .82f, .59f);
                light.intensity = .22f;
                light.range = 1.15f;
                light.shadows = LightShadows.None;
                light.bounceIntensity = 0f;
                light.renderMode = LightRenderMode.Auto;
                return true;
            }
            return false;
        }
    }
}

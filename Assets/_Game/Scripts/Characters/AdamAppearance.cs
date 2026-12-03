using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    // Reuse the Young Man bones, animator, sockets and facial blend shape bindings.
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class AdamAppearance : MonoBehaviour
    {
        private void Awake()
        {
            var model = Resources.Load<GameObject>("FamilyV42/Adam");
            if (model == null)
                return;

            var source = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            SkinnedMeshRenderer body = null;
            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var item in renderers)
                if (item.name == "Body")
                {
                    body = item;
                    break;
                }

            if (source == null || source.sharedMesh == null || body == null)
                return;

            var existing = new Dictionary<string, Transform>();
            foreach (Transform bone in body.bones)
                if (bone != null)
                    existing[bone.name] = bone;
            if (body.rootBone != null)
                existing[body.rootBone.name] = body.rootBone;

            var newBones = new Transform[source.bones.Length];
            for (int i = 0; i < newBones.Length; ++i)
            {
                var old = source.bones[i];
                if (old == null || !existing.TryGetValue(old.name, out newBones[i]))
                    return;
            }
            if (source.rootBone == null || !existing.TryGetValue(source.rootBone.name, out var root))
                return;

            body.sharedMesh = source.sharedMesh;
            body.sharedMaterials = source.sharedMaterials;
            body.bones = newBones;
            body.rootBone = root;
            body.localBounds = source.localBounds;

            // The new scan already has its own headphones at the collar.
            foreach (var item in renderers)
                if (item != body && item.name.IndexOf("Headphone", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    item.forceRenderingOff = true;
        }
    }
}

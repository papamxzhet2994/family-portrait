using System;
using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Childhood
{
    // A very short physical pickup, using exactly the visible model meshes.
    // No clone of the collectible component, physics, new particles or material.
    internal sealed class PickupModelTransfer : MonoBehaviour
    {
        private const float Duration = .24f;
        private const int MaxRenderers = 48;
        private Transform recipient;
        private Vector3 origin, originalScale;
        private Quaternion orientation;
        private float elapsed;

        internal static bool TryPlay(Transform visual, Transform room, Transform hero)
        {
            if (visual == null || room == null || hero == null ||
                !visual.gameObject.activeInHierarchy || !room.gameObject.activeInHierarchy ||
                CombatVisuals.Density <= .01f || !Application.isPlaying)
                return false;

            var renderers = visual.GetComponentsInChildren<MeshRenderer>(false);
            int count = 0;
            foreach (var renderer in renderers)
                if (Drawable(renderer))
                    ++count;
            if (count == 0 || count > MaxRenderers)
                return false;

            GameObject host = null;
            try
            {
                host = new GameObject("Collected item · visual only");
                var root = host.transform;
                // Copy the original hierarchy's local TRS, then move the purely
                // visual snapshot to the room (never below the hidden pickup).
                root.SetParent(visual.parent, false);
                CopyPose(visual, root);
                root.SetParent(room, true);

                var copies = new Dictionary<Transform, Transform> { [visual] = root };
                foreach (var renderer in renderers)
                {
                    if (!Drawable(renderer))
                        continue;
                    var node = CopyNode(renderer.transform, copies);
                    var mesh = node.gameObject.AddComponent<MeshFilter>();
                    mesh.sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var copy = node.gameObject.AddComponent<MeshRenderer>();
                    copy.sharedMaterials = renderer.sharedMaterials;
                    copy.shadowCastingMode = ShadowCastingMode.Off;
                    copy.receiveShadows = renderer.receiveShadows;
                    node.gameObject.layer = renderer.gameObject.layer;
                    // Preserve per-renderer art overrides if the original had any.
                    if (renderer.HasPropertyBlock())
                    {
                        var block = new MaterialPropertyBlock();
                        renderer.GetPropertyBlock(block);
                        copy.SetPropertyBlock(block);
                    }
                }

                var flight = host.AddComponent<PickupModelTransfer>();
                flight.recipient = hero;
                flight.origin = root.position;
                flight.orientation = root.rotation;
                flight.originalScale = root.localScale;
                return true;
            }
            catch (Exception problem)
            {
                if (host != null)
                {
                    host.SetActive(false);
                    Destroy(host);
                }
                Debug.LogWarning($"Pickup presentation skipped: {problem.Message}");
                return false; // Presentation never invalidates an already granted reward.
            }
        }

        private static bool Drawable(MeshRenderer r) => r.enabled && !r.forceRenderingOff &&
            r.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null;

        private static void CopyPose(Transform source, Transform destination)
        {
            destination.localPosition = source.localPosition;
            destination.localRotation = source.localRotation;
            destination.localScale = source.localScale;
        }

        private static Transform CopyNode(Transform source, Dictionary<Transform, Transform> copies)
        {
            if (copies.TryGetValue(source, out Transform node))
                return node;
            node = new GameObject(source.name).transform;
            node.SetParent(CopyNode(source.parent, copies), false);
            CopyPose(source, node);
            copies.Add(source, node);
            return node;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (recipient == null || CombatVisuals.Density <= .01f || elapsed >= Duration)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            float t = elapsed / Duration;
            transform.position = PickupModelMotion.TransferPosition(origin, recipient.position + Vector3.up * .86f, t);
            transform.rotation = orientation * Quaternion.Euler(10f * Mathf.Sin(Mathf.PI * t), 0f, 0f);
            transform.localScale = originalScale * PickupModelMotion.TransferScale(t);
        }

        private void OnDisable()
        {
            // Leaving the room cancels the effect permanently.
            if (Application.isPlaying && gameObject.scene.isLoaded)
                Destroy(gameObject);
        }
    }
}

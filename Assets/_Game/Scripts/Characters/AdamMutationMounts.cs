using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    public enum AdamMutationSlot
    {
        Head, Face, Mouth, Eyes, Neck, Chest, Back, LeftHand, RightHand, Waist
    }

    /// <summary>Visual-only slots on Adam's existing gameplay skeleton.</summary>
    [DisallowMultipleComponent]
    public sealed class AdamMutationMounts : MonoBehaviour
    {
        [SerializeField] private HeroRig hero;

        private readonly Dictionary<AdamMutationSlot, GameObject> equipped = new();
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private MaterialPropertyBlock skinBaseline, skinOverride;
        private SkinnedMeshRenderer tintedFace;

        private readonly Dictionary<AdamMutationSlot, (Quaternion rotation, Vector3 scale)> restBasis = new();

        private void Awake() => CacheRestBasis();

        // Capture authored socket axes before locomotion samples the bones.
        // Editor dossier previews can also acquire an inactive prefab.
        private void CacheRestBasis()
        {
            if (hero == null)
                hero = GetComponentInChildren<HeroRig>(true);
            if (hero == null)
                return;
            for (int i = 0; i <= (int)AdamMutationSlot.Waist; i++)
            {
                var slot = (AdamMutationSlot)i;
                if (restBasis.ContainsKey(slot) || !TryGetMount(slot, out var mount))
                    continue;
                Vector3 s = mount.lossyScale;
                restBasis.Add(slot, (Quaternion.Inverse(mount.rotation) * hero.transform.rotation,
                    new Vector3(InverseAxis(s.x), InverseAxis(s.y), InverseAxis(s.z))));
            }
        }

        internal bool TryGetRestBasis(AdamMutationSlot slot, out Quaternion rotation, out Vector3 scale)
        {
            if (restBasis.Count == 0)
                CacheRestBasis();
            if (restBasis.TryGetValue(slot, out var basis))
            {
                rotation = basis.rotation;
                scale = basis.scale;
                return true;
            }

            rotation = Quaternion.identity;
            scale = Vector3.one;
            return false;
        }

        private static float InverseAxis(float value) => 1f / Mathf.Max(.001f, Mathf.Abs(value));

        // Change just this actor's old atlas. Material, skinned mesh and animation stay shared.
        internal void SetSkinAtlas(Texture2D expectedBase, Texture2D atlas)
        {
            if (hero == null)
                hero = GetComponentInChildren<HeroRig>(true);
            var face = hero != null ? hero.Face : null;
            var material = face != null ? face.sharedMaterial : null;
            if (atlas == null || expectedBase == null || material == null ||
                !material.HasProperty(BaseMap) || material.GetTexture(BaseMap) != expectedBase)
            {
                if (tintedFace != null)
                    tintedFace.SetPropertyBlock(skinBaseline.isEmpty ? null : skinBaseline, 0);
                tintedFace = null;
                return;
            }

            skinBaseline ??= new MaterialPropertyBlock();
            skinOverride ??= new MaterialPropertyBlock();
            if (tintedFace != face)
            {
                if (tintedFace != null)
                    tintedFace.SetPropertyBlock(skinBaseline.isEmpty ? null : skinBaseline, 0);
                face.GetPropertyBlock(skinBaseline, 0);
            }
            face.GetPropertyBlock(skinOverride, 0);
            skinOverride.SetTexture(BaseMap, atlas);
            face.SetPropertyBlock(skinOverride, 0);
            tintedFace = face;
        }

        public bool TryGetMount(AdamMutationSlot slot, out Transform mount)
        {
            mount = null;
            if (hero == null)
                hero = GetComponentInChildren<HeroRig>(true);
            if (hero == null || !TryMap(slot, out var socket))
                return false;

            return hero.TryGetSocket(socket, out mount);
        }

        /// <summary>One reversible visual per slot. Passing null clears the slot.</summary>
        public bool SetVisual(AdamMutationSlot slot, GameObject prefab)
        {
            if (!TryGetMount(slot, out var mount))
                return false;

            if (equipped.TryGetValue(slot, out var previous))
            {
                if (previous != null)
                {
                    previous.SetActive(false);
                    if (Application.isPlaying)
                        Destroy(previous);
                    else
                        DestroyImmediate(previous);
                }
                equipped.Remove(slot);
            }
            if (prefab != null)
                equipped.Add(slot, Instantiate(prefab, mount, false));

            return true;
        }

        // Item visuals may optionally author additive morph targets named Mutation_*.
        // Expression shapes remain owned by HeroRig and cannot be changed through this API.
        public bool SetMutationShape(string shape, float weight)
        {
            if (hero == null)
                hero = GetComponentInChildren<HeroRig>(true);
            var body = hero != null ? hero.Face : null;
            if (body == null || body.sharedMesh == null || string.IsNullOrEmpty(shape) ||
                !shape.StartsWith("Mutation_", StringComparison.Ordinal) || !float.IsFinite(weight))
                return false;

            Mesh mesh = body.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; ++i)
            {
                string imported = mesh.GetBlendShapeName(i);
                if (imported == shape || imported.EndsWith("." + shape, StringComparison.Ordinal))
                {
                    body.SetBlendShapeWeight(i, Mathf.Clamp(weight, 0f, 100f));
                    return true;
                }
            }

            return false;
        }

        /// <summary>Restores the base geometry without interrupting the current expression.</summary>
        public void ClearMutationShapes()
        {
            if (hero == null)
                hero = GetComponentInChildren<HeroRig>(true);
            var body = hero != null ? hero.Face : null;
            if (body == null || body.sharedMesh == null)
                return;
            for (int i = 0; i < body.sharedMesh.blendShapeCount; ++i)
            {
                string name = body.sharedMesh.GetBlendShapeName(i);
                if (name.StartsWith("Mutation_", StringComparison.Ordinal) ||
                    name.Contains(".Mutation_", StringComparison.Ordinal))
                    body.SetBlendShapeWeight(i, 0f);
            }
        }

        private static bool TryMap(AdamMutationSlot slot, out HeroSocket socket)
        {
            socket = slot switch
            {
                AdamMutationSlot.Head => HeroSocket.Head,
                AdamMutationSlot.Face => HeroSocket.Face,
                AdamMutationSlot.Mouth => HeroSocket.Mouth,
                AdamMutationSlot.Eyes => HeroSocket.Eyes,
                AdamMutationSlot.Neck => HeroSocket.Neck,
                AdamMutationSlot.Chest => HeroSocket.Chest,
                AdamMutationSlot.Back => HeroSocket.Back,
                AdamMutationSlot.LeftHand => HeroSocket.LeftHand,
                AdamMutationSlot.RightHand => HeroSocket.RightHand,
                AdamMutationSlot.Waist => HeroSocket.Waist,
                _ => default
            };
            return (uint)slot <= (uint)AdamMutationSlot.Waist;
        }
    }
}

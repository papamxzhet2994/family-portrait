using System;
using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    // One instance per player. It reads item state, but owns no combat stats or effects.
    internal sealed class AdamRunMutationLook
    {
        private readonly AdamMutationMounts mounts;
        private readonly AdamMutationCatalog catalog;
        private readonly ExpansionCharacterLook expansion;
        private readonly Dictionary<AdamMutationSlot, AdamMutationCatalog.Entry> selected = new();
        private readonly Dictionary<AdamMutationSlot, GameObject> applied = new();
        private readonly Dictionary<string,float> desiredWeights = new(StringComparer.Ordinal);
        private readonly HashSet<string> appliedShapes = new(StringComparer.Ordinal);
        private readonly List<AdamMutationSlot> remove = new();
        private AdamSkinMarks appliedSkin;

        internal AdamRunMutationLook(AdamMutationMounts mounts)
        {
            this.mounts = mounts;
            expansion = new ExpansionCharacterLook(mounts);
            catalog = Resources.Load<AdamMutationCatalog>(AdamMutationCatalog.ResourcePath);
        }

        internal string[] VisibleItems(PlayerCombat player)
        {
            if (mounts == null)
                return Array.Empty<string>();
            var result = new List<string>();
            expansion.ListVisible(player, result);
            if (catalog == null)
                return result.ToArray();
            foreach (var entry in catalog.Entries)
            {
                if (string.IsNullOrEmpty(entry.itemId) || !player.OwnsItem(entry.itemId) || entry.hideAfterGiftSpent && player.SisterGiftSpent)
                    continue;
                bool mesh = selected.TryGetValue(entry.slot, out var winner) && winner.itemId == entry.itemId &&
                    applied.ContainsKey(entry.slot);
                bool shape = !string.IsNullOrEmpty(entry.shape) && appliedShapes.Contains(entry.shape);
                if ((mesh || shape || (entry.skinMarks & appliedSkin) != 0) && !result.Contains(entry.itemId))
                    result.Add(entry.itemId);
            }
            return result.ToArray();
        }

        internal void Refresh(PlayerCombat player, ISet<string> previewIds = null)
        {
            if (mounts == null)
                return;
            expansion.Refresh(player, previewIds);
            if (catalog == null)
                return;
            selected.Clear();
            desiredWeights.Clear();
            AdamSkinMarks desiredSkin = AdamSkinMarks.None;
            foreach (var candidate in catalog.Entries)
            {
                if (string.IsNullOrEmpty(candidate.itemId))
                    continue;

                bool visible = previewIds != null ? previewIds.Contains(candidate.itemId) :
                    player.OwnsItem(candidate.itemId) && !(candidate.hideAfterGiftSpent && player.SisterGiftSpent);
                if (!visible)
                    continue;

                desiredSkin |= candidate.skinMarks;

                if (candidate.visual != null && (!selected.TryGetValue(candidate.slot,out var other) ||
                    candidate.priority > other.priority || candidate.priority == other.priority &&
                    string.CompareOrdinal(candidate.itemId,other.itemId) < 0))
                    selected[candidate.slot] = candidate;

                if (!string.IsNullOrEmpty(candidate.shape) && candidate.weight > 0f)
                {
                    desiredWeights.TryGetValue(candidate.shape,out float old);
                    desiredWeights[candidate.shape] = Mathf.Max(old,candidate.weight);
                }
            }

            if (desiredSkin != appliedSkin)
            {
                mounts.SetSkinAtlas(catalog.LegacyBase, catalog.SkinAtlas(desiredSkin));
                appliedSkin = desiredSkin;
            }

            remove.Clear();
            foreach (AdamMutationSlot slot in applied.Keys)
                if (!selected.ContainsKey(slot))
                    remove.Add(slot);
            foreach (AdamMutationSlot slot in remove)
            {
                mounts.SetVisual(slot,null);
                applied.Remove(slot);
            }
            foreach (var pair in selected)
            {
                GameObject prefab = pair.Value.visual;
                if ((!applied.TryGetValue(pair.Key,out var old) || old != prefab) && mounts.SetVisual(pair.Key,prefab))
                    applied[pair.Key] = prefab;
            }

            foreach (string shape in appliedShapes)
                if (!desiredWeights.ContainsKey(shape))
                    mounts.SetMutationShape(shape,0f);
            appliedShapes.Clear();
            foreach (var pair in desiredWeights)
                if (mounts.SetMutationShape(pair.Key,pair.Value))
                    appliedShapes.Add(pair.Key);
        }
    }
}
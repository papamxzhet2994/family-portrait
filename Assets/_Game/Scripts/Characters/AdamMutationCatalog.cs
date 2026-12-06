using System;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    [CreateAssetMenu(menuName = "Family Portrait/Items/Adam mutation catalog")]
    public sealed class AdamMutationCatalog : ScriptableObject
    {
        public const string ResourcePath = "AdamMutations/RunMutationCatalog";

        [Serializable]
        internal struct Entry
        {
            public string itemId;
            public AdamMutationSlot slot;
            public GameObject visual;
            public int priority;
            public string shape;
            [Range(0f,100f)] public float weight;
            public bool hideAfterGiftSpent;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        internal ReadOnlySpan<Entry> Entries => entries;
    }
}
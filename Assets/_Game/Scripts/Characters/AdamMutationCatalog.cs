using System;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    [Flags]
    public enum AdamSkinMarks { None = 0, Mute = 1, ScreamInside = 2, Both = Mute | ScreamInside }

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
            public AdamSkinMarks skinMarks;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [SerializeField] private Texture2D legacyBase;
        [SerializeField] private Texture2D muteSkin;
        [SerializeField] private Texture2D screamSkin;
        [SerializeField] private Texture2D combinedSkin;

        internal ReadOnlySpan<Entry> Entries => entries;
        internal Texture2D LegacyBase => legacyBase;

        internal Texture2D SkinAtlas(AdamSkinMarks marks) => marks switch
        {
            AdamSkinMarks.Mute => muteSkin,
            AdamSkinMarks.ScreamInside => screamSkin,
            AdamSkinMarks.Both => combinedSkin,
            _ => null
        };
    }
}
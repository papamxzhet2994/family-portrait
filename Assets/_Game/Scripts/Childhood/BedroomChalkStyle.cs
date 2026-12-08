using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed class BedroomChalkStyle : ScriptableObject
    {
        internal const string ResourcePath = "BedroomChalkStyle";

        [SerializeField] private Font handwriting;
        [SerializeField] private Color chalk = new Color32(222, 201, 168, 225);

        internal Font Handwriting => handwriting;
        internal Color Chalk => chalk;
    }
}

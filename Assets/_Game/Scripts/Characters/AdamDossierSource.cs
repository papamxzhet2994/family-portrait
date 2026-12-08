using UnityEngine;

namespace FamilyPortrait.Characters
{
    // Character and mesh references are the same assets used by the Childhood scene,
    // where the opening body/material replace the prefab defaults on the old rig.
    internal sealed class AdamDossierSource : ScriptableObject
    {
        public GameObject actor;
        public Mesh openingBody;
        public Material openingSurface;
        public AnimationClip idle;
        public Shader shader;
    }
}

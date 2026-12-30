using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // The supplied model has its irises painted onto one continuous face.
    // These atlas poses replace only the painted eyes; the rig still supplies
    // the small accompanying crease and all mouth motion independently.
    internal sealed class AdamEyelids
    {
        private const string ResourcePath = "FamilyAlbumCut/Portrait/Eyelids/";
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static Texture2D[] atlases;
        private readonly SkinnedMeshRenderer body;
        private readonly Texture open;
        private readonly MaterialPropertyBlock block = new();
        private Texture current;

        private AdamEyelids(SkinnedMeshRenderer body, Texture open)
        {
            this.body = body;
            this.open = open;
            current = open;
        }

        internal static AdamEyelids Bind(SkinnedMeshRenderer body)
        {
            Material material = body.sharedMaterial;
            if (!material || material.name != "Adam_Protagonist_Surface" || !material.HasProperty(BaseMap))
                return null;

            atlases ??= new[]
            {
                Resources.Load<Texture2D>(ResourcePath + "First"),
                Resources.Load<Texture2D>(ResourcePath + "Second"),
                Resources.Load<Texture2D>(ResourcePath + "Closed"),
            };

            return new AdamEyelids(body, material.GetTexture(BaseMap));
        }

        internal void Apply(float closure, AlbumGazeAtlas gaze = null, Vector2 direction = default)
        {
            int frame = closure >= .87f ? 3 : closure >= .59f ? 2 : closure >= .23f ? 1 : 0;
            Texture next = frame == 0 ? gaze?.Sample(open,direction) ?? open : atlases[frame - 1];
            if (!next || next==current)
                return;

            body.GetPropertyBlock(block);
            block.SetTexture(BaseMap, next);
            body.SetPropertyBlock(block);
            current = next;
        }
    }
}

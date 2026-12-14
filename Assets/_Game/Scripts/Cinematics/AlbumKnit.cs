using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    internal static class AlbumKnit
    {
        internal static void Style(SkinnedMeshRenderer part, MaterialPropertyBlock block, bool girl)
        {
            if (!part.name.StartsWith("Knit ")) return;
            // Share the child's URP material with all the skinned panels.
            var shirt = part.transform.parent.Find("Fisherman knit");
            if (shirt) part.sharedMaterial = shirt.GetComponent<Renderer>().sharedMaterial;
            Color tint = part.name switch
            {
                "Knit Brick" => new Color(.49f, .103f, .115f),
                "Knit Honey" => new Color(.67f, .396f, .124f),
                "Knit Buttons" => new Color(.54f, .17f, .086f),
                "Knit Ink" => new Color(.35f, .172f, .067f),
                _ => girl ? new Color(.94f, .855f, .692f) : new Color(.858f, .719f, .509f)
            };
            bool button = part.name == "Knit Buttons";
            block.SetColor("_BaseColor", tint);
            // The authored UVs follow the weighted garments. Distinct tiled
            // weave reads on the cardigan trim and the red raglan in close shots.
            var yarn = Resources.Load<Texture2D>("FamilyAlbumCut/ChildActors/" +
                (girl ? "ChildCardiganYarn" : "ChildRaglanYarn"));
            block.SetTexture("_BaseMap", button ? Texture2D.whiteTexture :
                yarn ? yarn : Resources.Load<Texture2D>("FamilyAlbumCut/HeroProps/WoolGrain"));
            block.SetFloat("_Smoothness", button ? .44f : .103f);
        }
    }
}

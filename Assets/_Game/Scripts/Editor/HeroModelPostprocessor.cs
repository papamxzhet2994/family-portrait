using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal sealed class HeroModelPostprocessor : AssetPostprocessor
    {
        private void OnPostprocessModel(GameObject root)
        {
            if (assetPath != HeroAssetsBuilder.ModelPath && assetPath != YoungManHeroBuilder.ModelPath)
                return;

            // Blender's FBX exporter can write every morph channel with a default of 100.
            foreach (SkinnedMeshRenderer part in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = part.sharedMesh;
                for (int shape = 0; shape < mesh.blendShapeCount; shape++)
                    part.SetBlendShapeWeight(shape, 0f);
            }
        }
    }
}

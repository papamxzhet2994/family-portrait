using System;
using FamilyPortrait.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class AdamPlayableValidation
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/Characters/YoungManGameplay.prefab";

        [MenuItem("Family Portrait/Validation/Check Playable Adam")]
        public static void Validate()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Require(prefab != null, "Gameplay Adam prefab not found.");
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject marker = null;
            try
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var appearance = copy.GetComponent<AdamAppearance>();
                Require(appearance != null && appearance.IsPlayableVariant, "Playable variant reference is missing.");
                Require(appearance.TryInstall(out var error), "Could not install the playable variant: " + error);
                var mounts = copy.GetComponent<AdamMutationMounts>();
                Require(mounts != null, "Mutation mounts are missing on the player prefab.");
                foreach (AdamMutationSlot slot in Enum.GetValues(typeof(AdamMutationSlot)))
                    Require(mounts.TryGetMount(slot, out var anchor) && anchor.IsChildOf(copy.transform),
                        "Missing local mutation socket " + slot);

                marker = new GameObject("Adam slot validation marker");
                Require(mounts.TryGetMount(AdamMutationSlot.Back, out var back), "Back socket is missing.");
                int children = back.childCount;
                Require(mounts.SetVisual(AdamMutationSlot.Back, marker) && back.childCount == children + 1,
                    "Back dressing visual is not attached.");
                Require(mounts.SetVisual(AdamMutationSlot.Back, marker) && back.childCount == children + 1,
                    "Replacing a dressing visual created a duplicate.");
                Require(mounts.SetVisual(AdamMutationSlot.Back, null) && back.childCount == children,
                    "Removing a dressing visual did not restore the mount.");
                Require(mounts.SetMutationShape("Mutation_ThroatTension", 65f) &&
                        mounts.SetMutationShape("Mutation_ThroatTension", 0f) &&
                        !mounts.SetMutationShape("Scream", 100f),
                    "Mutation shape or expression separation failed.");
                var animator = copy.GetComponentInChildren<Animator>(true);
                Require(animator != null && animator.runtimeAnimatorController.name == "AdamPlayable",
                    "Gameplay-only Animator Controller failed to install.");
                Debug.Log("Playable Adam: model, controller, ten sockets and reversible mutation preview verified.");
            }
            finally
            {
                if (marker != null)
                    Object.DestroyImmediate(marker);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}

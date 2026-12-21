using System;
using System.Collections.Generic;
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
        private const string SharedPrefabPath = "Assets/_Game/Prefabs/Characters/YoungMan.prefab";
        private const string ModelPath = "Assets/_Game/Art/Models/YoungMan/YoungMan.fbx";

        [MenuItem("Family Portrait/Validation/Check Playable Adam")]
        public static void Validate()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject marker = null;
            try
            {
                var clipCount = 0;
                foreach (string path in new[] { PrefabPath, SharedPrefabPath })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Require(prefab != null, "Adam prefab not found: " + path);
                    var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    var hero = copy.GetComponent<HeroRig>();
                    Require(hero != null && hero.Face != null, "Imported Body renderer is missing: " + path);
                    var body = hero.Face;
                    Require(AssetDatabase.GetAssetPath(body.sharedMesh) == ModelPath,
                        "The prefab does not use the baked direct skin.");
                    Require(body.rootBone != null && body.rootBone.IsChildOf(copy.transform),
                        "Adam's baked skin bound to the wrong rig.");
                    Require(body.sharedMaterial != null && body.sharedMaterial.name == "Adam_Protagonist_Surface",
                        "The FBX did not resolve the new material.");
                    foreach (var bone in body.bones)
                        Require(bone != null && bone.IsChildOf(copy.transform), "Imported skin has an incomplete rig.");
                    foreach (var shape in new[] { "Blink", "Fear", "Anger", "Scream", "Hurt", "Phone Smile", "Mutation_ThroatTension", "Mutation_JawDistention", "Mutation_SunkenCheeks",
                        "Viseme_AH", "Viseme_EE", "Viseme_OH", "Viseme_OO", "Viseme_MBP", "Viseme_FV" })
                        Require(body.sharedMesh.GetBlendShapeIndex(shape) >= 0, "Missing body shape: " + shape);

                    var animator = copy.GetComponent<Animator>();
                    Require(animator != null && animator.avatar != null && animator.avatar.isValid,
                        "Missing imported Animator or Avatar: " + path);
                    Require(animator.runtimeAnimatorController != null, "Missing Animator Controller: " + path);
                    if (path == PrefabPath)
                    {
                        Require(animator.runtimeAnimatorController.name == "AdamPlayable",
                            "Gameplay-only Animator Controller failed to bind.");
                        marker = new GameObject("Adam slot validation marker");
                        CheckMutations(copy, marker);
                    }

                    clipCount += CheckDeformation(copy, body, animator.runtimeAnimatorController.animationClips);
                }

                Debug.Log($"Adam: two prefabs, direct FBX skin, ten sockets and {clipCount} motion clips verified.");
            }
            finally
            {
                if (marker != null)
                    Object.DestroyImmediate(marker);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void CheckMutations(GameObject copy, GameObject marker)
        {
            var mounts = copy.GetComponent<AdamMutationMounts>();
            Require(mounts != null, "Mutation mounts are missing on the player prefab.");
            foreach (AdamMutationSlot slot in Enum.GetValues(typeof(AdamMutationSlot)))
                Require(mounts.TryGetMount(slot, out var anchor) && anchor.IsChildOf(copy.transform),
                    "Missing local mutation socket " + slot);

            Require(mounts.TryGetMount(AdamMutationSlot.Back, out var back), "Back socket is missing.");
            int children = back.childCount;
            Require(mounts.SetVisual(AdamMutationSlot.Back, marker) && back.childCount == children + 1,
                "Back dressing visual is not attached.");
            Require(mounts.SetVisual(AdamMutationSlot.Back, marker) && back.childCount == children + 1,
                "Replacing a dressing visual created a duplicate.");
            Require(mounts.SetVisual(AdamMutationSlot.Back, null) && back.childCount == children,
                "Removing a dressing visual did not restore the mount.");
            var face = copy.GetComponent<HeroRig>().Face;
            int scream = face.sharedMesh.GetBlendShapeIndex("Scream");
            face.SetBlendShapeWeight(scream, 45f);
            foreach (string shape in new[] { "Mutation_ThroatTension", "Mutation_JawDistention", "Mutation_SunkenCheeks" })
            {
                int index = face.sharedMesh.GetBlendShapeIndex(shape);
                Require(index >= 0 && mounts.SetMutationShape(shape, 65f) && face.GetBlendShapeWeight(index) == 65f,
                    "Unable to apply Adam mutation " + shape);
            }
            Require(!mounts.SetMutationShape("Scream", 100f) && face.GetBlendShapeWeight(scream) == 45f,
                "A mutation overwrote an expression.");
            mounts.ClearMutationShapes();
            Require(face.GetBlendShapeWeight(scream) == 45f &&
                    face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("Mutation_JawDistention")) == 0f &&
                    face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("Mutation_ThroatTension")) == 0f &&
                    face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("Mutation_SunkenCheeks")) == 0f,
                "Clearing mutations did not preserve the current expression.");
            face.SetBlendShapeWeight(scream, 0f);
        }

        private static int CheckDeformation(GameObject actor, SkinnedMeshRenderer body, AnimationClip[] clips)
        {
            var baked = new Mesh();
            var unique = new HashSet<AnimationClip>(clips);
            try
            {
                body.BakeMesh(baked);
                var rest = baked.vertices;
                var triangles = baked.triangles;
                Require(rest.Length > 0 && triangles.Length > 0, "No imported skin geometry.");
                // The imported Body has a rotated local basis. Measure standing
                // height along the character's up axis, not the mesh's local Y.
                Matrix4x4 toActor = actor.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
                var standing = new Bounds(toActor.MultiplyPoint3x4(rest[0]), Vector3.zero);
                foreach (Vector3 vertex in rest)
                    standing.Encapsulate(toActor.MultiplyPoint3x4(vertex));
                Require(standing.size.y > 1.65f && standing.size.y < 1.92f, $"Unexpected rest height {standing.size.y:F3}m.");
                int scream = body.sharedMesh.GetBlendShapeIndex("Scream");
                body.SetBlendShapeWeight(scream, 100f);
                body.BakeMesh(baked);
                Vector3[] opened = baked.vertices;
                float largest = 0;
                for (int i = 0; i < rest.Length; ++i)
                    largest = Mathf.Max(largest, (rest[i] - opened[i]).magnitude);
                Require(largest > .016f && largest < .07f, "Scream does not articulate the new mouth.");
                body.SetBlendShapeWeight(scream, 0f);

                foreach (var clip in unique)
                {
                    // An upper-body take has no leg tracks and must start on a fresh base pose.
                    if (clip.name == "Scream" || clip.name.StartsWith("Hurt", StringComparison.Ordinal))
                        Array.Find(clips, item => item.name == "Idle")?.SampleAnimation(actor, 0f);
                    int count = Mathf.Clamp(Mathf.CeilToInt(clip.length * clip.frameRate), 2, 120);
                    for (int frame = 0; frame <= count; ++frame)
                    {
                        clip.SampleAnimation(actor, clip.length * frame / count);
                        body.BakeMesh(baked);
                        Vector3[] sample = baked.vertices;
                        Require(float.IsFinite(baked.bounds.size.sqrMagnitude) && baked.bounds.size.magnitude < 2.9f,
                            $"Animated skin bounds blew up: {clip.name} sample {frame}");
                        for (int t = 0; t < triangles.Length; t += 3)
                        {
                            CheckEdge(rest, sample, triangles[t], triangles[t + 1], clip, frame);
                            CheckEdge(rest, sample, triangles[t + 1], triangles[t + 2], clip, frame);
                            CheckEdge(rest, sample, triangles[t + 2], triangles[t], clip, frame);
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(baked);
            }
            return unique.Count;
        }

        private static void CheckEdge(Vector3[] rest, Vector3[] sample, int a, int b, AnimationClip clip, int frame)
        {
            float limit = Mathf.Max(.065f, (rest[a] - rest[b]).magnitude * 2.25f + .012f);
            float length = Vector3.Distance(sample[a], sample[b]);
            if (!float.IsFinite(length) || length > limit)
                throw new InvalidOperationException($"Stretched Adam edge: {clip.name}, sample {frame}, {length:F3}m.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}

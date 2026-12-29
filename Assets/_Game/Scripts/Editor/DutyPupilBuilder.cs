using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    internal static class DutyPupilBuilder
    {
        private const string School = "Assets/_Game/Floors/SchoolI/";
        private const string Carrier = "Assets/_Game/Prefabs/Characters/Stage02/Whisper.prefab";
        private const string Skin = School + "Art/DutyPupil.fbx";
        private const string Cloth = School + "Materials/DutyPupil.mat";
        private const string Target = School + "Resources/SchoolI/Enemies/DutyPupil.prefab";

        [MenuItem("Family Portrait/Школа/Собрать Дежурного")]
        public static void Build()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Skin);
            var artist = source.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Mesh mesh = artist.sharedMesh;
            if (mesh.subMeshCount != 1 || !mesh.HasVertexAttribute(VertexAttribute.Color))
                throw new InvalidOperationException("Expected one baked duty uniform with vertex colours.");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(School + "Art/DutyPupil.shader");
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Check DutyPupil.shader before building the character.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Cloth);
            if (!material)
            {
                material = new Material(shader) { name = "DutyPupil" };
                AssetDatabase.CreateAsset(material, Cloth);
            }

            // Keep the original skeletal hierarchy, clips, audio and controller.
            // Blender and Unity need not enumerate skin influences in the same order.
            var actor = PrefabUtility.LoadPrefabContents(Carrier);
            try
            {
                actor.name = "DutyPupil";
                var body = actor.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var bones = body.bones.ToDictionary(bone => bone.name);
                var mapped = artist.bones.Select(bone => bones[bone.name]).ToArray();
                if (mapped.Length != bones.Count || mapped.Distinct().Count() != bones.Count)
                    throw new InvalidOperationException("Check the duty pupil armature.");
                body.bones = mapped;
                body.rootBone = artist.rootBone ? bones[artist.rootBone.name] : body.rootBone;
                body.sharedMesh = mesh;
                body.sharedMaterials = new[] { material };
                var bounds = body.localBounds;
                bounds.Encapsulate(artist.localBounds);
                body.localBounds = bounds;
                PrefabUtility.RecordPrefabInstancePropertyModifications(body);
                PrefabUtility.SaveAsPrefabAsset(actor, Target, out bool ok);
                if (!ok) throw new InvalidOperationException("Failed to save " + Target);
                Debug.Log($"Duty pupil: {mesh.vertexCount} vertices, {mesh.GetIndexCount(0) / 3} triangles, {mapped.Length} bones.");
            }
            finally { PrefabUtility.UnloadPrefabContents(actor); }
        }
    }
}

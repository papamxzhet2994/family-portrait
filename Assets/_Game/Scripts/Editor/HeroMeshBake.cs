using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class HeroMeshBake
    {
        private sealed class Layout
        {
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
            public readonly List<BoneWeight> Weights = new List<BoneWeight>();
            public readonly List<Transform> Bones = new List<Transform>();
            public readonly List<Matrix4x4> Bindposes = new List<Matrix4x4>();
            public readonly List<(int output, int original)> FaceLinks = new List<(int, int)>();
        }

        public static SkinnedMeshRenderer Bake(Transform hero, Transform rootBone,
            IReadOnlyList<SkinnedMeshRenderer> parts, HeroTextureAtlas atlas, string path, string name)
        {
            var layout = new Layout();
            SkinnedMeshRenderer face = null;
            foreach (SkinnedMeshRenderer part in parts)
            {
                bool morphs = part.sharedMesh.blendShapeCount > 0;
                if (morphs)
                {
                    if (face != null)
                        throw new InvalidDataException("The combined hero expects one facial morph source.");
                    face = part;
                }

                Append(part, hero.worldToLocalMatrix * part.localToWorldMatrix, layout, atlas, morphs);
            }

            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt16 };
            mesh.SetVertices(layout.Positions);
            mesh.SetNormals(layout.Normals);
            mesh.SetUVs(0, layout.Uvs);
            mesh.boneWeights = layout.Weights.ToArray();
            mesh.bindposes = layout.Bindposes.ToArray();
            mesh.SetTriangles(layout.Triangles, 0);
            mesh.RecalculateTangents();
            if (face != null)
                CopyMorphs(face.sharedMesh, hero.worldToLocalMatrix * face.localToWorldMatrix, mesh, layout.FaceLinks);

            Mesh previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (previous != null)
            {
                EditorUtility.CopySerialized(mesh, previous);
                EditorUtility.SetDirty(previous);
                Object.DestroyImmediate(mesh);
                mesh = previous;
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }

            var surface = new GameObject(name).AddComponent<SkinnedMeshRenderer>();
            surface.transform.SetParent(hero, false);
            surface.sharedMesh = mesh;
            surface.sharedMaterial = atlas.Surface;
            surface.bones = layout.Bones.ToArray();
            surface.rootBone = rootBone;
            surface.quality = SkinQuality.Bone2;
            surface.updateWhenOffscreen = false;
            surface.localBounds = new Bounds(Vector3.up * 0.9f, new Vector3(3.1f, 2.45f, 2.9f));
            return surface;
        }

        private static void Append(SkinnedMeshRenderer part, Matrix4x4 toHero, Layout layout,
            HeroTextureAtlas atlas, bool hasMorphs)
        {
            Mesh mesh = part.sharedMesh;
            Vector3[] source = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector2[] uvs = mesh.uv;
            BoneWeight[] weights = mesh.boneWeights;
            Transform[] bones = part.bones;
            Matrix4x4[] bindposes = mesh.bindposes;
            Matrix4x4 toOriginal = toHero.inverse;
            Matrix4x4 normalMatrix = toOriginal.transpose;
            var boneMap = new int[bones.Length];

            for (int i = 0; i < bones.Length; i++)
            {
                Matrix4x4 bindpose = bindposes[i] * toOriginal;
                int index = layout.Bones.IndexOf(bones[i]);
                if (index < 0)
                {
                    index = layout.Bones.Count;
                    layout.Bones.Add(bones[i]);
                    layout.Bindposes.Add(bindpose);
                }
                else
                {
                    for (int component = 0; component < 16; component++)
                    {
                        if (Mathf.Abs(bindpose[component] - layout.Bindposes[index][component]) > 0.001f)
                            throw new InvalidDataException($"Mismatched bind pose for {bones[i].name} in {part.name}.");
                    }
                }

                boneMap[i] = index;
            }

            Material[] materials = part.sharedMaterials;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                Material material = materials[sub];
                int[] input = mesh.GetTriangles(sub);
                var mapped = new int[source.Length];
                Array.Fill(mapped, -1);

                foreach (int vertex in input)
                {
                    if (mapped[vertex] == -1)
                    {
                        mapped[vertex] = layout.Positions.Count;
                        layout.Positions.Add(toHero.MultiplyPoint3x4(source[vertex]));
                        layout.Normals.Add(normalMatrix.MultiplyVector(normals[vertex]).normalized);
                        layout.Uvs.Add(atlas.Map(material, uvs[vertex]));
                        layout.Weights.Add(Remap(weights[vertex], boneMap, part.name));

                        if (hasMorphs)
                            layout.FaceLinks.Add((mapped[vertex], vertex));
                    }
                }

                bool twoSided = material.GetFloat("_Cull") == (float)CullMode.Off;
                for (int i = 0; i < input.Length; i += 3)
                {
                    int a = mapped[input[i]];
                    int b = mapped[input[i + 1]];
                    int c = mapped[input[i + 2]];
                    layout.Triangles.Add(a);
                    layout.Triangles.Add(b);
                    layout.Triangles.Add(c);
                    if (twoSided)
                    {
                        layout.Triangles.Add(a);
                        layout.Triangles.Add(c);
                        layout.Triangles.Add(b);
                    }
                }
            }
        }

        private static BoneWeight Remap(BoneWeight old, int[] boneMap, string part)
        {
            if (old.weight2 > 0.00001f || old.weight3 > 0.00001f)
                throw new InvalidDataException($"More than two bone influences in {part}.");

            old.boneIndex0 = boneMap[old.boneIndex0];
            old.boneIndex1 = old.weight1 > 0f ? boneMap[old.boneIndex1] : old.boneIndex0;
            old.boneIndex2 = old.boneIndex0;
            old.boneIndex3 = old.boneIndex0;
            return old;
        }

        private static void CopyMorphs(Mesh source, Matrix4x4 toHero, Mesh target,
            IReadOnlyList<(int output, int original)> links)
        {
            var sourcePositions = new Vector3[source.vertexCount];
            var sourceNormals = new Vector3[source.vertexCount];
            var positions = new Vector3[target.vertexCount];
            var normals = new Vector3[target.vertexCount];
            Matrix4x4 normalMatrix = toHero.inverse.transpose;

            for (int shape = 0; shape < source.blendShapeCount; shape++)
            for (int frame = 0; frame < source.GetBlendShapeFrameCount(shape); frame++)
            {
                source.GetBlendShapeFrameVertices(shape, frame, sourcePositions, sourceNormals, null);
                foreach ((int output, int original) in links)
                {
                    positions[output] = toHero.MultiplyVector(sourcePositions[original]);
                    normals[output] = normalMatrix.MultiplyVector(sourceNormals[original]);
                }

                target.AddBlendShapeFrame(source.GetBlendShapeName(shape), source.GetBlendShapeFrameWeight(shape, frame),
                    positions, normals, null);
            }
        }
    }
}

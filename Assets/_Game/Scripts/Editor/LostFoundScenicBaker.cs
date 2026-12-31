using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    // Rebuild approved scenic geometry from Blender's explicit corner, material and UV export.
    public static class LostFoundScenicBaker
    {
        private const string Source = "SourceAssets/ChildhoodII/LostFoundScenery/";
        private const string Target = "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt/LostFoundScenery/";
        [Serializable] private sealed class Part
        {
            public string name, texture;
            public float metallic, smoothness;
            public int[] triangles;
        }
        [Serializable] private sealed class Model
        {
            public string name;
            public Vector3[] vertices, normals;
            public Vector2[] uv;
            public Part[] parts;
        }
        public static void Bake()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string name in new[] {"PigeonholeParcels", "ClaimStubs"})
            {
                var data = JsonUtility.FromJson<Model>(File.ReadAllText(Source + name + ".json"));
                if (data.vertices.Length != data.normals.Length || data.vertices.Length != data.uv.Length)
                    throw new InvalidDataException(name);
                var mesh = new Mesh { name = name + "Native", indexFormat = data.vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.vertices = data.vertices;
                mesh.normals = data.normals;
                mesh.uv = data.uv;
                mesh.subMeshCount = data.parts.Length;
                int total = 0;
                for (int i = 0; i < data.parts.Length; i++)
                {
                    var p = data.parts[i];
                    var valid = new List<int>();
                    for (int j = 0; j < p.triangles.Length; j += 3)
                    {
                        int a = p.triangles[j], b = p.triangles[j + 1], c = p.triangles[j + 2];
                        if (Vector3.Cross(data.vertices[b]-data.vertices[a], data.vertices[c]-data.vertices[a]).sqrMagnitude <= 1e-20f)
                            continue;
                        valid.Add(a); valid.Add(b); valid.Add(c);
                    }
                    if (valid.Count == 0) throw new InvalidDataException(name + ": empty submesh");
                    mesh.SetTriangles(valid, i, false); total += valid.Count / 3;
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Target + p.texture + ".png");
                    if (!texture) throw new InvalidDataException(p.texture);
                    var path = Target + name + i.ToString("D2") + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!mat)
                    {
                        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        AssetDatabase.CreateAsset(mat,path);
                    }
                    mat.name = name + i.ToString("D2");
                    mat.SetTexture("_BaseMap",texture);
                    mat.SetColor("_BaseColor",Color.white);
                    mat.SetFloat("_Metallic",p.metallic);
                    mat.SetFloat("_Smoothness",p.smoothness);
                    if (name == "ClaimStubs") mat.SetFloat("_Cull",0f);
                    EditorUtility.SetDirty(mat);
                }
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                var resource = Target + name + "Native.asset";
                var old = AssetDatabase.LoadAssetAtPath<Mesh>(resource);
                if (old) { EditorUtility.CopySerialized(mesh,old); UnityEngine.Object.DestroyImmediate(mesh); }
                else AssetDatabase.CreateAsset(mesh,resource);
                Debug.Log($"FP_LOST_FOUND_NATIVE {name} triangles={total} slots={data.parts.Length} bounds={data.vertices.Min(v=>v.y):F4},{data.vertices.Max(v=>v.y):F4}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
    }
}

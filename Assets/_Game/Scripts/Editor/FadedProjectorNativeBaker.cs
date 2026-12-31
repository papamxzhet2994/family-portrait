using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Bake importer unit/handedness conversion into the exact two static native
    // meshes. Raw .01/100 FBX transform cannot be discarded by assigning its mesh.
    public static class FadedProjectorNativeBaker
    {
        private const string Source = "Assets/_Game/Art/Environment/ChildhoodII/FadedProjector/FadedProjector.fbx";
        private const string Native = "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIFadedProjector/";
        private const string MaterialPath = "Assets/_Game/Resources/ChildhoodIFurniture/SlideProjectorCart/FP_SlideProjectorCart.mat";
        public static void Bake()
        {
            System.IO.Directory.CreateDirectory(Native);AssetDatabase.Refresh();
            var importer = (ModelImporter)AssetImporter.GetAtPath(Source);
            if (!importer) throw new InvalidOperationException("Missing FadedProjector FBX.");
            bool readable = importer.isReadable;
            if (!readable) { importer.isReadable = true; importer.SaveAndReimport(); }
            try
            {
                var filters = AssetDatabase.LoadAssetAtPath<GameObject>(Source).GetComponentsInChildren<MeshFilter>(true);
                if (filters.Length != 2) throw new InvalidOperationException($"Expected two source parts, got {filters.Length}.");
                foreach (string name in new[] { "Cart", "OpticalHead" })
                {
                    var filter = filters.Single(f => f.name == name || f.sharedMesh.name == name + "_Geometry" || f.sharedMesh.name == name);
                    var mat = filter.GetComponent<MeshRenderer>().sharedMaterials;
                    if (mat.Length != 1 || mat[0] != AssetDatabase.LoadAssetAtPath<Material>(MaterialPath))
                        throw new InvalidOperationException(name + " source material remap missing.");
                    var mesh = Object.Instantiate(filter.sharedMesh);
                    mesh.name = name + "Native";
                    // Established ChildhoodII native coordinate correction:
                    // Blender XYZ -> intended Unity (x,z,-y), including X reflection.
                    Matrix4x4 matrix = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)) * filter.transform.localToWorldMatrix;
                    Matrix4x4 normals = matrix.inverse.transpose;
                    var v = mesh.vertices; var n = mesh.normals; var t = mesh.tangents;
                    for (int i = 0; i < v.Length; i++) v[i] = matrix.MultiplyPoint3x4(v[i]);
                    for (int i = 0; i < n.Length; i++) n[i] = normals.MultiplyVector(n[i]).normalized;
                    for (int i = 0; i < t.Length; i++)
                    {
                        Vector3 d = matrix.MultiplyVector(new Vector3(t[i].x,t[i].y,t[i].z)).normalized;
                        t[i] = new Vector4(d.x,d.y,d.z,t[i].w*Mathf.Sign(matrix.determinant));
                    }
                    if (matrix.determinant < 0f)
                    {
                        for (int sub = 0; sub < mesh.subMeshCount; sub++)
                        {
                            int[] indices = mesh.GetTriangles(sub,true);
                            for (int i=0;i<indices.Length;i+=3) (indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
                            mesh.SetTriangles(indices,sub,false);
                        }
                    }
                    mesh.vertices=v;mesh.normals=n;mesh.tangents=t;mesh.RecalculateBounds();
                    Vector3 lo = name == "Cart" ? new Vector3(-.345f,.00065323f,-.2550001f) : new Vector3(-.21685147f,.74884182f,-.25386479f);
                    Vector3 hi = name == "Cart" ? new Vector3(.345f,.7528916f,.25759557f) : new Vector3(.21545282f,1.00600004f,.22147453f);
                    int expected = name == "Cart" ? 6128 : 11408;
                    if (Vector3.Distance(mesh.bounds.min,lo)>.002f || Vector3.Distance(mesh.bounds.max,hi)>.002f ||
                        mesh.subMeshCount!=1 || mesh.GetIndexCount(0)!=expected*3 || n.Length!=v.Length || t.Length!=v.Length)
                        throw new InvalidOperationException($"{name} cannot be fitted safely: {mesh.bounds} vs {lo}/{hi}, tris {mesh.GetIndexCount(0)/3}.");
                    // Optical glass really lies near the measured center. This guards
                    // against silently mirrored native parts even if their envelope is similar.
                    if (name == "OpticalHead" && v.Min(p=>Vector3.Distance(p,new Vector3(-.08315225f,.86697954f,-.20965591f)))>.012f)
                        throw new InvalidOperationException("Native lens center is absent/mirrored.");
                    string path=Native+name+"Native.asset";
                    var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!existing) AssetDatabase.CreateAsset(mesh,path);
                    else { EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(existing); }
                    Debug.Log($"FP_FADED_PROJECTOR_BAKE {path} {mesh.bounds} tris={expected} material={mat[0].name} GUID={AssetDatabase.AssetPathToGUID(path)}");
                }
                AssetDatabase.SaveAssets();
            }
            finally { if (!readable) { importer=(ModelImporter)AssetImporter.GetAtPath(Source);importer.isReadable=false;importer.SaveAndReimport(); } }
        }
    }
}
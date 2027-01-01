using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Static room art only. Native mesh geometry changes on the exact named legacy objects.
    public static class ChildhoodIIMirrorSlideOilclothAuthor
    {
        private const string Art="Assets/_Game/Art/Environment/ChildhoodII/MirrorSlideAndOilcloth/";
        private const string Rooms="Assets/_Game/Floors/ChildhoodII/Rooms/";
        private static readonly Vector3 GlassSize=new(.43f,.04f,.33f),SlideSize=new(.19f,.03f,.25f),ClothSize=new(.98f,.017f,.57f),WoodSize=new(.32f,1.73f,.12f);
        private const string Solid="Fitted backboard solid";
        public static void BakeAndApply()
        {
            AssetDatabase.Refresh();
            Bake("MirrorShardA",GlassSize);Bake("MirrorShardB",GlassSize);
            Bake("BrokenFamilySlide",SlideSize);Bake("TornOilcloth",ClothSize);
            Bake("StrippedMirrorBackboardA",WoodSize);Bake("StrippedMirrorBackboardB",WoodSize);
            MakeMaterial("Glass",.57f,.79f);MakeMaterial("Slide",.06f,.47f);MakeMaterial("Cloth",0f,.29f);MakeMaterial("Wood",.03f,.24f);
            ApplyAll();AssetDatabase.SaveAssets();
        }
        private static void MakeMaterial(string name,float metal,float smooth)
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Remnants_Albedo.png");
            if(!texture)throw new InvalidOperationException("Missing remnants atlas");
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader)throw new InvalidOperationException("URP Lit missing");
            string path=Art+"FP_Remnant"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
            mat.SetTexture("_BaseMap",texture);mat.SetColor("_BaseColor",Color.white);
            mat.SetFloat("_Metallic",metal);mat.SetFloat("_Smoothness",smooth);
            EditorUtility.SetDirty(mat);
        }
        private static void Bake(string name,Vector3 originalScale)
        {
            var path=Art+name+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            if(importer==null)throw new InvalidOperationException(path);
            importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.SaveAndReimport();
            var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);var source=root.GetComponentsInChildren<MeshFilter>(true).Single();
            var mesh=Object.Instantiate(source.sharedMesh);mesh.name=name+"Native";
            var matrix=Matrix4x4.Scale(new Vector3(1/originalScale.x,1/originalScale.y,1/originalScale.z))
                * Matrix4x4.Scale(new Vector3(-1,1,1))*source.transform.localToWorldMatrix;
            var normalMatrix=matrix.inverse.transpose;
            var v=mesh.vertices;var n=mesh.normals;var t=mesh.tangents;
            for(int i=0;i<v.Length;i++)v[i]=matrix.MultiplyPoint3x4(v[i]);
            for(int i=0;i<n.Length;i++)n[i]=normalMatrix.MultiplyVector(n[i]).normalized;
            for(int i=0;i<t.Length;i++){var dir=matrix.MultiplyVector(new Vector3(t[i].x,t[i].y,t[i].z)).normalized;t[i]=new Vector4(dir.x,dir.y,dir.z,t[i].w*Mathf.Sign(matrix.determinant));}
            if(matrix.determinant<0)
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    int[] indices=mesh.GetTriangles(sub,true);
                    for(int i=0;i<indices.Length;i+=3)(indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
                    mesh.SetTriangles(indices,sub,false);
                }
            mesh.vertices=v;mesh.normals=n;mesh.tangents=t;mesh.RecalculateBounds();
            if(mesh.subMeshCount!=1 || mesh.uv.Length!=mesh.vertexCount || mesh.vertexCount<20)throw new InvalidOperationException("Incomplete native geometry: "+name);
            var native=Art+name+"Native.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(native);
            if(!old)AssetDatabase.CreateAsset(mesh,native);else{EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(mesh);}
            Debug.Log($"FP_CH2_FLOOR_REMNANT {name} triangles={mesh.GetIndexCount(0)/3} bounds={mesh.bounds}");
            importer.isReadable=false;importer.SaveAndReimport();
        }
        internal static void ApplyAll()
        {
            if(!AssetDatabase.LoadAssetAtPath<Material>(Art+"FP_RemnantGlass.mat"))return;
            ApplyRoom("ch2-mirror-seam","Splintered reflection",new[]{"MirrorShardA","MirrorShardB"},"Glass",5,.012f,false);
            ApplyRoom("ch2-mirror-seam","Stripped backboard",new[]{"StrippedMirrorBackboardA","StrippedMirrorBackboardB"},"Wood",5,.900f,true);
            ApplyRoom("ch2-faded-projection","Broken slide in its tray",new[]{"BrokenFamilySlide"},"Slide",7,.007f,false);
            ApplyRoom("ch2-sideways-kitchen","Oil cloth remnant",new[]{"TornOilcloth"},"Cloth",4,.024f,false);
        }
        private static void ApplyRoom(string id,string objectName,string[] models,string kind,int count,float groundedY,bool solid)
        {
            var path=Rooms+id+".prefab";var room=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"FP_Remnant"+kind+".mat");
                if(!material)throw new InvalidOperationException("Missing remnants material: "+kind);
                var targets=room.GetComponentsInChildren<Transform>(true).Where(t=>t.name==objectName)
                    .OrderBy(t=>t.localPosition.x).ThenBy(t=>t.localPosition.z).ToArray();
                if(targets.Length!=count)throw new InvalidOperationException($"Unexpected {objectName} count {targets.Length}");
                for(int i=0;i<targets.Length;i++)
                {
                    var target=targets[i];var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+models[i%models.Length]+"Native.asset");
                    if(!mesh)throw new InvalidOperationException("Missing native mesh "+models[i%models.Length]);
                    target.GetComponent<MeshFilter>().sharedMesh=mesh;
                    target.GetComponent<MeshRenderer>().sharedMaterials=new[]{material};
                    Vector3 pos=target.localPosition;pos.y=groundedY;target.localPosition=pos;
                    if(solid)FitBoardSolid(target,mesh.bounds);
                }
                PrefabUtility.SaveAsPrefabAsset(room,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(room);}
        }
        private static void FitBoardSolid(Transform board,Bounds bounds)
        {
            var holder=board.Find(Solid);
            if(!holder){holder=new GameObject(Solid).transform;holder.SetParent(board,false);}
            int layer=LayerMask.NameToLayer("EnvironmentSolid");
            if(layer<0)throw new InvalidOperationException("Missing EnvironmentSolid layer");
            holder.gameObject.layer=layer;
            var box=holder.GetComponent<BoxCollider>();if(!box)box=holder.gameObject.AddComponent<BoxCollider>();
            // Narrow actual plywood body against the wall, not a blocking volume across the room.
            box.center=bounds.center;box.size=bounds.size;box.isTrigger=false;
        }
    }
}

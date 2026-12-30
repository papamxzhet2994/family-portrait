using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // The Blender FBX importer stores unit/axis conversion on its model root.
    // Bake that matrix into the standalone static meshes used by room prefabs.
    public static class ChildhoodIINativeVisualBaker
    {
        [Serializable] private sealed class Row
        {
            public string source, sourceGuid, native, nativeGuid, mesh, bounds;
            public int submeshes, triangles;
            public string[] materials, materialGuids;
        }
        [Serializable] private sealed class Manifest { public Row[] rows; }
        public static void Bake()
        {
            const string root="Assets/_Game/Art/Environment/ChildhoodII/";
            var files = new List<string>{root+"RepairCart/RepairCart.fbx",root+"LaundryFrame/LaundryFrame.fbx",root+"RibbonCrate/RibbonCrate.fbx"};
            files.AddRange(Directory.GetFiles(root+"SidewaysKitchen","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"LandingStairs","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"PaintedSupplyPipeSystem","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"NurserySplitToyBlocks","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"FrayedRunnerReuse","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"MirrorRepairStall","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"ServiceShutters","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"ClockmakerBench","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"ReelShelves","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"PressingBoards","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"BargainDeskPaymentTray","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"RewindBenchLooseTape","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"QuietNookWindowsill","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"TwinStandTapePractice","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            files.AddRange(Directory.GetFiles(root+"PaperLayersFoldedEnvelope","*.fbx").Select(x=>x.Replace('\\','/')).OrderBy(x=>x));
            string selected=System.Environment.GetEnvironmentVariable("FP_CH2_NATIVE_ONLY");
            if(!string.IsNullOrEmpty(selected)) files=files.Where(path=>selected.Split(';').Contains(path)).ToList();
            if(files.Count==0) throw new InvalidOperationException("No approved FBX meshes selected for bake.");
            var rows=new List<Row>();
            foreach(var path in files)
            {
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                bool readable=importer.isReadable;
                if(!readable){importer.isReadable=true;importer.SaveAndReimport();}
                try
                {
                    var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var filter=model.GetComponentsInChildren<MeshFilter>(true).Single();
                    var renderer=filter.GetComponent<MeshRenderer>();
                    var mesh=Object.Instantiate(filter.sharedMesh);
                    mesh.name=filter.sharedMesh.name+"Native";
                    var matrix=filter.transform.localToWorldMatrix;
                    // Stair, pipe and grounded block components are authored against exact Unity local support coordinates M^-1=(x,z,-y).
                    // Blender/FBX handedness adds the X reflection; undo it only for these fitted components.
                    if(path.Contains("/LandingStairs/")||path.Contains("/PaintedSupplyPipeSystem/")||path.Contains("/NurserySplitToyBlocks/")||path.Contains("/FrayedRunnerReuse/")||path.Contains("/MirrorRepairStall/")||path.Contains("/ServiceShutters/")||path.Contains("/ClockmakerBench/")||path.Contains("/ReelShelves/")||path.Contains("/PressingBoards/")||path.Contains("/BargainDeskPaymentTray/")||path.Contains("/RewindBenchLooseTape/")||path.Contains("/QuietNookWindowsill/")||path.Contains("/TwinStandTapePractice/")||path.Contains("/PaperLayersFoldedEnvelope/"))matrix=Matrix4x4.Scale(new Vector3(-1,1,1))*matrix;
                    var normalMatrix=matrix.inverse.transpose;
                    var v=mesh.vertices;var n=mesh.normals;var t=mesh.tangents;
                    for(int i=0;i<v.Length;i++)v[i]=matrix.MultiplyPoint3x4(v[i]);
                    for(int i=0;i<n.Length;i++)n[i]=normalMatrix.MultiplyVector(n[i]).normalized;
                    for(int i=0;i<t.Length;i++){var d=matrix.MultiplyVector(new Vector3(t[i].x,t[i].y,t[i].z)).normalized;t[i]=new Vector4(d.x,d.y,d.z,t[i].w*Mathf.Sign(matrix.determinant));}
                    if(matrix.determinant<0)
                    {
                        for(int sub=0;sub<mesh.subMeshCount;sub++)
                        {
                            if(mesh.GetTopology(sub)!=MeshTopology.Triangles)throw new InvalidOperationException("Cannot reverse non-triangle submesh: "+path);
                            int[] indices=mesh.GetTriangles(sub,true);
                            for(int i=0;i<indices.Length;i+=3)(indices[i+1],indices[i+2])=(indices[i+2],indices[i+1]);
                            mesh.SetTriangles(indices,sub,false);
                        }
                    }
                    mesh.vertices=v;mesh.normals=n;mesh.tangents=t;mesh.RecalculateBounds();
                    if(renderer.sharedMaterials.Length!=mesh.subMeshCount)throw new InvalidOperationException($"{path}: materials={renderer.sharedMaterials.Length} vs mesh={mesh.subMeshCount}");
                    if(renderer.sharedMaterials.Any(m=>m==null))throw new InvalidOperationException("Missing mapped material: "+path);
                    string specialGroup = new[]{ "BargainDeskPaymentTray", "RewindBenchLooseTape", "QuietNookWindowsill", "TwinStandTapePractice", "PaperLayersFoldedEnvelope" }.FirstOrDefault(name => path.Contains("/" + name + "/"));
                    var native=specialGroup!=null ? "Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt/"+specialGroup+"/"+Path.GetFileNameWithoutExtension(path)+"Native.asset" : path.Substring(0,path.Length-4)+"Native.asset";
                    var existing=AssetDatabase.LoadAssetAtPath<Mesh>(native);
                    if(existing==null)AssetDatabase.CreateAsset(mesh,native);
                    else{EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(mesh);}
                    var mappedMaterials=path.Contains("/NurserySplitToyBlocks/") ? new[]{AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Resources/ChildhoodIFurniture/WoodBuildingBlocks/FPR_WoodBuildingBlocks.mat")} : renderer.sharedMaterials;
                    if(mappedMaterials.Any(m=>m==null))throw new InvalidOperationException("Missing fitted material: "+path);
                    var row=new Row{source=path,sourceGuid=AssetDatabase.AssetPathToGUID(path),native=native,nativeGuid=AssetDatabase.AssetPathToGUID(native),mesh=mesh.name,bounds=mesh.bounds.ToString("F5"),submeshes=mesh.subMeshCount,triangles=Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(int)mesh.GetIndexCount(i)/3),materials=mappedMaterials.Select(m=>m.name).ToArray(),materialGuids=mappedMaterials.Select(m=>AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m))).ToArray()};
                    Debug.Log($"FP_NATIVE_BAKE {row.source} -> {row.native} {row.bounds} materials={string.Join(",",row.materials)}");rows.Add(row);
                }
                finally{if(!readable){importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.isReadable=false;importer.SaveAndReimport();}}
            }
            AssetDatabase.SaveAssets();
            string output=System.Environment.GetEnvironmentVariable("FP_CH2_NATIVE_MANIFEST");
            if(string.IsNullOrEmpty(output))
            {
                if(!string.IsNullOrEmpty(selected))throw new InvalidOperationException("A selective bake requires a separate FP_CH2_NATIVE_MANIFEST path.");
                output="SourceAssets/Environment/ChildhoodII/native-visual-manifest.json";
            }
            File.WriteAllText(output,JsonUtility.ToJson(new Manifest{rows=rows.ToArray()},true));
        }
    }
}
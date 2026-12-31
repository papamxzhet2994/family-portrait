#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    public static class HazardModelNativeBaker
    {
        private const string Source="SourceAssets/Environment/ChildhoodII/HazardModels/";
        private const string Path="Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIHazardModels/";
        [Serializable] private sealed class Manifest { public Model[] models; public Paint[] materials; }
        [Serializable] private sealed class Model { public string id,source;public Part[] parts;public int triangles; }
        [Serializable] private sealed class Part { public string id,child,sha256;public int vertices,triangles;public string[] slots;public float[] min,max; }
        [Serializable] private sealed class Paint { public string name;public float roughness,metallic,normal; }
        private static readonly string[] Ids={"WireJunction","FaultCRT","FallingArmoire","PendulumCabinet","FracturedMirror",
            "WindupSnail","SplitToy","SlidingChair","SlidingNightstand","FaultReceiver","SequenceMeter"};

        public static void Bake()
        {
            AssetDatabase.Refresh();
            Manifest spec=JsonUtility.FromJson<Manifest>(File.ReadAllText(Source+"native_manifest.json"));
            if(spec==null||spec.models==null||spec.models.Length!=Ids.Length||
                !Ids.SequenceEqual(spec.models.Select(m=>m.id))||
                spec.models.Select(m=>m.source).Distinct().Count()!=Ids.Length)throw new InvalidDataException("Hazard model manifest mismatch");
            Shader lit=Shader.Find("Universal Render Pipeline/Lit");
            if(!lit)throw new InvalidOperationException("URP Lit missing");
            var meshes=new Dictionary<string,Mesh>();
            foreach(var model in spec.models)
            {
                if(model.parts.Sum(p=>p.triangles)!=model.triangles||model.parts.Length<1||model.parts.Length>2)
                    throw new InvalidDataException(model.id+" part manifest");
                foreach(var part in model.parts)meshes.Add(part.id,Read(part));
            }
            var mats=new Dictionary<string,Material>();
            foreach(var paint in spec.materials.Where(m=>spec.models.Any(model=>model.parts.Any(p=>p.slots.Contains(m.name)))))
            {
                var m=new Material(lit){name=paint.name};
                m.SetTexture("_BaseMap",Texture(paint.name+"_Albedo",false));m.SetTexture("_BumpMap",Texture(paint.name+"_Normal",true));
                m.SetColor("_BaseColor",Color.white);m.SetFloat("_Metallic",paint.metallic);m.SetFloat("_Smoothness",1f-paint.roughness);
                m.SetFloat("_BumpScale",paint.normal);m.EnableKeyword("_NORMALMAP");m.SetFloat("_Surface",0);m.SetFloat("_AlphaClip",0);
                m.SetFloat("_ZWrite",1);m.SetFloat("_Cull",(float)CullMode.Back);m.renderQueue=(int)RenderQueue.Geometry;
                mats.Add(paint.name,Save(m,Path+paint.name+".mat"));
            }
            foreach(var model in spec.models)
            {
                var host=new GameObject(model.id);
                try
                {
                    foreach(var part in model.parts)
                    {
                        Mesh mesh=Save(meshes[part.id],Path+part.id+".asset");
                        var child=new GameObject(part.child);child.transform.SetParent(host.transform,false);
                        child.AddComponent<MeshFilter>().sharedMesh=mesh;
                        var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=part.slots.Select(x=>mats[x]).ToArray();
                        r.lightProbeUsage=LightProbeUsage.Off;
                    }
                    var prefab=PrefabUtility.SaveAsPrefabAsset(host,Path+model.id+".prefab");
                    if(!prefab)throw new InvalidOperationException("Prefab save failed "+model.id);
                    Debug.Log($"FP_HAZARD_ART_BAKE {model.source} => {model.id} triangles={model.triangles} parts={model.parts.Length}");
                }
                finally{Object.DestroyImmediate(host);}
            }
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        }
        private static T Save<T>(T asset,string path) where T:Object
        {
            T existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!existing){AssetDatabase.CreateAsset(asset,path);return asset;}
            EditorUtility.CopySerialized(asset,existing);Object.DestroyImmediate(asset);EditorUtility.SetDirty(existing);return existing;
        }
        private static Texture2D Texture(string name,bool normal)
        {
            string path=Path+name+".png";var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer)throw new InvalidOperationException("Missing map "+path);
            var expected=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            if(importer.textureType!=expected||importer.sRGBTexture==normal||!importer.mipmapEnabled||
                importer.maxTextureSize!=512||importer.npotScale!=TextureImporterNPOTScale.None)
            {
                importer.textureType=expected;importer.sRGBTexture=!normal;importer.mipmapEnabled=true;importer.maxTextureSize=512;
                importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!tex||tex.width!=384||tex.height!=384)throw new InvalidOperationException("Map dimensions "+path);
            return tex;
        }
        private static Vector3 V(float[] a)=>new(a[0],a[1],a[2]);
        private static Mesh Read(Part part)
        {
            byte[] data=File.ReadAllBytes(Source+part.id+".bin");
            using(var hash=SHA256.Create())
            {
                string actual=BitConverter.ToString(hash.ComputeHash(data)).Replace("-","").ToLowerInvariant();
                if(actual!=part.sha256)throw new InvalidDataException(part.id+" data SHA mismatch");
            }
            using var r=new BinaryReader(new MemoryStream(data));
            if(new string(r.ReadChars(4))!="FPH1"||r.ReadInt32()!=part.vertices||r.ReadInt32()!=part.slots.Length)
                throw new InvalidDataException(part.id+" binary header invalid");
            var v=new Vector3[part.vertices];var normals=new Vector3[v.Length];var tangent=new Vector4[v.Length];var uv=new Vector2[v.Length];
            Vector3 V3()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int i=0;i<v.Length;i++)
            {
                v[i]=V3();normals[i]=V3();tangent[i]=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                if(Mathf.Abs(normals[i].sqrMagnitude-1f)>.005f||
                    Mathf.Abs(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z).sqrMagnitude-1f)>.005f||
                    Mathf.Abs(tangent[i].w)!=1f||float.IsNaN(uv[i].x)||float.IsNaN(uv[i].y))
                    throw new InvalidDataException(part.id+" invalid normal/UV");
            }
            var mesh=new Mesh{name=part.id,indexFormat=v.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.vertices=v;mesh.normals=normals;mesh.tangents=tangent;mesh.uv=uv;mesh.subMeshCount=part.slots.Length;
            int total=0;
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                int count=r.ReadInt32();if(count<=0||count%3!=0||count>part.triangles*3)throw new InvalidDataException(part.id+" invalid submesh");
                var ix=new int[count];for(int i=0;i<count;i++){ix[i]=r.ReadInt32();if(ix[i]<0||ix[i]>=v.Length)throw new InvalidDataException(part.id+" index");}
                mesh.SetTriangles(ix,s,false);total+=count/3;
            }
            mesh.RecalculateBounds();
            if(total!=part.triangles||r.BaseStream.Position!=r.BaseStream.Length||
                Vector3.Distance(mesh.bounds.min,V(part.min))>.00001f||Vector3.Distance(mesh.bounds.max,V(part.max))>.00001f)
                throw new InvalidDataException(part.id+" bounds/triangles");
            return mesh;
        }
    }
}
#endif

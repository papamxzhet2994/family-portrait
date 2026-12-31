#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Reproducible bake from the approved, reimported FBX vertex data. The binary conversion
    // by export_native.py already resolves FBX unit scale and Blender -> Unity joint-local axes.
    public static class BossSummonNativeBaker
    {
        private const string Source="SourceAssets/Enemies/ChildhoodII/BossSummons/";
        private const string Path="Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIBossSummons/";
        private static readonly (string name,int vertices,int triangles,int slots,Vector3 min,Vector3 max)[] Parts =
        {
            ("New_Doll_SpoolCoat",2352,2444,6,new(-.1487674f,.2850008f,-.0753998f),new(.1512701f,1.1304998f,.0846809f)),
            ("New_Doll_WoodenMask",3048,4816,3,new(-.1069172f,-.0870000f,-.0669636f),new(.1101715f,.1340000f,.0808438f)),
            ("New_Doll_ShoulderL",1335,1544,4,new(-.1731625f,-.3545204f,-.0499973f),new(.0144882f,.0260000f,.1253198f)),
            ("New_Doll_ShoulderR",1336,1544,4,new(-.0144882f,-.3545204f,-.0499973f),new(.1731625f,.0260000f,.1253198f)),
            ("New_Doll_HipHinge",2204,2824,4,new(-.128f,-.259f,-.052f),new(.128f,.0293488f,.112f)),
            ("New_Hand_PalmCuff",1542,1936,3,new(-.143f,-.066f,-.2497392f),new(.141f,.0688287f,.144f)),
            ("New_Hand_Digit0",636,768,3,new(-.0309292f,-.0654634f,-.0153162f),new(.029f,.0404728f,.1930393f)),
            ("New_Hand_Digit1",637,768,3,new(-.029f,-.0660071f,-.0149017f),new(.029f,.0404771f,.2216415f)),
            ("New_Hand_Digit2",636,768,3,new(-.029f,-.0654634f,-.0153162f),new(.0309292f,.0404728f,.1930393f)),
            ("New_Hand_Digit3",644,768,3,new(-.1175780f,-.0654230f,-.0240124f),new(.0263071f,.0404709f,.1508040f))
        };
        // Same roughness and normal strengths as the approved Blender materials.
        private static readonly (string name,float rough,float metal,float normal)[] Paint =
        {
            ("Wood",.64f,0f,.45f),("Mask",.61f,0f,.45f),("Coat",.89f,0f,.45f),
            ("Cuff",.94f,0f,.45f),("ClothTrim",.91f,0f,.45f),("Shoes",.74f,0f,.45f),
            ("Brass",.50f,.22f,.45f),("Twine",.94f,0f,.45f),("Void",.98f,0f,.45f),
            ("Skin",.72f,0f,.26f),("Nail",.53f,0f,.26f),("SkinFold",.78f,0f,.26f)
        };
        public static void Bake()
        {
            AssetDatabase.Refresh();
            Shader lit=Shader.Find("Universal Render Pipeline/Lit");
            if(!lit) throw new InvalidOperationException("URP Lit missing");
            var meshes=Parts.Select(ReadMesh).ToArray();
            foreach(var paint in Paint)
            {
                string key="FP_Summon_"+paint.name;
                Texture2D albedo=Texture(key+"_Albedo",false),normal=Texture(key+"_Normal",true);
                foreach(bool fade in new[]{false,true})
                {
                    var mat=new Material(lit) { name=key+(fade?"_Fade":"") };
                    mat.SetTexture("_BaseMap",albedo);mat.SetTexture("_BumpMap",normal);
                    mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Metallic",paint.metal);
                    mat.SetFloat("_Smoothness",1f-paint.rough);mat.SetFloat("_BumpScale",paint.normal);
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetFloat("_Surface",fade?1:0);mat.SetFloat("_Blend",0);mat.SetFloat("_BlendModePreserveSpecular",0);
                    mat.SetFloat("_AlphaClip",0);mat.DisableKeyword("_ALPHATEST_ON");
                    mat.SetFloat("_Cull",(float)CullMode.Back);
                    mat.SetFloat("_ZWrite",fade?0:1);mat.SetFloat("_SrcBlend",(float)(fade?BlendMode.SrcAlpha:BlendMode.One));
                    mat.SetFloat("_DstBlend",(float)(fade?BlendMode.OneMinusSrcAlpha:BlendMode.Zero));
                    mat.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);
                    mat.SetFloat("_DstBlendAlpha",(float)(fade?BlendMode.OneMinusSrcAlpha:BlendMode.Zero));
                    if(fade)mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");mat.DisableKeyword("_ALPHAMODULATE_ON");
                    mat.SetOverrideTag("RenderType",fade?"Transparent":"Opaque");
                    mat.renderQueue=(int)(fade?RenderQueue.Transparent:RenderQueue.Geometry);
                    mat.SetShaderPassEnabled("ShadowCaster",false);
                    Save(mat,Path+mat.name+".mat");
                }
            }
            for(int i=0;i<Parts.Length;i++)
            {
                Save(meshes[i],Path+Parts[i].name+".asset");
                Debug.Log($"FP_SUMMON_BAKE {Parts[i].name} vertices={Parts[i].vertices} tris={Parts[i].triangles} local min/max={Parts[i].min}/{Parts[i].max}");
            }
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        }
        private static Texture2D Texture(string name,bool normal)
        {
            string path=Path+name+".png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer)throw new InvalidOperationException("Missing map "+path);
            var expected=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            if(importer.textureType!=expected||importer.sRGBTexture==normal||!importer.mipmapEnabled||importer.maxTextureSize!=512||importer.npotScale!=TextureImporterNPOTScale.None)
            {
                importer.textureType=expected;
                importer.sRGBTexture=!normal;importer.mipmapEnabled=true;importer.maxTextureSize=512;
                importer.npotScale=TextureImporterNPOTScale.None;
                importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!tex||tex.width!=384||tex.height!=384)throw new InvalidOperationException("Incorrect map dimensions "+path);
            return tex;
        }
        private static void Save<T>(T asset,string path) where T:Object
        {
            T existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!existing)AssetDatabase.CreateAsset(asset,path);
            else{EditorUtility.CopySerialized(asset,existing);Object.DestroyImmediate(asset);EditorUtility.SetDirty(existing);}
        }
        private static Mesh ReadMesh((string name,int vertices,int triangles,int slots,Vector3 min,Vector3 max) part)
        {
            using var r=new BinaryReader(File.OpenRead(Source+part.name+".bin"));
            if(new string(r.ReadChars(4))!="FPS1"||r.ReadInt32()!=part.vertices||r.ReadInt32()!=part.slots)
                throw new InvalidDataException(part.name+" native header mismatch");
            var v=new Vector3[part.vertices];var normals=new Vector3[v.Length];var tangent=new Vector4[v.Length];var uv=new Vector2[v.Length];
            Vector3 V3()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int i=0;i<v.Length;i++)
            {
                v[i]=V3();normals[i]=V3();tangent[i]=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                if(Mathf.Abs(normals[i].sqrMagnitude-1f)>.005f||Mathf.Abs(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z).sqrMagnitude-1f)>.005f||
                    Mathf.Abs(tangent[i].w)!=1||uv[i].x<0||uv[i].x>1||uv[i].y<0||uv[i].y>1)
                    throw new InvalidDataException(part.name+" normal/tangent/UV mismatch");
            }
            var mesh=new Mesh { name=part.name };
            mesh.vertices=v;mesh.normals=normals;mesh.tangents=tangent;mesh.uv=uv;mesh.subMeshCount=part.slots;
            int total=0;
            for(int s=0;s<part.slots;s++)
            {
                int count=r.ReadInt32();if(count<=0||count%3!=0||count>part.triangles*3)throw new InvalidDataException(part.name+" invalid submesh");
                var ix=new int[count];
                for(int i=0;i<count;i++){ix[i]=r.ReadInt32();if(ix[i]<0||ix[i]>=v.Length)throw new InvalidDataException(part.name+" invalid index");}
                for(int i=0;i<count;i+=3)if(Vector3.Cross(v[ix[i+1]]-v[ix[i]],v[ix[i+2]]-v[ix[i]]).sqrMagnitude<1e-22f)
                    throw new InvalidDataException(part.name+" degenerate triangle");
                mesh.SetTriangles(ix,s,false);total+=count/3;
            }
            mesh.RecalculateBounds();
            if(r.BaseStream.Position!=r.BaseStream.Length||total!=part.triangles||
               Vector3.Distance(mesh.bounds.min,part.min)>.00001f||Vector3.Distance(mesh.bounds.max,part.max)>.00001f)
                throw new InvalidDataException(part.name+" native extent/triangle mismatch");
            return mesh;
        }
    }
}
#endif

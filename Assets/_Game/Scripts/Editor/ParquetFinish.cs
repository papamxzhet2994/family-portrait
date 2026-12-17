using UnityEditor;
using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;

// Recut parquet, generated in texture space. Alpha stores varnish / rough wear.
namespace FamilyPortrait.Editor
{
    internal static class ParquetFinish
    {
        private const string Root = "Assets/_Game/Art/Environment/AfterDinner/";
        private const int Size = 512;

        private static float Noise(int index)
        {
            uint state = unchecked((uint)index * 0x9E3779B9u);
            state ^= state >> 16;
            state = unchecked(state * 0x85ebca6bu);
            return (state & 65535) / 65535f;
        }

        public static void Build()
        {
            var wood = new Color32[Size * Size];
            var height = new float[Size * Size];
            for(int y=0;y<Size;y++)
            for(int x=0;x<Size;x++)
            {
                int i=y*Size+x;
                float px=(x+.5f)*16/Size, py=(y+.5f)*16/Size;
                int u=FloorToInt(px), v=FloorToInt(py);
                // Four-stave herringbone. Complete each diagonal with a perpendicular plank.
                int band=(u-v+16)%8;
                bool vertical=band>=4;
                int step=vertical?7-band:band;
                int id=vertical ? u+16*((v-step+16)%16)+256 : (u-step+16)%16 + v*16;
                float along=(step+(vertical?py-v:px-u))*.25f;
                float across=vertical?px-u:py-v;
                float joint=Min(Min(across,1-across),4*Min(along,1-along));
                float seal=SmoothStep(.13f,1,joint*25);
                float bevel=SmoothStep(0,1,joint*14);
                float seed=Noise(id+153)*93;
                float dx=along-Noise(id*87+91),dy=across-Noise(id*27+51);
                float core=Exp(-55*dx*dx-14*dy*dy);
                float warp=across+.15f*core+.06f*PerlinNoise(along*4,across*1.7f+seed);
                float fibre=PerlinNoise(along*4+seed,warp*32);
                float rings=PerlinNoise(along*2+seed,warp*7);
                float sap=PerlinNoise(along*8,warp*74+seed);
                float wear=PerlinNoise(px*.77f,py*.77f);
                float grit=Noise(i)-.5f;
                float tone=(.89f+.21f*Noise(id+421))*(.71f+.22f*rings+.17f*fibre+.13f*sap)
                    + .09f*grit-.18f*Pow(core,5)+.055f*(wear-.5f);
                float scratch=SmoothStep(0,1,(sap-.79f)*15)*.15f;
                float varnish=.21f+.24f*wear+.08f*fibre+.04f*grit;
                Color pigment=Color.Lerp(new Color(.37f,.25f,.19f),new Color(.53f,.37f,.245f),Noise(id+7));
                Color board=pigment*(tone+scratch)*seal;
                board.a=varnish*seal;
                wood[i]=board;
                height[i]=.52f*bevel+.13f*fibre+.08f*rings+.065f*grit-scratch;
            }
            var pores=new Color32[wood.Length];
            float H(int x,int y) => height[(y+Size)%Size*Size+(x+Size)%Size];
            for(int y=0;y<Size;y++)
            for(int x=0;x<Size;x++)
            {
                Vector3 n=new Vector3(H(x-1,y)-H(x+1,y),H(x,y-1)-H(x,y+1),1.5f).normalized;
                pores[y*Size+x]=new Color(.5f+n.x*.5f,.5f+n.y*.5f,.5f+n.z*.5f,1);
            }
            const string path=Root+"Old Oak.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.SetTexture("_BaseMap",Map("Oak",wood,false));
            mat.SetTexture("_BumpMap",Map("Oak Relief",pores,true));
            mat.SetFloat("_BumpScale",.8f);
            mat.SetFloat("_Smoothness",.94f);
            mat.SetFloat("_SmoothnessTextureChannel",1);
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
        }

        // Woven face sits inside the original rug's bound edges and fringe.
        public static void Weave(Transform root)
        {
            Color wine = new(.41f, .14f, .105f);
            Color indigo = new(.12f, .13f, .16f);
            Color flax = new(.69f, .48f, .28f);
            Color brick = new(.53f, .23f, .13f);
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                float u = Abs((x + .5f) / Size - .5f) * 28;
                float v = Abs((y + .5f) / Size - .5f) * 20;
                float edge = Min(14 - u, 10 - v);
                float stitch = Abs(Repeat(u + .5f, 1) - .5f) + Abs(Repeat(v + .5f, 1) - .5f);
                float diamond = Abs(Repeat(u + 1, 2) - 1) + Abs(Repeat(v + 1, 2) - 1);
                float rosette = Max(Max(u, v), .68f * (u + v)) + .31f * stitch;
                Color ink = diamond < .32f ? brick : wine;
                if (rosette < 5.2f)
                {
                    ink = rosette > 4.93f || rosette < .47f ? flax : indigo;
                    if (rosette < 3.78f && rosette > 1.94f) ink = diamond < .62f ? flax : brick;
                    if (rosette < 1.46f) ink = diamond < .92f ? wine : flax;
                }
                else if (u + v > 13 || Abs(u - 8) + v < 1.92f)
                    ink = diamond < .51f ? flax : indigo;
                if (edge < 3.15f)
                {
                    ink = edge < .21f || edge > 2.92f ? wine : indigo;
                    if (Abs(edge - 1.55f) < 1.04f)
                    {
                        float bead = Abs(edge - 1.55f) + Abs(Repeat(14-u < 10-v ? v : u, 2) - 1);
                        ink = bead < .29f ? indigo : bead < .57f ? flax : bead < .91f ? brick : indigo;
                    }
                    else if (stitch < .53f) ink = flax;
                }
                float worn = PerlinNoise(u * .4f, v * .6f);
                float thread = .81f + .18f * Noise(i) + .065f * Noise(y) + .06f * (x % 2);
                pixels[i] = Color.Lerp(ink, new Color(.37f,.28f,.22f), worn * .72f) * thread;
            }
            const string path = Root + "Medallion.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", Map("Medallion", pixels, false));
            mat.SetFloat("_Smoothness", .09f);
            EditorUtility.SetDirty(mat);

            const int nx = 20, ny = 14;
            var vertices = new Vector3[(nx + 1) * (ny + 1)];
            var uv = new Vector2[vertices.Length];
            var indices = new int[nx * ny * 6];
            int t = 0;
            for (int y = 0; y <= ny; y++)
            for (int x = 0; x <= nx; x++)
            {
                int i = y * (nx + 1) + x;
                float u = x / (float)nx, v = y / (float)ny;
                uv[i] = new Vector2(u, v);
                vertices[i] = new Vector3((u-.5f)*3.78f + .014f*Noise(i+52), .039f+.004f*Noise(i),
                    (v-.5f)*2.71f + .014f*Noise(i+71));
                if (x == 0 || y == 0) continue;
                indices[t++] = i; indices[t++] = i - nx - 1; indices[t++] = i - 1;
                indices[t++] = i - 1; indices[t++] = i - nx - 1; indices[t++] = i - nx - 2;
            }
            const string meshPath = Root + "Pile.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool create = !mesh;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            if (create) AssetDatabase.CreateAsset(mesh, meshPath);
            else EditorUtility.SetDirty(mesh);
            var rug = new GameObject("Threadbare medallion", typeof(MeshFilter), typeof(MeshRenderer));
            rug.transform.SetParent(root, false);
            rug.transform.localPosition = Vector3.forward * .5f;
            rug.transform.localRotation = Quaternion.Euler(0, -8, 0);
            rug.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = rug.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal static Texture2D Map(string name,Color32[] pixels,bool normal, string folder=Root)
        {
            string path=folder+name+".png";
            var map=new Texture2D(Size,Size,TextureFormat.RGBA32,false,normal);
            map.SetPixels32(pixels);
            File.WriteAllBytes(path,map.EncodeToPNG());
            Object.DestroyImmediate(map);
            AssetDatabase.ImportAsset(path);
            var import=(TextureImporter)AssetImporter.GetAtPath(path);
            import.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            import.sRGBTexture=!normal;
            import.mipmapEnabled=true;
            import.anisoLevel=4;
            import.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    /// <summary>Original texture plates and hero props built at the real scale of the opening set.</summary>
    public static class IntroFilmSetDetail
    {
        private const string ScenePath="Assets/_Game/Scenes/Intro.unity";
        private const string Art="Assets/_Game/Art/";
        private const string Wood=Art+"Materials/Intro/ModernSet/Film Finish Walnut.mat";
        private const string Tex=Art+"Textures/Intro/ModernSet/Film Detail";
        private const string Props=Art+"Models/IntroModernSet/Film Hero Props.asset";
        private const string PropMaterial=Art+"Materials/Intro/ModernSet/Film Printed Wall.mat";
        private const int Size=768;

        [MenuItem("Family Portrait/Cinematics/Author film texture plates and hero props")]
        public static void Apply()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var apartment=scene.GetRootGameObjects().Single(r=>r.name=="Apartment · connected sets").transform;
            var dining=apartment.Cast<Transform>().Single(r=>r.Find("Birthday table")!=null);
            var all=dining.GetComponentsInChildren<Transform>(true);
            var source=AssetDatabase.LoadAllAssetsAtPath(Wood).OfType<Material>().ToArray();
            if(source.Length<4 || AssetDatabase.LoadMainAssetAtPath(Props)!=null) throw new InvalidOperationException("Run the film finish first.");
            if(!AssetDatabase.IsValidFolder(Tex)) AssetDatabase.CreateFolder(Path.GetDirectoryName(Tex).Replace('\\','/'),Path.GetFileName(Tex));
            var wood=AssetDatabase.LoadAssetAtPath<Material>(Wood);
            var fabric=source.Single(m=>m.name=="Film tea-stained cotton");
            var seat=source.Single(m=>m.name=="Film faded check upholstery");
            Paint(wood,Write("Walnut oiled endgrain and pores",Walnut,.0019f),Hex("#D4B79A"),.43f,.58f);
            var cotton=Write("Cotton close weave and soft staining",Cotton,.0012f);
            Paint(fabric,cotton,Hex("#D3C3A6"),.19f,.43f);
            Paint(seat,cotton,Hex("#A66B68"),.11f,.54f);

            var wallpaper=new Material(AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/Intro/ModernSet/Printed wallpaper.mat"))
                {name="Film faded botanical wallpaper"};
            AssetDatabase.CreateAsset(wallpaper,PropMaterial);
            Paint(wallpaper,Write("Faded botanical print and paper creases",Wallpaper,.0017f),Hex("#C3C9C4"),.17f,.52f);
            var linoleum=new Material(AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/Intro/ModernSet/Resilient linoleum with worn seams.mat"))
                {name="Film burnished stone-print linoleum"};
            AssetDatabase.AddObjectToAsset(linoleum,wallpaper);
            Paint(linoleum,Write("Linoleum granules and inset seams",Linoleum,.0011f),Hex("#C8BFAF"),.29f,.42f);
            var amber=new Material(fabric){ name="Heavier amber lampshade fabric" };
            amber.SetColor("_BaseColor",Hex("#C89A68"));
            amber.SetColor("_EmissionColor",new Color(.095f,.060f,.026f));
            amber.EnableKeyword("_EMISSION");
            amber.SetFloat("_Cull",0f);
            AssetDatabase.AddObjectToAsset(amber,wallpaper);
            var cord=new Material(wood){name="Dark cotton birthday cord"};
            cord.SetColor("_BaseColor",Hex("#4A372A"));
            cord.SetFloat("_Smoothness",.10f);
            AssetDatabase.AddObjectToAsset(cord,wallpaper);

            foreach(var room in apartment.Cast<Transform>())
            foreach(var node in room.Cast<Transform>())
            {
                if(node.TryGetComponent(out MeshRenderer r))
                {
                    if(node.name is "Worn linoleum" or "Hall floor" or "Bedroom linoleum") Assign(r,linoleum);
                    if(node.name is "Street wall" or "Far wallpaper" or "Camera-side wallpaper" or
                        "Right wallpaper front" or "Right wallpaper rear" or "Lintel plaster")
                        Assign(r,wallpaper);
                }
            }

            Mesh Store(Mesh mesh)
            {
                if(!AssetDatabase.LoadMainAssetAtPath(Props)) AssetDatabase.CreateAsset(mesh,Props);
                else AssetDatabase.AddObjectToAsset(mesh,Props);
                return mesh;
            }

            var shade=all.Single(t=>t.name=="Amber fabric shade");
            PutMesh(shade, Store(LatheShade()));
            Assign(shade.GetComponent<MeshRenderer>(),amber);
            var tv=all.Single(t=>t.name=="Phosphor glass");
            PutMesh(tv,Store(CurvedTelevision()));
            var pennants=all.Where(t=>t.name.StartsWith("Paper pennant ",StringComparison.Ordinal) && t.childCount>=2)
                .OrderBy(t=>t.localPosition.x).ToArray();
            var paper=Store(PaperFlag());
            for(int i=0;i<pennants.Length;i++)
            {
                var tag=pennants[i];
                var original=tag.Find("Folded paper");
                if(original==null) continue;
                var mat=original.GetComponent<MeshRenderer>().sharedMaterial;
                foreach(Transform old in tag){old.gameObject.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);}
                var flag=Model(tag,"Creased birthday pennant",paper,mat);
                flag.transform.localRotation=Quaternion.Euler(0,(i%3-1)*8,i%2==0?2:-2);
            }
            if(pennants.Length>=2)
            {
                var knots=pennants.Select(p=>p.localPosition+new Vector3(0,.045f,-.020f)).ToArray();
                var stringMesh=Store(Cord(knots));
                Model(dining,"Birthday pennant cord",stringMesh,cord);
            }

            var handles=Store(ServingUtensil());
            foreach(var node in all.Where(t=>t.name=="Cutlery handle"))
            {
                // A real raised metal profile in the same footprint and same serving position.
                PutMesh(node,handles);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save detailed film set.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_FILM_SET_DETAIL authored four seamless PBR surfaces and curved hero props.");
        }

        private readonly struct Plate
        {
            public readonly Texture2D Base,Normal;
            public Plate(Texture2D @base,Texture2D normal){Base=@base;Normal=normal;}
        }
        private delegate (Color color,float height) Surface(float u,float v);

        private static Plate Write(string name,Surface source,float depth)
        {
            var c=new Color32[Size*Size]; var h=new float[c.Length];
            var n=new Color32[c.Length];
            for(int y=0;y<Size;y++) for(int x=0;x<Size;x++)
            {
                int i=y*Size+x;
                var sample=source((x+.5f)/Size,(y+.5f)/Size);
                c[i]=sample.color; h[i]=sample.height;
            }
            for(int y=0;y<Size;y++) for(int x=0;x<Size;x++)
            {
                int i=y*Size+x;
                float dx=h[y*Size+(x+1)%Size]-h[y*Size+(x+Size-1)%Size];
                float dy=h[((y+1)%Size)*Size+x]-h[((y+Size-1)%Size)*Size+x];
                Vector3 normal=new Vector3(-dx*depth*Size,-dy*depth*Size,2f).normalized;
                n[i]=new Color(normal.x*.5f+.5f,normal.y*.5f+.5f,normal.z*.5f+.5f,1);
            }
            return new Plate(WriteMap(name+" - albedo",c,false),WriteMap(name+" - normal",n,true));
        }

        private static Texture2D WriteMap(string name,Color32[] pixels,bool normal)
        {
            string path=Tex+"/"+name+".png";
            var map=new Texture2D(Size,Size,TextureFormat.RGB24,false,normal);
            map.SetPixels32(pixels); map.Apply(false);
            File.WriteAllBytes(path,map.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(map);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!normal; importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize=1024; importer.npotScale=TextureImporterNPOTScale.None;
            importer.alphaSource=TextureImporterAlphaSource.None; importer.mipmapEnabled=true;
            importer.wrapMode=TextureWrapMode.Repeat; importer.anisoLevel=8; importer.filterMode=FilterMode.Trilinear;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Paint(Material m,Plate p,Color tint,float smooth,float normal)
        {
            m.SetTexture("_BaseMap",p.Base);m.SetTexture("_BumpMap",p.Normal);
            m.SetColor("_BaseColor",tint);m.SetFloat("_BumpScale",normal);m.SetFloat("_Smoothness",smooth);
            m.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);
        }

        private static (Color,float) Walnut(float u,float v)
        {
            float wave=.12f*Mathf.Sin(6.28318f*u)+.18f*(Noise(u,v,4f,3.8f,9)-.5f);
            float band=28f*v + .92f*Mathf.Sin(6.28318f*u) + 1.24f*Mathf.Sin(6.28318f*(v*3f+wave)) +
                2.4f*(Noise(u,v,4f,12f,19)-.5f);
            float dark=Mathf.Pow(.5f+.5f*Mathf.Cos(6.28318f*band),8f);
            float narrow=Mathf.Pow(.5f+.5f*Mathf.Cos(6.28318f*(band*3f+.35f*Noise(u,v,12f,44f,27))),7f);
            float pores=Noise(u,v,45,158,13), broad=Noise(u,v,4,8,2);
            Color c=Color.Lerp(new(.28f,.154f,.080f),new(.56f,.365f,.219f),.31f+.48f*broad+.18f*pores);
            c*=1f-.23f*dark-.11f*narrow+.14f*(pores-.5f);
            return(c,.49f-.19f*dark-.13f*narrow+.18f*pores);
        }

        private static (Color,float) Cotton(float u,float v)
        {
            float warp=Mathf.Sin(6.28318f*u*122), weft=Mathf.Sin(6.28318f*v*126);
            float fibers=.042f*warp+.040f*weft+.020f*warp*weft;
            float stain=Mathf.Pow(Mathf.Max(0,Noise(u,v,8,7,69)-.43f),2f)*.80f;
            float slub=Noise(u,v,44,138,33)-.5f;
            float aged=Noise(u,v,5f,10f,40)-.5f;
            Color c=new(.86f,.802f,.714f);
            c*=1f+fibers+slub*.10f+aged*.11f-stain;
            return(c,.48f+fibers*2f+slub*.16f);
        }

        private static (Color,float) Wallpaper(float u,float v)
        {
            float x=Mathf.Repeat(u*3f+.5f,1f)-.5f;
            float y=Mathf.Repeat(v*4f+.5f+Mathf.Floor(u*3f)*.5f,1f)-.5f;
            float stem=Mathf.Abs(x-.080f*Mathf.Sin(y*6.28f));
            float flute=1f-Mathf.SmoothStep(0f,1f,(stem-.008f)*55f);
            float leaf=0;
            for(int k=-1;k<=1;k++)
            {
                float dy=y-k*.24f, dx=x-(k%2==0?.104f:-.094f);
                float oval=(dx+dy*.61f)*(dx+dy*.61f)*91f+dy*dy*175f;
                leaf=Mathf.Max(leaf,1f-Mathf.SmoothStep(0f,1f,(oval-.62f)*2.8f));
            }
            float fleck=Noise(u,v,118,124,27);
            float age=Noise(u,v,5,7,15)*.64f+Noise(u,v,13,24,71)*.36f;
            float seam=Mathf.Abs(u-.5f);
            float mark=1f-Mathf.SmoothStep(0,1,(seam-.0021f)*320f);
            Color tone=Color.Lerp(new(.65f,.675f,.590f),new(.81f,.81f,.728f),age);
            tone=Color.Lerp(tone,new(.48f,.546f,.487f),(.35f*leaf+.14f*flute)*(.64f+.31f*age));
            tone*=.95f+.09f*fleck-.06f*mark;
            return(tone,.47f+.12f*fleck-.07f*mark+.028f*leaf);
        }

        private static (Color,float) Linoleum(float u,float v)
        {
            float shift=Mathf.Floor(v*4f)*.5f;
            float s=Mathf.Repeat(u*4f+shift,1), t=Mathf.Repeat(v*4f,1);
            float edge=Mathf.Min(Mathf.Min(s,1-s),Mathf.Min(t,1-t));
            float seam=1-Mathf.SmoothStep(0f,1f,(edge-.009f)*38f);
            float swirl=Noise(u,v,18f,11f,51),grain=Noise(u,v,190f,186f,11);
            float scuffs=Mathf.Pow(Noise(u,v,32,115,31),4f);
            var c=Color.Lerp(new(.30f,.287f,.255f),new(.56f,.521f,.445f),.30f+swirl*.52f+grain*.14f);
            c*=1f-.26f*seam+.098f*scuffs;
            return(c,.45f+.21f*grain+.051f*swirl-.15f*seam);
        }

        private static float Noise(float u,float v,float sx,float sy,float seed)
        {
            float w=Mathf.SmoothStep(0,1,u),h=Mathf.SmoothStep(0,1,v);
            float a=u*sx+seed,b=v*sy+seed*.91f;
            return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(a,b),Mathf.PerlinNoise(a-sx,b),w),
                Mathf.Lerp(Mathf.PerlinNoise(a,b-sy),Mathf.PerlinNoise(a-sx,b-sy),w),h);
        }

        private static Mesh LatheShade()
        {
            return Grid("Sewn linen shade with rolled top and lower beads",96,24,(u,v)=>{
                float a=u*Mathf.PI*2;
                float rib=Mathf.Sin(a*28f)*.0048f*Mathf.Sin(v*Mathf.PI);
                float trim=.011f*(Mathf.Exp(-v*v*1800f)+Mathf.Exp(-(1-v)*(1-v)*2100f));
                float r=Mathf.Lerp(.983f,.665f,v)+rib+trim;
                return new Vector3(Mathf.Cos(a)*r,v,Mathf.Sin(a)*r);
            },true);
        }

        private static Mesh CurvedTelevision()
        {
            return Grid("Convex television phosphor glass with rounded corners",42,28,(u,v)=>{
                float a=u*2f-1f,b=v*2f-1f;
                return new Vector3(a*.496f*Mathf.Sqrt(1f-.075f*b*b),b*.496f*Mathf.Sqrt(1f-.105f*a*a),
                    -.53f+.184f*a*a+.128f*b*b);
            },true);
        }

        private static Mesh PaperFlag()
        {
            return Grid("Creased paper triangle with curled point",16,18,(u,v)=>{
                float across=(u-.5f)*.176f*(1-v);
                float crease=Mathf.Abs(u-.5f)*.022f+Mathf.Sin(18f*u+.23f)*.0049f;
                return new Vector3(across+.028f*v*v,.048f-v*.237f,-.019f-crease-v*v*.026f);
            });
        }

        private static Mesh ServingUtensil() => Grid("Stamped cutlery handle with pressed border",14,64,(u,v)=>{
            float a=u*Mathf.PI*2;
            float cap=Mathf.Sqrt(Mathf.Clamp01(1f-Mathf.Pow(Mathf.Abs(v-.5f)*2f,14f)));
            float w=(.29f+.19f*Mathf.Sin(v*3.1f))*cap;
            return new Vector3(w*Mathf.Cos(a),.33f*cap*Mathf.Sin(a)+.045f*Mathf.Sin(v*8),v-.5f);
        });

        private static Mesh Cord(Vector3[] knots)
        {
            return Grid("Cotton string connecting the birthday pennants",8,(knots.Length-1)*6,(u,v)=>{
                float t=v*(knots.Length-1);
                int i=Mathf.Min(knots.Length-2,Mathf.FloorToInt(t));
                float blend=t-i;
                Vector3 pos=Vector3.Lerp(knots[i],knots[i+1],blend)-Vector3.up*(.019f*Mathf.Sin(blend*Mathf.PI));
                float a=u*Mathf.PI*2f;
                return pos+.0034f*new Vector3(0,Mathf.Cos(a),Mathf.Sin(a));
            });
        }

        private static Mesh Grid(string name,int columns,int rows,Func<float,float,Vector3> point,bool reverse=false)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var ids=new List<int>();
            for(int j=0;j<=rows;j++) for(int i=0;i<=columns;i++)
            {
                float u=i/(float)columns,v=j/(float)rows;
                vertices.Add(point(u,v));uv.Add(new(u,v));
                if(i==columns||j==rows) continue;
                int a=j*(columns+1)+i,b=a+columns+1;
                ids.AddRange(reverse?new[]{a,b,a+1,a+1,b,b+1}:new[]{a,a+1,b,a+1,b+1,b});
            }
            var m=new Mesh{name=name};m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(ids,0);
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
        }

        private static void PutMesh(Transform node,Mesh mesh)
        {
            var filter=node.GetComponent<MeshFilter>();filter.sharedMesh=mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);EditorUtility.SetDirty(filter);
        }
        private static void Assign(MeshRenderer view,Material material)
        {
            view.sharedMaterial=material;PrefabUtility.RecordPrefabInstancePropertyModifications(view);EditorUtility.SetDirty(view);
        }
        private static GameObject Model(Transform parent,string name,Mesh mesh,Material mat)
        {
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);
            g.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.TwoSided;
            return g;
        }
        private static Color Hex(string hex)=>ColorUtility.TryParseHtmlString(hex,out var color)?color:Color.white;
    }
}

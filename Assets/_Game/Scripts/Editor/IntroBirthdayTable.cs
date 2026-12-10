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
    // Bakes scene-only meshes. The five animated flame transforms are deliberately not edited.
    public static class IntroBirthdayTable
    {
        private const string ScenePath = "Assets/_Game/Scenes/Intro.unity";
        private const string Folder = "Assets/_Game/Art/Models/IntroModernSet";
        private const string Asset = Folder + "/Birthday Table Closeup.asset";
        private const float Tau = Mathf.PI * 2f;

        [MenuItem("Family Portrait/Cinematics/Author birthday table close-up")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var cake = nodes.Single(t => t.name == "Birthday cake and candles");
            if (cake.Find("Hand-decorated birthday cake")) return;
            if (AssetDatabase.LoadMainAssetAtPath(Asset))
                throw new InvalidOperationException("The birthday asset already exists without its scene instance.");

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit is required.");
            var porcelain = new Material(shader) {name = "Ivory glazed porcelain"};
            porcelain.SetColor("_BaseColor", Hex("#C6A982"));
            porcelain.SetFloat("_Smoothness", .61f);
            AssetDatabase.CreateAsset(porcelain, Asset);

            Material ColorMat(string name, string color, float shine, bool twoSided = false)
            {
                var m = new Material(shader) {name=name};
                m.SetColor("_BaseColor", Hex(color));
                m.SetFloat("_Smoothness", shine);
                if (twoSided) m.SetFloat("_Cull",0);
                AssetDatabase.AddObjectToAsset(m,Asset);
                return m;
            }
            var sponge = ColorMat("Dark cocoa crumb", "#FFFFFF", .15f);
            var dark = ColorMat("Set chocolate and warm ganache", "#FFFFFF", .43f);
            var cream = ColorMat("Vanilla buttercream", "#FFFFFF", .32f);
            var berry = ColorMat("Redcurrant glaze", "#A32630", .57f);
            var rim = ColorMat("Worn petroleum-blue underglaze", "#335B55", .58f);
            var ribbon = ColorMat("Tempered chocolate shavings", "#5F3024", .59f, true);
            var paper = ColorMat("Warm paper napkin", "#D7BA93", .20f, true);

            Map(sponge, 23, Hex("#6D412C"), Hex("#351A14"), .82f);
            Map(dark, 31, Hex("#633027"), Hex("#432018"), .25f);
            Map(cream, 45, Hex("#EBD2A3"), Hex("#C49366"), .19f);
            Mesh Save(Geometry g,string name)
            {
                var mesh=g.ToMesh(name);
                AssetDatabase.AddObjectToAsset(mesh,Asset);
                return mesh;
            }

            // Preserve the tabletop footprint, surface height, and candle baselines.
            var tray=cake.Find("Cake stand");
            Assign(tray,Save(Plate(14, .046f),"Fluted porcelain serving platter"),porcelain,rim);
            foreach (Transform child in cake)
            {
                if (child.name is not ("Layer cake" or "Icing top" or "Icing bead")) continue;
                child.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            }
            var hero=new GameObject("Hand-decorated birthday cake").transform;
            hero.SetParent(cake,false);

            var crumb=new Geometry();
            var filling=new Geometry();
            for(int i=0;i<3;i++)
            {
                int k=i;
                crumb.Loft(84, 15, (a,v) => Polar(a, Radius(a)+.0022f*Mathf.Sin(21*a+v*5+k)+.002f*Mathf.Sin(7*a-4*v),
                    .049f+k*.053f+v*.046f+.0022f*Mathf.Sin(5*a+k)+.0018f*Mathf.Sin(11*a+v+k)));
                if(i==2) break;
                filling.Loft(84,8,(a,v)=>Polar(a,Radius(a)+.001f-.0038f*Mathf.Sin(Mathf.PI*v)+.0016f*Mathf.Sin(19*a+k),
                    .091f+k*.053f+v*.015f+.0022f*Mathf.Sin(5*a+k)+.0018f*Mathf.Sin(11*a+1+k)));
            }
            Put(hero,"Exposed hand-cut cocoa sponge",Save(crumb,"Three uneven sponge layers"),sponge);
            Put(hero,"Uneven buttercream filling",Save(filling,"Two pressed buttercream seams"),cream);

            var glaze=new Geometry();
            glaze.Loft(128,18,(a,v)=>
            {
                float drip=.046f*Drip(a,4.35f,.13f)+.034f*Drip(a,5.08f,.095f)+.027f*Drip(a,3.83f,.09f)
                    +.031f*Drip(a,2.62f,.095f)+.017f*Drip(a,.62f,.12f)+.018f*Drip(a,1.56f,.08f);
                float low=.192f+.0035f*Mathf.Sin(13*a+.4f)-drip;
                return Polar(a,Radius(a)+.0005f+.009f*Mathf.Pow(Mathf.Sin(v*Mathf.PI*.88f),.65f),
                    Mathf.Lerp(low,.223f+.0025f*Mathf.Sin(5*a)+.0015f*Mathf.Cos(9*a),v));
            });
            glaze.Loft(128,34,(a,v)=>
            {
                float r=(1-v)*(Radius(a)+.0063f)+v*.00005f;
                float waves=Mathf.Sin(55*r+2.7f*a+2.2f*Mathf.Sin(3*a))*.0014f*Mathf.Clamp01(r/.05f);
                return Polar(a,r,.223f+.0045f*Mathf.Sin(v*Mathf.PI*.96f)+(1-v)*(.0025f*Mathf.Sin(5*a)+.0015f*Mathf.Cos(9*a))+v*(1-v)*waves*4);
            });
            Put(hero,"Hand-poured ganache with six gravity drips",Save(glaze,"Flowing ganache cap and drips"),dark);

            var piped=new Geometry();
            var fruit=new Geometry();
            var curls=new Geometry();
            for(int i=0;i<14;i++)
            {
                int index=i;
                float a=Tau*i/14f+.025f*Mathf.Sin(i*2.35f);
                Vector3 c=Polar(a,.203f+.004f*Mathf.Sin(i*4.18f),.222f);
                piped.Loft(28,16,(t,v)=>
                {
                    float spiral=t-v*(2.5f+.16f*Mathf.Sin(index));
                    float lobes=.79f+.21f*Mathf.Cos(7*spiral)+.035f*Mathf.Sin(3*t+index);
                    float envelope=Mathf.Sin(Mathf.PI*(.18f+.82f*v))*.028f*(1-.45f*v)+.00014f;
                    Vector3 p=Polar(t,envelope*lobes,.037f*v+.002f*Mathf.Sin(7*spiral)*(1-v));
                    return c+p+Polar(a,.012f*v,0);
                });
                if(i%3==0 || i==10)
                {
                    for(int j=0;j<3;j++)
                    {
                        Vector3 f=Polar(a+.062f*(j-1),.171f-.011f*(j%2),.228f);
                        float rad=.010f+.002f*Mathf.Sin(j*2.6f+i);
                        fruit.Loft(16,12,(t,v)=>f+Polar(t,rad*Mathf.Sin(Mathf.PI*v)*(1+.07f*Mathf.Sin(5*t+j)),
                            rad*(1-Mathf.Cos(Mathf.PI*v))*1.18f));
                    }
                }
                if(i%4==1)
                {
                    Vector3 origin=Polar(a,.151f,.228f);
                    Vector3 radial=Polar(a,1,0), tangent=Polar(a+Mathf.PI/2,1,0);
                    curls.Patch(18,6,(u,v)=>
                    {
                        float t=u*4.6f;
                        float curlRadius=.022f-.012f*u;
                        Vector3 center=origin + tangent*(Mathf.Sin(t)*curlRadius)
                            + Vector3.up*(.022f+Mathf.Sin(t-1.3f)*curlRadius) + radial*(u*.022f);
                        return center + (v-.5f)*(.041f*Mathf.Sin(Mathf.PI*(.13f+.84f*u)))*radial
                            + Vector3.up*(.006f*(v-.5f)*(v-.5f)*Mathf.Sin(t+1));
                    },0);
                }
            }
            Put(hero,"Fourteen hand-piped star-tip rosettes",Save(piped,"Twisted fluted buttercream"),cream);
            Put(hero,"Small redcurrant clusters",Save(fruit,"Irregular glazed redcurrants"),berry);
            Put(hero,"Four curled chocolate ribbons",Save(curls,"Rolled chocolate with torn ends"),ribbon);

            var dish=Save(Plate(9,.023f),"Scalloped porcelain side plate");
            var napkin=new Geometry();
            for(int layer=0;layer<3;layer++)
            {
                int k=layer;
                napkin.Patch(14,14,(u,v)=>
                {
                    float x=Mathf.Lerp(-.50f,.53f-.11f*v,u)*(.99f-.09f*k);
                    float z=Mathf.Lerp(-.52f+.075f*k,.46f-.14f*u,v);
                    float y=-.31f+.20f*k+.38f*Mathf.Exp(-90f*Mathf.Pow(u-.45f-.17f*v,2))+.10f*Mathf.Sin(8*u+4*v+k);
                    return new Vector3(x,y,z);
                },0);
            }
            var paperMesh=Save(napkin,"Folded napkin sheets and ridges");
            var table=cake.parent;
            foreach(Transform child in table)
            {
                if(child.name=="Chipped plate") Assign(child,dish,porcelain,rim);
                if(child.name=="Folded paper napkin") Assign(child,paperMesh,paper);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save the birthday table.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_BIRTHDAY_TABLE authored layered cake, chocolate drips, piping and sculpted porcelain.");
        }

        private static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex,out var color)) throw new ArgumentException(hex);
            return color;
        }

        private static Vector3 Polar(float a,float r,float y) => new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
        private static float Radius(float a) => .244f+.0053f*Mathf.Sin(3*a+.45f)+.0036f*Mathf.Sin(7*a-.7f)+.0017f*Mathf.Cos(13*a);
        private static float Drip(float a,float at,float width)
        {
            float d=Mathf.DeltaAngle(a*Mathf.Rad2Deg,at*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            return Mathf.Exp(-d*d/(width*width));
        }

        private static Geometry Plate(int flutes,float amplitude)
        {
            var g=new Geometry();
            var profile=new Vector2[]{new(.0001f,.02f),new(.46f,.02f),new(.48f,0f),new(.61f,0f),new(.63f,.08f),
                new(.90f,.19f),new(.984f,.43f),new(1f,.58f),new(.992f,.70f),new(.969f,.75f),new(.935f,.71f),
                new(.904f,.65f),new(.865f,.56f),new(.71f,.34f),new(.61f,.26f),new(.0001f,.25f)};
            for(int i=0;i<profile.Length-1;i++)
            {
                int k=i;
                g.Loft(96,1,(a,v)=>
                {
                    Vector2 p=Vector2.Lerp(profile[k],profile[k+1],v);
                    float rim=Mathf.Clamp01((p.x-.65f)/.35f);
                    return Polar(a,p.x*(1+rim*amplitude*Mathf.Cos(flutes*a)),
                        p.y+rim*.053f*Mathf.Cos(flutes*a)+rim*.016f*Mathf.Sin(3*a));
                },i==9||i==10||i==11 ? 1:0);
            }
            return g;
        }

        private static void Map(Material m,int seed,Color baseColor,Color dark,float bump)
        {
            const int size=256;
            var rgb=new Color32[size*size];
            var normals=new Color32[rgb.Length];
            var h=new float[rgb.Length];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float u=Tau*x/size,v=Tau*y/size;
                float broad=Mathf.PerlinNoise(seed+2.6f*Mathf.Cos(u)+.63f*Mathf.Cos(v), seed*.19f+2.6f*Mathf.Sin(u)+.63f*Mathf.Sin(v));
                uint n=unchecked((uint)(x*73856093 ^ y*19349663 ^ seed*83492791));
                n^=n>>13; n*=1274126177u; n^=n>>16;
                float grain=(n&65535)/65535f;
                float pores=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((grain-.81f)*6.8f));
                float palette=Mathf.Clamp01(.14f+.39f*broad+pores*bump*.56f);
                int p=y*size+x;
                rgb[p]=Color.Lerp(baseColor,dark,palette);
                h[p]=(.64f*broad+grain*.14f-pores*.27f)*bump;
            }
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float dx=h[y*size+(x+1)%size]-h[y*size+(x+size-1)%size];
                float dy=h[((y+1)%size)*size+x]-h[((y+size-1)%size)*size+x];
                // URP UnpackNormal reads x from red times alpha, with alpha left at one.
                var n=new Vector3(-dx,-dy,1).normalized;
                normals[y*size+x]=new Color(.5f*n.x+.5f,.5f*n.y+.5f,.5f*n.z+.5f,1);
            }
            Texture2D Store(string suffix, Color32[] pixels, bool linear)
            {
                var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,linear)
                    {name=m.name+suffix,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
                tex.SetPixels32(pixels);
                tex.Apply(true,false);
                EditorUtility.CompressTexture(tex,linear?TextureFormat.BC5:TextureFormat.DXT1,TextureCompressionQuality.Best);
                AssetDatabase.AddObjectToAsset(tex,Asset);
                return tex;
            }
            m.SetTexture("_BaseMap",Store(" albedo",rgb,false));
            m.SetTexture("_BumpMap",Store(" relief",normals,true));
            m.SetFloat("_BumpScale",.8f);
            m.EnableKeyword("_NORMALMAP");
        }

        private static void Put(Transform parent,string name,Mesh mesh,params Material[] materials)
        {
            var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(parent,false);
            Assign(o.transform,mesh,materials);
        }
        private static void Assign(Transform node,Mesh mesh,params Material[] materials)
        {
            var filter=node.GetComponent<MeshFilter>();
            var renderer=node.GetComponent<MeshRenderer>();
            filter.sharedMesh=mesh;
            renderer.sharedMaterials=materials;
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        private sealed class Geometry
        {
            private readonly List<Vector3> vertices=new();
            private readonly List<Vector2> uv=new();
            private readonly List<int>[] tris={new(),new()};
            public void Loft(int around,int rows,Func<float,float,Vector3> at,int sub=0) =>
                Patch(around,rows,(u,v)=>at(u*Tau,v),sub);
            public void Patch(int columns,int rows,Func<float,float,Vector3> at,int sub)
            {
                int start=vertices.Count, stride=columns+1;
                for(int y=0;y<=rows;y++) for(int x=0;x<=columns;x++)
                {
                    float u=(float)x/columns,v=(float)y/rows;
                    vertices.Add(at(u,v)); uv.Add(new Vector2(u,v));
                }
                for(int y=0;y<rows;y++) for(int x=0;x<columns;x++)
                {
                    int i=start+y*stride+x;
                    tris[sub].Add(i); tris[sub].Add(i+stride); tris[sub].Add(i+1);
                    tris[sub].Add(i+1); tris[sub].Add(i+stride); tris[sub].Add(i+stride+1);
                }
            }
            public Mesh ToMesh(string name)
            {
                var m=new Mesh {name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                m.SetVertices(vertices); m.SetUVs(0,uv);
                m.subMeshCount=tris[1].Count>0?2:1;
                for(int i=0;i<m.subMeshCount;i++) m.SetTriangles(tris[i],i);
                m.RecalculateNormals();
                // Smooth coincident patch boundaries, including the cylindrical UV seam.
                var sums=new Dictionary<Vector3Int,Vector3>();
                var ns=m.normals;
                Vector3Int Key(int i)=>Vector3Int.RoundToInt(vertices[i]*100000f);
                for(int i=0;i<ns.Length;i++)
                {
                    var key=Key(i); sums.TryGetValue(key,out var old); sums[key]=old+ns[i];
                }
                for(int i=0;i<ns.Length;i++) ns[i]=sums[Key(i)].normalized;
                m.normals=ns;
                m.RecalculateTangents(); m.RecalculateBounds();
                return m;
            }
        }
    }
}

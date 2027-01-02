using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Cosmetic authored geometry only; no hazard, navigation, collider or runtime changes.
    public static class ChildhoodIIWornDetailsAuthor
    {
        const string Art="Assets/_Game/Art/Environment/ChildhoodII/WornDetails/";
        const string Rooms="Assets/_Game/Floors/ChildhoodII/Rooms/";
        static readonly string[] RoomIds={ "ch2-crooked-gallery","ch2-disconnected-room","ch2-folded-luggage","ch2-landing","ch2-linen-canyon","ch2-nursery-after","ch2-nursery-stage","ch2-sideways-kitchen","ch2-supply-counter","ch2-television-tide","ch2-unclaimed-gifts" };
        sealed class Geometry
        {
            public readonly List<Vector3> v=new();
            public readonly List<Vector2> uv=new();
            public readonly List<Color> colors=new();
            public readonly List<int>[] indices={new(),new(),new()};
            public int Add(Vector3 p,Color c,Vector2 u){v.Add(p);colors.Add(c);uv.Add(u);return v.Count-1;}
            public void Tri(int s,int a,int b,int c){indices[s].Add(a);indices[s].Add(b);indices[s].Add(c);}
            public void Quad(int s,int a,int b,int c,int d){Tri(s,a,b,c);Tri(s,a,c,d);}
            public Mesh Mesh(string name,int slots)
            {
                var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.SetColors(colors);
                m.subMeshCount=slots;for(int s=0;s<slots;s++)m.SetTriangles(indices[s],s);
                m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
            }
        }
        static void Save(Mesh m)
        {
            var path=Art+m.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(m,old);Object.DestroyImmediate(m);EditorUtility.SetDirty(old);}
            else AssetDatabase.CreateAsset(m,path);
        }
        static Material Mat(string name,Shader shader,Color color,float smooth=0,float metal=0)
        {
            string path=Art+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
            EditorUtility.SetDirty(m);return m;
        }
        public static void BakeAndApply()
        {
            AssetDatabase.Refresh();
            if(!AssetDatabase.IsValidFolder(Art.TrimEnd('/')))AssetDatabase.CreateFolder(Art.TrimEnd('/').Substring(0,Art.TrimEnd('/').LastIndexOf('/')),"WornDetails");
            var wear=Resources.Load<Shader>("ChildhoodIISpecialArt/FloorWear");
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            if(!wear||!lit)throw new InvalidOperationException("Missing surface shaders");
            Mat("FP_WornSurface",wear,Color.white);
            Mat("FP_GlassFractureRim",lit,new Color(.28f,.30f,.29f),.82f,.45f);
            Mat("FP_CableRubber",lit,new Color(.048f,.041f,.034f),.35f,0);
            Mat("FP_CableInsulation",lit,new Color(.24f,.105f,.066f),.43f,0);
            Mat("FP_CableCopper",lit,new Color(.48f,.25f,.10f),.53f,.7f);
            var wood=Mat("FP_WetSplitWood",lit,Color.white,.22f,.01f);
            wood.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Environment/ChildhoodII/MirrorSlideAndOilcloth/Remnants_Albedo.png"));
            for(int i=0;i<3;i++){Save(Seam(i));Save(Tear(i));Save(FamilyPrint(i));for(int j=0;j<3;j++)Save(Crack(i,j));}
            for(int i=0;i<2;i++){Save(Cable(i));Save(Splinter(i));}
            ApplyAll();AssetDatabase.SaveAssets();
        }
        // Feathered ragged ribbons in a surface plane. No raised geometry, no fake shadow.
        static void Ribbon(Geometry g,List<Vector2> points,float width,float strength,bool vertical,int seed,int slot=0)
        {
            var rng=new System.Random(seed);int start=g.v.Count;
            for(int i=0;i<points.Count;i++)
            {
                Vector2 d=(points[Math.Min(i+1,points.Count-1)]-points[Math.Max(0,i-1)]).normalized;
                // Floor strips are metres long but only centimetres across. In this normalized
                // space oblique offsets fold the feather over adjacent spans and multiply it twice.
                Vector2 n = vertical ? new Vector2(-d.y, d.x) : Vector2.up;
                float t=(float)i/(points.Count-1);
                float taper=Mathf.Lerp(.12f,1f,Mathf.Sin(Mathf.PI*t));
                if(i==0||i==points.Count-1)taper=.10f;
                float w=width*taper*(.65f+.55f*(float)rng.NextDouble());
                float a=strength*(.75f+.25f*(float)rng.NextDouble());
                if(i==0||i==points.Count-1)a*=.27f;
                for(int k=-1;k<=1;k++)
                {
                    Vector2 p=points[i]+n*w*k;
                    Vector3 pos=vertical?new Vector3(p.x,p.y,-.067f-(slot==1?.0007f:0)):new Vector3(p.x,0,p.y);
                    g.Add(pos,new Color(.22f,.17f,.12f,k==0?a:0f),new Vector2(t,(k+1)*.5f));
                }
            }
            for(int i=0;i<points.Count-1;i++)for(int k=0;k<2;k++)
            {
                int a=start+i*3+k,b=a+1,c=a+3,d=a+4;
                g.Quad(slot,a,b,d,c);
            }
        }
        [MenuItem("Family Portrait/CHILDHOOD II/Обновить швы паркета")]
        public static void BakeParquetSplits()
        {
            for (int i = 0; i < 3; i++)
                Save(Seam(i));
            AssetDatabase.SaveAssets();
        }

        static Mesh Seam(int variant)
        {
            var g=new Geometry();var rng=new System.Random(2027+variant*13);var p=new List<Vector2>();
            for(int i=0;i<25;i++)
            {
                float t=i/24f;float z=i==0||i==24?0:((float)rng.NextDouble()-.5f)*.65f;
                p.Add(new Vector2(t-.5f,z));
            }
            Ribbon(g,p,.30f,.55f,false,variant+3);
            // Short split grain branches with narrower tips, not extra full-length lines.
            foreach(int k in new[]{5,11,18})
            {
                float s=k%2==0?1:-1;var a=p[k];
                Ribbon(g,new(){a,a+new Vector2(.025f,s*.35f),a+new Vector2(.065f,s*.54f),a+new Vector2(.087f,s*.55f)},.10f,.51f,false,variant+k);
            }
            return g.Mesh("ParquetSplit"+variant,1);
        }
        static Mesh Tear(int variant)
        {
            var g=new Geometry();var rng=new System.Random(40+variant);var p=new List<Vector2>();
            // local normalized dimensions, mapped back into the existing physical tear bounds.
            for(int i=0;i<29;i++)p.Add(new Vector2(i/28f-.5f,((float)rng.NextDouble()-.5f)*.41f));
            Ribbon(g,p,.40f,.87f,true,85+variant);
            for(int i=3;i<26;i+=4)
            {
                var a=p[i];float s=i%3==0?-1:1;
                Ribbon(g,new(){a,a+new Vector2(.02f,s*.32f),a+new Vector2(.045f,s*.49f)},.09f,.48f,true,i+variant);
            }
            // Tear uses its own transform; flatten the z coordinate.
            for(int i=0;i<g.v.Count;i++){var a=g.v[i];a.z=0;g.v[i]=a;}
            return g.Mesh("PrintTear"+variant,1);
        }
        static Mesh Crack(int variant,int arm)
        {
            var g=new Geometry();var rng=new System.Random(230+variant*19+arm);
            Vector2 origin=new(.015f+variant*.023f,.015f-variant*.041f);
            // Three connected irregular impact branches within the existing photo aperture.
            Vector2[] ends={new(-.253f,.19f),new(.245f,-.265f),new(.13f,.346f)};
            if(variant==1)ends=new Vector2[]{new(-.258f,-.22f),new(.256f,.16f),new(-.06f,.345f)};
            if(variant==2)ends=new Vector2[]{new(-.247f,.29f),new(.25f,.27f),new(.08f,-.298f)};
            var e=ends[arm];var p=new List<Vector2>{origin};
            var dir=(e-origin).normalized;Vector2 n=new(-dir.y,dir.x);
            for(int k=1;k<7;k++)p.Add(Vector2.Lerp(origin,e,k/7f)+n*((float)rng.NextDouble()-.5f)*.045f);
            p.Add(e);Ribbon(g,p,.0042f,.74f,true,arm+variant*8);
            Ribbon(g,p.Select(x=>x+n*.0023f).ToList(),.0016f,.68f,true,arm+7,1);
            var b=p[3];var branch=new List<Vector2>{b,b+dir*.035f+n*.04f,b+dir*.095f+n*.064f};
            Ribbon(g,branch,.002f,.52f,true,arm+42);
            return g.Mesh("GlassImpact"+variant+"_"+arm,2);
        }
        static Mesh FamilyPrint(int variant)
        {
            var g=new Geometry();
            // The source is the game's actual 640x300 family portrait. A landscape
            // print or two pair crops fit the existing aperture without stretching.
            float u0=variant==2?.5f:0f, u1=variant==1?.5f:1f;
            float aspect=(640f/300f)*(u1-u0);
            float h=.56f/aspect/.68f*.5f;
            // Photo face looks along -Z; map the original picture right-side up.
            int a=g.Add(new(-.5f,-h,-.5f),Color.white,new(u0,0));
            int b=g.Add(new(-.5f,h,-.5f),Color.white,new(u0,1));
            int c=g.Add(new(.5f,h,-.5f),Color.white,new(u1,1));
            int d=g.Add(new(.5f,-h,-.5f),Color.white,new(u1,0));
            g.Quad(0,a,b,c,d);
            return g.Mesh("FamilyPrint"+variant,1);
        }
        public static void BakePhotoUvOnly(){for(int i=0;i<3;i++)Save(FamilyPrint(i));AssetDatabase.SaveAssets();}
        static void Tube(Geometry g,Vector3[] points,float radius,int slot)
        {
            const int sides=10;int a=g.v.Count;
            for(int i=0;i<points.Length;i++)
            {
                var tangent=(points[Math.Min(points.Length-1,i+1)]-points[Math.Max(0,i-1)]).normalized;
                var side=Vector3.Cross(tangent,Vector3.up).normalized;
                var up=Vector3.Cross(side,tangent).normalized;
                for(int k=0;k<sides;k++)
                {
                    float angle=2*Mathf.PI*k/sides;var delta=(side*Mathf.Cos(angle)+up*Mathf.Sin(angle))*radius;
                    g.Add(points[i]+delta,Color.white,new Vector2(i/(float)(points.Length-1),k/(float)sides));
                }
            }
            for(int i=0;i<points.Length-1;i++)for(int k=0;k<sides;k++)
            { int b=a+i*sides+k,c=a+i*sides+(k+1)%sides;g.Quad(slot,b,b+sides,c+sides,c); }
            for(int k=1;k<sides-1;k++){g.Tri(slot,a,a+k+1,a+k);int b=a+(points.Length-1)*sides;g.Tri(slot,b,b+k,b+k+1);}
        }
        static Mesh Cable(int variant)
        {
            var g=new Geometry();float s=variant==0?1:-1;
            var p=new List<Vector3>();
            for(int i=0;i<17;i++){float t=i/16f;p.Add(new Vector3(-.14f+t*.229f,.011f+.007f*Mathf.Sin(t*Mathf.PI),s*.019f*Mathf.Sin(t*4.8f)));}
            Tube(g,p.ToArray(),.011f,0);
            var b=p.Last();for(int j=-1;j<=1;j++)
            {
                var q=b+new Vector3(.026f,.003f,j*.012f);
                Tube(g,new[]{b,b+new Vector3(.012f,.002f,j*.003f),q},.004f,1);
                Tube(g,new[]{q,q+new Vector3(.028f,.002f,j*.009f),q+new Vector3(.043f,0,j*.010f)},.0018f,2);
            }
            return g.Mesh("CutCable"+variant,3);
        }
        static Mesh Splinter(int variant)
        {
            var g=new Geometry();float s=variant==0?1:-1;
            Vector2[] outline={new(-.325f,-.055f),new(-.25f,-.071f),new(-.14f,-.063f),new(.07f,-.073f),new(.24f,-.058f),new(.325f,-.021f),new(.24f,-.014f),new(.314f,.023f),new(.19f,.03f),new(.266f,.063f),new(.066f,.072f),new(-.13f,.06f),new(-.325f,.058f),new(-.27f,.009f)};
            // Strip of swollen parquet, visible end-grain and lifted broken veneer.
            int n=outline.Length;
            Vector2 U(Vector2 p,bool top)=>new((top?.25f:.5f)+(.025f+.95f*(p.y+.075f)/.15f)*.25f,.5f+(.025f+.95f*(p.x+.325f)/.65f)*.5f);
            float Height(Vector2 p)=>.013f+.035f*Mathf.Pow((p.x+.325f)/.65f,2)+.007f*Mathf.Sin((p.y+.075f)*32+variant);
            for(int i=0;i<n;i++){var p=outline[i];p.y*=s;g.Add(new Vector3(p.x,0,p.y),Color.white,U(p,false));}
            for(int i=0;i<n;i++){var p=outline[i];p.y*=s;g.Add(new Vector3(p.x,Height(p),p.y),Color.white,U(p,true));}
            // Triangulate concave outline with an interior fan, using separate top/bottom centers.
            int bc=g.Add(new Vector3(-.03f,0,0),Color.white,U(new(-.03f,0),false));
            int tc=g.Add(new Vector3(-.03f,.027f,0),Color.white,U(new(-.03f,0),true));
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                if(s>0){g.Tri(0,bc,i,j);g.Tri(0,tc,j+n,i+n);g.Quad(0,i,i+n,j+n,j);}
                else{g.Tri(0,bc,j,i);g.Tri(0,tc,i+n,j+n);g.Quad(0,j,j+n,i+n,i);}
            }
            return g.Mesh("DampParquetShard"+variant,1);
        }
        static Mesh MeshAsset(string n)=>AssetDatabase.LoadAssetAtPath<Mesh>(Art+n+".asset");
        static Material MaterialAsset(string n)=>AssetDatabase.LoadAssetAtPath<Material>(Art+n+".mat");
        static void Install(Transform t,string name,bool marks,params Material[] mat)
        {
            if(t.GetComponentsInChildren<Collider>(true).Length!=0)throw new InvalidOperationException("Unexpected collider on "+t.name);
            var f=t.GetComponent<MeshFilter>();var r=t.GetComponent<MeshRenderer>();var mesh=MeshAsset(name);
            if(!mesh||!f||!r||mat.Any(x=>!x))throw new InvalidOperationException("Incomplete art "+name);
            f.sharedMesh=mesh;r.sharedMaterials=mat;
            if(marks){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
        }
        internal static void ApplyAll()
        {
            var surface=MaterialAsset("FP_WornSurface");if(!surface)return;
            var rim=MaterialAsset("FP_GlassFractureRim");
            var realPrint=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/Stage04/Stage04 Family Print.mat");
            int seams=0,cracks=0,tears=0,cables=0,boards=0,prints=0;
            foreach(string id in RoomIds)
            {
                string path=Rooms+id+".prefab";var room=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var all=room.GetComponentsInChildren<Transform>(true);
                    var floor=all.Where(t=>t.name=="Seam in the parquet").OrderBy(t=>t.localPosition.x).ThenBy(t=>t.localPosition.z).ToArray();
                    for(int i=0;i<floor.Length;i++){var t=floor[i];var p=t.localPosition;p.y=.005f;t.localPosition=p;Install(t,"ParquetSplit"+(i%3),true,surface);seams++;}
                    var groups=all.Where(t=>t.name=="Glass fracture").GroupBy(t=>t.parent).OrderBy(g=>g.Key.localPosition.x).ThenBy(g=>g.Key.localPosition.z).ToArray();
                    for(int i=0;i<groups.Length;i++)
                    {
                        var group=groups[i].ToArray();if(group.Length!=3)throw new InvalidOperationException("Unexpected glass group "+id);
                        var photo=groups[i].Key.Find("Existing family print"); if(!photo)throw new InvalidOperationException("Missing framed photo "+id);
                        Install(photo,"FamilyPrint"+(i%3),false,realPrint);photo.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;prints++;
                        // Preserve the serialized child identities and use frame-local space.
                        for(int j=0;j<3;j++){var t=group[j];t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;t.localScale=Vector3.one;Install(t,"GlassImpact"+(i%3)+"_"+j,true,surface,rim);cracks++;}
                    }
                    var torn=all.Where(t=>t.name=="Tear through the print").OrderBy(t=>t.parent.localPosition.x).ToArray();
                    for(int i=0;i<torn.Length;i++){Install(torn[i],"PrintTear"+(i%3),true,surface);tears++;}
                    var wire=all.Where(t=>t.name=="Cable cut at the baseboard").OrderBy(t=>t.localPosition.x).ToArray();
                    for(int i=0;i<wire.Length;i++){var t=wire[i];var p=t.localPosition;p.y=.002f;t.localPosition=p;t.localScale=Vector3.one;Install(t,"CutCable"+(i%2),false,MaterialAsset("FP_CableRubber"),MaterialAsset("FP_CableInsulation"),MaterialAsset("FP_CableCopper"));cables++;}
                    var scrap=all.Where(t=>t.name=="Scrap of floor lifted by damp").OrderBy(t=>t.localPosition.x).ToArray();
                    for(int i=0;i<scrap.Length;i++){var t=scrap[i];var p=t.localPosition;p.y=.002f;t.localPosition=p;t.localScale=Vector3.one;Install(t,"DampParquetShard"+(i%2),false,MaterialAsset("FP_WetSplitWood"));boards++;}
                    PrefabUtility.SaveAsPrefabAsset(room,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(room);}
            }
            if(seams!=38||cracks!=84||tears!=28||cables!=7||boards!=4||prints!=28)throw new InvalidOperationException($"Unexpected art counts {seams}/{cracks}/{tears}/{cables}/{boards}/{prints}");
            Debug.Log($"FP_CH2_WORN_DETAIL_COUNTS seams={seams} cracks={cracks} tears={tears} cable={cables} parquet={boards}/{prints}");
        }
    }
}

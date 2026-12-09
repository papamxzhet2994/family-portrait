using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FamilyPortrait.Enemies;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Geometry built in the editor on the original six animation pivots. Never runs during a fight.
    internal static class ChildhoodIISilhouettePass
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/EnemyArt/Silhouette";
        private static Vector3 V(float x,float y,float z) => new(x,y,z);

        internal static void Author(string id, Transform actor)
        {
            var art = new Sculpt(id,actor);
            switch (id)
            {
                case "Puppet": Marionette(art); break;
                case "Hollow": Hollow(art); break;
                case "TwinLeft": Twins(art,false); break;
                case "TwinRight": Twins(art,true); break;
                case "Grudge": Grudge(art); break;
                case "Reflection": Reflection(art); break;
                case "BrokenDoll": Doll(art); break;
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
            art.Save();
            if (id=="Puppet") ArticulateStrings(art);
        }

        // All details of one surface on one pivot are baked into a single renderer.
        private sealed class Sculpt
        {
            private readonly string id;
            private readonly Transform root;
            private readonly Dictionary<(string pivot,string surface), Shape> shapes = new();
            internal Sculpt(string id,Transform root) { this.id=id;this.root=root; }
            private readonly Dictionary<string,Transform> joints = new();
            internal Transform Pivot(string p) => p=="Body" ? root :
                joints.TryGetValue(p,out var joint) ? joint : root.Find(p);
            internal void Joint(string name,string parent,Vector3 position)
            {
                var joint=new GameObject(name).transform;
                joint.SetParent(Pivot(parent),false);
                joint.localPosition=position;
                joints.Add(name,joint);
            }
            internal void Remove(string pivot,params string[] exact)
            {
                foreach (var t in Pivot(pivot).Cast<Transform>().Where(t=>exact.Contains(t.name)).ToArray())
                    Object.DestroyImmediate(t.gameObject);
            }
            internal Shape On(string pivot,string surface)
            {
                var key=(pivot,surface);
                if (!shapes.TryGetValue(key,out var shape)) shapes.Add(key, shape=new Shape());
                return shape;
            }
            internal void Save()
            {
                string dir=Root+"/"+id;
                Directory.CreateDirectory(dir);
                AssetDatabase.Refresh();
                var surfaces=new Dictionary<string,Material>();
                foreach (var pair in shapes)
                {
                    var (pivot,surface)=pair.Key;
                    if (!surfaces.TryGetValue(surface,out var mat))
                        surfaces[surface]=mat=Surface(dir,surface,id);
                    string name=pivot+" - "+surface;
                    var center=joints.TryGetValue(pivot,out var joint) ? joint.localPosition : Vector3.zero;
                    var m=Upsert(pair.Value.Mesh(name,center),dir+"/"+name+".asset");
                    var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                    item.transform.SetParent(Pivot(pivot),false);
                    item.GetComponent<MeshFilter>().sharedMesh=m;
                    item.GetComponent<MeshRenderer>().sharedMaterial=mat;
                }
            }
        }

        private sealed class Shape
        {
            private readonly List<Vector3> v = new();
            private readonly List<Vector2> uv = new();
            private readonly List<Color> color = new();
            private readonly List<int> tri = new();
            private void Add(Vector3 a,Vector2 u)
            { v.Add(a); uv.Add(u); }
            internal void Face(Vector3 a,Vector3 b,Vector3 c)
            {
                Vector3 n=Vector3.Cross(b-a,c-a);
                if(n.sqrMagnitude < 1e-10f)return;
                n.Normalize();
                // Keep consistent UV scale across broken plates and across the two sides of cloth.
                Vector3 u=Vector3.Cross(Mathf.Abs(n.y)>.91f?Vector3.right:Vector3.up,n).normalized;
                Vector3 w=Vector3.Cross(n,u);
                Vector2 Uv(Vector3 x)=>new(Vector3.Dot(u,x)*2.5f+.5f,Vector3.Dot(w,x)*2.5f+.5f);
                int i=v.Count;
                Add(a,Uv(a));Add(b,Uv(b));Add(c,Uv(c));
                tri.Add(i);tri.Add(i+1);tri.Add(i+2);
                for(int j=0;j<3;j++)color.Add(Color.white);
            }
            internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            { Face(a,b,c);Face(a,c,d); }
            internal void Cloth(Vector3[] top,Vector3[] middle,Vector3[] bottom)
            {
                for(int i=1;i<top.Length;i++)
                {
                    Quad(top[i-1],middle[i-1],middle[i],top[i]);
                    Quad(middle[i-1],bottom[i-1],bottom[i],middle[i]);
                    Quad(top[i],middle[i],middle[i-1],top[i-1]);
                    Quad(middle[i],bottom[i],bottom[i-1],middle[i-1]);
                }
            }
            internal void Prism(Vector3[] points,Vector3 depth)
            {
                var center=points.Aggregate(Vector3.zero,(a,b)=>a+b)/points.Length;
                // Orient the front normal toward the outside of the extruded plane.
                if (Vector3.Dot(Vector3.Cross(points[0]-center,points[1]-center),depth)>0)
                    points=points.Reverse().ToArray();
                for(int i=0;i<points.Length;i++)
                {
                    var a=points[i];var b=points[(i+1)%points.Length];
                    Face(center,a,b);
                    Face(center+depth,b+depth,a+depth);
                    Quad(a,a+depth,b+depth,b);
                }
            }
            internal void Wire(float r,params Vector3[] line)
            {
                for(int k=1;k<line.Length;k++)
                {
                    var a=line[k-1];var b=line[k]; var f=(b-a).normalized;
                    var right=Vector3.Cross(Mathf.Abs(f.y)>.94f?Vector3.right:Vector3.up,f).normalized;
                    var side=Vector3.Cross(f,right);
                    Vector3 Ring(int i)
                    {
                        float t=2*Mathf.PI*i/5;
                        return r*(right*Mathf.Cos(t)+side*Mathf.Sin(t));
                    }
                    for(int i=0;i<5;i++)
                    {
                        var x=Ring(i);var y=Ring(i+1);
                        Quad(a+x,a+y,b+y,b+x);Face(a,a+y,a+x);Face(b,b+x,b+y);
                    }
                }
            }
            internal void Horn(Vector3 center,Vector3 axis,float mouthWidth,float mouthHeight,float length,int sides,Shape interior=null)
            {
                axis.Normalize();
                var u=Vector3.Cross(Vector3.up,axis).normalized;
                var w=Vector3.Cross(axis,u);
                Vector3 Ring(int i,float radius,float z)
                {
                    float t=2*Mathf.PI*i/sides;
                    float warp=1+.09f*Mathf.Sin(3*t)+.06f*Mathf.Cos(5*t);
                    return center+radius*warp*(Mathf.Cos(t)*u*mouthWidth+Mathf.Sin(t)*w*mouthHeight)+axis*z;
                }
                for(int i=0;i<sides;i++)
                {
                    int j=i+1;
                    Quad(Ring(i,.48f,-length),Ring(j,.48f,-length),Ring(j,.64f,-length*.42f),Ring(i,.64f,-length*.42f));
                    Quad(Ring(i,.64f,-length*.42f),Ring(j,.64f,-length*.42f),Ring(j,1,0),Ring(i,1,0));
                    Quad(Ring(i,1,0),Ring(j,1,0),Ring(j,.86f,0),Ring(i,.86f,0));
                    (interior ?? this).Quad(Ring(i,.86f,0),Ring(j,.86f,0),Ring(j,.24f,-length*.85f),Ring(i,.24f,-length*.85f));
                }
            }
            // Horizontal rings with hand-authored centers/radii keep the profiles faceted and asymmetric.
            internal void Husk((Vector3 center,float width,float depth)[] rings,int sides)
            {
                Vector3 At(int r,int i)
                {
                    var (center,width,depth)=rings[r];
                    float angle=2f*Mathf.PI*i/sides;
                    float warp=1f+.09f*Mathf.Sin(3f*angle+.65f*r);
                    return center+V(Mathf.Sin(angle)*width*warp,0f,Mathf.Cos(angle)*depth*warp);
                }
                for(int i=0;i<sides;i++)
                {
                    for(int r=0;r<rings.Length-1;r++)
                        Quad(At(r,i),At(r,i+1),At(r+1,i+1),At(r+1,i));
                    Face(rings[0].center,At(0,i+1),At(0,i));
                    int last=rings.Length-1;
                    Face(rings[last].center,At(last,i),At(last,i+1));
                }
            }

            internal Mesh Mesh(string name,Vector3 center)
            {
                var mesh=new Mesh {name=name};
                mesh.SetVertices(v.Select(point=>point-center).ToArray());mesh.SetUVs(0,uv);mesh.SetColors(color);mesh.SetTriangles(tri,0);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static T Upsert<T>(T value,string path) where T:Object
        {
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing==null) {AssetDatabase.CreateAsset(value,path);return value;}
            EditorUtility.CopySerialized(value,existing);Object.DestroyImmediate(value);EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material Surface(string dir,string surface,string id)
        {
            string hex = surface switch
            {
                "Flaked lacquer"=>"89382E","Bare splinter"=>"BA884A","Soot iron"=>"493C33",
                "Tarnished brass"=>"9E8055","Chalk enamel"=>"B0B5A2","Oil blue"=>"334B59",
                "Deep cavity"=>"12292D","Jade glaze"=>"7CACA9","Bruised hide"=>"776958",
                "Grief wool"=>"514549","Bandage"=>"ACA08A","Rust fold"=>"62352C",
                "Oxidized mirror"=>"59818B","Silvered edge"=>"A3B5AF","Signal red"=>"A93038",
                "Velvet blue"=>"3F536F","Doll porcelain"=>"DAC6A1","Ochre spring"=>"9E6835",
                "Ripped lining"=>"91565A","Embroidery"=>"BAB390",_=>"524950"
            };
            ColorUtility.TryParseHtmlString("#"+hex,out var baseColor);
            bool enamel=surface is "Chalk enamel" or "Doll porcelain" or "Silvered edge";
            bool cloth=surface is "Grief wool" or "Velvet blue" or "Ripped lining" or "Bandage";
            bool wood=surface is "Flaked lacquer" or "Bare splinter";
            bool glass=surface is "Oxidized mirror" or "Silvered edge";
            var tex=new Texture2D(64,64,TextureFormat.RGBA32,true)
                {name=surface+" wear",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat,anisoLevel=1};
            var colors=new Color32[64*64];
            int seed=(id+surface).Aggregate(29,(n,c)=>unchecked(n*31+c)) & 4095;
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float broad=Mathf.PerlinNoise(seed*.031f+x*.077f,y*.085f);
                float fleck=Mathf.PerlinNoise(x*.41f+1.6f,y*.53f+seed*.12f);
                var tone=baseColor*(.74f+broad*.47f+(fleck-.5f)*.085f);
                if (wood)
                {
                    float grain=Mathf.Sin(x*.83f+Mathf.Sin(y*.10f)*1.8f+broad*4);
                    tone*=.90f+.14f*grain;
                    if(fleck>.66f && broad>.56f)tone=Color.Lerp(tone,new Color(.74f,.54f,.31f),.68f);
                }
                if (cloth)
                {
                    tone*=((x&3)==0 || (y&3)==0)?.83f:1.04f;
                    if (broad<.32f)tone=Color.Lerp(tone,new Color(.18f,.12f,.10f),.31f);
                }
                if (enamel && broad<.43f && fleck>.58f)tone=Color.Lerp(tone,new Color(.36f,.25f,.19f),.56f);
                if (glass)tone*=.72f+Mathf.Abs(Mathf.Sin(x*.063f-y*.052f+broad*.32f))*.41f;
                tone.a=1;colors[y*64+x]=tone;
            }
            tex.SetPixels32(colors);tex.Apply();
            var sampled=Upsert(tex,dir+"/"+surface+" wear.asset");
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            var material=new Material(shader) {name=surface};
            material.SetTexture("_BaseMap",sampled);
            material.SetFloat("_Metallic",glass?.61f:surface=="Tarnished brass"?.30f:0f);
            material.SetFloat("_Smoothness",glass?.63f:enamel?.28f:.11f);
            return Upsert(material,dir+"/"+surface+".mat");
        }

        private static void Marionette(Sculpt a)
        {
            a.Remove("Head","Wood mask cut from a hinge","Nail eye socket","Offset brass eye","Mask seam","Split painted chin");
            a.Remove("Body","Slack upper string");
            a.Joint("Control bar","Body",V(.04f,1.64f,-.075f));
            a.Joint("Hinged jaw","Head",V(-.039f,-.112f,.158f));
            // Take out the human rib cage, boots and both upper-arm masses. The only body
            // silhouette left is a narrow wishbone hinged around an open triangle.
            a.Remove("Torso","Carved rib cage","Painted stay","Sleeveless waist wrap");
            var chassis=a.On("Torso","Bare splinter");
            chassis.Wire(.045f,V(.02f,-.322f,-.08f),V(-.047f,-.064f,-.065f),V(-.011f,.21f,-.098f),
                V(.12f,.385f,-.058f));
            chassis.Wire(.033f,V(-.18f,.298f,.022f),V(.106f,.361f,-.06f),V(.285f,.289f,-.04f));
            a.On("Torso","Soot iron").Wire(.021f,V(-.16f,.274f,.026f),V(-.019f,-.234f,.057f),
                V(.245f,.274f,-.011f));
            foreach(string leg in new[]{"LegL","LegR"})
            {
                float side=leg=="LegL"?-1f:1f;
                a.Remove(leg,"Bent thigh","Thin shin spindle","Pronounced knee rivet","Offset foot");
                a.On(leg,"Bare splinter").Wire(.026f,V(0f,.042f,0f),V(.104f*side,-.242f,-.072f),
                    V(.079f*side,-.52f,.065f));
                a.On(leg,"Bare splinter").Wire(.018f,V(.079f*side,-.52f,.065f),V(.105f*side,-.58f,.211f));
            }
            // Split proscenium mask: exposed bare wood under one half and a long hanging jaw.
            a.On("Head","Flaked lacquer").Prism(new[]{
                V(-.149f,.259f,.156f),V(-.198f,.066f,.132f),V(-.102f,-.187f,.165f),
                V(-.007f,-.089f,.195f),V(-.035f,.023f,.189f),V(.019f,.301f,.115f)},V(.014f,.012f,-.147f));
            a.On("Head","Bare splinter").Prism(new[]{
                V(.060f,.237f,.115f),V(.152f,.206f,.137f),V(.198f,.066f,.124f),
                V(.080f,-.092f,.177f),V(.019f,-.056f,.175f),V(.091f,.033f,.162f),V(.032f,.101f,.154f)},V(0,0,-.116f));
            a.On("Head","Soot iron").Wire(.017f,V(-.066f,.176f,.169f),V(-.104f,.116f,.180f),V(-.057f,.095f,.182f));
            a.On("Head","Tarnished brass").Horn(V(.094f,.108f,.159f),Vector3.forward,.035f,.029f,.033f,7);
            a.On("Hinged jaw","Bare splinter").Prism(new[]{
                V(-.075f,-.105f,.173f),V(-.117f,-.223f,.215f),V(-.013f,-.292f,.225f),V(.074f,-.217f,.214f),V(.032f,-.151f,.177f)},V(0,-.009f,-.044f));
            a.On("Head","Soot iron").Wire(.013f,V(-.119f,-.091f,.141f),V(-.112f,-.218f,.157f),V(-.029f,-.251f,.176f),V(.075f,-.202f,.157f),V(.118f,-.074f,.128f));
            var wood=a.On("Control bar","Bare splinter");
            wood.Wire(.036f,V(-.43f,1.63f,-.10f),V(.04f,1.64f,-.075f),V(.38f,1.67f,-.185f));
            wood.Wire(.028f,V(-.09f,1.64f,-.28f),V(.052f,1.64f,.115f));
            var ribbon=a.On("Torso","Flaked lacquer");
            ribbon.Cloth(new[]{V(-.19f,.24f,-.062f),V(-.128f,.32f,-.061f),V(-.046f,.332f,-.070f)},
                new[]{V(-.258f,.02f,-.175f),V(-.182f,.045f,-.193f),V(-.034f,.036f,-.160f)},
                new[]{V(-.36f,-.38f,-.236f),V(-.185f,-.223f,-.333f),V(-.136f,-.35f,-.27f)});
            foreach(string arm in new[]{"ArmL","ArmR"})
            {
                float s=arm=="ArmL"?-1:1;
                a.Remove(arm,"Turned upper handle","Exposed elbow pivot","Lacquered palm");
                a.On(arm,"Tarnished brass").Wire(.026f,V(0f,.035f,.002f),V(.05f*s,-.205f,.019f),
                    V(.109f*s,-.38f,.067f));
                a.On(arm,"Tarnished brass").Wire(.017f,V(.055f*s,-.295f,.085f),V(.137f*s,-.48f,.103f),
                    V(.148f*s,-.68f,.125f));
                a.On(arm,"Flaked lacquer").Prism(new[]{V(.075f*s,-.371f,.077f),V(.208f*s,-.39f,.08f),V(.176f*s,-.67f,.15f),V(.092f*s,-.55f,.15f)},V(0,0,-.035f));
            }
        }

        private static void ArticulateStrings(Sculpt a)
        {
            var body=a.Pivot("Body");
            var crossbar=a.Pivot("Control bar");
            var parentNames=new[] {"ArmL","ArmR","Head"};
            var knots=new[] {V(-.024f,-.105f,.018f),V(.028f,-.105f,.018f),V(-.022f,.16f,.028f)};
            var pegs=new[] {V(-.395f,-.009f,-.032f),V(.316f,.021f,-.103f),V(.012f,-.006f,.169f)};
            var rig=body.gameObject.AddComponent<PuppetStrings>();
            var data=new SerializedObject(rig);
            data.FindProperty("crossbar").objectReferenceValue=crossbar;
            var anchors=data.FindProperty("anchors");
            var threads=data.FindProperty("threads");
            var sockets=data.FindProperty("pegs");
            anchors.arraySize=threads.arraySize=sockets.arraySize=knots.Length;
            var threadMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Puppet/Flaked lacquer.mat");
            for (int i=0;i<knots.Length;i++)
            {
                var anchor=new GameObject("Thread knot").transform;
                anchor.SetParent(a.Pivot(parentNames[i]),false);
                anchor.localPosition=knots[i];
                var line=new GameObject("Working thread "+(i+1),typeof(LineRenderer)).GetComponent<LineRenderer>();
                line.transform.SetParent(body,false);
                line.useWorldSpace=false;
                line.sharedMaterial=threadMaterial;
                line.widthMultiplier=i==2?.019f:.026f;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                anchors.GetArrayElementAtIndex(i).objectReferenceValue=anchor;
                threads.GetArrayElementAtIndex(i).objectReferenceValue=line;
                sockets.GetArrayElementAtIndex(i).vector3Value=pegs[i];
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            rig.Refresh();
        }

        private static void Hollow(Sculpt a)
        {
            a.Remove("Head","Washed ceramic head shell","Hollow face shadow","Chipped face rim left","Chipped face rim right","Single deep glaze");
            a.Remove("Torso","Void behind the ribs");
            a.Remove("LegL","Bent thigh","Thin shin spindle","Pronounced knee rivet","Offset foot");
            a.Remove("LegR","Bent thigh","Thin shin spindle","Pronounced knee rivet","Offset foot");
            a.Remove("ArmL","Vacant sleeve","Empty porcelain cuff");
            a.Remove("ArmR","Vacant sleeve","Empty porcelain cuff");
            // Shape the mask with an open, deep aperture, not a dark sticker or a sphere.
            a.On("Head","Chalk enamel").Horn(V(-.007f,.121f,.213f),V(-.07f,.47f,1),.259f,.225f,.37f,11,a.On("Head","Deep cavity"));
            a.On("Head","Deep cavity").Prism(new[]{V(-.11f,.175f,-.115f),V(.113f,.147f,-.105f),V(.094f,-.047f,-.104f),V(-.081f,-.037f,-.118f)},V(0,0,-.029f));
            a.Joint("Inner glaze","Head",V(.014f,.104f,.061f));
            a.On("Inner glaze","Jade glaze").Horn(V(.014f,.104f,.072f),V(-.07f,.47f,1),.067f,.077f,.073f,8);
            a.On("Head","Chalk enamel").Prism(new[]{
                V(-.224f,.096f,.11f),V(-.33f,.175f,.016f),V(-.29f,-.09f,-.017f),
                V(-.231f,-.17f,.104f),V(-.183f,-.087f,.135f)},V(.052f,0,-.033f));
            a.On("Head","Oil blue").Wire(.014f,V(.231f,.168f,.124f),V(.183f,.162f,.035f),V(.192f,.083f,-.012f),V(.135f,.04f,-.057f));
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1;
                var pivot=i==0?"ArmL":"ArmR";
                var coat=a.On(pivot,"Oil blue");
                coat.Cloth(new[]{V(-.064f,.067f,.068f),V(.034f,.10f,.067f),V(.074f*s,.063f,-.070f)},
                    new[]{V(-.115f*s,-.154f,.123f),V(.188f*s,-.23f,.077f),V(.177f*s,-.31f,-.122f)},
                    new[]{V(-.166f*s,-.45f,.13f),V(.283f*s,-.62f,.129f),V(.218f*s,-.49f,-.195f)});
                var bone=a.On(pivot,"Chalk enamel");
                bone.Wire(.040f,V(0,.026f,0),V(.17f*s,-.219f,.052f),V(.24f*s,-.413f,.087f));
                bone.Wire(.019f,V(.24f*s,-.413f,.087f),V(.33f*s,-.521f,.173f),V(.28f*s,-.616f,.187f));
            }
            a.On("Torso","Oil blue").Cloth(new[]{V(-.15f,.36f,-.07f),V(-.01f,.43f,-.115f),V(.19f,.33f,-.09f)},
                new[]{V(-.18f,.035f,-.16f),V(.08f,.066f,-.28f),V(.20f,.044f,-.189f)},
                new[]{V(-.23f,-.38f,-.22f),V(.137f,-.52f,-.36f),V(.25f,-.29f,-.24f)});
            // A torn conical shroud replaces the silhouette of walking legs. An open front
            // and the uneven hem leave a long slit and small holes visible from the game camera.
            var shroud=a.On("Torso","Oil blue");
            for(int i=0;i<11;i++)
            {
                float start=-2.69f+i*.451f,end=start+.451f;
                if(i==5 || i==6)continue;
                Vector3 Tail(float angle,int ring)
                {
                    float d=ring==0?.23f:ring==1?.392f:.51f;
                    float y=ring==0?.31f:ring==1?-.10f:-.70f+.115f*Mathf.Cos(5f*angle)+.052f*Mathf.Sin(11f*angle);
                    return V(d*Mathf.Sin(angle)-.056f*ring,y,d*.74f*Mathf.Cos(angle)-.09f*ring);
                }
                var bite=Tail(start,2);
                if(i==1 || i==8)bite.y+=.21f;
                shroud.Cloth(new[]{Tail(start,0),Tail(end,0)},new[]{Tail(start,1),Tail(end,1)},
                    new[]{bite,Tail(end,2)});
            }
            a.On("Torso","Tarnished brass").Wire(.014f,V(-.049f,.193f,.137f),V(-.009f,.161f,.159f),V(.04f,.181f,.131f));
        }

        private static void Twins(Sculpt a,bool receiver)
        {
            a.Remove("Head","Torn left eye","Torn right eye","Turquoise witness bead","Red witness bead",
                "Thin receiver mask","Swollen matching mask","Speaking tube interior","Bent lower face tube","Horizontal stitched mouth","Wire stitch");
            a.Remove("ArmL","Small open palm");
            a.Remove("ArmR","Small open palm");
            float s=receiver?-1:1;
            var glaze=a.On("Head","Chalk enamel");
            glaze.Prism(new[]{V(-.20f,.22f,.13f),V(-.16f,-.02f,.156f),V(-.071f,-.14f,.177f),
                V(.05f,-.079f,.173f),V(.065f,.02f,.167f),V(.215f,.139f,.13f),V(.142f,.282f,.091f)},V(0,0,-.142f));
            a.On("Head","Deep cavity").Wire(.022f,V(-.13f,.099f,.151f),V(-.086f,.077f,.170f),V(-.048f,.09f,.170f));
            a.On("Head",receiver?"Jade glaze":"Flaked lacquer").Horn(V(.094f,.118f,.168f),Vector3.forward,.034f,.027f,.035f,7);
            var thread=a.On("Torso","Signal red");
            for(int i=0;i<5;i++)
                thread.Wire(.010f,V(-.14f*s,.29f-i*.058f,.151f),V(.04f*s,.22f-i*.055f,.172f),V(.104f*s,.192f-i*.05f,.155f));
            // The common face stays, but the left twin is a shield-like floor-hugging
            // striker; the receiver is a two-pronged, tall tuning fork with spindly knees.
            a.Remove("Torso","Old casing with stitched seam","Repair seam");
            foreach(string leg in new[]{"LegL","LegR"})
            {
                float side=leg=="LegL"?-1f:1f;
                a.Remove(leg,"Bent thigh","Thin shin spindle","Pronounced knee rivet","Offset foot");
                if(receiver)
                    a.On(leg,"Oil blue").Wire(.029f,V(0f,.038f,0f),V(.143f*side,-.242f,-.044f),
                        V(.113f*side,-.513f,.097f),V(.136f*side,-.513f,.215f));
                else
                    a.On(leg,"Soot iron").Husk(new[]{(V(.101f*side,-.53f,.065f),.107f,.19f),
                        (V(.13f*side,-.44f,.039f),.152f,.171f),(V(.01f,-.102f,-.027f),.094f,.103f)},6);
            }
            if(receiver)
            {
                var fork=a.On("Torso","Oil blue");
                fork.Wire(.059f,V(-.11f,-.267f,-.042f),V(-.047f,-.043f,-.061f),
                    V(-.143f,.367f,-.074f),V(-.234f,.72f,-.116f),V(-.295f,.978f,-.075f));
                fork.Wire(.046f,V(.113f,-.26f,-.067f),V(.094f,-.025f,-.022f),
                    V(.143f,.32f,-.06f),V(.225f,.61f,-.106f),V(.238f,.869f,-.089f));
                a.On("Torso","Tarnished brass").Wire(.039f,V(-.22f,.746f,-.1f),V(-.285f,1.016f,-.063f));
                a.On("Torso","Tarnished brass").Wire(.034f,V(.195f,.672f,-.123f),V(.251f,.924f,-.089f));
                a.Remove("ArmR","Mismatched sleeve","Bent joint");
                a.On("Head","Tarnished brass").Horn(V(.10f,-.027f,.29f),V(.51f,.27f,1),.155f,.097f,.275f,9,a.On("Head","Deep cavity"));
                a.On("ArmR","Oil blue").Wire(.052f,V(0,.02f,0),V(.111f,-.255f,.044f),V(.268f,-.27f,.119f));
                a.Joint("Receiver bell","ArmR",V(.188f,-.263f,.064f));
                a.On("Receiver bell","Chalk enamel").Horn(V(.269f,-.256f,.238f),V(.5f,.31f,1),.135f,.101f,.24f,9,a.On("Receiver bell","Deep cavity"));
                a.On("Torso","Oil blue").Cloth(new[]{V(-.21f,.31f,-.09f),V(-.06f,.40f,-.13f),V(.14f,.29f,-.08f)},
                    new[]{V(-.29f,.057f,-.108f),V(-.084f,.126f,-.211f),V(.216f,.032f,-.104f)},
                    new[]{V(-.25f,-.222f,-.096f),V(-.052f,-.38f,-.225f),V(.231f,-.124f,-.186f)});
            }
            else
            {
                a.On("Torso","Flaked lacquer").Husk(new[]{(V(.027f,-.338f,.091f),.319f,.23f),
                    (V(.074f,-.172f,.097f),.453f,.324f),(V(.084f,.166f,-.04f),.405f,.24f),
                    (V(.129f,.267f,-.032f),.273f,.139f)},8);
                a.On("Head","Soot iron").Prism(new[]{V(-.115f,.028f,.201f),V(-.098f,-.176f,.20f),V(.033f,-.211f,.25f),
                    V(.161f,-.07f,.222f),V(.118f,-.018f,.198f)},V(0,0,-.054f));
                a.On("Head","Tarnished brass").Wire(.013f,V(-.116f,-.01f,.229f),V(-.067f,-.116f,.234f),V(.004f,-.141f,.255f),V(.038f,-.076f,.239f));
                a.Joint("Striker knuckles","ArmL",V(-.119f,-.648f,.145f));
                var fist=a.On("Striker knuckles","Soot iron");
                fist.Prism(new[]{V(-.149f,-.64f,.22f),V(-.253f,-.748f,.19f),V(-.186f,-.849f,.20f),
                    V(-.087f,-.839f,.267f),V(.019f,-.732f,.266f),V(-.001f,-.664f,.229f)},V(.018f,.013f,-.145f));
                a.On("Striker knuckles","Tarnished brass").Wire(.028f,V(-.233f,-.702f,.172f),V(-.163f,-.718f,.239f),V(-.048f,-.719f,.258f));
                a.On("Torso","Flaked lacquer").Prism(new[]{V(.116f,.29f,.091f),V(.341f,.367f,.011f),V(.43f,.233f,-.027f),
                    V(.272f,.096f,.06f),V(.142f,.108f,.132f)},V(-.041f,-.012f,-.10f));
            }
        }

        private static void Grudge(Sculpt a)
        {
            a.Pivot("Torso").localScale=new Vector3(1.11f,1f,1.15f);
            a.Remove("Torso","Collapsed overcoat","Folded spine");
            foreach(string leg in new[]{"LegL","LegR"})
            {
                float side=leg=="LegL"?-1f:1f;
                a.Remove(leg,"Crushed trouser","Heavy shoe");
                a.On(leg,"Grief wool").Husk(new[]{(V(.107f*side,-.515f,.106f),.17f,.253f),
                    (V(.174f*side,-.418f,.099f),.215f,.261f),(V(.085f*side,-.173f,.017f),.123f,.127f)},8);
            }
            // Rockfall profile: the broadest contour sits down at the hip, with a much smaller
            // off-axis summit. This is intentionally bigger than the shoulder contour.
            a.On("Torso","Grief wool").Husk(new[]{(V(.001f,-.423f,.009f),.377f,.32f),
                (V(.019f,-.282f,-.049f),.622f,.456f),(V(-.041f,-.115f,-.101f),.596f,.489f),
                (V(.035f,.138f,-.136f),.529f,.411f),(V(.103f,.325f,-.207f),.437f,.317f),
                (V(.054f,.548f,-.292f),.25f,.186f),(V(.129f,.612f,-.31f),.111f,.091f)},11);
            a.On("Torso","Grief wool").Husk(new[]{(V(-.276f,-.315f,.1f),.241f,.202f),
                (V(-.351f,-.11f,.144f),.254f,.239f),(V(-.279f,.096f,.137f),.20f,.172f),
                (V(-.186f,.22f,.064f),.09f,.055f)},8);
            a.Remove("Head","Convex ruined head","Deep reverse mouth","Broken tooth","Sunken left eye","Sunken right eye","Burnt pinpoint");
            a.On("Head","Bruised hide").Horn(V(.02f,-.024f,.215f),V(.10f,.13f,1),.253f,.164f,.257f,11,a.On("Head","Deep cavity"));
            a.On("Head","Deep cavity").Prism(new[]{V(-.095f,.058f,.07f),V(.143f,.026f,.069f),V(.086f,-.122f,.05f),V(-.11f,-.125f,.05f)},V(0,0,-.07f));
            var teeth=a.On("Head","Bandage");
            for(int i=0;i<7;i++)
            {
                float x=(i-3)*.054f;
                teeth.Prism(new[]{V(x-.017f,.069f-.24f*x*x,.204f),V(x+.016f,.085f,.204f),
                    V(x+.011f,-.025f+(i%3)*.025f,.24f)},V(0,0,-.025f));
            }
            a.On("Head","Grief wool").Cloth(new[]{V(-.14f,.29f,-.04f),V(-.016f,.329f,.078f),V(.171f,.26f,.059f)},
                new[]{V(-.199f,.121f,.181f),V(-.062f,.157f,.205f),V(.184f,.140f,.157f)},
                new[]{V(-.19f,.032f,.202f),V(-.094f,.073f,.221f),V(.211f,.019f,.161f)});
            a.Joint("Coat fold","Torso",V(.037f,.402f,-.133f));
            var ox=a.On("Coat fold","Rust fold");
            ox.Cloth(new[]{V(-.31f,.392f,.09f),V(-.209f,.488f,.041f),V(-.01f,.514f,-.022f),V(.236f,.426f,-.094f),V(.377f,.348f,-.123f)},
                new[]{V(-.366f,.363f,-.077f),V(-.237f,.52f,-.126f),V(.037f,.60f,-.213f),V(.279f,.47f,-.238f),V(.415f,.346f,-.23f)},
                new[]{V(-.272f,.114f,-.225f),V(-.143f,.244f,-.311f),V(.161f,.278f,-.449f),V(.328f,.177f,-.329f),V(.399f,.052f,-.233f)});
            var pleats=a.On("Coat fold","Grief wool");
            for(int i=0;i<5;i++)
            {
                float f=(i-2)*.10f;
                pleats.Wire(.021f,V(f-.051f,.458f-Mathf.Abs(f)*.28f,.006f),
                    V(f+.01f,.53f-Mathf.Abs(f)*.32f,-.164f),V(f+.089f,.343f,-.313f-Mathf.Cos(f*9f)*.054f));
            }
            var shroud=a.On("Torso","Grief wool");
            shroud.Cloth(new[]{V(-.36f,.371f,.102f),V(-.17f,.49f,.011f),V(.095f,.51f,-.145f),V(.417f,.363f,-.174f)},
                new[]{V(-.40f,.097f,.172f),V(-.21f,.164f,.224f),V(.089f,.20f,.172f),V(.482f,.094f,-.136f)},
                new[]{V(-.31f,-.211f,.11f),V(-.215f,-.289f,.195f),V(.122f,-.135f,.26f),V(.414f,-.22f,-.146f)});
            for(int i=0;i<4;i++)
            {
                float x=-.22f+i*.108f;
                a.On("Torso","Bandage").Wire(.029f,V(x-.019f,.07f,.215f),V(x+.051f,.24f,.18f),V(x+.025f,.39f,.102f),V(x+.027f,.505f,-.133f));
            }
            foreach(string arm in new[]{"ArmL","ArmR"})
            {
                float s=arm=="ArmL"?-1:1;
                float down=s<0?.69f:.58f;
                var hide=a.On(arm,"Bruised hide");
                hide.Prism(new[]{V(s*.19f,-down+.13f,.19f),V(s*.38f,-down+.02f,.15f),V(s*.39f,-down-.13f,.16f),
                    V(s*.15f,-down-.18f,.24f),V(s*.052f,-down-.093f,.23f)},V(0,-.015f,-.16f));
                for(int i=0;i<3;i++)
                    a.On(arm,"Bandage").Wire(.019f,V(s*.075f,-down+.15f-i*.061f,.09f),V(s*.20f,-down+.17f-i*.06f,.209f),V(s*.34f,-down+.106f-i*.052f,.14f));
            }
        }

        private static void Reflection(Sculpt a)
        {
            a.Remove("Head","Right empty eye","Dull right iris","Split mouth");
            // Hard planes grow from just one side of the recognized human face, with tinted back silver.
            var glass=a.On("Head","Oxidized mirror");
            var silver=a.On("Head","Silvered edge");
            glass.Prism(new[]{V(.014f,.168f,.162f),V(.117f,.215f,.139f),V(.227f,.098f,.13f),
                V(.103f,-.121f,.142f),V(.027f,-.065f,.165f),V(.055f,.036f,.205f)},V(.007f,.004f,-.056f));
            silver.Wire(.010f,V(.113f,.19f,.163f),V(.079f,.081f,.192f),V(.156f,.048f,.162f),V(.102f,-.099f,.165f));
            a.On("Head","Deep cavity").Prism(new[]{V(.031f,.076f,.203f),V(.133f,.077f,.20f),V(.103f,.009f,.203f)},V(0,0,-.014f));
            silver.Wire(.015f,V(-.055f,-.080f,.158f),V(.004f,-.093f,.185f),V(.107f,-.047f,.166f));

            // The recognizable headphones/sleeve are the left half. The right half is
            // a diagonal fan of mismatched shards separated by light gaps, not another arm.
            a.Remove("ArmR","Long sleeve","Hanging hand");
            a.Remove("LegR","School trouser","Sneaker","Rubber toe");
            a.On("LegR","Oxidized mirror").Prism(new[]{V(.041f,-.024f,.014f),V(.117f,-.21f,-.072f),
                V(.056f,-.393f,.146f),V(-.031f,-.202f,.139f)},V(0f,-.027f,-.051f));
            a.On("LegR","Oxidized mirror").Prism(new[]{V(.082f,-.422f,.066f),V(.118f,-.605f,.114f),
                V(-.025f,-.592f,.243f)},V(.019f,.008f,-.049f));
            Vector3[][] shards=
            {
                new[]{V(.12f,.267f,-.105f),V(.69f,.599f,-.278f),V(.523f,.208f,-.305f),V(.276f,.122f,-.144f)},
                new[]{V(.264f,.117f,-.152f),V(.892f,.266f,-.168f),V(.661f,-.166f,-.346f),V(.345f,-.121f,-.215f)},
                new[]{V(-.167f,.25f,-.125f),V(-.283f,.324f,-.232f),V(-.343f,.046f,-.411f),V(-.152f,.01f,-.205f)},
                new[]{V(.042f,.393f,-.153f),V(.36f,.714f,-.286f),V(.433f,.329f,-.338f)}
            };
            for (int i=0;i<shards.Length;i++)
            {
                var shard=shards[i];
                string joint="Lagging shard "+(i+1);
                a.Joint(joint,"Torso",shard[0]);
                var plates=a.On(joint,"Oxidized mirror");
                var slivers=a.On(joint,"Silvered edge");
                plates.Prism(shard,V(0,-.021f,-.058f));
                slivers.Wire(.011f,shard[0]+Vector3.forward*.010f,shard[1]+Vector3.forward*.010f,shard[2]+Vector3.forward*.010f);
            }
            a.On("Torso","Signal red").Wire(.014f,V(-.229f,.399f,.092f),V(-.167f,.266f,.159f),V(-.074f,.17f,.174f),
                V(.12f,.115f,.192f),V(.197f,-.056f,.124f));
            var splitArm=a.On("ArmR","Silvered edge");
            splitArm.Prism(new[]{V(-.068f,.022f,.071f),V(.203f,-.105f,.014f),
                V(.294f,-.316f,-.037f),V(.048f,-.212f,.108f)},V(.008f,.009f,-.061f));
            splitArm.Prism(new[]{V(.276f,-.368f,-.033f),V(.242f,-.681f,.113f),
                V(.036f,-.573f,.16f),V(.121f,-.377f,.102f)},V(.008f,.009f,-.054f));
        }

        private static void Doll(Sculpt a)
        {
            a.Remove("Torso","Canvas dress body","Hanging hem","Faded heart patch","Stitch");
            a.Remove("Head","Painted worn cap","Painted cheek left","Painted cheek right","Empty broken glass socket",
                "Loose glass bead","Offset pupil","Crack under eye","Sawed left ribbon","Sawed right ribbon");
            foreach(string leg in new[]{"LegL","LegR"})
                a.Remove(leg,"Painted stocking","Exposed knee hinge","Stocking shin","Scuffed Mary Jane","Loose shoe strap");
            foreach(string arm in new[]{"ArmL","ArmR"})
            {
                a.Remove(arm,"Porcelain forearm","Finger mitten","Ball hinge");
                float side=arm=="ArmL"?-1f:1f;
                a.On(arm,"Doll porcelain").Prism(new[]{V(.044f*side,-.06f,.07f),V(.217f*side,-.139f,.102f),
                    V(.197f*side,-.253f,.194f),V(.02f*side,-.218f,.146f)},V(0f,0f,-.120f));
            }
            // The skirt becomes a shallow broken carousel canopy. With both legs gone,
            // three exposed revolutions underneath read as a single squat spring mass.
            var coil=a.On("Torso","Ochre spring");
            for(int i=1;i<=27;i++)
            {
                Vector3 Spring(int step)
                {
                    float t=(float)step/27f;
                    float angle=t*Mathf.PI*5.7f;
                    return V(-.094f+Mathf.Sin(angle)*(.117f+.075f*t),-.201f-.398f*t,
                        -.009f+Mathf.Cos(angle)*(.134f+.06f*t));
                }
                coil.Wire(.041f,Spring(i-1),Spring(i));
            }
            a.On("Torso","Ripped lining").Husk(new[]{(V(-.09f,-.642f,-.005f),.217f,.169f),
                (V(-.073f,-.568f,-.007f),.238f,.176f),(V(-.064f,-.526f,-.004f),.157f,.114f)},8);
            // Make the dress as thin draped fabric with gaps, not a closed solid bell.
            var skirt=a.On("Torso","Velvet blue");
            var lining=a.On("Torso","Ripped lining");
            var hems=a.On("Torso","Embroidery");
            const int count=14;
            Vector3 Ring(int k,int layer)
            {
                float t=2*Mathf.PI*k/count;
                float pleat=1+Mathf.Cos(5*t)*.125f;
                float radius=layer==0?.174f:layer==1?.352f:(.50f+.069f*Mathf.Cos(3*t))*pleat;
                float y=layer==0?.16f:layer==1?.035f:-.197f+.081f*Mathf.Sin(3*t)+(k%4==0?.057f:0);
                return V(Mathf.Cos(t)*radius-.045f,y,Mathf.Sin(t)*radius*.7f-.023f);
            }
            for(int i=0;i<count;i++)
            {
                int j=(i+1)%count;
                var section=i is 1 or 2 or 10?lining:skirt;
                var lower=i==1?Vector3.Lerp(Ring(i,1),Ring(i,2),.36f):Ring(i,2);
                var other=i==2?Vector3.Lerp(Ring(j,1),Ring(j,2),.48f):Ring(j,2);
                section.Cloth(new[]{Ring(i,0),Ring(j,0)},new[]{Ring(i,1),Ring(j,1)},new[]{lower,other});
                if(i!=1 && i!=2 && i!=10)hems.Wire(.009f,lower+Vector3.up*.03f,other+Vector3.up*.03f);
            }
            a.Joint("Wind-up key","Torso",V(.143f,.163f,-.37f));
            var key=a.On("Wind-up key","Ochre spring");
            key.Wire(.025f,V(.033f,.185f,-.142f),V(.090f,.181f,-.329f),V(.143f,.163f,-.37f));
            foreach(int s in new[]{-1,1})
            {
                var off=new Vector3(.160f+s*.117f,.17f,-.37f);
                key.Wire(.023f,off+V(-.122f,-.012f,0),off+V(-.075f,.061f,-.044f),off+V(.041f,.097f,-.019f),
                    off+V(.109f,.019f,0),off+V(.059f,-.059f,-.008f),off+V(-.042f,-.080f,.004f),off+V(-.122f,-.012f,0));
            }
            a.On("Head","Deep cavity").Horn(V(-.103f,.163f,.164f),V(-.38f,.08f,1),.093f,.114f,.085f,9);
            a.On("Head","Doll porcelain").Prism(new[]{V(-.204f,.296f,.093f),V(-.222f,.182f,.161f),V(-.144f,.089f,.189f),
                V(-.071f,.122f,.202f),V(-.077f,.213f,.177f),V(-.129f,.239f,.148f)},V(0,-.018f,-.044f));
            a.On("Head","Jade glaze").Horn(V(.108f,.147f,.202f),V(.21f,.31f,1),.045f,.050f,.063f,8,a.On("Head","Deep cavity"));
            a.On("Head","Deep cavity").Wire(.008f,V(-.148f,.30f,.139f),V(-.129f,.227f,.182f),V(-.175f,.206f,.200f),V(-.142f,.123f,.215f),V(-.154f,.061f,.168f));
            a.On("Head","Ripped lining").Wire(.015f,V(.105f,.068f,.19f),V(.157f,.075f,.164f));
            var tie=a.On("Head","Ripped lining");
            tie.Cloth(new[]{V(.075f,.307f,.005f),V(.15f,.311f,-.036f),V(.204f,.318f,-.072f)},
                new[]{V(.103f,.377f,-.033f),V(.263f,.367f,-.025f),V(.306f,.351f,-.061f)},
                new[]{V(.15f,.47f,-.079f),V(.313f,.408f,-.049f),V(.327f,.444f,-.132f)});
            a.On("ArmR","Ochre spring").Wire(.024f,V(.142f,-.14f,.049f),V(.229f,-.074f,.091f),
                V(.279f,-.213f,.116f),V(.355f,-.123f,.184f));
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Cinematics
{
    internal sealed class IntroAlbumDinnerProps
    {
        readonly Transform root;
        readonly Material wax, inlay, wick, melt, fire;
        readonly MeshRenderer[] flames=new MeshRenderer[2];
        readonly Light[] pools=new Light[2];
        readonly MaterialPropertyBlock block=new();
        static readonly int Breath=Shader.PropertyToID("_Breath");
        internal float Brightness { get; private set; }

        public IntroAlbumDinnerProps(Transform cake)
        {
            foreach(var t in cake.GetComponentsInChildren<Transform>(true))
                if(t.name.StartsWith("Candle body") || t.name.StartsWith("Candle flame") ||
                   t.name.StartsWith("Birthday candle"))t.gameObject.SetActive(false);

            root=new GameObject("Wax candles • 20").transform;
            root.SetParent(cake,false);
            root.localPosition=new Vector3(0,.203f,.006f);
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            wax=Surface("Cherry wax",new Color(.78f,.104f,.064f),.41f,.045f);
            inlay=Surface("Ivory wax inlay",new Color(.97f,.835f,.66f),.36f,.044f);
            wick=Surface("Burnt cotton",new Color(.098f,.046f,.024f),.14f,0);
            melt=Surface("Molten rim",new Color(1,.34f,.09f),.78f,.47f);
            fire=new Material(Resources.Load<Shader>("FamilyAlbumCut/CandleFire"));
            Material Surface(string name,Color tint,float sheen,float emission)
            {
                var m=new Material(shader){name=name,color=tint};
                m.SetFloat("_Smoothness",sheen);
                if(emission>0){
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor",tint.linear*emission);
                }
                return m;
            }

            var two=new List<Vector2>();
            void Curve(Vector2 a,Vector2 b,Vector2 c,Vector2 d,int n)
            {
                for(int k=two.Count==0?0:1;k<=n;k++)
                {
                    float t=(float)k/n,s=1-t;
                    two.Add(.001f*(a*(s*s*s)+b*(3*t*s*s)+c*(3*t*t*s)+d*(t*t*t)));
                }
            }
            Curve(new(-37,111),new(-36,158),new(38,158),new(38,110),26);
            Curve(new(38,110),new(38,76),new(-24,56),new(-31,34),26);
            Curve(new(-31,34),new(-35,21),new(-28,14),new(-15,14),12);
            Curve(new(-15,14),new(-1,14),new(22,14),new(42,14),4);
            var zero=new List<Vector2>();
            for(int i=0;i<=72;i++)
            {
                float a=i*Mathf.PI/36;
                zero.Add(new Vector2(.038f*Mathf.Sin(a),.079f+.067f*Mathf.Cos(a)));
            }
            Digit(0,two,-.064f);
            Digit(1,zero,.062f);
            Set(0);
        }

        void Digit(int i,List<Vector2> line,float x)
        {
            var digit=Shape(root,i==0?"Moulded two":"Moulded zero",Ribbon(line,.015f,.010f,.004f),wax);
            digit.localPosition=new Vector3(x,0,i==0?-.003f:.003f);
            digit.localRotation=Quaternion.Euler(0,i==0?-3:4,i==0?1.9f:-1.6f);
            Shape(digit,"Cream centre",Ribbon(line,.009f,.002f,.0016f),inlay).localPosition=Vector3.back*.0098f;
            float crown=i==0?.1616f:.161f;
            var top=new Vector3(0,crown,0);
            Shape(digit,"Pooled wax",Lathe(new[]{new Vector2(0,-.006f),new(.009f,-.004f),
                new(.007f,.0009f),new(.004f,.0012f),new(0,.0003f)},22),melt).localPosition=top;
            var cotton=Shape(digit,"Charred wick",Lathe(new[]{new Vector2(.0013f,0),
                new(.0011f,.0104f),new(.0005f,.011f),new(0,.0112f)},10),wick);
            cotton.localPosition=top;cotton.localRotation=Quaternion.Euler(0,0,i==0?-11:15);
            Shape(digit,"Wax tear",Lathe(new[]{new Vector2(0,0),new(.00215f,.0016f),
                new(.0015f,.005f),new(.0018f,.011f),new(.0031f,.016f),new(.001f,.019f)},12),melt)
                .localPosition=new Vector3(i==0?.007f:-.008f,crown-.023f,-.0103f);
            Shape(digit,"Cake pin",Lathe(new[]{new Vector2(.003f,-.016f),new(.003f,.019f)},12),wax);
            var quad=new Mesh{name="Wick plume"};
            quad.vertices=new[]{new Vector3(-.018f,0),new Vector3(.018f,0),new Vector3(.018f,.052f),new Vector3(-.018f,.052f)};
            quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            quad.triangles=new[]{0,1,2,2,3,0};
            quad.bounds=new Bounds(Vector3.up*.026f,new Vector3(.05f,.06f,.05f));
            var flame=Shape(digit,"Wick fire",quad,fire);
            flame.localPosition=top+Vector3.up*.0052f;
            flames[i]=flame.GetComponent<MeshRenderer>();
            flames[i].shadowCastingMode=ShadowCastingMode.Off;
            var glow=new GameObject("Reflected candlelight").AddComponent<Light>();
            glow.transform.SetParent(flame,false);
            glow.transform.localPosition=new Vector3(0,.018f,-.026f);
            glow.type=LightType.Point;
            glow.color=new Color(1,.60f,.27f);
            glow.range=.43f;
            glow.shadows=LightShadows.None;
            pools[i]=glow;
        }

        internal Vector3 Flame(int index)=>flames[index].transform.TransformPoint(Vector3.up*.017f);

        public void Set(float seconds)
        {
            float air=AccessibilitySettings.EffectsIntensity;
            float draft=.19f*Mathf.Sin(seconds*3.4f)+.087f*Mathf.Sin(seconds*6.37f+.5f);
            Brightness=0;
            for(int i=0;i<2;i++)
            {
                float t=seconds+i*5.73f;
                float slow=Mathf.Sin(t*5.73f+i);
                float ripple=Mathf.Sin(t*12.7f)+.41f*Mathf.Sin(t*18.6f);
                float heat=1+air*(slow*.07f+ripple*.036f);
                Brightness+=.5f*heat;
                pools[i].intensity=.014f*heat;
                block.SetVector(Breath,new Vector4(.81f+.074f*air*ripple,
                    air*(draft+.11f*slow),air*.058f*ripple,heat));
                flames[i].SetPropertyBlock(block);
            }
        }

        public void Dispose()
        {
            if(root)foreach(var mesh in root.GetComponentsInChildren<MeshFilter>(true))
                if(mesh.sharedMesh)Object.Destroy(mesh.sharedMesh);
            Object.Destroy(wax);Object.Destroy(wick);Object.Destroy(inlay);
            Object.Destroy(melt);Object.Destroy(fire);
            if(root)Object.Destroy(root.gameObject);
        }
        private static Transform Shape(Transform root,string label,Mesh mesh,Material mat)
        {
            var g=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);
            g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=mat;
            mesh.name=label;
            return g.transform;
        }
        private static Mesh Lathe(Vector2[] rings,int n)
        {
            var v=new List<Vector3>();var idx=new List<int>();
            for(int i=0;i<rings.Length;i++)
            for(int j=0;j<n;j++)
            {
                float a=j*Mathf.PI*2/n;
                v.Add(new Vector3(rings[i].x*Mathf.Sin(a),rings[i].y,rings[i].x*Mathf.Cos(a)));
                if(i==0)continue;
                int x=(i-1)*n+j,y=(i-1)*n+(j+1)%n;
                idx.AddRange(new[]{x,y,x+n,y,y+n,x+n});
            }
            return Form(v,idx);
        }

        static Mesh Ribbon(List<Vector2> path,float width,float depth,float bevel)
        {
            var v=new List<Vector3>();var e=new List<int>();
            bool closed=(path[0]-path[^1]).sqrMagnitude<1e-10f;
            const int count=20;
            for(int i=0;i<path.Count;i++)
            {
                Vector2 d=closed && (i==0 || i==path.Count-1)?path[1]-path[^2]:
                    path[Mathf.Min(path.Count-1,i+1)]-path[Mathf.Max(0,i-1)];
                var side=new Vector2(-d.y,d.x).normalized;
                int start=v.Count;
                for(int j=0;j<count;j++)
                {
                    float a=(j/5+(j%5)/4f)*Mathf.PI*.5f;
                    float s=j<5 || j>=15?1:-1;
                    float h=j<10?-1:1;
                    var q=path[i]+side*(s*(width-bevel)+bevel*Mathf.Cos(a));
                    v.Add(new Vector3(q.x,q.y,h*(depth-bevel)-bevel*Mathf.Sin(a)));
                    if(i==0)continue;
                    int x=start-count+j,y=start-count+(j+1)%count;
                    e.AddRange(new[]{x,x+count,y,y,x+count,y+count});
                }
            }
            if(!closed)
            {
                int end=v.Count-count;
                for(int j=1;j<count-1;j++)e.AddRange(new[]{0,j,j+1,end,end+j+1,end+j});
            }
            return Form(v,e);
        }
        static Mesh Form(List<Vector3> v,List<int> i)
        {
            var m=new Mesh();m.SetVertices(v);m.SetTriangles(i,0);m.RecalculateNormals();return m;
        }
    }
}

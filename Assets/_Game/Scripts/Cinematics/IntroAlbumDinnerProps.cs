using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    internal sealed class IntroAlbumDinnerProps
    {
        private readonly Transform root;
        private readonly Material wax, wick, cotton, melt;
        private readonly Transform[] flames = new Transform[2];

        public IntroAlbumDinnerProps(Transform cake)
        {
            root=new GameObject("Wax candles • 20").transform;
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            wax=Surface(shader,"Old birthday wax",new Color(.82f,.24f,.16f),.38f);
            cotton=Surface(shader,"Burnt thread",new Color(.14f,.07f,.05f),.1f);
            melt=Surface(shader,"Liquid wax",new Color(.96f,.37f,.14f),.67f);
            wax.EnableKeyword("_EMISSION");
            wax.SetColor("_EmissionColor",new Color(.085f,.006f,.002f));
            wick=Surface(shader,"Candle flame",new Color(1f,.57f,.23f),.34f);
            wick.EnableKeyword("_EMISSION");wick.SetColor("_EmissionColor",new Color(1,.34f,.07f)*6.8f);
            if(cake)
            {
                foreach(var t in cake.GetComponentsInChildren<Transform>(true))
                    if(t.name.StartsWith("Candle body",System.StringComparison.Ordinal) || t.name.StartsWith("Candle flame",System.StringComparison.Ordinal))
                        t.gameObject.SetActive(false);
                var digits=root;digits.SetParent(cake,false);
                digits.localPosition=new Vector3(0,.206f,-.046f);
                var two=new[]{new Vector2(-.045f,.126f),new(-.022f,.152f),new(.020f,.153f),new(.043f,.133f),
                    new(.042f,.107f),new(.022f,.084f),new(-.034f,.032f),new(-.044f,.017f),new(.039f,.017f)};
                var zero=new Vector2[23];
                for(int i=0;i<zero.Length;i++)
                {
                    float a=2*Mathf.PI*i/(zero.Length-1);
                    zero[i]=new Vector2(Mathf.Sin(a)*.040f,.085f+Mathf.Cos(a)*.068f);
                }
                CreateDigit(two,-.064f,0);CreateDigit(zero,.066f,1);
                void CreateDigit(Vector2[] curve,float x,int i)
                {
                    if (i == 0)
                    {
                        // Soften the stamped corners of the two, keeping the squared feet.
                        var rounded = new List<Vector2> { curve[0] };
                        for (int k = 1; k < curve.Length-1; k++)
                        {
                            rounded.Add(Vector2.Lerp(curve[k],curve[k-1],.22f));
                            rounded.Add(Vector2.Lerp(curve[k],curve[k+1],.22f));
                        }
                        rounded.Add(curve[^1]);
                        curve = rounded.ToArray();
                    }
                    var digit=Shape(digits,i==0?"Moulded two":"Moulded zero",Ribbon(curve,.017f,.016f),wax);
                    digit.localPosition=new Vector3(x,0,0);
                    var thread=Shape(digit,"Charred cotton",Lathe(new[]{new Vector2(.0013f,0),
                        new Vector2(.0011f,.014f)},6),cotton);
                    thread.localPosition=new Vector3(0,.168f,0);
                    var flame=Shape(digit,"Wax wick and flame",Lathe(new[]{new Vector2(0,0),
                        new Vector2(.004f,.003f),new Vector2(.007f,.011f),new Vector2(.006f,.020f),
                        new Vector2(.003f,.029f),new Vector2(0,.044f)},10),wick);
                    flame.localPosition=new Vector3(0,.179f,0);
                    flame.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    flames[i]=flame;
                    Drip(digit, i==0 ? -.021f : .012f,.149f,i==0 ? .022f : .029f);
                    Drip(digit, i==0 ? .038f : -.028f,.12f,.014f);
                }

                void Drip(Transform digit,float x,float y,float length)
                {
                    var drop=Shape(digit,"Melted wax",Lathe(new[]{new Vector2(0,0),
                        new Vector2(.0031f,.002f),new Vector2(.003f,.005f),
                        new Vector2(.0021f,.009f),new Vector2(.004f,length),
                        new Vector2(.001f,length+.003f)},8),melt);
                    drop.localPosition=new Vector3(x,y-length,-.014f);
                }
            }
        }

        internal Vector3 Flame(int index) => flames[index] ?
            flames[index].TransformPoint(Vector3.up*.015f) : Vector3.zero;

        public void Set(float seconds)
        {
            for(int i=0;i<flames.Length;i++)
            {
                if (!flames[i]) continue;
                float air = AccessibilitySettings.EffectsIntensity;
                float tremor = Mathf.Sin(seconds*(3.7f+i)+i*2);
                float lean = 6*Mathf.Sin(3.1f*seconds)+3*tremor;
                flames[i].localRotation = Quaternion.Euler(0,0,lean*air);
                flames[i].localScale = new Vector3(1,.92f+tremor*.11f*air,1);
            }
        }

        public void Dispose()
        {
            if(root)foreach(var mesh in root.GetComponentsInChildren<MeshFilter>(true))
                if(mesh.sharedMesh)Object.Destroy(mesh.sharedMesh);
            Object.Destroy(wax);Object.Destroy(wick);
            Object.Destroy(cotton);Object.Destroy(melt);
        }
        private static Material Surface(Shader shader,string name,Color c,float rough)
        {
            var m=new Material(shader){name=name,color=c};
            m.SetFloat("_Smoothness",rough);return m;
        }
        private static Transform Shape(Transform root,string label,Mesh mesh,Material mat)
        {
            var g=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);
            g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=mat;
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
        private static Mesh Ribbon(Vector2[] path,float r,float thickness)
        {
            var v=new List<Vector3>();var e=new List<int>();
            bool closed = (path[0]-path[^1]).sqrMagnitude < .00000001f;
            for(int i=0;i<path.Length;i++)
            {
                Vector2 d = closed && (i==0 || i==path.Length-1) ? (path[1]-path[^2]).normalized :
                    (path[Mathf.Min(path.Length-1,i+1)]-path[Mathf.Max(0,i-1)]).normalized;
                Vector2 p=new(-d.y,d.x);
                int start=v.Count;
                for(int j=0;j<8;j++)
                {
                    float a=j*Mathf.PI/4f;
                    Vector2 q=path[i]+p*(Mathf.Sin(a)*r);
                    v.Add(new Vector3(q.x,q.y,Mathf.Cos(a)*thickness));
                    if(i==0)continue;
                    int x=start-8+j,y=start-8+(j+1)%8;
                    e.AddRange(new[]{x,y,x+8,y,y+8,x+8});
                }
            }
            if (!closed)
            {
                int end = v.Count-8;
                for (int j=1;j<7;j++)
                    e.AddRange(new[]{0,j,j+1,end,end+j+1,end+j});
            }
            return Form(v,e);
        }
        private static Mesh Form(List<Vector3> v,List<int> i)
        {
            var m=new Mesh();m.SetVertices(v);m.SetTriangles(i,0);m.RecalculateNormals();return m;
        }
    }
}

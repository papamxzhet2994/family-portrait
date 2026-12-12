using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    internal sealed class IntroAlbumDinnerProps
    {
        private readonly Transform root;
        private readonly Arm[] arms;
        private readonly GameObject[] cups;
        private readonly Material glaze, liquid, wax, wick;
        private readonly Transform[] flames = new Transform[2];

        public IntroAlbumDinnerProps(Transform parent,Transform cake,Transform[] hands)
        {
            root=new GameObject("Album • birthday props").transform;
            root.SetParent(parent,false);
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            glaze=Surface(shader,"Muted clear tumbler",new Color(.44f,.60f,.59f),.92f);
            liquid=Surface(shader,"Amber in the glass",new Color(.5f,.22f,.062f),.75f);
            wax=Surface(shader,"Old birthday wax",new Color(.82f,.24f,.16f),.38f);
            wick=Surface(shader,"Candle flame",new Color(1f,.57f,.23f),.34f);
            wick.EnableKeyword("_EMISSION");wick.SetColor("_EmissionColor",new Color(1,.37f,.12f)*2.1f);
            arms=new Arm[hands.Length];cups=new GameObject[hands.Length];
            for(int i=0;i<hands.Length;i++)
            {
                if(!hands[i] || !hands[i].parent || !hands[i].parent.parent)continue;
                arms[i]=new Arm{hand=hands[i],elbow=hands[i].parent,shoulder=hands[i].parent.parent};
                var cup=new GameObject("Toast glass "+i).transform;cup.SetParent(root,false);cups[i]=cup.gameObject;
                Shape(cup,"Ground glass rim and base",Lathe(new[]{new Vector2(0,0),new(.030f,0),new(.035f,.008f),new(.034f,.015f),
                    new(.041f,.097f),new(.039f,.101f),new(.036f,.098f),new(.029f,.017f),new(0,.017f)},14),glaze);
                Shape(cup,"Warm drink",Lathe(new[]{new Vector2(0,.018f),new(.027f,.018f),new(.034f,.067f),new(0,.067f)},14),liquid);
                cup.gameObject.SetActive(false);
            }
            if(cake)
            {
                foreach(var t in cake.GetComponentsInChildren<Transform>(true))
                    if(t.name.StartsWith("Candle body",System.StringComparison.Ordinal) || t.name.StartsWith("Candle flame",System.StringComparison.Ordinal))
                        t.gameObject.SetActive(false);
                var digits=new GameObject("Wax candles • 20").transform;digits.SetParent(cake,false);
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
                    var g=Shape(digits,i==0?"Moulded two":"Moulded zero",Ribbon(curve,.019f,.019f),wax);
                    g.localPosition=new Vector3(x,0,0);
                    var flame=Shape(digits,"Wax wick and flame",Lathe(new[]{new Vector2(0,0),new(.009f,.012f),new(.007f,.031f),new(0,.05f)},9),wick);
                    flame.localPosition=new Vector3(x,.159f,0);flames[i]=flame;
                }
            }
        }

        public void Set(float seconds,float toast,float end)
        {
            float gain=Ramp(seconds,toast-.85f,toast+.45f)*(1-Ramp(seconds,end,end+1.4f));
            for(int i=0;i<arms.Length;i++)
            {
                Arm arm=arms[i];if(arm==null)continue;
                arm.Restore();
                bool show=gain>.025f && arm.hand.gameObject.activeInHierarchy;
                cups[i].SetActive(show);
                if(!show)continue;
                Vector3 goal=arm.shoulder.position+Vector3.up*(-.082f+Mathf.Sin(seconds*1.6f+i)*.008f)
                    +arm.shoulder.root.forward*.27f;
                arm.Raise(goal,gain*.73f);
                cups[i].transform.SetPositionAndRotation(arm.hand.position+Vector3.up*.015f,Quaternion.identity);
            }
            for(int i=0;i<flames.Length;i++)
                if(flames[i])flames[i].localScale=new Vector3(1,.85f+Mathf.Sin(seconds*(3.7f+i)+i*2)*.13f,1);
        }

        public void Restore()
        {
            foreach(var a in arms)a?.Restore();
        }

        private sealed class Arm
        {
            public Transform shoulder,elbow,hand;
            Quaternion a,b,ap,bp;
            bool posed;
            public void Restore()
            {
                if(!posed)return;
                if(Mathf.Abs(Quaternion.Dot(shoulder.localRotation,ap))>.99999f)shoulder.localRotation=a;
                if(Mathf.Abs(Quaternion.Dot(elbow.localRotation,bp))>.99999f)elbow.localRotation=b;
                posed=false;
            }
            public void Raise(Vector3 goal,float strength)
            {
                Vector3 x=shoulder.position,y=elbow.position,z=hand.position;
                float l=(y-x).magnitude,m=(z-y).magnitude;
                Vector3 da=Vector3.Lerp(z,goal,strength)-x;
                if(da.sqrMagnitude<.0004f || l<.02f || m<.02f)return;
                float d=Mathf.Clamp(da.magnitude,Mathf.Abs(l-m)+.01f,l+m-.008f);
                Vector3 n=da.normalized;
                Vector3 pole=Vector3.ProjectOnPlane(y-x,n).normalized;
                if(pole.sqrMagnitude<.05f)pole=Vector3.ProjectOnPlane(Vector3.down,n).normalized;
                float q=(l*l-m*m+d*d)/(2*d);
                Vector3 t=x+n*q+pole*Mathf.Sqrt(Mathf.Max(0,l*l-q*q));
                a=shoulder.localRotation;b=elbow.localRotation;
                shoulder.rotation=Quaternion.FromToRotation(y-x,t-x)*shoulder.rotation;
                elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,x+n*d-elbow.position)*elbow.rotation;
                ap=shoulder.localRotation;bp=elbow.localRotation;posed=true;
            }
        }

        private static float Ramp(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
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
                idx.AddRange(new[]{x,x+n,y,y,x+n,y+n});
            }
            return Form(v,idx);
        }
        private static Mesh Ribbon(Vector2[] path,float r,float thickness)
        {
            var v=new List<Vector3>();var e=new List<int>();
            for(int i=0;i<path.Length;i++)
            {
                var d=(path[Mathf.Min(path.Length-1,i+1)]-path[Mathf.Max(0,i-1)]).normalized;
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
            return Form(v,e);
        }
        private static Mesh Form(List<Vector3> v,List<int> i)
        {
            var m=new Mesh();m.SetVertices(v);m.SetTriangles(i,0);m.RecalculateNormals();return m;
        }
    }
}

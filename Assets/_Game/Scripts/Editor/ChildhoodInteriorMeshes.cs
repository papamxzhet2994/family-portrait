using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodSetBuilder
    {
        private const int Ink=0, Oak=1, Honey=2, Gold=3, Wine=4, Teal=5, Moss=6, Cream=7,
            Parchment=8, Leather=9, Blue=10, Cord=11, Amber=12, Glass=13, Snow=14, Rust=15;

        // A single atlas and a single mesh per assemblage, with bevels modelled in silhouette.
        private sealed class Geometry
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector2> uv = new();
            private readonly List<int> indices = new();

            public void Write(Mesh mesh,string name)
            {
                mesh.Clear();
                mesh.name=name;
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
            }

            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int dye,bool both=false)
            {
                int n=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                Vector2 tile=new(dye%4*.25f+.011f,dye/4*.25f+.011f);
                Vector2 u=Vector2.right*.228f,v=Vector2.up*.228f;
                if(dye<0){tile=Vector2.zero;u=Vector2.right;v=Vector2.up;}
                uv.Add(tile); uv.Add(tile+u); uv.Add(tile+u+v); uv.Add(tile+v);
                indices.Add(n); indices.Add(n+2); indices.Add(n+1);
                indices.Add(n); indices.Add(n+3); indices.Add(n+2);
                if (both) Quad(b,a,d,c,dye);
            }

            public void Box(float x,float y,float z,float w,float h,float depth,int dye,float roll=0,float yaw=0)
            {
                Vector3 p=new(x,y,z);
                Quaternion q=Quaternion.Euler(0,yaw,roll);
                Vector3 a=q*Vector3.right*(w*.5f), b=q*Vector3.up*(h*.5f), c=q*Vector3.forward*(depth*.5f);
                void Face(Vector3 u,Vector3 v,Vector3 n) =>
                    Quad(p+n-u-v,p+n+u-v,p+n+u+v,p+n-u+v,dye);
                Face(a,b,-c); Face(-a,b,c); Face(a,c,b); Face(a,-c,-b); Face(c,b,a); Face(-c,b,-a);
            }

            public void Rod(Vector3 from,Vector3 to,float radius,int dye,int sides=7)
            {
                Vector3 line=(to-from).normalized;
                Vector3 x=Vector3.Cross(line,Abs(line.z)<.95f ? Vector3.forward:Vector3.up).normalized*radius;
                Vector3 y=Vector3.Cross(line,x);
                Vector3 last=x;
                for(int i=1;i<=sides;i++)
                {
                    float t=i*2*PI/sides;
                    Vector3 next=x*Cos(t)+y*Sin(t);
                    Quad(from+last,to+last,to+next,from+next,dye);
                    last=next;
                }
            }

            public void Disc(float x,float y,float z,float width,float height,int dye,int sides=14)
            {
                Vector3 p=new(x,y,z);
                Vector3 At(float t)=>p+new Vector3(Cos(t)*width,Sin(t)*height,0);
                for(int i=0;i<sides;i+=2)
                    Quad(p,At(i*PI*2/sides),At((i+1)*PI*2/sides),At((i+2)*PI*2/sides),dye);
            }

            public void Curve(Vector3 a,Vector3 mid,Vector3 end,float radius,int dye,int steps=16)
            {
                Vector3 last=a;
                for(int i=1;i<=steps;i++)
                {
                    float t=(float)i/steps;
                    Vector3 next=Vector3.Lerp(Vector3.Lerp(a,mid,t),Vector3.Lerp(mid,end,t),t);
                    Rod(last,next,radius,dye);
                    last=next;
                }
            }

            // Rounded rectangular travelling cases with recessed seams.
            public void Case(float x,float y,float w,float h,float d,int dye,float angle)
            {
                var q=Quaternion.Euler(0,angle,0);
                Vector3 p=new(x,y,0);
                void Lid(float bottom,float top,float r,int tone)
                {
                    for(int i=0;i<20;i++)
                    {
                        Vector3 Rim(int index,float level,float bevel)
                        {
                            float t=(index/5+index%5*.25f)*PI*.5f;
                            float a=(index/5+.5f)*PI*.5f;
                            return p+q*new Vector3(Sign(Cos(a))*(w*.5f-r)+(r-bevel)*Cos(t),
                                level,Sign(Sin(a))*(d*.5f-r)+(r-bevel)*Sin(t));
                        }
                        int j=(i+1)%20;
                        Vector3 lo=Rim(i,bottom,0),hi=Rim(i,top-.028f,0),cap=Rim(i,top,.025f);
                        Quad(lo,Rim(j,bottom,0),Rim(j,top-.028f,0),hi,tone);
                        Quad(hi,Rim(j,top-.028f,0),Rim(j,top,.025f),cap,tone);
                    }
                    Box(x,y+top-.016f,0,w-.12f,.032f,d-.094f,tone,0,angle);
                }
                Lid(0,h*.69f,.091f,dye);
                Lid(h*.69f-.008f,h*.69f+.036f,.085f,Ink);
                Lid(h*.69f+.025f,h,.091f,dye);
                void Trim(float u,float v,float z,float a,float b,float c,int tone)
                {
                    Vector3 at=p+q*new Vector3(u,v,z);
                    Box(at.x,at.y,at.z,a,b,c,tone,0,angle);
                }
                foreach(float side in new[]{-1f,1f})
                {
                    Trim(w*.295f*side,h*.5f,0,.098f,h+.022f,d+.022f,Oak);
                    Trim(w*.295f*side,h*.68f,-d*.5f-.024f,.119f,.105f,.034f,Gold);
                    Trim(w*.295f*side,h*.69f,-d*.5f-.044f,.058f,.044f,.012f,Ink);
                    Trim(side*.15f,h*.52f,-d*.5f-.044f,.044f,.04f,.092f,Gold);
                    Trim(w*.413f*side,h-.026f,0,.08f,.062f,d*.86f,Leather);
                }
                Trim(0,h*.52f,-d*.5f-.087f,.32f,.048f,.048f,Ink);
            }
        }

        private static GameObject Luggage()
        {
            var g=new Geometry();
            g.Case(0,.01f,1.42f,.42f,.9f,Leather,-3);
            g.Case(.05f,.438f,1.26f,.39f,.79f,Teal,7);
            g.Case(-.09f,.836f,1.04f,.31f,.68f,Wine,-9);
            return Save("Suitcases",g,solid:true);
        }

        private static void House(Geometry g,float x,float y,float z,float w,float h,int tone)
        {
            float roof=w*.48f;
            g.Box(x,y+h*.5f,z,w,h,w*.93f,tone);
            for (int s=-1;s<=1;s+=2)
            {
                g.Box(x+s*w*.25f,y+h+roof*.5f,z,w*.76f,.06f,w*1.04f,Oak,-s*44);
                g.Box(x+s*w*.28f,y+h*.63f,z-w*.47f,.106f,.135f,.021f,Ink);
                g.Box(x+s*w*.28f,y+h*.63f,z-w*.49f,.077f,.096f,.016f,Parchment);
            }
            g.Box(x,y+.14f,z-w*.47f,.12f,.28f,.027f,Oak);
            g.Box(x-w*.27f,y+h+roof*.84f,z+.023f,.081f,.23f,.096f,Rust);
        }

        private static GameObject ToyHouses()
        {
            var g=new Geometry();
            g.Box(0,.185f,0,1.4f,.37f,.89f,Teal);
            for(int i=0;i<8;i++)g.Box((i-3.5f)*.17f,.199f,-.45f,.142f,.29f,.015f,i%2==0?Honey:Wine);
            g.Box(0,.38f,0,1.44f,.083f,.905f,Honey);
            House(g,-.31f,.42f,.024f,.68f,.46f,Wine);
            House(g,.34f,.42f,-.05f,.52f,.39f,Moss);
            return Save("Toy rooftops",g,solid:true);
        }

        private static GameObject Albums()
        {
            var g=new Geometry();
            for(int i=0;i<6;i++)
            {
                float y=.02f+i*.183f;
                float angle=Sin(i*13.4f)*8;
                int dye=i%3==0?Wine:i%3==1?Moss:Oak;
                g.Box(0,y+.08f,0,1.29f,.16f,.805f,Parchment,0,angle);
                g.Box(0,y,0,1.37f,.036f,.88f,dye,0,angle);
                g.Box(0,y+.157f,0,1.37f,.04f,.88f,dye,0,angle);
                g.Box(-.652f,y+.08f,0,.06f,.165f,.865f,dye,0,angle);
                for(int j=0;j<3;j++)
                    g.Box(0,y+.05f+j*.028f,0,1.25f,.008f,.81f,Leather,0,angle);
            }
            g.Box(0,1.112f,0,.76f,.009f,.47f,Gold,0,-8);
            g.Box(0,1.12f,0,.72f,.009f,.43f,Wine,0,-8);
            foreach(float x in new[]{-.33f,.33f})g.Box(x,.575f,0,.036f,1.138f,.98f,Honey);
            return Save("Bound albums",g,solid:true);
        }

        private static GameObject Receiver()
        {
            var g=new Geometry();
            g.Box(0,.55f,0,1.38f,1.09f,.89f,Oak);
            g.Box(0,.55f,-.445f,1.31f,1,.04f,Leather);
            g.Box(-.13f,.555f,-.472f,.97f,.88f,.05f,Ink);
            g.Box(-.13f,.555f,-.5f,.88f,.73f,.04f,Snow);
            for(int j=0;j<19;j++)g.Box(-.13f,.21f+j*.038f,-.522f,.879f,.009f,.006f,Teal);
            for(int j=0;j<2;j++)g.Disc(.486f,.89f-j*.207f,-.49f,.093f,.093f,Ink);
            for(int j=0;j<9;j++)g.Box(.49f,.15f+j*.042f,-.49f,.21f,.02f,.02f,Ink);
            for(int i=0;i<13;i++)g.Box(-.45f+i*.074f,1.096f,.12f,.044f,.012f,.28f,Ink);
            g.Curve(new(-.46f,1.12f,.38f),new(.01f,1.29f,-.48f),new(.64f,1.12f,-.38f),.024f,Ink);
            return Save("Dead channel",g,solid:true);
        }
        // North-wall pieces face local -Z. A pleated pelmet and two curtains
        // frame the painted glow, leaving space for existing furniture below.
        // Rebuild only the two authored meshes. Keep the existing prefab,
        // GUIDs, materials, lights, and serialized room arrangements intact.
        internal static void RebuildWindowGeometry()
        {
            foreach (var (name, dye) in new[] { ("Port velvet", Wine), ("Teal velvet", Teal) })
            {
                var mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(Root + name + ".asset");
                if (!mesh) throw new System.InvalidOperationException("Missing curtain mesh " + name);
                WindowGeometry(dye).Write(mesh, name);
                UnityEditor.EditorUtility.SetDirty(mesh);
            }
            UnityEditor.AssetDatabase.SaveAssets();
        }

        private static GameObject Window(string name,int velvet) => Save(name,WindowGeometry(velvet));

        private static Geometry WindowGeometry(int velvet)
        {
            var g=new Geometry();
            g.Box(0,1.98f,-.062f,4.78f,2.38f,.12f,Oak);
            g.Box(0,1.98f,-.132f,4.46f,2.25f,.03f,Glass);
            for(int i=-2;i<=2;i++)
                g.Box(i*1.07f,1.99f,-.168f,i==0?.113f:.061f,2.28f,.071f,Oak);
            g.Box(0,2.37f,-.19f,4.6f,.104f,.069f,Oak);
            g.Box(0,.91f,-.25f,4.04f,.108f,.49f,Honey);
            g.Box(0,3.43f,-.32f,6.45f,.13f,.13f,Gold);
            // Branches beyond the glass.
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 root=new(s*1.73f,1,-.153f), fork=new(s*1.17f,2.1f,-.153f);
                g.Rod(root,fork,.038f,Teal);
                g.Curve(fork,new(s*.73f,2.36f,-.153f),new(s*.46f,3.06f,-.153f),.021f,Teal);
                g.Curve(fork,new(s*1.43f,2.39f,-.153f),new(s*1.64f,2.92f,-.153f),.017f,Teal);
                g.Rod(new(s*1.39f,1.65f,-.153f),new(s*.55f,1.94f,-.153f),.021f,Teal);
                g.Rod(new(s*.92f,1.81f,-.153f),new(s*.61f,2.21f,-.153f),.012f,Teal);
                Vector3 Fold(float u,float v)
                {
                    float tuck=Pow(Sin(v*PI),3);
                    float span=1.94f-.95f*tuck+.44f*v;
                    float pleat = Cos(u*PI*10+v*.78f);
                    float z=.405f+(.104f-.048f*tuck)*pleat+.13f*v*v;
                    float y=3.42f-v*(3.28f+.09f*Sin(24*u+s));
                    // The sill projects to z=-.495. The old inward creases
                    // cut straight through it. Sweep the cloth outward around
                    // the sill height, smoothly blending into the upper folds
                    // and into the original floor hem below.
                    float clearance = SmoothStep(0f,1f,Clamp01((1.70f-y)/.30f)) *
                        SmoothStep(0f,1f,Clamp01((y-.32f)/.22f));
                    z=Lerp(z,Max(z,.555f+.025f*pleat),clearance);
                    return new Vector3(s*(2.99f+.21f*tuck-u*span),y,-z);
                }
                for(int i=0;i<36;i++)
                {
                    float u=i/36f,k=(i+1)/36f;
                    for(int j=0;j<12;j++)
                    {
                        float v=j/12f,w=(j+1)/12f;
                        g.Quad(Fold(u,v),Fold(k,v),Fold(k,w),Fold(u,w),i==35?Honey:velvet,true);
                    }
                    g.Rod(Fold(u,.54f)+Vector3.back*.05f,Fold(k,.54f)+Vector3.back*.05f,.039f,Gold);
                }
                Vector3 tie=Fold(.97f,.54f)+Vector3.back*.11f;
                g.Curve(tie,tie+new Vector3(.21f*s,-.2f,-.2f),tie+Vector3.down*.5f,.023f,Gold);
                g.Box(tie.x,tie.y-.54f,tie.z,.096f,.21f,.09f,Honey);
            }
            return g;
        }

        private static GameObject Cabinet(string name,bool village)
        {
            var g=new Geometry();
            g.Box(0,2.72f,-.084f,6.46f,1.65f,.14f,Ink);
            for(int i=-2;i<=2;i++)g.Box(i*1.56f,2.76f,-.208f,.128f,1.67f,.42f,Oak);
            for(int i=0;i<3;i++)
            {
                float y=1.97f+i*.78f;
                g.Box(0,y,-.26f,6.55f,.109f,.55f,Oak);
                g.Box(0,y+.021f,-.54f,6.56f,.032f,.018f,Honey);
            }
            int[] dyes={Wine,Teal,Leather,Moss,Honey,Blue};
            for(int i=0;i<8;i++)
            {
                float x=(i%4-1.5f)*1.56f, y=2.026f+i/4*.78f;
                if(village && (i==1 || i==3 || i==6))
                {
                    House(g,x-.31f,y,-.36f,.51f,.33f,Wine);
                    House(g,x+.286f,y,-.35f,.48f,.376f,Moss);
                }
                else if(i%3==0)
                {
                    g.Case(x,y,1.19f,.42f,.50f,dyes[i%6],0);
                    g.Box(x,y+.489f,-.33f,.92f,.1f,.32f,Parchment,0,6);
                }
                else for(int j=0;j<9;j++)
                {
                    float h=.36f+.26f*Abs(Sin(i*3.1f+j*7.7f)), a=x-.59f+j*.14f;
                    float tilt=j==8?-11:0;
                    g.Box(a,y+h*.5f,-.335f,.124f,h,.345f,dyes[(j+i*3)%6],tilt);
                    if(j%3!=0)g.Box(a,y+.106f,-.511f,.121f,.033f,.02f,Gold);
                }
            }
            return Save(name,g);
        }

        private static GameObject Wiring()
        {
            var g=new Geometry();
            for(int j=0;j<3;j++)
            {
                float x=2.7f-j*.27f, y=3.24f-j*.25f;
                g.Rod(new(-3.23f,y,-.23f),new(x,y,-.23f),.093f,Rust);
                g.Rod(new(x,y+.067f,-.23f),new(x,.1f,-.23f),.089f,Rust);
                for(int i=-2;i<3;i++)
                    g.Box(i*1.08f,y,-.23f,.089f,.235f,.225f,Oak);
            }
            g.Box(-1.5f,2.34f,-.23f,1.15f,1.01f,.45f,Teal);
            for(int i=0;i<5;i++)
                g.Box(-1.48f,2.6f-.123f*i,-.467f,.87f,.041f,.029f,Ink);
            g.Disc(-1.06f,2.74f,-.47f,.04f,.04f,Amber);
            for(int j=0;j<4;j++)g.Curve(new(-1.49f,1.96f,-.296f),new(j*.4f,1.45f-j*.51f,-.79f),
                new(2.18f,2.54f,-.275f),.025f,Ink);
            return Save("Porcelain fuses",g);
        }

        private static GameObject Clothesline(string name,bool stars)
        {
            var g=new Geometry();
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 At(float t)=>new(side*(.91f+6.85f*t),3.84f-Sin(PI*t)*(side>0?.81f:1.04f),
                    -.23f-.55f*Sin(PI*t));
                for(int i=0;i<26;i++)g.Rod(At(i/26f),At((i+1)/26f),.021f,Cord);
                for(int j=0;j<13;j++)
                {
                    Vector3 p=At((j+.48f)/13);
                    if (j%2==0)
                    {
                        g.Box(p.x,p.y-.047f,p.z,.084f,.12f,.09f,Ink);
                        g.Disc(p.x,p.y-.167f,p.z-.019f,.072f,.096f,j%6==0?Honey:Amber);
                        continue;
                    }
                    float lean=Sin(j*21+side)*.24f;
                    Vector3 d=new(Mathf.Sin(lean),-Mathf.Cos(lean),0);
                    Vector3 a=new(-d.y,d.x,0);
                    if(stars)
                    {
                        g.Quad(p-a*.227f,p+a*.227f,p+d*.52f+a*.006f,p+d*.52f-a*.006f,
                            j%3==0?Wine:j%3==1?Honey:Teal,true);
                        var star=p+d*.194f+Vector3.back*.013f;
                        for(int k=0;k<5;k++)
                        {
                            Vector3 Spike(float t)=>new(Sin(t),Cos(t),0);
                            float t=k*PI*.4f;
                            g.Quad(star,star+Spike(t-.62f)*.048f,star+Spike(t)*.12f,star+Spike(t+.62f)*.048f,Cream,true);
                        }
                    }
                    else
                    {
                        Vector3 f=p+Vector3.back*.018f;
                        g.Quad(p-a*.213f,p+a*.213f,p+d*.53f+a*.213f,p+d*.53f-a*.213f,Parchment,true);
                        g.Quad(f+d*.034f-a*.182f,f+d*.034f+a*.182f,f+d*.418f+a*.182f,f+d*.418f-a*.182f,Leather,true);
                        Vector3 head=f+d*.191f+Vector3.back*.016f;
                        g.Disc(head.x,head.y,head.z,.081f,.099f,Ink);
                        g.Disc(head.x,head.y-.155f,head.z,.135f,.062f,Ink);
                        g.Box(head.x,head.y,head.z-.014f,.19f,.026f,.014f,Wine,lean*80);
                        g.Box(p.x,p.y,p.z-.061f,.042f,.149f,.051f,Honey,lean*57);
                    }
                }
            }
            return Save(name,g);
        }

        private static GameObject Cable()
        {
            var g=new Geometry();
            for(int i=0;i<4;i++)
            for(int s=-1;s<=1;s+=2)
            {
                var a=new Vector3(.96f*s,3.65f,-.31f);
                var b=new Vector3(s*7.79f,3.28f,-.26f);
                g.Curve(a,new Vector3(s*(3.8f+.67f*i),2.44f-i*.52f,-1.12f),b,.022f+i*.008f,Ink);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=3.48f*s;
                g.Rod(new(x,3.28f,-.76f),new(x,2.33f,-.76f),.022f,Ink);
                g.Box(x,2.35f,-.76f,.19f,.22f,.19f,Gold);
                g.Disc(x,2.16f,-.82f,.12f,.147f,Amber);
            }
            return Save("Loose leads",g);
        }

        private static GameObject Sill()
        {
            var g=new Geometry();
            g.Box(0,.006f,0,1.8f,.012f,.28f,Oak);
            foreach(float z in new[]{-.124f,.124f})g.Box(0,.015f,z,1.82f,.012f,.025f,Gold);
            for(int i=-3;i<=3;i++)
                g.Box(i*.231f,.016f,0,.118f,.012f,.126f,i==0?Cream:Honey,0,45);
            return Save("Brass sill",g);
        }
    }
}

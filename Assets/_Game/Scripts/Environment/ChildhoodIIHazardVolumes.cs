using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One scoped translucent pass alongside the existing closed-fragment pass.
    // All coordinates are actual room-space volumes. No billboards/particles,
    // extra lights, colliders, pooled GameObjects or another attack clock.
    internal sealed class ChildhoodIIHazardVolumes
    {
        private const int Rings=8;
        private const int Latitudes=6;
        private const int Longitudes=12;
        private const float Tau=Mathf.PI*2f;
        internal const float Filament=0f, Wave=1f, Cloud=2f;
        private static Material opaque, transparent;
        private static Shader Shader=>Resources.Load<Shader>("ChildhoodIIHazardVfx/HazardAtmosphere");
        internal static Material Opaque
        {
            get
            {
                if(opaque) return opaque;
                var shader=Shader;
                if(!shader) return null;
                opaque=new Material(shader){name="Hazard physical fragment finish",hideFlags=HideFlags.DontSave};
                return opaque;
            }
        }

        private readonly List<Vector3> vertices=new(4096);
        private readonly List<Vector3> normals=new(4096);
        private readonly List<Color> colors=new(4096);
        private readonly List<Vector4> surface=new(4096);
        private readonly List<int> indices=new(16000);
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private Matrix4x4 frame;
        private int lastRing;
        private Vector3 previousNormal;
        internal ChildhoodIIHazardVolumes(Transform parent)
        {
            var node=new GameObject("Room hazard · transient optical volume");
            node.transform.SetParent(parent,false);
            var filter=node.AddComponent<MeshFilter>();
            renderer=node.AddComponent<MeshRenderer>();
            mesh=new Mesh{name="Childhood II closed optical volumes",hideFlags=HideFlags.DontSave};
            mesh.MarkDynamic();filter.sharedMesh=mesh;
            if(!transparent && Shader)
            {
                transparent=new Material(Shader){name="Hazard optical volume",hideFlags=HideFlags.DontSave};
                transparent.SetFloat("_VolumeMode",1f);
                transparent.SetFloat("_SrcBlend",(float)BlendMode.One);
                transparent.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                transparent.SetFloat("_DepthWrite",0f);
                transparent.SetFloat("_CullMode",(float)CullMode.Off);
                transparent.SetOverrideTag("RenderType","Transparent");
                transparent.renderQueue=(int)RenderQueue.Transparent+7;
            }
            renderer.sharedMaterial=transparent;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            Hide();
        }
        internal void Begin(Matrix4x4 toLocal)
        {
            frame=toLocal;
            vertices.Clear(); normals.Clear(); colors.Clear(); surface.Clear(); indices.Clear();
        }
        internal void Hide()=>renderer.enabled=false;
        internal void Release()=>Object.Destroy(mesh);
        internal void Upload()
        {
            if(indices.Count==0||!renderer.sharedMaterial){Hide();return;}
            mesh.Clear();
            if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);
            mesh.SetUVs(0,surface);mesh.SetTriangles(indices,0,true);
            renderer.enabled=true;
        }
        private int V(Vector3 p,Vector3 n,Color c,float u,float v,float mode,float t)
        {
            int k=vertices.Count;
            vertices.Add(frame.MultiplyPoint3x4(p));
            normals.Add(frame.MultiplyVector(n).normalized);
            colors.Add(c);surface.Add(new Vector4(u,v,mode,t));return k;
        }
        private void Tri(int a,int b,int c)
        {
            // Unity uses clockwise front-facing triangles. Match the authored
            // outward analytic normals independent of local handedness.
            Vector3 cross=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
            if(Vector3.Dot(cross,normals[a]+normals[b]+normals[c])<0)
                (b,c)=(c,b);
            indices.Add(a);indices.Add(b);indices.Add(c);
        }
        private void Quad(int a,int b,int c,int d){Tri(a,b,c);Tri(c,b,d);}

        // A smoothly shaded physical tube following each exact jagged arc.
        // Optical thickness is handled by the material, not chunky white rods.
        internal void TubeRing(Vector3 center,Vector3 tangent,float radius,Color tint,bool first,bool last,float phase)
        {
            Vector3 axis=tangent.sqrMagnitude>.000001f?tangent.normalized:Vector3.forward;
            if(first)previousNormal=Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up;
            Vector3 across=Vector3.Cross(previousNormal,axis);
            if(across.sqrMagnitude<.01f)across=Vector3.Cross(Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up,axis);
            across.Normalize();
            previousNormal=Vector3.Cross(axis,across).normalized;
            int start=vertices.Count;
            for(int i=0;i<Rings;i++)
            {
                float a=i*Tau/Rings;
                Vector3 n=across*Mathf.Cos(a)+previousNormal*Mathf.Sin(a);
                V(center+n*radius,n,tint,i/(float)Rings,0,Filament,phase);
            }
            if(!first)
                for(int i=0;i<Rings;i++)
                {
                    int j=(i+1)%Rings;
                    Quad(lastRing+i,lastRing+j,start+i,start+j);
                }
            // Closed ends, their alpha nearly zero where tangent meets the eye.
            if(first||last)
            {
                int cap=V(center,last?axis:-axis,tint,0,0,Filament,phase);
                for(int i=0;i<Rings;i++)Tri(cap,start+i,start+(i+1)%Rings);
            }
            lastRing=start;
        }

        // Ellipsoids for local ion glow, bursting flash and irregular dust
        // puffs. Poles are unique vertices; no zero-area coincident triangles.
        internal void Puff(Vector3 center,Vector3 radius,Quaternion rotation,Color tint,float mode,float phase)
        {
            radius=new Vector3(Mathf.Max(.002f,radius.x),Mathf.Max(.002f,radius.y),Mathf.Max(.002f,radius.z));
            int top=V(center+rotation*Vector3.up*radius.y,rotation*Vector3.up,tint,0,0,mode,phase);
            int start=vertices.Count;
            for(int y=1;y<Latitudes;y++)
            {
                float a=Mathf.PI*y/Latitudes;
                for(int j=0;j<Longitudes;j++)
                {
                    float b=Tau*j/Longitudes;
                    Vector3 unit=new(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(b));
                    Vector3 n=rotation*new Vector3(unit.x/radius.x,unit.y/radius.y,unit.z/radius.z).normalized;
                    V(center+rotation*Vector3.Scale(unit,radius),n,tint,j/(float)Longitudes,y/(float)Latitudes,mode,phase);
                }
            }
            int bottom=V(center-rotation*Vector3.up*radius.y,-(rotation*Vector3.up),tint,0,1,mode,phase);
            for(int j=0;j<Longitudes;j++)
            {
                int next=(j+1)%Longitudes;
                Tri(top,start+j,start+next);
                for(int y=0;y<Latitudes-2;y++)
                {
                    int a=start+y*Longitudes;
                    Quad(a+j,a+next,a+j+Longitudes,a+next+Longitudes);
                }
                int tail=start+(Latitudes-2)*Longitudes;
                Tri(bottom,tail+j,tail+next);
            }
        }

        // A real distorted elliptical membrane, thick in Z, traveling inside
        // the CRT's authoritative contact depth. Mesh is curved and closed
        // with a common rear/front rim; interference is only its material.
        internal void PressureMembrane(float width,float height,float rear,float tip,float phase,Color tint,float skew)
        {
            if(tip-rear<.006f||width<.025f)return;
            const int radial=6, angles=32;
            float depth=(tip-rear)*.5f;
            float center=rear+depth;
            float y0=.08f+height*.48f;
            int faceStart=vertices.Count;
            for(int side=0;side<2;side++)
            {
                float sign=side==0?1f:-1f;
                int pole=V(new Vector3(0,y0,center+depth*.88f*sign),Vector3.forward*sign,tint,0,0,Wave,phase);
                int start=vertices.Count;
                for(int ring=1;ring<=radial;ring++)
                {
                    float r=ring/(float)radial;
                    for(int i=0;i<angles;i++)
                    {
                        float a=i*Tau/angles;
                        float x=Mathf.Cos(a)*r, y=Mathf.Sin(a)*r;
                        float bulge=Mathf.Sqrt(Mathf.Max(0,1f-r*r));
                        float noise=(.09f*Mathf.Sin(a*4f+phase*5f)+.05f*Mathf.Sin(a*7f-skew))*r*(1-r);
                        float z=center+depth*(.89f*sign*bulge+noise);
                        Vector3 normal=new Vector3(x/(Mathf.Max(.03f,width)),y/(Mathf.Max(.03f,height*.5f)),sign*bulge/(depth+.01f)).normalized;
                        Color c=tint;c.a*=Mathf.Lerp(.91f,.38f,r*r);
                        V(new Vector3(x*width,y0+y*height*.46f,z),normal,c,x*.5f+.5f,y*.5f+.5f,Wave,phase);
                    }
                }
                for(int i=0;i<angles;i++)
                {
                    int next=(i+1)%angles;
                    Tri(pole,start+i,start+next);
                    for(int ring=0;ring<radial-1;ring++)
                    {
                        int k=start+ring*angles;
                        Quad(k+i,k+next,k+i+angles,k+next+angles);
                    }
                }
            }
            // Last rings have the same XYZ at r=1, forming a closed optical
            // shell with separate smooth front/back normal directions.
        }
    }
}
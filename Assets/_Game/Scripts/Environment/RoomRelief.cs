using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    // Room-local metres. Leave the door axes and the low camera-facing cutaway open.
    internal sealed class RoomRelief
    {
        readonly List<Vector3> vertices = new(2048);
        readonly List<Vector2> uv = new(2048);
        readonly List<int> wood = new(1536), metal = new(3072);

        internal void Build(Mesh mesh, Vector2 size, System.ReadOnlySpan<Vector4> holes, int seed, int floor)
        {
            float x = size.x * .5f, z = size.y * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                float extent = x - .24f, front = x - .22f;
                foreach (var hole in holes)
                {
                    float edge = side > 0 ? hole.x : -hole.z;
                    float far = side > 0 ? hole.z : -hole.x;
                    if (far <= 0) continue;
                    if (hole.w > z - .96f) extent = Mathf.Min(extent, edge - .26f);
                    if (hole.y < -z + .54f) front = Mathf.Min(front, edge - .16f);
                }
                int variant = (seed >> (side > 0 ? 3 : 7)) & 3;
                if (extent > 2.45f) Bay(side, extent, z, variant, floor, side == ((seed&1)==0 ? 1 : -1));
                if (front < 2.8f) continue;
                // Low stepped cap and iron sockets on the near parapet.
                float length = Mathf.Min(front - 1.8f, 1.35f + .38f * variant);
                float mid = side * (front - length * .5f);
                Box(new(mid,.48f,-z+.08f), new(length,.13f,.29f));
                Box(new(mid,.57f,-z+.08f), new(length+.08f,.055f,.34f));
                for (int k = 0; k < 2; k++)
                {
                    float end = side * (front - .12f - k * (length-.24f));
                    Box(new(end,.61f,-z+.08f),new(.16f,.12f,.31f),true);
                    Box(new(end,.70f,-z+.08f),new(.095f,.07f,.10f),true);
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(wood,0);
            mesh.SetTriangles(metal,1);
            if (vertices.Count > 0)
            {
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
            }
        }

        void Bay(int side, float extent, float depth, int variant, int floor, bool service)
        {
            float back = depth-.31f;
            float start = 1.50f + variant*.09f;
            float span = extent-start;
            float mid = side*(extent+start)*.5f;
            float post = side*(extent-.20f);
            float width = floor == 3 ? .36f : .26f;
            Box(new(mid,2.88f,back),new(span,.24f,.37f));
            Box(new(mid,2.73f,back-.045f),new(span,.07f,.43f));
            Box(new(post,1.39f,back),new(width,2.78f,.36f));
            Box(new(post,.29f,back-.04f),new(width+.12f,.58f,.44f));
            Box(new(post,2.61f,back-.04f),new(width+.11f,.17f,.44f));
            Box(new(post,2.48f,back-.03f),new(width+.06f,.09f,.41f),true);
            // Parallel heating pipes with collars. Damaged upper floor has a deeper sag.
            int pipes = floor == 3 ? 2 : 1;
            for (int j=0; j<pipes; j++)
            {
                float y = 2.59f-.105f*j;
                Vector3 a = new(side*start,y,back-.29f);
                Vector3 b = new(post+side*(.069f-.138f*j),y,back-.29f);
                Rod(a,b,.042f);
                Rod(a,a+Vector3.forward*.52f,.043f);
                Rod(b,b+Vector3.down*(y-.15f),.044f);
                Box(new(b.x,.16f,b.z+.055f),new(.113f,.19f,.24f),true);
                for (int k=0; k<3; k++)
                {
                    Vector3 pin = Vector3.Lerp(a,b,.07f+k*.43f);
                    Rod(pin-Vector3.right*.045f,pin+Vector3.right*.045f,.061f);
                    Box(pin+Vector3.forward*.26f,new(.05f,.09f,.52f),true);
                }
            }
            float sag = (floor == 2 ? .88f : floor == 3 ? .48f : .37f)+variant*.10f;
            Box(new(side*(start+.12f),2.56f,back-.09f),new(.15f,.34f,.55f),true);
            Box(new(side*(extent-.19f),2.56f,back-.30f),new(.28f,.33f,.14f),true);
            if (service)
            {
                // A boxed riser frames just one side of the recess. The louvres
                // project into the light, leaving real gaps against the backing.
                float x = side*start;
                Box(new(x,1.39f,back+.02f),new(.44f,2.77f,.36f));
                Box(new(x,.19f,back-.03f),new(.56f,.37f,.47f));
                Box(new(x,1.48f,back-.19f),new(.40f,.72f,.09f),true);
                for (int i=0; i<7; i++)
                    Box(new(x,1.21f+i*.088f,back-.26f),new(.34f,.035f,.09f));
                Box(new(x,1.89f,back-.16f),new(.52f,.075f,.32f));
                Box(new(x,1.08f,back-.16f),new(.52f,.075f,.32f));
                for (int j=-1;j<=1;j+=2)
                    Box(new(x+j*.197f,1.45f,back-.17f),new(.046f,2.13f,.067f));
                // On this side the cable is clipped to the beam.
                if (floor!=2) return;
                sag *= .42f;
            }
            for (int strand=0; strand<(floor==2 ? 3 : 2); strand++)
            {
                Vector3 last = default;
                for (int i=0; i<=16; i++)
                {
                    float t = i/16f, bend = 4*t*(1-t);
                    Vector3 point = new(side*(start+.12f+t*(span-.31f)),
                        2.61f-.075f*strand-bend*sag*(1-.28f*strand),
                        back-.33f-bend*(.14f+strand*.085f));
                    if (i>0) Rod(last,point,strand==0 ? .022f : .014f);
                    last = point;
                }
            }
        }

        void Rod(Vector3 from, Vector3 to, float radius)
        {
            Vector3 axis = (to-from).normalized;
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.z)>.9f ? Vector3.up : Vector3.forward).normalized * radius;
            Vector3 v = Vector3.Cross(axis,u);
            Vector3 prev = u;
            for (int i=1;i<=8;i++)
            {
                float angle = i*Mathf.PI*.25f;
                Vector3 next = Mathf.Cos(angle)*u+Mathf.Sin(angle)*v;
                Quad(from+prev,from+next,to+next,to+prev,metal);
                prev = next;
            }
        }

        void Box(Vector3 center, Vector3 size, bool iron=false)
        {
            var indices = iron ? metal : wood;
            Vector3 x = Vector3.right*size.x*.5f, y = Vector3.up*size.y*.5f, z = Vector3.forward*size.z*.5f;
            void Face(Vector3 n,Vector3 u,Vector3 v)
            {
                Vector3 p = center+n;
                Quad(p-u-v,p+u-v,p+u+v,p-u+v,indices);
            }
            Face(x,y,z); Face(-x,z,y);
            Face(y,z,x); Face(-y,x,z);
            Face(z,x,y); Face(-z,y,x);
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,List<int> indices)
        {
            int k = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            float w = (b-a).magnitude, h = (d-a).magnitude;
            uv.Add(Vector2.zero); uv.Add(new(w,0)); uv.Add(new(w,h)); uv.Add(new(0,h));
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }
    }
}

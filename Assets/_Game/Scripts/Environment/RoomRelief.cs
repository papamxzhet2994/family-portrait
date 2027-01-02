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

        // Visual-only service geometry is replaced in the single CHILDHOOD I pilot.
        // Leave the default Build signature/geometry unchanged for other rooms and tests.
        internal bool ReplaceChildhoodServiceRiser { get; set; }
        internal Vector3? ServiceRiserPosition { get; private set; }

        internal static int SeedForRoom(string id)
        {
            int seed=17;
            unchecked { foreach(char c in id) seed=seed*31+c; }
            return seed;
        }

        private static float NorthExtent(int side,float x,float z,System.ReadOnlySpan<Vector4> holes)
        {
            float extent=x-.24f;
            foreach(var hole in holes)
            {
                float edge=side>0?hole.x:-hole.z,far=side>0?hole.z:-hole.x;
                if(far>0 && hole.w>z-.96f)extent=Mathf.Min(extent,edge-.26f);
            }
            return extent;
        }

        private static bool RecessSpan(int side,float start,float extent,int variant,out float center,out float width)
        {
            float available=extent-start-.68f;
            width=Mathf.Min(available,.98f+.24f*variant);
            center=side*(start+.52f+width*.5f+(available-width)*.74f);
            return width>=1.15f;
        }

        // Keep wall-mounted art away from the protruding jambs and the inset
        // aperture. These are the same dimensions and seeded bay decisions as
        // Build/Recess, not guesses about the decorative wall's silhouette.
        internal static Bounds[] SecondFloorWallArtKeepouts(string id,Vector2 size,Vector4[] holes)
        {
            if(!id.StartsWith("ch2-",System.StringComparison.Ordinal))return System.Array.Empty<Bounds>();
            int seed=SeedForRoom(id);
            float x=size.x*.5f,z=size.y*.5f;
            var bounds=new List<Bounds>();
            for(int side=-1;side<=1;side+=2)
            {
                float extent=NorthExtent(side,x,z,holes);
                if(extent<=2.45f)continue;
                int variant=(seed>>(side>0?3:7))&3;
                float start=1.50f+variant*.09f;
                bool service=side==((seed&1)==0?1:-1);
                bounds.Add(new Bounds(new Vector3(side*(extent-.20f),1.39f,z-.31f),new Vector3(.42f,2.78f,.66f)));
                if(service)
                    bounds.Add(new Bounds(new Vector3(side*start,1.39f,z-.31f),new Vector3(.70f,2.78f,.72f)));
                else if(extent-start>=2.65f && RecessSpan(side,start,extent,variant,out float center,out float width))
                    bounds.Add(new Bounds(new Vector3(center,(1.13f+2.37f)*.5f,z-.36f),new Vector3(width+.22f,1.42f,.80f)));
            }
            return bounds.ToArray();
        }

        internal void Build(Mesh mesh, Vector2 size, System.ReadOnlySpan<Vector4> holes, int seed, int floor)
        {
            ServiceRiserPosition = null;
            vertices.Clear();
            uv.Clear();
            wood.Clear();
            metal.Clear();
            float x = size.x * .5f, z = size.y * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                float extent = NorthExtent(side,x,z,holes), front = x - .22f;
                foreach (var hole in holes)
                {
                    float edge = side > 0 ? hole.x : -hole.z;
                    float far = side > 0 ? hole.z : -hole.x;
                    if (far <= 0) continue;
                    if (hole.y < -z + .54f) front = Mathf.Min(front, edge - .16f);
                }
                int variant = (seed >> (side > 0 ? 3 : 7)) & 3;
                if (extent > 2.45f) Bay(side, extent, z, variant, floor, side == ((seed&1)==0 ? 1 : -1));
                // Side walls are independent of the north/south faces. Terminate before
                // any cut corner and never cross the east/west central door.
                if (x > 3.1f && z > 3.0f)
                    EdgeWall(side, x, z, holes, variant, floor);
                if (front < 2.8f) continue;
                // Low stepped cap and iron sockets on the near parapet.
                float length = Mathf.Min(front - 1.8f, 1.35f + .38f * variant);
                float mid = side * (front - length * .5f);
                Box(new(mid,.48f,-z+.08f), new(length,.13f,.29f));
                Box(new(mid,.57f,-z+.08f), new(length+.08f,.055f,.34f));
                // One heavier foreground pier instead of another matching pair.
                // Its footprint is within the existing parapet strip.
                if (side == ((seed & 2) == 0 ? -1 : 1))
                {
                    float end = side * (front - .25f);
                    Box(new(end,.27f,-z+.17f),new(.38f,.54f,.34f));
                    Box(new(end,.60f,-z+.17f),new(.47f,.12f,.40f));
                    Box(new(end,.70f,-z+.17f),new(.52f,.08f,.43f));
                }
                // Let a sagging old lead silhouette cross just the near parapet,
                // not the floor or fight. At perspective distances its narrow
                // curved outline gives parallax against the room instead of an
                // opaque screen-space slab. One asymmetric cable group only.
                if (side == ((seed & 2) == 0 ? -1 : 1))
                    ParapetLead(side, front, length, z, variant, floor);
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

        void ParapetLead(int side,float front,float length,float depth,int variant,int floor)
        {
            float start=front-length+.14f, end=front-.14f;
            if(end-start<.50f) return;
            int strands=floor==2 ? 2 : 1;
            for(int j=0;j<strands;j++)
            {
                Vector3 last=default;
                for(int i=0;i<=12;i++)
                {
                    float t=i/12f,bend=4*t*(1-t);
                    Vector3 p=new(side*Mathf.Lerp(start,end,t),
                        .635f-j*.045f-bend*(.25f+variant*.023f),
                        -depth+.275f+bend*(.12f+j*.018f));
                    if(i>0) Rod(last,p,j==0 ? .022f : .012f);
                    last=p;
                }
            }
        }

        void Bay(int side, float extent, float depth, int variant, int floor, bool service)
        {
            float back = depth-.31f;
            float start = 1.50f + variant*.09f;
            float span = extent-start;
            float post = side*(extent-.20f);
            float width = floor == 3 ? .36f : .26f;
            // A continuous, subtly bowed beam creates a silhouette and coherent
            // shadow across the bay without a row of overlapping/coplanar boxes.
            float beamSag = floor == 2 ? .17f + variant*.025f : floor == 3 ? .045f + variant*.016f : .07f + variant*.015f;
            BowedBeam(side, start, extent, back, beamSag);
            // The framing is deliberately uneven, but keeps all added surfaces
            // anchored to the existing wall and out of the doorway.
            if (!service && span >= 2.65f)
                Recess(side, start, extent, depth, variant, floor);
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
                if (floor == 1 && ReplaceChildhoodServiceRiser)
                {
                    // Center the replacement on the existing shaft/vent footprint.
                    ServiceRiserPosition = new Vector3(x,0f,back-.0575f);
                }
                else
                {
                    Box(new(x,1.39f,back+.02f),new(.44f,2.77f,.36f));
                    Box(new(x,.19f,back-.03f),new(.56f,.37f,.47f));
                    Box(new(x,1.48f,back-.19f),new(.40f,.72f,.09f),true);
                    for (int i=0; i<7; i++)
                        Box(new(x,1.21f+i*.088f,back-.26f),new(.34f,.035f,.09f));
                    Box(new(x,1.89f,back-.16f),new(.52f,.075f,.32f));
                    Box(new(x,1.08f,back-.16f),new(.52f,.075f,.32f));
                    for (int j=-1;j<=1;j+=2)
                        Box(new(x+j*.197f,1.45f,back-.17f),new(.046f,2.13f,.067f));
                }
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

        // A shallow architectural recess, not a fictional open passage. The
        // existing solid wall remains at the back; no new collider or doorway.
        void Recess(int side, float start, float extent, float depth, int variant, int floor)
        {
            if(!RecessSpan(side,start,extent,variant,out float center,out float width))return;
            float left = center-width*.5f, right = center+width*.5f;
            float yBottom = floor==3 ? 1.21f : 1.13f;
            const float top = 2.37f;
            float height = top-yBottom;
            float y = (yBottom+top)*.5f;
            // Keep the authentic painted wall as the inset backing. A new flat
            // timber plate reads as a black rectangle from the gameplay camera.
            const float jamb = .15f;
            for (int j=-1;j<=1;j+=2)
            {
                float p = j<0 ? left+jamb*.5f : right-jamb*.5f;
                Box(new(p,y,depth-.34f),new(jamb,height,.42f));
                Box(new(p,y-.04f,depth-.52f),new(jamb+.04f,height-.16f,.12f));
            }
            Box(new(center,top-.10f,depth-.34f),new(width,.20f,.44f));
            Box(new(center,top-.10f,depth-.535f),new(width+.06f,.11f,.13f));
            Box(new(center,yBottom,depth-.36f),new(width+.10f,.13f,.46f));
            // Broad projecting stone/timber sill. The deepest plane is still
            // behind the pipes and never extends >.7 m into the arena.
            Box(new(center,yBottom+.08f,depth-.43f),new(width+.18f,.09f,.48f));
        }

        // Curved underside of a sagging, continuous four-sided lintel.
        void BowedBeam(int side,float start,float end,float back,float bend)
        {
            const int segments = 8;
            const float hy = .125f, hz = .23f;
            Vector3 Center(float t) => new(side*Mathf.Lerp(start,end,t),
                2.85f-bend*4*t*(1-t),back-.045f);
            Vector3 Offset(int index)
            {
                float y = index is 0 or 1 ? -hy : hy;
                float z = index is 0 or 3 ? -hz : hz;
                return new(0,y,z);
            }
            for (int i=0;i<segments;i++)
            {
                Vector3 a=Center(i/(float)segments), b=Center((i+1)/(float)segments);
                for (int j=0;j<4;j++)
                {
                    Vector3 p=Offset(j),q=Offset((j+1)%4);
                    if (side>0) Quad(a+q,a+p,b+p,b+q,wood);
                    else Quad(a+p,a+q,b+q,b+p,wood);
                }
            }
            Vector3 first=Center(0),last=Center(1);
            // Cross-section order has a -X normal. Cap the two exposed ends.
            if (side>0)
            {
                Quad(first+Offset(0),first+Offset(1),first+Offset(2),first+Offset(3),wood);
                Quad(last+Offset(3),last+Offset(2),last+Offset(1),last+Offset(0),wood);
            }
            else
            {
                Quad(first+Offset(3),first+Offset(2),first+Offset(1),first+Offset(0),wood);
                Quad(last+Offset(0),last+Offset(1),last+Offset(2),last+Offset(3),wood);
            }
        }

        void EdgeWall(int side,float x,float z,System.ReadOnlySpan<Vector4> holes,int variant,int floor)
        {
            // West has a full wall. East is a camera-side cutaway, so its
            // details are always low. Both are attached to the perimeter,
            // not solid objects occupying the floor's movement area.
            for (int end=-1;end<=1;end+=2)
            {
                float usable=z-.30f;
                foreach (var cut in holes)
                {
                    if (side>0 ? cut.z < x-.85f : cut.x > -x+.85f) continue;
                    float far=end>0 ? cut.w : -cut.y;
                    float edge=end>0 ? cut.y : -cut.w;
                    if (far>0) usable=Mathf.Min(usable,edge-.16f);
                }
                float length=Mathf.Min(1.48f+variant*.14f,usable-1.66f);
                if (length<.72f) continue;
                float mid=end*(usable-length*.5f);
                float edgeX=side*(x-.19f);
                // One low, partly worn-away wall plinth and projecting bracket.
                Box(new(edgeX,.22f,mid),new(.28f,.42f,length));
                Box(new(edgeX-side*.07f,.47f,mid),new(.38f,.11f,length+.04f));
                if (side<0 && end>0 && length>1.18f)
                {
                    // Taller service column only on the distant half of the
                    // full-height western wall; avoids all foreground occlusion.
                    float shaft=end*(usable-.24f);
                    Box(new(edgeX,1.42f,shaft),new(.34f,2.83f,.38f));
                    Box(new(edgeX-side*.03f,.26f,shaft),new(.44f,.52f,.50f));
                    Box(new(edgeX-side*.06f,2.55f,shaft),new(.49f,.22f,.48f));
                    if (floor>1)
                      Rod(new(edgeX-side*.25f,2.39f,shaft),new(edgeX-side*.25f, .57f,shaft),.042f);
                }
                else
                {
                    float post=end*(usable-.15f);
                    Box(new(edgeX-side*.035f,.56f,post),new(.32f,.14f,.22f),true);
                    Box(new(edgeX-side*.035f,.66f,post),new(.13f,.08f,.13f),true);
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

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One static mesh for small personal belongings. No colliders, trigger, light,
    // pickup script, game RNG or changes to authored furniture/reward positions.
    internal static class RoomObjectHistory
    {
        private const string Node = "Room object history";
        private const float ClusterRadius = .58f;
        private enum Kind { Books, Study, Toys, Drink, Hygiene, Cassette, Satchel, Sports }
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color32[] Palette =
        {
            new(192,180,151,255), // aged paper / ivory
            new(128,58,47,255),   // faded oxblood
            new(86,112,107,255),  // worn green fabric
            new(131,89,52,255),   // varnished wood
            new(48,48,46,255),    // graphite and black rubber
            new(171,133,61,255),  // dull ochre pencil paint
        };

        internal static void Build(Transform parent, string id, Vector2 size, ReadOnlySpan<Vector4> cutouts)
        {
            if (!parent || string.IsNullOrEmpty(id)) return;
            var previous = parent.Find(Node);
            if (size.x < 5f || size.y < 5f || IsArena(id))
            {
                if (previous && previous.TryGetComponent(out MeshFilter old) && old.sharedMesh) old.sharedMesh.Clear();
                return;
            }

            // During assembly the room root is intentionally inactive. Resolve
            // authored local bounds instead of relying on Collider.bounds or physics.
            Transform room = parent.parent ? parent.parent : parent;
            var occupied = CollectOccupied(parent, room);
            var priorPages = parent.Find("Loose pages");
            Vector3[] paper = Array.Empty<Vector3>();
            if (priorPages && priorPages.TryGetComponent(out MeshFilter pages) && pages.sharedMesh)
                paper = pages.sharedMesh.vertices;

            int seed = 59;
            unchecked { foreach (char c in id) seed = seed * 31 + c; }
            var random = new System.Random(seed);
            float Range(float a, float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
            var made = new List<Vector2>(2);
            var batch = new ArtMesh();
            float floor = id.StartsWith("school1-", StringComparison.Ordinal) ? .055f : .012f;
            Kind kind = Theme(id);
            int maxGroups = size.x * size.y >= 120f ? 2 : 1;
            // Each attempt is a perimeter location; the central area, all four
            // door approach axes and known reward zone stay clear regardless of seed.
            for (int attempt = 0; attempt < 36 && made.Count < maxGroups; attempt++)
            {
                bool northSouth = attempt % 4 < 2;
                float sx = attempt % 2 == 0 ? 1f : -1f;
                float sz = (attempt / 2) % 2 == 0 ? 1f : -1f;
                float bx = size.x*.5f, bz = size.y*.5f;
                Vector2 c = northSouth
                    ? new Vector2(sx*Range(bx*.39f,bx-1.42f),sz*(bz-Range(1.60f,2.30f)))
                    : new Vector2(sx*(bx-Range(1.60f,2.30f)),sz*Range(bz*.39f,bz-1.42f));
                if (!Available(c, size, cutouts, occupied, made, paper)) continue;
                batch.At(new Vector3(c.x,floor,c.y), Range(-180f,180f));
                batch.Group(kind, (seed+made.Count)&1);
                made.Add(c);
            }

            if (made.Count == 0 && !previous) return;
            var material = Resources.Load<Material>("RoomObjectHistory/History neutral");
            if (!material) return; // A missing art resource cannot prevent the room loading.
            GameObject node = previous ? previous.gameObject : new GameObject(Node, typeof(MeshFilter),typeof(MeshRenderer),typeof(RoomObjectHistoryMesh));
            if (!previous) node.transform.SetParent(parent,false);
            var filter = node.GetComponent<MeshFilter>();
            var owner = node.GetComponent<RoomObjectHistoryMesh>();
            var renderer = node.GetComponent<MeshRenderer>();
            if (!filter.sharedMesh)
            {
                filter.sharedMesh = new Mesh { name = "Everyday remnants", hideFlags = HideFlags.DontSave };
                owner.Own(filter.sharedMesh);
            }
            // Rebuild even if the node exists: RoomSession can DressFloor again
            // with a new size or corner void after the first presentation pass.
            var mesh = filter.sharedMesh;
            mesh.Clear();
            if (made.Count == 0)
            {
                renderer.enabled = false;
                return;
            }
            batch.Apply(mesh,renderer,material);
            renderer.enabled = true;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        private static bool Has(string id, params string[] tokens)
        {
            foreach (string t in tokens) if (id.IndexOf(t,StringComparison.Ordinal)>=0) return true;
            return false;
        }
        private static bool IsArena(string id) =>
            Has(id,"-arena","ch2-puppet-master","ch2-other-me","ch2-uninvited","school1-assembly-hall","ch2-nursery-stage");
        private static Kind Theme(string id)
        {
            if (Has(id,"toy","playroom","nursery","gift")) return Kind.Toys;
            if (Has(id,"medical","toilet","missing-water","linen","service-closet","janitor","chemistry","biology")) return Kind.Hygiene;
            if (Has(id,"television","darkroom","projection","static-archive","disconnected","rehearsal","computer-lab")) return Kind.Cassette;
            if (Has(id,"canteen","kitchen","turning-table","living","counter","staff-room")) return Kind.Drink;
            if (Has(id,"gym")) return Kind.Sports;
            if (Has(id,"corridor","cloakroom","vestibule","stairs","hall","landing","luggage","wardrobe")) return Kind.Satchel;
            if (Has(id,"classroom","blackboard","workshop","drawing","bedroom","sonya","principal")) return Kind.Study;
            return Kind.Books;
        }

        private static bool ActiveWithin(Transform t, Transform root)
        {
            for (; t && t!=root; t=t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        private static Bounds LocalBounds(Transform parent, Transform obj, Bounds src)
        {
            Matrix4x4 toLocal = parent.worldToLocalMatrix * obj.localToWorldMatrix;
            var b = new Bounds(toLocal.MultiplyPoint3x4(src.center), Vector3.zero);
            Vector3 e = src.extents;
            for (int i=0;i<8;i++)
                b.Encapsulate(toLocal.MultiplyPoint3x4(src.center+
                    new Vector3((i&1)==0?-e.x:e.x,(i&2)==0?-e.y:e.y,(i&4)==0?-e.z:e.z)));
            return b;
        }

        private static List<Bounds> CollectOccupied(Transform parent, Transform room)
        {
            var occupied = new List<Bounds>(96);
            void Add(Transform obj, Bounds src, bool render)
            {
                var b = LocalBounds(parent,obj,src);
                // Floor tiles and thin floor finishes can support the art. Wall
                // colliders, stools and props above them are real exclusion zones.
                if (b.max.y <= .115f || b.min.y >= .67f) return;
                // School art may have a single room-wide architectural mesh;
                // its true solid furniture boxes are handled by the colliders.
                if (render && (b.size.x>4.5f||b.size.z>4.5f)) return;
                b.Expand(new Vector3(.14f,0,.14f));
                occupied.Add(b);
            }
            foreach (Collider col in room.GetComponentsInChildren<Collider>(true))
            {
                if (!col || !col.enabled || col.isTrigger || col.transform.IsChildOf(parent) || !ActiveWithin(col.transform,room)) continue;
                Bounds src;
                if (col is BoxCollider box) src = new Bounds(box.center,box.size);
                else if (col is MeshCollider m && m.sharedMesh) src = m.sharedMesh.bounds;
                else if (col is SphereCollider s) src = new Bounds(s.center,Vector3.one*s.radius*2f);
                else if (col is CapsuleCollider cap)
                {
                    Vector3 size = Vector3.one*(2f*cap.radius);
                    size[cap.direction] = Mathf.Max(size[cap.direction],cap.height);
                    src = new Bounds(cap.center,size);
                }
                else continue;
                Add(col.transform,src,false);
            }
            foreach (MeshRenderer vis in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!vis || !vis.enabled || vis.transform.IsChildOf(parent) || !ActiveWithin(vis.transform,room)) continue;
                Add(vis.transform,vis.localBounds,true);
            }
            return occupied;
        }

        private static bool Available(Vector2 c, Vector2 size, ReadOnlySpan<Vector4> holes,
            List<Bounds> blockers, List<Vector2> made, Vector3[] paper)
        {
            float r = ClusterRadius;
            if (Mathf.Abs(c.x) < 1.65f+r || Mathf.Abs(c.y) < 1.65f+r ||
                Mathf.Abs(c.x)+r > size.x*.5f-.55f || Mathf.Abs(c.y)+r > size.y*.5f-.55f) return false;
            // Reward points are near the center even on special floors.
            if (c.sqrMagnitude < (3.15f+r)*(3.15f+r)) return false;
            foreach (var cut in holes)
                if (c.x+r > cut.x-.16f && c.x-r < cut.z+.16f && c.y+r > cut.y-.16f && c.y-r < cut.w+.16f) return false;
            foreach (var b in blockers)
                if (c.x+r>b.min.x && c.x-r<b.max.x && c.y+r>b.min.z && c.y-r<b.max.z) return false;
            foreach (var p in made) if ((c-p).sqrMagnitude<2.1f*2.1f) return false;
            // Avoid overlapping the existing loose notebook leaves.
            for (int i=0;i<paper.Length;i+=5)
            {
                float dx=c.x-paper[i].x, dz=c.y-paper[i].z;
                if (dx*dx+dz*dz<(r+.20f)*(r+.20f)) return false;
            }
            return true;
        }

        private sealed class ArtMesh
        {
            private readonly List<Vector3> v = new(2048);
            private readonly List<Vector2> uv = new(2048);
            private readonly List<int>[] triangles = { new(),new(),new(),new(),new(),new() };
            private Vector3 origin;
            private Quaternion rotation;
            private const int Ink=4, Paper=0, Red=1, Green=2, Wood=3, Ochre=5;
            internal void At(Vector3 p,float yaw) { origin=p; rotation=Quaternion.Euler(0,yaw,0); }
            private void Add(Vector3 p,Vector2 t) { v.Add(origin+rotation*p); uv.Add(t); }
            private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat)
            {
                int k=v.Count;
                Add(a,Vector2.zero); Add(b,Vector2.right); Add(c,Vector2.one); Add(d,Vector2.up);
                triangles[mat].Add(k);triangles[mat].Add(k+1);triangles[mat].Add(k+2);
                triangles[mat].Add(k);triangles[mat].Add(k+2);triangles[mat].Add(k+3);
            }
            private void Tri(Vector3 a,Vector3 b,Vector3 c,int mat)
            {
                int k=v.Count; Add(a,Vector2.zero);Add(b,Vector2.right);Add(c,Vector2.up);
                triangles[mat].Add(k);triangles[mat].Add(k+1);triangles[mat].Add(k+2);
            }
            private void Box(Vector3 p,Vector3 size,int mat,float yaw=0)
            {
                Quaternion q=Quaternion.Euler(0,yaw,0);
                Vector3 x=q*Vector3.right*size.x*.5f, y=Vector3.up*size.y*.5f,z=q*Vector3.forward*size.z*.5f;
                void Face(Vector3 n,Vector3 a,Vector3 b) =>
                    Quad(p+n-a-b,p+n+a-b,p+n+a+b,p+n-a+b,mat);
                Face(x,y,z);Face(-x,z,y);Face(y,z,x);Face(-y,x,z);Face(z,x,y);Face(-z,y,x);
            }
            private void Rod(Vector3 a,Vector3 b,float ra,float rb,int mat,int sides=8,bool caps=true)
            {
                Vector3 axis=(b-a).normalized;
                Vector3 u=Vector3.Cross(axis, Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
                Vector3 w=Vector3.Cross(axis,u);
                Vector3 point(int i)=>u*Mathf.Cos(2*Mathf.PI*i/sides)+w*Mathf.Sin(2*Mathf.PI*i/sides);
                for (int i=0;i<sides;i++)
                {
                    var p=point(i);var q=point(i+1);
                    if(rb>0 && ra>0) Quad(a+p*ra,a+q*ra,b+q*rb,b+p*rb,mat);
                    else if(ra>0) Tri(a+p*ra,a+q*ra,b,mat);
                    else if(rb>0) Tri(a,b+q*rb,b+p*rb,mat);
                    if (caps) { if(ra>0) Tri(a,a+q*ra,a+p*ra,mat); if(rb>0) Tri(b,b+p*rb,b+q*rb,mat); }
                }
            }

            private void Notebook(Vector3 p,int cover,float tilt)
            {
                Quaternion q=Quaternion.Euler(0,tilt,0);
                Vector3 P(float x,float y,float z)=>p+q*new Vector3(x,y,z);
                Box(P(0,.012f,0),new(.32f,.024f,.43f),cover,tilt);
                Box(P(.006f,.038f,0),new(.295f,.028f,.398f),Paper,tilt);
                Box(P(0,.063f,0),new(.32f,.021f,.43f),cover,tilt);
                Box(P(-.148f,.036f,0),new(.034f,.064f,.426f),Wood,tilt);
                Box(P(.012f,.076f,-.036f),new(.18f,.005f,.10f),Paper,tilt);
                Box(P(.012f,.079f,-.024f),new(.12f,.004f,.007f),Ink,tilt);
                Box(P(.07f,.033f,.218f),new(.023f,.013f,.058f),Red,tilt);
            }
            private void Pencil(Vector3 p,float yaw,int paint)
            {
                var d=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                var a=p+Vector3.up*.025f;
                var b=a+d*.285f; var tip=b+d*.052f;
                Rod(a,b,.022f,.022f,paint,6);
                Rod(b,tip,.022f,.002f,Wood,6);
                Rod(tip,tip+d*.018f,.004f,0,Ink,6);
                Rod(a-d*.042f,a,.022f,.022f,Red,6);
            }
            private void Ruler(Vector3 p,float yaw)
            {
                var q=Quaternion.Euler(0,yaw,0);
                Box(p+Vector3.up*.013f,new(.076f,.026f,.40f),Wood,yaw);
                for(int i=0;i<8;i++)
                    Box(p+q*new Vector3(.018f,.028f,-.167f+i*.045f),new(.025f,.004f,.006f),Ink,yaw);
            }
            private void Truck(Vector3 p)
            {
                Box(p+new Vector3(0,.09f,0),new(.29f,.07f,.40f),Wood);
                Box(p+new Vector3(0,.155f,.11f),new(.23f,.14f,.17f),Red);
                Box(p+new Vector3(0,.16f,.18f),new(.15f,.065f,.009f),Ink);
                Box(p+new Vector3(0,.142f,-.10f),new(.24f,.08f,.18f),Ochre);
                foreach(float z in new[]{-.15f,.15f})
                foreach(float x in new[]{-.155f,.155f})
                {
                    Vector3 a=p+new Vector3(x-.032f,.070f,z),b=p+new Vector3(x+.032f,.070f,z);
                    Rod(a,b,.070f,.070f,Ink,10);
                    Vector3 outwards=Vector3.right*Mathf.Sign(x);
                    var hub=p+new Vector3(x,.070f,z)+outwards*.033f;
                    Rod(hub,hub+outwards*.007f,.030f,.030f,Wood,8);
                }
            }
            private void Block(Vector3 p,int mat,float yaw)
            {
                Box(p+Vector3.up*.074f,new(.148f,.148f,.148f),mat,yaw);
                Box(p+Vector3.up*.151f,new(.08f,.006f,.08f),Paper,yaw+12);
            }
            private void Mug(Vector3 p)
            {
                // Cup has a true open rim, inside wall and floor, not a solid cylinder.
                const float h=.18f,r=.095f,inner=.073f;
                Vector3 P(int j,float a,float y) => p+new Vector3(Mathf.Cos(j*Mathf.PI/6)*a,y,Mathf.Sin(j*Mathf.PI/6)*a);
                for(int i=0;i<12;i++)
                {
                    Vector3 a=P(i,r,0),b=P(i+1,r,0),c=P(i+1,r,h),d=P(i,r,h);
                    Quad(b,a,d,c,Green);
                    Quad(d,P(i,inner,h),P(i+1,inner,h),c,Paper);
                    Quad(P(i,inner,.024f),P(i+1,inner,.024f),P(i+1,inner,h),P(i,inner,h),Ink);
                }
                Rod(p+Vector3.up*.012f,p+Vector3.up*.025f,inner,inner,Ink,12);
                Vector3 last=p+new Vector3(.082f,.145f,0);
                for(int j=0;j<=8;j++)
                {
                    float t=j*Mathf.PI/8;
                    Vector3 end=p+new Vector3(.086f+Mathf.Sin(t)*.083f,.090f+Mathf.Cos(t)*.055f,0);
                    if(j>0)Rod(last,end,.014f,.014f,Green,6);
                    last=end;
                }
            }
            private void Spoon(Vector3 p,float yaw)
            {
                Vector3 d=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                Box(p+Vector3.up*.015f,new(.029f,.024f,.23f),Ink,yaw);
                var bowl=p+d*.14f;
                Rod(bowl+Vector3.up*.008f,bowl+Vector3.up*.031f,.050f,.045f,Paper,10);
            }
            private void Cloth(Vector3 p,int mat,float yaw)
            {
                Box(p+Vector3.up*.028f,new(.26f,.056f,.32f),mat,yaw);
                Box(p+Vector3.up*.065f,new(.18f,.025f,.28f),mat,yaw+9);
                Box(p+Vector3.up*.080f,new(.13f,.007f,.025f),Wood,yaw+9);
            }
            private void Bottle(Vector3 p)
            {
                // A fallen empty bottle, cap pointing sideways.
                var a=p+new Vector3(0,.085f,-.15f);
                var b=a+Vector3.forward*.24f;
                Rod(a,b,.078f,.070f,Green,10);
                Rod(b,b+Vector3.forward*.045f,.070f,.037f,Green,10);
                Rod(b+Vector3.forward*.045f,b+Vector3.forward*.075f,.038f,.038f,Red,10);
                Rod(a+Vector3.forward*.07f,a+Vector3.forward*.15f,.078f,.076f,Paper,10);
            }
            private void Cassette(Vector3 p,int label)
            {
                Box(p+Vector3.up*.034f,new(.32f,.068f,.23f),Ink);
                Box(p+new Vector3(0,.071f,-.02f),new(.27f,.006f,.12f),label);
                foreach(float x in new[]{-.070f,.070f})
                {
                    Rod(p+new Vector3(x,.074f,0),p+new Vector3(x,.084f,0),.040f,.040f,Ink,10);
                    Rod(p+new Vector3(x,.084f,0),p+new Vector3(x,.092f,0),.021f,.021f,Paper,8);
                }
                Box(p+new Vector3(0,.074f,.075f),new(.185f,.012f,.039f),Wood);
            }
            private void Satchel(Vector3 p)
            {
                Box(p+Vector3.up*.095f,new(.30f,.19f,.36f),Green,8);
                Box(p+new Vector3(.005f,.192f,.05f),new(.29f,.035f,.25f),Wood,8);
                foreach(float x in new[]{-.084f,.084f})
                {
                    Box(p+new Vector3(x,.213f,0),new(.026f,.012f,.31f),Ink,8);
                    Box(p+new Vector3(x,.223f,.105f),new(.045f,.011f,.051f),Ochre,8);
                }
            }
            private void Ball(Vector3 p)
            {
                // Worn ball: seven ring bands and dark narrow seam near equator.
                const int seg=12,rings=6;
                const float r=.18f;
                Vector3 C=p+Vector3.up*r;
                Vector3 P(int i,int j)
                {
                    float th=Mathf.PI*i/rings, phi=Mathf.PI*2*j/seg;
                    return C+r*new Vector3(Mathf.Sin(th)*Mathf.Cos(phi),Mathf.Cos(th),Mathf.Sin(th)*Mathf.Sin(phi));
                }
                for(int i=0;i<rings;i++)
                    for(int j=0;j<seg;j++)
                    {
                        int mat=(i+j/3)%3==0?Green:Ochre;
                        var a=P(i,j);var b=P(i+1,j);var c=P(i+1,j+1);var d=P(i,j+1);
                        if(i==0)Tri(a,c,b,mat);
                        else if(i==rings-1)Tri(a,d,b,mat);
                        else Quad(a,d,c,b,mat);
                    }
            }
            internal void Group(Kind kind,int alternate)
            {
                switch(kind)
                {
                    case Kind.Toys:
                        Truck(new(-.17f,0,-.045f)); Block(new(.18f,0,.02f),Red,19);
                        Block(new(.29f,0,-.17f),alternate==0?Green:Ochre,-15);break;
                    case Kind.Study:
                        Notebook(new(-.14f,0,.01f),Green,-12);
                        Pencil(new(.12f,0,-.24f),36,Ochre); Ruler(new(.32f,0,.05f),-21);break;
                    case Kind.Books:
                        Notebook(new(-.13f,0,-.02f),alternate==0?Red:Green,7);
                        Notebook(new(.21f,0,.03f),Wood,-31);break;
                    case Kind.Drink:
                        Mug(new(-.18f,0,.035f)); Spoon(new(.09f,0,-.08f),-33);
                        Cloth(new(.28f,0,.15f),Paper,24);break;
                    case Kind.Hygiene:
                        Bottle(new(-.17f,0,.015f)); Cloth(new(.13f,0,.085f),Paper,22);
                        Box(new(.27f,.034f,-.17f),new(.17f,.068f,.09f),Red,-18);break;
                    case Kind.Cassette:
                        Cassette(new(-.17f,0,.025f),Paper); Cassette(new(.19f,0,-.11f),alternate==0?Red:Green);
                        Pencil(new(.04f,0,.15f),78,Ochre);break;
                    case Kind.Satchel:
                        Satchel(new(-.16f,0,.03f)); Notebook(new(.20f,0,-.02f),Red,18);break;
                    case Kind.Sports:
                        Ball(new(-.14f,0,.03f)); Cloth(new(.24f,0,-.12f),Green,-15);break;
                }
            }
            internal void Apply(Mesh mesh,MeshRenderer renderer,Material material)
            {
                var used=new List<int>(6);
                for(int i=0;i<triangles.Length;i++) if(triangles[i].Count>0) used.Add(i);
                mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=used.Count;
                var materials=new Material[used.Count];
                for(int i=0;i<used.Count;i++)
                {
                    mesh.SetTriangles(triangles[used[i]],i);
                    materials[i]=material;
                }
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                renderer.sharedMaterials=materials;
                var block=new MaterialPropertyBlock();
                for(int i=0;i<used.Count;i++)
                {
                    block.Clear();block.SetColor(BaseColor,Palette[used[i]]);renderer.SetPropertyBlock(block,i);
                }
            }
        }
    }
}

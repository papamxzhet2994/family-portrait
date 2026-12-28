using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // A small, deterministic, surface-seated pass. It never creates a floor
    // obstacle, fake opening, extra light or an unattached wall-sized decal.
    internal static class RoomWallHistory
    {
        internal const string Marker = "Room wall history";
        private static Texture2D atlas;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private const float Lane = 1.24f, WallBand = 1.30f;
        private static readonly Color32[] Pigment = {
            new(157,143,120,255), new(114,105,95,255), new(183,167,133,255), new(198,180,146,255),
            new(122,107,91,255), new(117,73,65,255), new(74,90,88,255), new(83,103,116,255),
            new(172,134,73,255), new(75,73,66,255), new(191,178,151,255), new(144,132,110,255),
            new(91,83,74,255), new(164,156,135,255), new(123,128,112,255), new(121,87,63,255)
        };

        // One 128² atlas for the entire game, not a texture per room. The
        // swatches have baked high-frequency material grain rather than glow.
        private static Texture2D Atlas()
        {
            if (atlas) return atlas;
            const int size=128, cell=32;
            atlas = new Texture2D(size,size,TextureFormat.RGBA32,false,false)
                { name="Wall history pigment atlas", hideFlags=HideFlags.DontSave, filterMode=FilterMode.Bilinear,
                  wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color32[size*size];
            uint rng=0x75A12E37;
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                rng^=rng<<13; rng^=rng>>17; rng^=rng<<5;
                Color32 c=Pigment[(y/cell)*4+x/cell];
                int grain=(int)(rng%17)-8;
                if((rng&127)==0) grain-=12;
                byte V(byte v)=>(byte)Mathf.Clamp(v+grain,0,255);
                pixels[y*size+x]=new(V(c.r),V(c.g),V(c.b),255);
            }
            atlas.SetPixels32(pixels); atlas.Apply(false,true);
            return atlas;
        }

        internal static void Build(Transform parent,string id,Vector2 size,ReadOnlySpan<Vector4> cutouts)
        {
            if(!parent || !parent.parent || string.IsNullOrEmpty(id)) return;
            var old=parent.Find(Marker);
            if(Mathf.Min(size.x,size.y)<6f || id.EndsWith("-arena",StringComparison.Ordinal)
                || id is "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited" or "school1-assembly-hall")
            {
                if(old) old.gameObject.SetActive(false);
                return;
            }
            var material=Resources.Load<Material>("RoomWallHistory");
            if(!material) return;

            var probe=new WallProbe(parent,size);
            int hash=73;
            unchecked { foreach(char c in id) hash=hash*31+c; }
            var art=new PigmentMesh();
            var used=new List<Mark>(3);
            int floor=id.StartsWith("school1-",StringComparison.Ordinal)?3:id.StartsWith("ch2-",StringComparison.Ordinal)?2:1;
            bool child=id.Contains("playroom")||id.Contains("toys")||id.Contains("sonya")||
                id.Contains("nursery")||id.Contains("drawing")||id.Contains("toyroom")||id.Contains("classroom")||
                id.Contains("two-blackboards")||id.Contains("yearbook")||id.Contains("reading")||id.Contains("photographs");
            bool corridor=id.Contains("hall")||id.Contains("corridor")||id.Contains("landing")||id.Contains("vestibule")||
                id.Contains("stairs")||id.Contains("cloakroom");
            bool socket=id.Contains("computer")||id.Contains("television")||id.Contains("workshop")||id.Contains("lab")||
                id.Contains("kitchen")||id.Contains("missing-water")||id.Contains("living")||id.Contains("staff")||id.Contains("storage");
            bool wet=id.Contains("water")||id.Contains("toilets")||id.Contains("medical")||id.Contains("chemistry");
            // Story clue first; chips around newer interventions are a smaller
            // supporting mark, never wallpaper strips repeated in every bay.
            if(child && (Find(probe,cutouts,used,hash,floor==3?.78f:1.55f,.78f,.60f,out var clue) ||
                floor==3 && Find(probe,cutouts,used,hash,1.88f,.78f,.60f,out clue)))
            {
                used.Add(clue); art.Drawing(clue,floor,hash);
            }
            else if(floor==3 && corridor && Find(probe,cutouts,used,hash,1.83f,.46f,.37f,out var tally))
            {
                used.Add(tally); art.Tally(tally,hash);
            }

            float chipWidth=floor==2?1.12f:floor==3?.94f:.72f;
            float chipHeight=floor==2?.61f:floor==3?.48f:.44f;
            if(Find(probe,cutouts,used,hash^0x21A13,wet?.86f:floor==3?1.86f:1.57f,chipWidth,chipHeight,out var chip))
            {
                used.Add(chip); art.Tear(chip,floor,hash,wet);
            }

            if((socket||corridor||floor==2&&!child) && Find(probe,cutouts,used,hash^0x7351, socket?.52f:.94f,
                    .34f,.36f,out var switchSpot))
            {
                used.Add(switchSpot); art.Hardware(switchSpot,socket,floor);
            }
            // Baseboard scuffs use the actual lower strip plane. A taller
            // skirting or a nearby chair causes the mark to be skipped.
            if(Find(probe,cutouts,used,hash^0x953, .095f,.76f,.09f,out var scuff))
                art.Skirt(scuff,hash,floor);

            if(art.Count==0)
            {
                if(old) old.gameObject.SetActive(false);
                return;
            }
            var node=old?old.gameObject:new GameObject(Marker,typeof(MeshFilter),typeof(MeshRenderer),typeof(RoomWallHistoryMesh));
            if(!old) node.transform.SetParent(parent,false);
            var owner=node.GetComponent<RoomWallHistoryMesh>();
            Mesh mesh=owner.Generated;
            if(!mesh)
            {
                mesh=new Mesh { name="Wall history details",hideFlags=HideFlags.DontSave };
                owner.Generated=mesh;
                node.GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            art.Finish(mesh);
            var renderer=node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=true;
            var properties=new MaterialPropertyBlock();
            properties.SetTexture(BaseMap,Atlas());
            renderer.SetPropertyBlock(properties);
            node.SetActive(true);
        }

        private readonly struct Mark
        {
            public readonly bool West;
            public readonly float U,Y,Depth,W,H,Edge;
            public Mark(bool west,float u,float y,float depth,float width,float height,float edge)
            {West=west;U=u;Y=y;Depth=depth;W=width;H=height;Edge=edge;}
            // Both frames face the room. Mesh faces reverse projected CCW
            // winding so that the normal points towards the camera/arena.
            public Vector3 Point(float u,float y,float raised=0)
            {
                float d=Depth+raised;
                return West?new Vector3(-Edge+d,Y+y,U+u):new Vector3(U+u,Y+y,Edge-d);
            }
        }

        private static bool Find(WallProbe probe,ReadOnlySpan<Vector4> cuts,List<Mark> used,int hash,
            float y,float width,float height,out Mark result)
        {
            result=default;
            for(int wall=0;wall<2;wall++)
            {
                bool west=wall==1;  // primary rear wall first for gameplay camera
                float half=west?probe.Height:probe.Width;
                float edge=west?probe.Width:probe.Height;
                float near=Lane+width*.5f+.09f;
                float far=half-width*.5f-.25f;
                if(far<=near)continue;
                int steps=Mathf.Clamp(Mathf.CeilToInt((far-near)/.42f),2,18);
                int start=(hash&0x7fffffff)%(steps+1);
                int sideFirst=(hash&1)==0?1:-1;
                // Thin strips can straddle the dado seam at one height. Test
                // two nearby heights but never let decor jump to the ceiling.
                for(int offset=0;offset<(y<.3f?1:3);offset++)
                for(int s=0;s<2;s++)
                for(int i=0;i<=steps;i++)
                {
                    float cy=y+(offset==1?.18f:offset==2?-.18f:0);
                    if(cy-height*.5f<.04f || cy+height*.5f>2.42f)continue;
                    float u=sideFirst*(s==0?1:-1)*Mathf.Lerp(near,far,((start+i)%(steps+1))/(float)steps);
                    bool blocked=false;
                    foreach(var mark in used)
                    {
                        if(mark.West==west && Mathf.Abs(mark.U-u)<(mark.W+width)*.5f+.18f &&
                            Mathf.Abs(mark.Y-cy)<(mark.H+height)*.5f+.13f) { blocked=true; break; }
                    }
                    if(blocked)continue;
                    foreach(var cut in cuts)
                    {
                        float px=west?-edge+.12f:u, pz=west?u:edge-.12f;
                        float dx=west?.50f:width*.5f+.12f,dz=west?width*.5f+.12f:.50f;
                        if(px+dx>cut.x && px-dx<cut.z && pz+dz>cut.y && pz-dz<cut.w)
                        { blocked=true;break; }
                    }
                    if(blocked || !probe.Flat(west,u,cy,width,height,out float depth))continue;
                    result=new Mark(west,u,cy,depth+.005f,width,height,edge);
                    return true;
                }
            }
            return false;
        }

        // Orthographic projection on both real full-height walls. Triangle
        // depth is measured in metres inward from the room edge. Unlike
        // Physics.Raycast this also works while authored rooms are inactive.
        private sealed class WallProbe
        {
            public readonly float Width,Height;
            readonly List<Facet>[] faces={new List<Facet>(),new List<Facet>()};
            readonly List<Vector4>[] unknown={new List<Vector4>(),new List<Vector4>()};
            readonly List<Facet> candidateFaces=new(128);
            private readonly struct Facet
            {
                public readonly Vector3 A,B,C;
                public readonly float MinU,MaxU,MinY,MaxY,Den;
                public Facet(Vector3 a,Vector3 b,Vector3 c)
                {
                    A=a;B=b;C=c;MinU=Mathf.Min(a.x,Mathf.Min(b.x,c.x));MaxU=Mathf.Max(a.x,Mathf.Max(b.x,c.x));
                    MinY=Mathf.Min(a.y,Mathf.Min(b.y,c.y));MaxY=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                    Den=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);
                }
                public bool Hit(float u,float y,out float depth)
                {
                    depth=0;
                    if(u<MinU-.0005f || u>MaxU+.0005f || y<MinY-.0005f || y>MaxY+.0005f || Mathf.Abs(Den)<.00001f)
                        return false;
                    float a=((B.y-C.y)*(u-C.x)+(C.x-B.x)*(y-C.y))/Den;
                    float b=((C.y-A.y)*(u-C.x)+(A.x-C.x)*(y-C.y))/Den;
                    float c=1-a-b;
                    if(a<-.001f||b<-.001f||c<-.001f)return false;
                    depth=a*A.z+b*B.z+c*C.z;return depth>=-.10f&&depth<=WallBand;
                }
            }

            public WallProbe(Transform root,Vector2 size)
            {
                Width=size.x*.5f;Height=size.y*.5f;
                Transform room=root.parent;
                var schoolArt=room.Find("School architecture and furniture");
                bool nativeSchool=schoolArt && schoolArt.TryGetComponent<MeshFilter>(out var baked) &&
                    baked.sharedMesh && baked.sharedMesh.isReadable;
                var verts=new List<Vector3>(8192);
                var indices=new List<int>(12288);
                foreach(var filter in room.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(!filter || !filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled)
                        continue;
                    bool active=true;
                    for(var t=filter.transform;t!=room && t;t=t.parent)
                        if(!t.gameObject.activeSelf || t.name==Marker) {active=false;break;}
                    if(!active)continue;
                    // Exclude the rig's own air, dust, floor scraps, and
                    // contact stamps; structural relief remains an occluder.
                    if(filter.transform.IsChildOf(root) && filter.name!="Wall returns and service lines")continue;
                    Mesh mesh=filter.sharedMesh;
                    Matrix4x4 toRoom=root.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                    Bounds b=mesh.bounds;
                    var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
                    var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
                    for(int i=0;i<8;i++)
                    {
                        Vector3 p=toRoom.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(
                            (i&1)!=0?1:-1,(i&2)!=0?1:-1,(i&4)!=0?1:-1)));
                        lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);
                    }
                    if(hi.y<.03f||lo.y>2.47f)continue;
                    bool north=hi.z>=Height-WallBand&&lo.z<=Height+.10f;
                    bool west=lo.x<=-Width+WallBand&&hi.x>=-Width-.10f;
                    if(!north&&!west)continue;
                    if(!mesh.isReadable)
                    {
                        // Imported, axis-aligned WallStraight FBXs are deliberately
                        // not CPU-readable in a player build. Their AABBs are
                        // backing walls, *not* furniture occluders. Only the exact
                        // plain shell modules (no doors, frames or props) are
                        // permitted this fallback. School has its own readable
                        // native wall finish mesh, so rely exclusively on its
                        // actual paint/dado triangles there, not the backing.
                        bool plain=IsPlainBacking(filter.transform,room);
                        if(plain)
                        {
                            if(!nativeSchool)
                            {
                                if(north && hi.z-lo.z<.42f && hi.x-lo.x>.20f)
                                    AddPlane(0,lo.x,hi.x,lo.y,hi.y,Height-lo.z);
                                if(west && hi.x-lo.x<.42f && hi.z-lo.z>.20f)
                                    AddPlane(1,lo.z,hi.z,lo.y,hi.y,Width+hi.x);
                            }
                        }
                        else
                        {
                            if(north)unknown[0].Add(new Vector4(lo.x,lo.y,hi.x,hi.y));
                            if(west)unknown[1].Add(new Vector4(lo.z,lo.y,hi.z,hi.y));
                        }
                        continue;
                    }
                    verts.Clear();mesh.GetVertices(verts);
                    for(int i=0;i<verts.Count;i++)verts[i]=toRoom.MultiplyPoint3x4(verts[i]);
                    for(int sub=0;sub<mesh.subMeshCount;sub++)
                    {
                        if(mesh.GetTopology(sub)!=MeshTopology.Triangles)continue;
                        indices.Clear();mesh.GetTriangles(indices,sub);
                        for(int i=0;i+2<indices.Count;i+=3)
                        {
                            var a=verts[indices[i]];var c=verts[indices[i+1]];var d=verts[indices[i+2]];
                            if(north)Add(0,new(a.x,a.y,Height-a.z),new(c.x,c.y,Height-c.z),new(d.x,d.y,Height-d.z));
                            if(west)Add(1,new(a.z,a.y,Width+a.x),new(c.z,c.y,Width+c.x),new(d.z,d.y,Width+d.x));
                        }
                    }
                }
            }
            private static bool IsPlainBacking(Transform visual,Transform room)
            {
                if(visual.name is not ("WallStraight Mesh" or "WallPlinth Mesh" or "Baseboard Mesh"))return false;
                for(var t=visual.parent;t && t!=room;t=t.parent)
                    if(t.name is "WallStraight" or "WallStraightCut")return true;
                return false;
            }
            private void AddPlane(int side,float a,float b,float loY,float hiY,float depth)
            {
                // Inset from the measured planar module perimeter; adjacent
                // modules physically meet and have matching face depths.
                if(depth<-.04f||depth>.36f||hiY-loY<.04f)return;
                Vector3 p=new(a,loY,depth),q=new(b,loY,depth),
                    r=new(b,hiY,depth),s=new(a,hiY,depth);
                Add(side,p,q,r);Add(side,p,r,s);
            }
            private void Add(int side,Vector3 a,Vector3 b,Vector3 c)
            {
                if(Mathf.Min(a.z,Mathf.Min(b.z,c.z))>WallBand || Mathf.Max(a.z,Mathf.Max(b.z,c.z))<-.10f ||
                    Mathf.Max(a.y,Mathf.Max(b.y,c.y))<.03f || Mathf.Min(a.y,Mathf.Min(b.y,c.y))>2.47f)return;
                var f=new Facet(a,b,c);
                if(Mathf.Abs(f.Den)>.00001f)faces[side].Add(f);
            }

            public bool Flat(bool west,float u,float y,float w,float h,out float depth)
            {
                depth=float.NegativeInfinity; float low=float.PositiveInfinity;
                int side=west?1:0;
                foreach(var b in unknown[side])
                    if(u+w*.5f>b.x && u-w*.5f<b.z && y+h*.5f>b.y && y-h*.5f<b.w)
                        return false;
                candidateFaces.Clear();
                float minX=u-w*.5f-.001f,maxX=u+w*.5f+.001f,minY=y-h*.5f-.001f,maxY=y+h*.5f+.001f;
                foreach(var facet in faces[side])
                    if(facet.MaxU>=minX && facet.MinU<=maxX && facet.MaxY>=minY && facet.MinY<=maxY)
                        candidateFaces.Add(facet);
                if(candidateFaces.Count==0)return false;
                for(int a=-2;a<=2;a++)for(int b=-1;b<=1;b++)
                {
                    float x=u+a*w*.25f, yy=y+b*h*.5f, front=float.NegativeInfinity;
                    foreach(var tri in candidateFaces)
                        if(tri.Hit(x,yy,out float hit))front=Mathf.Max(front,hit);
                    // Candidates must be flush to existing plaster, not a
                    // chair, protruding frame, door recess or pipe casing.
                    if(float.IsNegativeInfinity(front)||front<-.04f||front>.37f)return false;
                    depth=Mathf.Max(depth,front);low=Mathf.Min(low,front);
                    if(depth-low>.013f)return false;
                }
                return true;
            }
        }

        private sealed class PigmentMesh
        {
            readonly List<Vector3> v=new();
            readonly List<Vector2> uv=new();
            readonly List<int> tri=new();
            public int Count=>v.Count;
            private void Face(Mark m,int pigment,float height,params Vector2[] points)
            {
                int first=v.Count;
                foreach(var p in points)
                {
                    v.Add(m.Point(p.x,p.y,height));
                    // Use the entire interior of a selected grain swatch,
                    // retaining two-pixel margins to avoid palette bleed.
                    uv.Add(new Vector2(((pigment%4)*32+2+Mathf.Repeat(p.x*3.1f+.5f,1)*28)/128,
                        ((pigment/4)*32+2+Mathf.Repeat(p.y*3.1f+.5f,1)*28)/128));
                }
                for(int i=1;i<points.Length-1;i++){tri.Add(first);tri.Add(first+i+1);tri.Add(first+i);}
            }
            private void Rect(Mark m,int color,float x,float y,float w,float h,float z)
            {
                float a=w*.5f,b=h*.5f;
                Face(m,color,z,new(x-a,y-b),new(x+a,y-b),new(x+a,y+b),new(x-a,y+b));
            }
            private void Stroke(Mark m,int color,float z,float width,params Vector2[] path)
            {
                for(int i=1;i<path.Length;i++)
                {
                    var a=path[i-1];var b=path[i];var d=b-a;
                    if(d.sqrMagnitude<.0000001f)continue;
                    var n=new Vector2(-d.y,d.x).normalized*width*.5f;
                    Face(m,color,z,a-n,b-n,b+n,a+n);
                }
            }
            private void Disc(Mark m,int color,float x,float y,float radius,float z)
            {
                // clockwise face is corrected by Face; fixed centre prevents
                // skinny polygon triangles at the socket/screw graphic.
                var c=new Vector2(x,y);
                for(int i=0;i<12;i++)
                {
                    float angle=i*Mathf.PI/6,next=(i+1)*Mathf.PI/6;
                    Face(m,color,z,c,c+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,
                        c+new Vector2(Mathf.Cos(next),Mathf.Sin(next))*radius);
                }
            }

            public void Tear(Mark m,int floor,int seed,bool wet)
            {
                uint random=unchecked((uint)seed)^0x61E5D2A9;
                float R(){random^=random<<13;random^=random>>17;random^=random<<5;return (random&1023)/1023f;}
                int n=17;
                var ring=new Vector2[n];
                for(int i=0;i<n;i++)
                {
                    float a=2*Mathf.PI*i/n;
                    float radius=.74f+.22f*R();
                    ring[i]=new Vector2(Mathf.Cos(a)*m.W*.46f*radius,Mathf.Sin(a)*m.H*.45f*radius);
                }
                // Jagged outer paper/paint edge, then exposed irregular
                // plaster and several curled overlapping flakes.
                for(int i=0;i<n;i++)
                {
                    var a=ring[i];var b=ring[(i+1)%n];
                    Face(m,wet?14:11,.0015f,Vector2.zero,a,b);
                    Face(m,(i%3==0)?1:0,.003f,Vector2.zero,a*.86f,b*.86f);
                    if(i%4==0)
                    {
                        var mid=(a+b)*.5f;
                        Face(m,2,.006f,a*.88f,b*.88f,mid*.63f);
                    }
                }
                // Thin hairline break branches. No perfectly drawn contour.
                for(int i=0;i<5;i++)
                {
                    var p=ring[i*3];
                    Stroke(m,1,.005f,.008f,p*.80f,p*1.03f,p*1.12f+new Vector2(.025f,-.015f));
                }
            }
            public void Drawing(Mark m,int floor,int seed)
            {
                float w=m.W*.40f,h=m.H*.39f;
                Face(m,11,.002f,new(-w,-h),new(w*.91f,-h),new(w,-h*.83f),new(w,h*.95f),new(-w,h),new(-w*.98f,-h*.88f));
                Face(m,3,.004f,new(-w*.97f,-h*.95f),new(w*.86f,-h*.95f),new(w*.96f,-h*.81f),
                    new(w*.95f,h*.90f),new(-w*.94f,h*.95f));
                Rect(m,10,-w*.73f,h*.91f,w*.31f,.035f,.008f);
                Rect(m,11,w*.73f,h*.91f,w*.28f,.034f,.009f);
                // Small hand-drawn house with broken, slightly crooked lines,
                // a child's figure and sun; upstairs the paper is worn and
                // the family figure has one interrupted stroke.
                float line=.013f;
                Stroke(m,5,.008f,line,new(-w*.84f,-h*.07f),new(-w*.46f,h*.59f),new(-w*.07f,-h*.12f));
                Stroke(m,6,.008f,line,new(-w*.76f,-h*.08f),new(-w*.74f,-h*.68f),new(-w*.17f,-h*.70f),new(-w*.18f,-h*.10f));
                Stroke(m,7,.009f,line,new(-w*.52f,-h*.66f),new(-w*.52f,-h*.34f),new(-w*.34f,-h*.35f),new(-w*.33f,-h*.69f));
                float sx=w*.53f,sy=h*.53f,r=.041f;
                var sun=new Vector2[10];
                for(int i=0;i<10;i++){float a=i*2*Mathf.PI/9;sun[i]=new(sx+r*Mathf.Cos(a),sy+r*Mathf.Sin(a));}
                Stroke(m,8,.01f,.011f,sun);
                for(int i=0;i<5;i++)
                {float a=i*2*Mathf.PI/5;Vector2 d=new(Mathf.Cos(a),Mathf.Sin(a));Stroke(m,8,.01f,.009f,new Vector2(sx,sy)+d*r*1.30f,new Vector2(sx,sy)+d*r*1.70f);}
                float x=w*.35f,head=h*.11f;
                Disc(m,5,x,head,.022f,.009f);
                Stroke(m,9,.010f,.010f,new(x,head-.025f),new(x,-h*.42f),new(x-w*.15f,-h*.72f));
                Stroke(m,9,.010f,.010f,new(x,-h*.42f),new(x+w*.16f,-h*.71f));
                Stroke(m,9,.010f,.010f,new(x-w*.19f,-h*.14f),new(x,-h*.20f),new(x+w*.18f,-h*.07f));
                if(floor==2)Stroke(m,1,.012f,.014f,new(w*.77f,h*.9f),new(w*.55f,h*.27f),new(w*.47f,-h*.32f),new(w*.64f,-h*.94f));
            }

            public void Tally(Mark m,int seed)
            {
                for(int i=0;i<4;i++){float x=(i-1.6f)*.050f;Stroke(m,12,.003f,.010f,new(x,-.097f),new(x+.017f,.094f));}
                Stroke(m,12,.004f,.010f,new(-.117f,.065f),new(.112f,-.070f));
                Stroke(m,15,.003f,.009f,new(.127f,-.045f),new(.165f,.034f),new(.19f,-.044f));
            }
            private void DepthFace(Mark m,int pigment,params Vector3[] points)
            {
                int first=v.Count;
                foreach(var p in points)
                {
                    v.Add(m.Point(p.x,p.y,p.z));
                    uv.Add(new Vector2(((pigment%4)*32+2+Mathf.Repeat(p.x*3.1f+.5f,1)*28)/128,
                        ((pigment/4)*32+2+Mathf.Repeat(p.y*3.1f+.5f,1)*28)/128));
                }
                for(int i=1;i<points.Length-1;i++){tri.Add(first);tri.Add(first+i+1);tri.Add(first+i);}
            }
            private void Plate(Mark m,int front,int edge,float w,float h,float near,float far)
            {
                float x=w*.5f,y=h*.5f;
                Vector3[] q={new(-x,-y,near),new(x,-y,near),new(x,y,near),new(-x,y,near)};
                var f=new Vector3[4];
                for(int i=0;i<4;i++){f[i]=q[i];f[i].z=far;}
                DepthFace(m,front,f);
                for(int i=0;i<4;i++){int j=(i+1)%4;DepthFace(m,edge,q[i],q[j],f[j],f[i]);}
            }
            public void Hardware(Mark m,bool socket,int floor)
            {
                Plate(m, floor==3?13:10,12,.285f,.31f,.001f,.014f);
                Plate(m,11,4,.232f,.252f,.014f,.019f);
                foreach(float y in new[]{-.10f,.10f}){Disc(m,1,0,y,.011f,.023f);Stroke(m,12,.025f,.005f,new(-.008f,y),new(.008f,y));}
                if(socket)
                {
                    Disc(m,4,0,0,.072f,.021f);Disc(m,2,0,0,.065f,.023f);
                    Disc(m,9,-.027f,0,.011f,.025f);Disc(m,9,.027f,0,.011f,.025f);
                }
                else
                {
                    Rect(m,4,0,0,.091f,.123f,.023f);Rect(m,3,0,.012f,.070f,.090f,.038f);
                    Rect(m,11,0,-.021f,.070f,.029f,.042f);
                }
            }
            public void Skirt(Mark m,int seed,int floor)
            {
                for(int i=0;i<5;i++)
                {
                    float x=(i-2)*.13f;float y=(i%2==0?-.012f:.012f);
                    Face(m, floor==2?1:11,.002f,new(x-.052f,y),new(x+.027f,y-.010f),
                        new(x+.056f,y+.006f),new(x-.021f,y+.018f));
                    Stroke(m,4,.004f,.009f,new(x-.063f,y-.016f),new(x+.058f,y+.012f));
                }
            }
            public void Finish(Mesh mesh)
            {
                mesh.Clear();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            }
        }
    }
}

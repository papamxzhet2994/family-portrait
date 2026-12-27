"""Bake the static, oriented contact shadows for School I room art.

Reads the same prop recipes and library geometry as the room author. No room,
material or texture assets are rewritten. Re-run after changing prop placements.
Each quad is clipped to the actual playable polygon before export, retaining its
original UV gradient. Native immutable Resources meshes are shared between room
instances, with no runtime mesh allocation or realtime shadow casters.
"""
import argparse
import functools
import json
import math
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
MESH_DIR = PROJECT / 'Assets/_Game/Floors/SchoolI/Resources/SchoolI/Contacts'


def bounds(points):
    return tuple((min(p[i] for p in points), max(p[i] for p in points)) for i in range(3))


def rectclip(poly, loX, loZ, hiX, hiZ):
    for axis, value, sense in ((0,loX,1),(1,loZ,1),(0,hiX,-1),(1,hiZ,-1)):
        if not poly: break
        result=[]
        a=poly[-1]
        for b in poly:
            ai=(a[axis]-value)*sense>=0;bi=(b[axis]-value)*sense>=0
            if ai != bi:
                factor=(value-a[axis])/(b[axis]-a[axis])
                p=tuple(a[k]+(b[k]-a[k])*factor for k in range(4))
                result.append(p)
            if bi: result.append(b)
            a=b
        # Exact boundary points can be emitted twice.
        poly=[]
        for p in result:
            if not poly or math.dist(p[:2],poly[-1][:2])>1e-8:poly.append(p)
        if len(poly)>1 and math.dist(poly[0][:2],poly[-1][:2])<=1e-8:poly.pop()
    return poly


def playable(w,d,cuts):
    xs=sorted({-w/2+.025,w/2-.025,*[q for l,b,r,t in cuts for q in (l,r) if -w/2+.025<q<w/2-.025]})
    zs=sorted({-d/2+.025,d/2-.025,*[q for l,b,r,t in cuts for q in (b,t) if -d/2+.025<q<d/2-.025]})
    return [(l,b,r,t) for l,r in zip(xs,xs[1:]) for b,t in zip(zs,zs[1:])
            if not any(a<(l+r)/2<c and x<(b+t)/2<z for a,x,c,z in cuts)]


def bake(author_dir):
    sys.path.insert(0,str(author_dir))
    import SchoolIAuthor as a
    import SchoolICompositions as c
    import SchoolICompositionPolish as polish
    import SchoolIRoomFormats as formats
    import SchoolIRoomShapes as shapes
    from SchoolILibrary import make_prop

    @functools.lru_cache(maxsize=128)
    def prop_bounds(name):
        model=make_prop(a.StageMesh,name)
        points=[v[:3] for faces in model.by_material.values() for f in faces for v in f]
        full=bounds(points);bottom,top=full[1]
        low=bounds([p for p in points if p[1]<=bottom+min(.19,(top-bottom)*.27)+1e-6])
        return full,low

    original=a.StageMesh.prop

    def record(self,name,x,z,y=0,yaw=0,scale=1,solid=False):
        result=original(self,name,x,z,y,yaw,scale,solid)
        full,low=prop_bounds(name)
        bottom=y+full[1][0]*scale
        height=(full[1][1]-full[1][0])*scale
        width=(low[0][1]-low[0][0])*scale
        depth=(low[2][1]-low[2][0])*scale
        # Only materially grounded, solid-looking silhouettes. No tabletop
        # books, hanging radios/lamps, wall posters, or flat rugs.
        if bottom<-.055 or bottom>.115 or height<.23 or width<.17 or depth<.15:
            return result
        ca,sa=math.cos(math.radians(yaw)),math.sin(math.radians(yaw))
        ox=(low[0][0]+low[0][1])*.5*scale;oz=(low[2][0]+low[2][1])*.5*scale
        if not hasattr(self,'contacts'): self.contacts=[]
        # Small skirt, not a directional fake cast shadow. The real rig casts
        # the long shadows; this only restores soft local grounding.
        pad=.11+min(.10,.055*height)
        self.contacts.append((name,x+ca*ox+sa*oz,z-sa*ox+ca*oz,width*.5+pad,depth*.5+pad,ca,sa,bool(solid)))
        return result

    a.StageMesh.prop=record

    def base(room,i):
        m=a.StageMesh()
        panel,*_=a.PROFILES[a.ROOM_PROFILE[room]]
        a.wall_details(m,i,panel);a.finish(m,room)
        polish.finishes(m,room,a.ROOM_PROFILE[room])
        c.build(room,m.prop,lambda *args:a.lane_inlay(m,*args),lambda *args:a.architecture(m,*args))
        polish.stage(m,room)
        return m

    def emit(id,m,w,d,cuts):
        contacts=getattr(m,'contacts',[])
        # Ground the broad fixed stair / dais as well as props; exclude decorative
        # doors/partitions, already visually in contact with an adjacent wall.
        for name,(x,y,z),(W,H,D) in m.colliders+m.fixture_colliders:
            if name.startswith('School prop') or 'door' in name.lower() or 'partition' in name.lower() or 'grille' in name.lower():continue
            if y-H/2>.115 or min(W,D)<.26 or max(W,D)>4.4 or H<.19:continue
            contacts.append((name,x,z,W/2+.14,D/2+.14,1.,0.,True))
        shallow=[]
        for faces in m.by_material.values():
            for f in faces:
                if any(v[4]<.98 for v in f): continue
                X,Y,Z=bounds([v[:3] for v in f])
                if Y[1]-Y[0]>.0001 or not 0<=Y[1]<=.09 or (X[1]-X[0])*(Z[1]-Z[0])<.025:continue
                shallow.append((X[0],Z[0],X[1],Z[1],Y[1]))
        regions=playable(w,d,cuts);vertices=[];uv=[];indices=[];stamp_count=0;non_solid=0;max_y=0
        for name,x,z,hx,hz,ca,sa,solid in contacts:
            # Clockwise in X/Z so triangles face upward in Unity.
            raw=[(x+ca*u*hx+sa*v*hz,z-sa*u*hx+ca*v*hz,u,v) for u,v in ((-1,-1),(-1,1),(1,1),(1,-1))]
            l,b=min(p[0] for p in raw),min(p[1] for p in raw)
            r,t=max(p[0] for p in raw),max(p[1] for p in raw)
            lift=max([0.0]+[y for A,B,C,D,y in shallow if min(r,C)>max(l,A) and min(t,D)>max(b,B)])+.008
            max_y=max(max_y,lift);fragments=0
            for region in regions:
                poly=rectclip(raw,*region)
                if len(poly)<3:continue
                area=abs(sum(poly[i][0]*poly[(i+1)%len(poly)][1]-poly[(i+1)%len(poly)][0]*poly[i][1] for i in range(len(poly))))*.5
                if area<.00005:continue
                start=len(vertices)//3
                for X,Z,U,V in poly:
                    assert abs(X)<=w/2+1e-6 and abs(Z)<=d/2+1e-6
                    assert not any(A+1e-6<X<C-1e-6 and B+1e-6<Z<D-1e-6 for A,B,C,D in cuts)
                    vertices.extend((round(X,5),round(lift,5),round(Z,5)));uv.extend((round(U,5),round(V,5)))
                for k in range(1,len(poly)-1):indices.extend((start,start+k,start+k+1))
                fragments+=1
            if fragments:
                stamp_count+=1;non_solid+=not solid
        assert stamp_count and len(vertices)//3<2048 and len(indices)//3<1024, (id,stamp_count)
        return dict(id=id,positions=vertices,uv=uv,indices=indices,stampCount=stamp_count,
                    nonSolidCount=non_solid,maxLift=round(max_y,5))

    result=[]
    try:
        for i,(room,*_) in enumerate(a.ROOMS):
            result.append(emit('school1-'+room,base(room,i),16,12,()))
        for room,(w,d) in formats.FORMATS.items():
            result.append(emit('school1-'+room+'-format',formats.build(room),w,d,()))
        for room,cuts in shapes.CUTOUTS.items():
            result.append(emit('school1-'+room+'-shape',shapes.build(room),16,12,cuts))
    finally: a.StageMesh.prop=original
    assert len(result)==40 and len({r['id'] for r in result})==40
    return dict(rooms=result)


def write_meshes(data, mesh_dir):
    import SchoolIAuthor as a
    old_root=a.ROOT
    # Use the existing native Mesh serializer, with an explicit destination;
    # all author data and the mesh template remain read-only.
    a.ROOT=mesh_dir.resolve().parents[2]
    try:
        for entry in data['rooms']:
            m=a.StageMesh()
            row=[(*entry['positions'][i*3:i*3+3],0.,1.,0.,*entry['uv'][i*2:i*2+2])
                 for i in range(len(entry['positions'])//3)]
            m.by_material={'contact':[tuple(row[k] for k in entry['indices'][i:i+3])
                                      for i in range(0,len(entry['indices']),3)]}
            asset=(mesh_dir/(entry['id']+'.asset')).resolve()
            m.save(asset.relative_to(a.ROOT).as_posix())
        a.folder_meta(mesh_dir.resolve())
    finally: a.ROOT=old_root


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--author-dir',type=Path,default=HERE)
    parser.add_argument('--mesh-dir',type=Path,default=MESH_DIR)
    parser.add_argument('--audit-json',type=Path)
    options=parser.parse_args()
    data=bake(options.author_dir)
    write_meshes(data,options.mesh_dir)
    if options.audit_json:
        options.audit_json.parent.mkdir(parents=True,exist_ok=True)
        options.audit_json.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    rooms=data['rooms']
    print(json.dumps(dict(rooms=len(rooms),stamps=sum(r['stampCount'] for r in rooms),
        nonSolid=sum(r['nonSolidCount'] for r in rooms), maxStamps=max(r['stampCount'] for r in rooms),
        maxVertices=max(len(r['positions'])//3 for r in rooms),
        maxTriangles=max(len(r['indices'])//3 for r in rooms),maxLift=max(r['maxLift'] for r in rooms)),indent=2))


if __name__=='__main__':main()

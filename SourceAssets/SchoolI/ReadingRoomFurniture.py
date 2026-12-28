"""Reading-room composition, version 2 (room-local, separate static native mesh).

Three tall filled shelving units with individual volumes and one fallen original
chair. Keeps the base baked room mesh byte-for-byte unchanged, preserving all
previous lighting/floor work. Separate append-only collider nodes. Run against
the actual room prefabs in a staging checkout, never over the user's worktree.

python ReadingRoomFurniture.py --source-root <authoring checkout> \
    --room-root <staging checkout> --out <new output directory>
"""
from pathlib import Path
import argparse
import math
import random
import re
import sys

ROOMS = ("reading-room", "reading-room-shape")
REL = Path("Assets/_Game/Floors/SchoolI")
ROOT_GO = 35000
ROOT_TR = 35001
ROOT_FILTER = 35002
ROOT_RENDER = 35003
COLLIDER_BASE = 35010

def docs(text):
    starts=list(re.finditer(r"(?m)^--- !u!\d+ &(-?\d+)(?: stripped)?\n",text))
    return {int(m[1]):text[m.start():starts[i+1].start() if i+1<len(starts) else len(text)] for i,m in enumerate(starts)}

def range3(text,key):
    return tuple(map(float,re.search(key+r": \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}",text).groups()))

def legacy_bodies(document):
    for k,d in document.items():
        if not d.startswith(f"--- !u!65 &{k}\n"): continue
        go=int(re.search(r"m_GameObject: \{fileID: (\d+)\}",d)[1])
        tr=int(re.search(r"component: \{fileID: (\d+)\}",document[go])[1])
        yield (range3(document[tr],"m_LocalPosition"),range3(d,"m_Size"))

def intersects(a,b,margin=.015):
    p,s=a; q,t=b
    return all(abs(p[k]-q[k])<(s[k]+t[k])*.5+margin for k in (0,2))

def bookcase(mesh,x,z,h,seed):
    # All shelf backs face north (+Z); book spines face the gameplay camera
    # looking into the deep wall. Frame is real solid wood with five tiers.
    rng=random.Random(seed)
    width=1.19
    depth=.45
    def box(mat, X,Y,Z,W,H,D,yaw=0):
        mesh.box(mat,x+X,.034+Y,z+Z,W,H,D,yaw)
    box("varnish",0,h*.5,.204,width-.08,h-.065,.040)
    for s in (-1,1):
        box("wood",s*(width-.075)*.5,h*.5,0,.075,h,depth)
        box("varnish",s*(width-.12)*.5,h*.5,-.211,.045,h-.11,.034)
    box("varnish",0,.064,0,width-.13,.128,depth-.04)
    box("wood",0,h-.039,0,width+.055,.078,depth+.025)
    levels=[.18,.60,1.05,1.47,1.91]
    # At least 3.5 tiers contain individual paper blocks, spine coverings and
    # occasional faint call-number labels. Tops vary; no single texture plane.
    palette=("blue","fabric","brick","mint","varnish","rustRed")
    for j,y in enumerate(levels):
        box("wood",0,y+.021,0,width-.13,.042,depth-.035)
        box("varnish",0,y+.023,-.219,width-.13,.055,.038)
        b_x=-.49+rng.uniform(.012,.065)
        count=0
        while b_x<.43:
            bw=rng.uniform(.060,.112)
            if b_x+bw>.49:break
            bh=rng.uniform(.23,.345)
            bd=rng.uniform(.255,.34)
            bx=b_x+bw*.5
            bz=-.202+bd/2+rng.uniform(0,.026)
            by=y+.044+bh*.5
            mat=rng.choice(palette)
            # Page block, cloth/leather front/back covers, spine.
            box("paper",bx,by,bz,bw-.014,bh-.018,bd-.027)
            box(mat,bx,by,bz-bd*.5+.011,bw,bh,.022)
            for s in (-1,1): box(mat,bx+s*(bw-.006)*.5,by,bz,.006,bh,bd)
            if (j+count+seed)%3==0:
                box("paper",bx,by-bh*.32,bz-bd*.5-.0015,bw*.58,.023,.003)
            count+=1
            b_x+=bw+rng.uniform(.009,.025)
            if count==4 and (j+seed)%3==0:b_x+=rng.uniform(.10,.15)
        assert count>=5
    # A thin cabinet identity strip, no text/branding or emissive decoration.
    box("paper",.40,h-.100,-.239,.16,.032,.006)
    mesh.solid("Reading annex: tall filled shelf",x,.034+h*.5,z,width+.06,h+.07,depth+.03)

def fallen(mesh,x,z,yaw):
    from SchoolILibrary import make_prop
    model=make_prop(type(mesh),"pupil-chair")
    # Side-fallen, not face-down: keep the seat and curved plywood back
    # separated in the 52-degree overhead view.  A 67-degree side roll
    # with a 10-degree backward cant shows the bent leg frames and empty
    # seat face in silhouette; exact mesh bounds solve ground contact.
    a=math.radians(yaw); c,s=math.cos(a),math.sin(a)
    b=math.radians(67); cr,sr=math.cos(b),math.sin(b)
    d=math.radians(-10); cp,sp=math.cos(d),math.sin(d)
    scale=1.08
    def turn(p):
        X,Y,Z=p
        # Roll about the chair's depth axis, backward cant, then yaw.
        u,v,w=cr*X-sr*Y,sr*X+cr*Y,Z
        v,w=cp*v-sp*w,sp*v+cp*w
        return (c*u+s*w,v,-s*u+c*w)
    def position(p):return tuple(q*scale for q in turn(p))
    all_points=[position(v[:3]) for faces in model.by_material.values() for f in faces for v in f]
    lo=[min(p[k] for p in all_points) for k in range(3)]
    hi=[max(p[k] for p in all_points) for k in range(3)]
    dx=x-(lo[0]+hi[0])*.5; dy=.036-lo[1]; dz=z-(lo[2]+hi[2])*.5
    for mat,faces in model.by_material.items():
        dest=mesh.by_material.setdefault(mat,[])
        for f in faces:
            dest.append([(*(q+t for q,t in zip(position(v[:3]),(dx,dy,dz))),*turn(v[3:6]),*v[6:]) for v in f])
    size=tuple(hi[k]-lo[k] for k in range(3))
    mesh.solid("Reading annex: fallen chair",x,.036+size[1]*.5,z,*size)

def anatomy(a,room):
    m=a.StageMesh()
    shaped=room.endswith("-shape")
    # No additions in the cut-out NW wing. Northern back wall clear of
    # the doorway axis and the existing warm east desk.
    x_left=-2.83 if shaped else -4.95
    for i,(x,h) in enumerate(((x_left,2.50),(2.66,2.39),(4.05,2.53))):
        bookcase(m,x,5.25,h,37+i+int(shaped)*83)
    # Piles are low decoration on the shelf apron, not extra obstacles.
    m.prop("stacked-books",x_left-.38,4.82,y=.034,yaw=-19,scale=1.08)
    m.prop("stacked-books",x_left+.30,4.83,y=.034,yaw=13,scale=1.16)
    m.prop("stacked-books",2.57,4.81,y=.034,yaw=8,scale=1.21)
    # A dropped book accent offset, never in the movement cross.
    m.prop("textbook",3.00,4.69,y=.036,yaw=-31,scale=1.09)
    fallen(m,x_left,3.98,33)
    return m

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-root",required=True,type=Path)
    parser.add_argument("--room-root",required=True,type=Path)
    parser.add_argument("--out",required=True,type=Path)
    args=parser.parse_args()
    source=args.source_root.resolve(); roomroot=args.room_root.resolve()
    out=args.out.resolve()
    assert out!=source and out!=roomroot
    sys.path.insert(0,str(source/"SourceAssets/SchoolI"))
    import SchoolIAuthor as a
    from SchoolIMeshIndex import decode_native_mesh
    from SchoolIRoomShapes import overlaps
    def write(path,data,kind,file_id=None):
        target=out/REL/path
        target.parent.mkdir(parents=True,exist_ok=True)
        target.write_text(data,encoding="utf-8",newline="\n")
        meta=f"fileFormatVersion: 2\nguid: {a.guid(path)}\n{kind}:\n  externalObjects: {{}}\n"
        if file_id is not None:meta+=f"  mainObjectFileID: {file_id}\n"
        target.with_name(target.name+".meta").write_text(meta,encoding="utf-8",newline="\n")
    a.write=write
    for room in ROOMS:
        name="school1-"+room
        p=REL/"Rooms"/(name+".prefab")
        old=(roomroot/p).read_text(encoding="utf-8")
        original=docs(old)
        # Re-running in a staging checkout with an existing annex removes
        # only our reserved append-only documents and exact child links.
        if ROOT_GO in original:
            prior_ids=set(range(ROOT_GO,ROOT_RENDER+1))|set(range(COLLIDER_BASE,COLLIDER_BASE+12))
            assert prior_ids <= original.keys() and "Reading annex furniture" in original[ROOT_GO]
            previous_children=[ROOT_TR]+[COLLIDER_BASE+1+i*3 for i in range(4)]
            for child in previous_children:
                link=f"  - {{fileID: {child}}}\n"
                assert link in original[10002]
                old=old.replace(link,"",1)
            for k in sorted(prior_ids):old=old.replace(original[k],"",1)
            original=docs(old)
        m=anatomy(a,room)
        art="Art/"+name+"-annex.asset"
        assert not any(k in original for k in range(ROOT_GO,35040))
        # Verify all blocking furniture bodies are on the real floor and
        # exclusively outside a four-metre wide open movement cross.
        new_bodies=[(pos,size) for _,pos,size in m.colliders]
        assert len(new_bodies)==4
        for i,(pos,size) in enumerate(new_bodies):
            x,y,z=pos
            assert abs(x)-size[0]*.5>2.0 and z-size[2]*.5>3.1
            assert abs(x)+size[0]*.5<7.5 and z+size[2]*.5<5.70
            assert y+size[1]*.5<2.8
            if room.endswith("-shape"):assert not overlaps("reading-room",x,z,size[0],size[2],.02)
            assert not any(intersects((pos,size),b) for b in legacy_bodies(original)),(room,pos,size)
            assert not any(intersects((pos,size),b) for b in new_bodies[:i]),(room,pos,size)
        m.save(art)
        native=decode_native_mesh((out/REL/art).read_text())
        previous=decode_native_mesh((roomroot/REL/"Art"/(name+".asset")).read_text())
        assert (len(native.indices)+len(previous.indices))//3<45000
        assert len(native.submeshes)+len(previous.submeshes)<=36
        # Every authored triangle is kept; independent material binding avoids
        # replacing the recently polished base mesh.
        ids=[COLLIDER_BASE+i*3 for i in range(len(m.colliders))]
        extra=a.node("Reading annex furniture",ROOT_GO,ROOT_TR,10002,
            components=(ROOT_FILTER,ROOT_RENDER),layer=9)
        extra+=a.mesh_renderer(ROOT_GO,ROOT_FILTER,ROOT_RENDER,art,m.by_material)
        for i,(label,pos,size) in enumerate(m.colliders):
            go=ids[i]
            extra+=a.node(label,go,go+1,10002,components=(go+2,),pos=pos,layer=8)
            extra+=a.collider(go,go+2,size)
        new_root=original[10002].replace("  m_Father: ", "".join(
            f"  - {{fileID: {child}}}\n" for child in [ROOT_TR]+[go+1 for go in ids])+"  m_Father: ",1)
        result=old.replace(original[10002],new_root)+extra
        after=docs(result)
        assert all(after[k]==v for k,v in original.items() if k!=10002)
        assert len(after)-len(original)==4+12
        dest=out/p;dest.parent.mkdir(parents=True,exist_ok=True);dest.write_text(result,encoding="utf-8",newline="\n")
        print(name, "3 shelves, 3 book stacks, dropped book, fallen chair;",native.vertex_count,
            "vertices;",len(native.indices)//3,"new triangles;",len(native.submeshes),"materials;",
            "4 audited colliders; all previous documents unchanged except root child references.")
if __name__=="__main__":main()

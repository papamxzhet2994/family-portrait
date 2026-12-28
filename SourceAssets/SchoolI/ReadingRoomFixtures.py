"""Room-specific reading practicals: reuse original desk-lamp model, replace
the rectangular placeholder rug with an irregular worn woven runner.

Exact mesh audit proves the last felt box is the sole removed geometry, every
other expanded triangle stream unchanged. New low-cost non-colliding fixtures
are separate native meshes, preserving the already-approved annex and lights.
The notched version had no old rug, so receives only the desk lamp.

python ReadingRoomFixtures.py --source-root <authoring checkout> \
    --room-root <staging checkout> --out <new output directory>
"""
from pathlib import Path
import argparse
import math
import random
import re
import struct
import sys
import zlib

REL=Path("Assets/_Game/Floors/SchoolI")
ROOMS=("school1-reading-room","school1-reading-room-shape")
LAMP_ID=35100
RUG_ID=35104
RUG_MAT="readingRoomRug"
RUG_ART="Art/reading-room-woven-rug.asset"
LAMP_ART="Art/reading-room-desk-lamp.asset"

def documents(text):
    starts=list(re.finditer(r"(?m)^--- !u!\d+ &(-?\d+)(?: stripped)?\n",text))
    return {int(m[1]):text[m.start():starts[i+1].start() if i+1<len(starts) else len(text)] for i,m in enumerate(starts)}

def png_rgb(width,height,data):
    def chunk(tag,raw):
        return struct.pack(">I",len(raw))+tag+raw+struct.pack(">I",zlib.crc32(tag+raw)&0xffffffff)
    rows=b"".join(b"\0"+data[i*width*3:(i+1)*width*3] for i in range(height))
    return b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">2I5B",width,height,8,2,0,0,0))+chunk(b"IDAT",zlib.compress(rows,9))+chunk(b"IEND",b"")

def textile():
    """Quiet faded wool/linen jacquard. One metre-scale border design and
    fine thread mottling, no contrasting grid or high contrast central symbols."""
    n,m=512,288
    rng=random.Random(2749)
    grid=[[rng.uniform(-1,1) for _ in range(13)] for _ in range(9)]
    output=bytearray()
    for j in range(m):
        v=j/(m-1)
        for i in range(n):
            u=i/(n-1)
            x,z=u*3.90,v*2.08
            d=min(x,3.90-x,z,2.08-z)
            # Uneven faded, almost misregistered dye lines from the weave.
            d+=.003*math.sin(11*i+.2*j)+.007*math.sin(31*u+24*v)+.003*math.cos(61*u-13*v)
            if d<.040:col=(74,71,62)
            elif d<.082:col=(113,100,81)
            elif d<.182:col=(99,73,65)
            elif d<.210:col=(134,119,92)
            elif d<.246:col=(79,87,79)
            else:
                col=(83,92,87)
            # Very faint small border diamonds, not a crisp decorative decal.
            if .088<d<.176:
                along=x if min(z,2.08-z)<min(x,3.90-x) else z
                motif=abs((along/.17)%1-.5)+abs((d-.132)/.09)
                if motif<.47:col=(121,101,83)
            # Off-centre worn walk path softens the old pigment and pile.
            gx,gy=u*11.999,v*7.999
            ix,iy=int(gx),int(gy)
            fx,fy=gx-ix,gy-iy
            noise=(grid[iy][ix]*(1-fx)+grid[iy][ix+1]*fx)*(1-fy)+(grid[iy+1][ix]*(1-fx)+grid[iy+1][ix+1]*fx)*fy
            wear=min(.69,max(0,.35*math.exp(-((u-.24)**2/.033+(v-.57)**2/.11))+.28*math.exp(-((u-.73)**2/.022+(v-.30)**2/.06))+.17*noise))
            if d<.055:wear+=.14
            worn=(120,113,97)
            # Alternating strands and irregular pile compression in the albedo;
            # fine enough to be softened by the existing native floor shader.
            yarn=1.5*math.sin(i*math.pi)+2.6*math.cos(j*2.72+i*.07)+1.4*math.cos(i*3.14+j*.13)+rng.uniform(-3.2,3.2)
            nap=4.2*noise+yarn
            output.extend(max(0,min(255,round(c*(1-wear)+w*wear+nap))) for c,w in zip(col,worn))
    return png_rgb(n,m,output)

def fresh_rug(a):
    mesh=a.StageMesh()
    rng=random.Random(7615)
    X,Z=1.895,1.015
    cz=-2.41
    nx,nz=40,24
    left=[-.022+rng.uniform(-.021,.021) for _ in range(nz+1)]
    right=[-.017+rng.uniform(-.025,.025) for _ in range(nz+1)]
    south=[-.018+rng.uniform(-.021,.021) for _ in range(nx+1)]
    north=[-.017+rng.uniform(-.021,.021) for _ in range(nx+1)]
    pts={}
    for j in range(nz+1):
        v=j/nz
        for i in range(nx+1):
            u=i/nx
            bendX=left[j]*(1-u)-right[j]*u
            bendZ=south[i]*(1-v)-north[i]*v
            x=-X+2*X*u+bendX
            z=cz-Z+2*Z*v+bendZ
            # Rounded, worn corners and softened cloth lips.
            if i in (0,nx) and j in (0,nz):
                x+=(.048 if i==0 else -.048);z+=(.040 if j==0 else -.040)
            edge=min(i,nx-i,j,nz-j)==0
            h=.047+(0 if edge else .004)+.0015*math.sin(i*.62+j*.44)+.001*math.cos(i*.29-j*.35)
            pts[i,j]=(x,h,z)
    def uv(p):return ((p[0]+1.95)/3.90,(p[2]-cz+1.04)/2.08)
    for j in range(nz):
        for i in range(nx):
            vs=(pts[i,j],pts[i,j+1],pts[i+1,j+1],pts[i+1,j])
            mesh.quad(RUG_MAT,vs,tuple(uv(p) for p in vs))
    border=[pts[i,0] for i in range(nx+1)]+[pts[nx,j] for j in range(1,nz+1)]+[pts[i,nz] for i in range(nx-1,-1,-1)]+[pts[0,j] for j in range(nz-1,0,-1)]
    for i,p in enumerate(border):
        q=border[(i+1)%len(border)]
        # Tiny turned edge, no levitating sheet or intersecting surface.
        b=(p[0],.033,p[2]);c=(q[0],.033,q[2])
        mesh.quad(RUG_MAT,(p,q,c,b),(uv(p),uv(q),uv(q),uv(p)))
    # Short irregular tufts at the woven ends along X. Each a small actual
    # tapering ribbon, tinted by the same cloth texture (no transparent plane).
    for side in (-1,1):
        for j in range(1,nz):
            p=pts[nx if side>0 else 0,j]
            for k in range(2 if j%3!=0 else 1):
                zz=p[2]+(-.019 if k==0 else .015)+rng.uniform(-.006,.006)
                x=p[0]-side*.006
                width=rng.uniform(.010,.019)
                length=rng.uniform(.035,.114)
                tipx=x+side*length;tipz=zz+rng.uniform(-.018,.018)
                vs=((x,.043,zz-width/2),(x,.044,zz+width/2),(tipx,.039,tipz))
                if side<0:vs=vs[::-1]
                # Always outward upward face for overhead rendering.
                mesh.tri(RUG_MAT,vs,tuple(uv(p) for p in vs))
    return mesh

def original_lamp(a):
    # The original school library model already contains the base, switch,
    # bent articulated stand, cone shade and paper diffuser. No new lights.
    # Aim the shade into the existing warm cone; leave existing book stack
    # free, with the entire base physically on the desk in both layouts.
    mesh=a.StageMesh()
    mesh.prop("desk-lamp",4.38,4.17,y=.759,yaw=15,scale=1.25)
    base=[v for f in mesh.by_material["ink"] for v in f]
    points=[v for ss in mesh.by_material.values() for f in ss for v in f]
    assert min(v[0] for v in base)>4.22 and max(v[0] for v in base)<4.54
    assert min(v[2] for v in base)>3.895 and max(v[2] for v in base)<4.465
    assert .758<min(v[1] for v in points)<.761
    assert 1.25<max(v[1] for v in points)<1.32
    # Shape has the nearest books (4.67,4.21,.86 scale). No shared volume.
    assert max(v[0] for v in points)<4.67-.123*.86
    return mesh

def remove_placeholder(a,base,art,pref):
    from SchoolIMeshIndex import decode_native_mesh,ROW
    old=(base/art).read_text(encoding="utf-8")
    n=decode_native_mesh(old)
    materials=re.search(r"(?m)^  m_Materials:\n((?:  - \{[^\n]+\}\n)+)",pref)[1].splitlines()
    assert len(materials)==len(n.submeshes)
    felt=a.MAT_GUIDS["felt"]
    slots=[i for i,line in enumerate(materials) if felt in line]
    if not slots:return old,pref,False
    assert slots==[len(n.submeshes)-1],"felt must be entire final rug submesh"
    slot=slots[0];sub=n.submeshes[slot]
    assert sub.index_count==36 and sub.vertex_count==24
    intended=a.StageMesh();a.lane_inlay(intended,0,-2.41,3.94,2.14,"felt")
    source={ROW.pack(*v) for f in intended.by_material["felt"] for v in f}
    actual={n.vertices[k*ROW.size:(k+1)*ROW.size] for k in range(sub.first_vertex,n.vertex_count)}
    assert source==actual,"original rug did not match exact authoring geometry"
    vb=n.vertices[:sub.first_vertex*ROW.size];indices=n.indices[:sub.first_byte//2]
    ib=struct.pack("<"+"H"*len(indices),*indices)
    begin=list(re.finditer(r"(?m)^  - serializedVersion: 2\n    firstByte:",old))
    assert len(begin)==len(n.submeshes)
    end=old.index("  m_Shapes:",begin[-1].start())
    new=old[:begin[-1].start()]+old[end:]
    new=re.sub(r"(?m)^  m_IndexBuffer: [\da-f]+$","  m_IndexBuffer: "+ib.hex(),new,count=1)
    new=re.sub(r"(?m)^    m_VertexCount: \d+$",f"    m_VertexCount: {len(vb)//ROW.size}",new,count=1)
    new=re.sub(r"(?m)^    m_DataSize: \d+$",f"    m_DataSize: {len(vb)}",new,count=1)
    new=re.sub(r"(?m)^    _typelessdata: [\da-f]+$","    _typelessdata: "+vb.hex(),new,count=1)
    final=decode_native_mesh(new)
    assert final.expanded_submeshes()==n.expanded_submeshes()[:-1]
    result=pref.replace(materials[slot]+"\n","",1)
    assert result!=pref
    print("Removed exact legacy felt box only: 12 triangles, 24 vertices. Every other native triangle bit-identical.")
    return new,result,True

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-root",required=True,type=Path)
    parser.add_argument("--room-root",required=True,type=Path)
    parser.add_argument("--out",required=True,type=Path)
    opt=parser.parse_args()
    base=opt.room_root.resolve();source=opt.source_root.resolve();out=opt.out.resolve()
    assert out!=base and out!=source
    sys.path.insert(0,str(source/"SourceAssets/SchoolI"))
    import SchoolIAuthor as a
    from SchoolIMeshIndex import decode_native_mesh
    def write(path,data,kind,file_id=None):
        target=out/REL/path;target.parent.mkdir(parents=True,exist_ok=True)
        if isinstance(data,bytes):target.write_bytes(data)
        else:target.write_text(data,encoding="utf-8",newline="\n")
        meta=f"fileFormatVersion: 2\nguid: {a.guid(path)}\n{kind}:\n  externalObjects: {{}}\n"
        if file_id is not None:meta+=f"  mainObjectFileID: {file_id}\n"
        target.with_name(target.name+".meta").write_text(meta,encoding="utf-8",newline="\n")
    a.write=write
    material="Materials/"+RUG_MAT+".mat";texture="Materials/"+RUG_MAT+".png"
    a.MAT_GUIDS[RUG_MAT]=a.guid(material)
    tex=out/REL/texture;tex.parent.mkdir(parents=True,exist_ok=True);tex.write_bytes(textile())
    meta=(base/REL/"Materials/felt.png.meta").read_text()
    meta=re.sub(r"(?m)^guid: \w+$","guid: "+a.guid(texture),meta,count=1)
    meta=re.sub(r"(?m)^(    wrap[UV]: )0$",r"\g<1>1",meta)
    tex.with_name(tex.name+".meta").write_text(meta,encoding="utf-8",newline="\n")
    original=(base/REL/"Materials/felt.mat").read_text()
    material_doc=original.replace("  m_Name: felt","  m_Name: "+RUG_MAT).replace(a.guid("Materials/felt.png"),a.guid(texture))
    material_doc=re.sub(r"(?m)^    - _Smoothness: .*","    - _Smoothness: 0.32",material_doc)
    material_doc=re.sub(r"(?m)^    - _BumpScale: .*","    - _BumpScale: 3.2",material_doc)
    write(material,material_doc,"NativeFormatImporter",2100000)
    rug=fresh_rug(a);rug.save(RUG_ART)
    lamp=original_lamp(a);lamp.save(LAMP_ART)
    for path in (RUG_ART,LAMP_ART):
        n=decode_native_mesh((out/REL/path).read_text())
        print(path,n.vertex_count,len(n.indices)//3,"triangles",len(n.submeshes),"materials")
    for room in ROOMS:
        rel=REL/"Rooms"/(room+".prefab")
        old=(base/rel).read_text(encoding="utf-8")
        ids=[LAMP_ID]+([RUG_ID] if room==ROOMS[0] else [])
        d=documents(old)
        # Re-runnable against a staged room: delete only known earlier fixture
        # documents and their child links, not annex geometry or light docs.
        if LAMP_ID in d:
            for go in ids:
                assert go in d and all(k in d for k in range(go,go+4))
                assert "Reading practical:" in d[go]
                link=f"  - {{fileID: {go+1}}}\n"
                assert link in d[10002]
                old=old.replace(link,"",1)
                for k in range(go,go+4):old=old.replace(d[k],"",1)
        if room==ROOMS[0]:
            art=REL/"Art"/(room+".asset")
            result,old,changed=remove_placeholder(a,base,art,old)
            if changed:
                dest=out/art;dest.parent.mkdir(parents=True,exist_ok=True);dest.write_text(result,encoding="utf-8",newline="\n")
        else:
            assert a.MAT_GUIDS["felt"] not in old
        d=documents(old);assert all(k not in d for go in ids for k in range(go,go+4))
        extra=""
        for go,label,path,m in [(LAMP_ID,"desk lamp",LAMP_ART,lamp)]+([(RUG_ID,"worn woven rug",RUG_ART,rug)] if room==ROOMS[0] else []):
            extra+=a.node("Reading practical: "+label,go,go+1,10002,components=(go+2,go+3),layer=9)
            extra+=a.mesh_renderer(go,go+2,go+3,path,m.by_material)
        root=d[10002].replace("  m_Father: ","".join(f"  - {{fileID: {go+1}}}\n" for go in ids)+"  m_Father: ",1)
        new=old.replace(d[10002],root)+extra
        after=documents(new)
        assert len(after)-len(d)==len(ids)*4
        assert all(after[k]==doc for k,doc in d.items() if k!=10002)
        dest=out/rel;dest.parent.mkdir(parents=True,exist_ok=True);dest.write_text(new,encoding="utf-8",newline="\n")
        print(room,"lamp"+(" and rug" if room==ROOMS[0] else " only (no old rug in shape)")+"; no light or collider added.")
    # Keep the durable authoring plan from bringing back the flat rectangle.
    src=Path("SourceAssets/SchoolI/SchoolICompositions.py")
    old=(source/src).read_text()
    new=old.replace('        if room in ("locked-library", "reading-room"):\n            floor(0,-2.41,3.94,2.14,"felt")',
                    '        # Reading room rug is authored separately in ReadingRoomFixtures.py.\n        if room == "locked-library":\n            floor(0,-2.41,3.94,2.14,"felt")')
    if new!=old:
        dest=out/src;dest.parent.mkdir(parents=True,exist_ok=True);dest.write_text(new,encoding="utf-8",newline="\n")
if __name__=="__main__":main()

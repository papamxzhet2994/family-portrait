"""Small deterministic QA pass for the geometry and exported School catalog."""
from collections import Counter
import hashlib
import math
import re
import struct

from SchoolIAuthor import StageMesh, MATERIALS, ROOMS, ROOT, guid
from SchoolILibrary import dimensions, make_prop, cross, sub


def stats(mesh):
    vertices=triangles=0
    data=hashlib.sha256()
    for material, faces in mesh.by_material.items():
        assert material in MATERIALS, material
        data.update(material.encode())
        for face in faces:
            assert len(face) in (3,4)
            assert all(math.isfinite(x) for v in face for x in v), material
            v0=face[0]
            for i in range(1,len(face)-1):
                area=cross(sub(face[i][:3],v0[:3]),sub(face[i+1][:3],v0[:3]))
                assert sum(x*x for x in area)>1e-14 and sum(a*b for a,b in zip(area,v0[3:6]))<0, (material,face)
            vertices+=len(face)
            triangles+=len(face)-2
            data.update(b''.join(struct.pack('<8f',*v) for v in face))
    return vertices,triangles,data.hexdigest()


def asset_metrics(path):
    s=path.read_text()
    n=int(re.search(r'^    m_VertexCount: (\d+)',s,re.M)[1])
    counts=[int(c) for c in re.findall(r'^    indexCount: (\d+)',s,re.M)]
    block=re.search(r'^  m_IndexBuffer: ([\da-f]+)',s,re.M)[1]
    vertex=re.search(r'^    _typelessdata: ([\da-f]+)',s,re.M)[1]
    assert len(vertex)==n*64 and len(block)==sum(counts)*4 and max(struct.unpack('<'+'H'*sum(counts),bytes.fromhex(block)))<n, path.name
    assert len(counts)>0 and all(c%3==0 for c in counts)
    return n,sum(counts)//3,len(counts)


def validate():
    model_geom=set()
    out=[]
    for name in sorted(dimensions()):
        mesh=make_prop(StageMesh,name)
        n,t,k=stats(mesh)
        lib=ROOT/'Library/Meshes'/f'{name}.asset'
        prefab=ROOT/'Library/Prefabs'/f'{name}.prefab'
        assert asset_metrics(lib)[:2]==(n,t) and guid(lib) in prefab.read_text(), name
        assert k not in model_geom, name
        model_geom.add(k)
        out.append(t)
    assert 60<=len(out)<=80, len(out)
    rooms=[]
    for name,*_ in ROOMS:
        path=ROOT/'Art'/f'school1-{name}.asset'
        n,t,slots=asset_metrics(path)
        assert n<65536 and t<=45000 and slots<=36, (name,n,t,slots)
        rooms.append((name,n,t,slots))
    assert 25<=len(rooms)<=30 and len({hashlib.sha256((ROOT/'Art'/f'school1-{name}.asset').read_bytes()).digest()
                                      for name,*_ in rooms})==len(rooms)

    legacy=(ROOT/'Resources/SchoolI/SchoolIFloorBeforeArt.asset').read_text()
    current=(ROOT/'Resources/SchoolI/SchoolIFloor.asset').read_text()
    get=lambda s: re.findall(r'guid: (\w+)',s.split('  templates:')[1].split('  preferDistinctCombatTemplates:')[0])
    assert len(get(legacy))==17 and len(get(current))==len(rooms) and get(legacy)==get(current)[:17]
    print(f'{len(out)} distinct library meshes, {sum(out)} triangles; {min(out)}–{max(out)} per model')
    print(f'{len(rooms)} room bakes; {min(t for _,_,t,_ in rooms)}–{max(t for _,_,t,_ in rooms)} triangles; '
          f'peak {max(n for _,n,_,_ in rooms)} vertices and {max(s for _,_,_,s in rooms)} material slots')
    print('Highest room costs:', sorted(rooms,key=lambda r:-r[2])[:5])


if __name__=='__main__':
    validate()

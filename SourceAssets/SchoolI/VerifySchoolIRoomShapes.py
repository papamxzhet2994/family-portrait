"""Offline school v3 shape-art verification; runtime shell clip tested separately.
Checks exact shape surface, no void furniture, prefab references, and transit grid.
"""
from collections import deque
from math import hypot,cos,sin,radians,floor
import json,re,struct,subprocess
import SchoolIAuthor as a
from SchoolIRoomShapes import CUTOUTS,build,overlaps,SIZE,shape_field
from SchoolIMeshIndex import decode_native_mesh
from SchoolIValidate import stats
BASE='f7ec6cc8e5a9ecfafb7df9b0fdf961133a591e9e';REPO=a.ROOT.parents[3]
def old(path):return subprocess.check_output(['git','show',BASE+':'+str(path.relative_to(REPO))],cwd=REPO)
def clearance(p,b):
    n,c,s=b;return hypot(max(0,abs(p[0]-c[0])-s[0]/2),max(0,abs(p[2]-c[2])-s[2]/2))
def overlapping(a,b):return min((a[2][k]+b[2][k])/2-abs(a[1][k]-b[1][k]) for k in range(3))
def grid(room,solids):
    # EncounterSpace .48m raster, .63m outside margin, .92m total dilation.
    cells={(x,z):(-7.37+x*.48,-5.37+z*.48) for x in range(31) for z in range(23)}
    return {k:p for k,p in cells.items() if not overlaps(room,*p,.92,.92) and not any(c[1]+s[1]/2>=.17 and c[1]-s[1]/2<=1.42 and abs(p[0]-c[0])<s[0]/2+.46 and abs(p[1]-c[2])<s[2]/2+.46 for _,c,s in solids)}
def near(g,p):return min(g,key=lambda k:(g[k][0]-p[0])**2+(g[k][1]-p[2])**2)
def reach(g,c):
    q=deque([c]);seen={c}
    while q:
        x,z=q.popleft()
        for k in ((x-1,z),(x+1,z),(x,z-1),(x,z+1)):
            if k in g and k not in seen:seen.add(k);q.append(k)
    return seen
results=[];masks=0;minpoint=999.
for room,cutouts in CUTOUTS.items():
    m=build(room);solids=m.colliders+m.fixture_colliders
    fixed=a.ENTRIES+a.SPAWNS+[(0,.025,.33)]
    for i,b in enumerate(solids):
        _,c,s=b;assert not overlaps(room,c[0],c[2],s[0],s[2],.04),(room,b)
        assert all(overlapping(b,other)<=.025 for other in solids[:i]),(room,b)
        v=min(clearance(p,b) for p in fixed);assert v>=.65,(room,b,v);minpoint=min(minpoint,v)
    # All geometry faces including decorative wall returns and furniture lie
    # on occupied cells; no art in missing corners. Check face centroid and
    # vertices to rule out crossing a boundary in a single large face.
    for mat,faces in m.by_material.items():
        for face in faces:
            points=[(v[0],v[2]) for v in face];points.append(tuple(sum(v[k] for v in points)/len(points) for k in range(2)))
            for x,z in points:
                assert not any(l+1e-5<x<r-1e-5 and b+1e-5<z<t-1e-5 for l,b,r,t in cutouts),(room,mat,x,z)
    mat='lino' if room=='workshop' else 'stageWood'
    floor_faces=[f for f in m.by_material[mat] if all(abs(v[1]-.03)<1e-7 and v[4]>.9 for v in f)]
    area=sum((max(v[0] for v in f)-min(v[0] for v in f))*(max(v[2] for v in f)-min(v[2] for v in f)) for f in floor_faces)
    expected=192-sum((r-l)*(t-b) for l,b,r,t in cutouts);assert abs(area-expected)<1e-6,(room,area,expected)
    g=grid(room,solids);seen=reach(g,near(g,(0,0,0)))
    assert len(seen)>=.9*len(g),(room,len(seen),len(g))
    for mask in range(1,16):
        assert all(near(g,p) in seen for i,p in enumerate(a.ENTRIES) if mask&(1<<i)),(room,mask);masks+=1
    assert all(near(g,p) in seen for p in fixed),room
    base=a.ROOT/'Rooms'/f'school1-{room}.prefab';variant=base.with_name(base.stem+'-shape.prefab')
    olddocs=a.documents(base);newdocs=a.documents(variant)
    assert olddocs[18001]==newdocs[18001] and olddocs[18002]==newdocs[18002],room
    legacy=a.ROOT/'Art'/f'school1-{room}.asset';assert base.read_bytes()==old(base) and legacy.read_bytes()==old(legacy),room
    layout=a.ROOT/'Layout'/f'school1-{room}.asset';assert layout.read_text().replace(shape_field(room),'').encode()==old(layout),room
    for i in range(len(solids)):
        go=20000+i*3;assert '  m_Layer: 8\n' in newdocs[go] and '  m_Enabled: 1\n' in newdocs[go+2] and '  m_IsTrigger: 0\n' in newdocs[go+2]
    n,t,_=stats(m,True);asset=a.ROOT/'Art'/f'school1-{room}-shape.asset';mesh=decode_native_mesh(asset.read_text());assert n==mesh.vertex_count and t==len(mesh.indices)//3 and n<65536 and t<=45000
    assert len(mesh.submeshes)==len(re.findall(r'fileID: 2100000, guid: (\w+)',newdocs[10006]))
    results.append(dict(room=room,cutouts=cutouts,floor_area_m2=area,vertices=n,triangles=t,material_slots=len(mesh.submeshes),physical_furniture=len(solids),free_cells=len(g),connected_cells=len(seen)))
print(json.dumps(dict(rooms=len(results),door_masks=masks,min_fixed_clearance_m=minpoint,peak_vertices=max(v['vertices'] for v in results),peak_triangles=max(v['triangles'] for v in results),rooms_detail=results),indent=2))

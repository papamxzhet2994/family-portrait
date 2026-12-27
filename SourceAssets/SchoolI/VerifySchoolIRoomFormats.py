"""Offline exact mesh/prefab and EncounterSpace raster audit for eight formats."""
from collections import deque
from math import hypot,cos,sin,radians,floor
import json,re,subprocess
import SchoolIAuthor as a
from SchoolIRoomFormats import FORMATS,SIZE,build
from SchoolIMeshIndex import decode_native_mesh
from SchoolIValidate import stats
BASE='17553497b3ed7cdbbd5c45339eb21f914854e827';REPO=a.ROOT.parents[3]
def old(path):return subprocess.check_output(['git','show',BASE+':'+str(path.relative_to(REPO))],cwd=REPO)
def clearance(p,b):
    n,c,s=b;return hypot(max(0,abs(p[0]-c[0])-s[0]/2),max(0,abs(p[2]-c[2])-s[2]/2))
def overlapping(a,b):return min((a[2][k]+b[2][k])/2-abs(a[1][k]-b[1][k]) for k in range(3))
def grid(w,d,solids):
    # EncounterSpace .48m raster, .63m outside margin, .92m total dilation.
    x0,z0=-w/2+.63,-d/2+.63
    cells={(x,z):(x0+x*.48,z0+z*.48) for x in range(floor(-x0*2/.48)+1) for z in range(floor(-z0*2/.48)+1)}
    return {k:p for k,p in cells.items() if not any(c[1]+s[1]/2>=.17 and c[1]-s[1]/2<=1.42 and abs(p[0]-c[0])<s[0]/2+.46 and abs(p[1]-c[2])<s[2]/2+.46 for _,c,s in solids)}
def near(g,p):return min(g,key=lambda k:(g[k][0]-p[0])**2+(g[k][1]-p[2])**2)
def reach(g,c):
    q=deque([c]);seen={c}
    while q:
        x,z=q.popleft()
        for k in [(x-1,z),(x+1,z),(x,z-1),(x,z+1)]:
            if k in g and k not in seen:seen.add(k);q.append(k)
    return seen
results=[];masks=0;minpoint=999;orig=a.StageMesh.prop
for room,(w,d) in FORMATS.items():
    placements=[]
    def capture(self,n,x,z,y=0,yaw=0,scale=1,solid=False):
        W,D,H=SIZE[n];c,s=abs(cos(radians(yaw))),abs(sin(radians(yaw)));placements.append((n,(x,y+H*scale/2,z),((W*c+D*s)*scale,H*scale,(W*s+D*c)*scale)))
        orig(self,n,x,z,y,yaw,scale,solid)
    a.StageMesh.prop=capture;m=build(room);a.StageMesh.prop=orig
    for i,b in enumerate(placements):assert all(overlapping(b,c)<=.03 for c in placements[:i]),(room,b)
    solids=m.colliders+m.fixture_colliders
    for i,b in enumerate(solids):assert all(overlapping(b,c)<=.025 for c in solids[:i]),(room,b)
    entries=[(0,.03,d/2-1.35),(w/2-1.35,.03,0),(0,.03,-d/2+1.35),(-w/2+1.35,.03,0)]
    fixed=entries+[(0,0,0),(0,.025,.33*d/12)]
    if room=='assembly-hall':fixed += [(-1.85*w/16,.025,-.95*d/12),(0,0,3.25),(5.38,0,3.68)]
    elif room=='supply-trunk':fixed += [(0,0,2.47*d/12)]
    else:fixed += [(x*w/16,y,z*d/12) for x,y,z in a.SPAWNS]
    for b in solids:
        _,c,s=b
        assert abs(c[0])+s[0]/2<=w/2 and abs(c[2])+s[2]/2<=d/2,(room,b)
        assert abs(c[0])-s[0]/2>=1.0 and abs(c[2])-s[2]/2>=1.0,(room,b)
        v=min(clearance(p,b) for p in fixed);assert v>=.65,(room,b,v);minpoint=min(minpoint,v)
    g=grid(w,d,solids);seen=reach(g,near(g,(0,0,0)))
    assert len(seen)>=.9*len(g),(room,len(seen),len(g))
    for mask in range(1,16):
        assert all(near(g,p) in seen for i,p in enumerate(entries) if mask&(1<<i)),(room,mask);masks+=1
    assert all(near(g,p) in seen for p in fixed),(room,'fixed disconnected')
    base=a.ROOT/'Rooms'/f'school1-{room}.prefab';variant=base.with_name(base.stem+'-format.prefab')
    origdocs=a.documents(base);newdocs=a.documents(variant)
    assert origdocs[18001]==newdocs[18001] and origdocs[18002]==newdocs[18002],room
    legacy_art=a.ROOT/'Art'/f'school1-{room}.asset';assert base.read_bytes()==old(base) and legacy_art.read_bytes()==old(legacy_art),room
    if room=='assembly-hall':assert origdocs[a.BOSS_ORIGIN]==newdocs[a.BOSS_ORIGIN],room
    if room=='supply-trunk':assert 'm_LocalPosition: '+a.vec((0,0,2.47*d/12)) in newdocs[30002],room
    for i in range(len(solids)):
        go=20000+i*3;assert '  m_Layer: 8\n' in newdocs[go] and '  m_Enabled: 1\n' in newdocs[go+2] and '  m_IsTrigger: 0\n' in newdocs[go+2]
        assert f'{{fileID: {go+1}}}' in newdocs[10002]
    n,t,_=stats(m,True);asset=a.ROOT/'Art'/f'school1-{room}-format.asset';mesh=decode_native_mesh(asset.read_text())
    assert n==mesh.vertex_count and t==len(mesh.indices)//3 and n<65536 and t<=45000
    assert len(mesh.submeshes)==len(re.findall(r'fileID: 2100000, guid: (\w+)',newdocs[10006]))
    results.append(dict(room=room,width=w,depth=d,vertices=n,triangles=t,material_slots=len(mesh.submeshes),props=len(placements),physical_colliders=len(solids),free_cells=len(g),connected_cells=len(seen)))
print(json.dumps(dict(rooms=len(results),door_masks=masks,min_fixed_clearance_m=minpoint,peak_vertices=max(v['vertices'] for v in results),peak_triangles=max(v['triangles'] for v in results),rooms_detail=results),indent=2))

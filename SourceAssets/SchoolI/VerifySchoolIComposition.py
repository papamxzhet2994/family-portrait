"""Offline audit of the published room composition and encounter raster.
Does not claim Unity Play Mode; mirrors the runtime raster for authored furniture
and architecture solids (the unchanged shared shell is validated separately).
"""
from collections import deque
from math import cos,sin,radians,hypot
from pathlib import Path
import json,re,subprocess,sys
import SchoolIAuthor as a
from SchoolICompositions import build
from SchoolICompositionPolish import stage
from SchoolILibrary import dimensions
from SchoolIMeshIndex import decode_native_mesh
from RebakeSchoolIComposition import docs,children,materials
BASE=sys.argv[1] if len(sys.argv)>1 else '28e4575e53e4ef13ed2f02f1e2f2d1bba87461a2'
REPO=a.ROOT.parents[3];SIZE=dimensions()

def gitold(path):return subprocess.check_output(['git','show',BASE+':'+str(path.relative_to(REPO))],cwd=REPO,text=True)
def clearance(p,b):
    n,c,s=b
    return hypot(max(0,abs(p[0]-c[0])-s[0]/2),max(0,abs(p[2]-c[2])-s[2]/2))
def overlap(a,b):
    return min((a[2][k]+b[2][k])/2-abs(a[1][k]-b[1][k]) for k in range(3))
def grid(boxes):
    # FloorSession.EncounterSpace.cs: Step=.48, min=-roomSize/2+.63,
    # filter vertical AABB .17–1.42; expand footprint by .92 total.
    cells={(x,z):(-7.37+x*.48,-5.37+z*.48) for x in range(31) for z in range(23)}
    return {k:p for k,p in cells.items() if not any(
        c[1]+s[1]/2>=.17 and c[1]-s[1]/2<=1.42 and
        abs(p[0]-c[0])<s[0]/2+.46 and abs(p[1]-c[2])<s[2]/2+.46 for _,c,s in boxes)}
def nearest(g,p):return min(g,key=lambda k:(g[k][0]-p[0])**2+(g[k][1]-p[2])**2)
def reach(g,k):
    q=deque([k]);seen={k}
    while q:
        x,z=q.popleft()
        for n in ((x-1,z),(x+1,z),(x,z-1),(x,z+1)):
            if n in g and n not in seen:seen.add(n);q.append(n)
    return seen

masks=0;added=0;wallprops=0;minpoint=999.;minx=999.;minz=999.;maxverts=0;maxtris=0;minfree=999;results=[]
for room,_,kind,*_ in a.ROOMS:
    m=a.StageMesh();oldprops=[];newprops=[];orig=m.prop
    def capture(lst):
        def put(name,x,z,y=0,yaw=0,scale=1,solid=False):
            w,d,h=SIZE[name];c,s=abs(cos(radians(yaw))),abs(sin(radians(yaw)))
            pos=(x,y+h*scale/2,z);size=((w*c+d*s)*scale,h*scale,(w*s+d*c)*scale)
            if lst is newprops:
                assert abs(x)+size[0]/2<=7.79 and abs(z)+size[2]/2<=5.84 and y+size[1]<=3.08,(room,name)
            lst.append((name,pos,size));orig(name,x,z,y,yaw,scale,solid)
        return put
    build(room,capture(oldprops),lambda *args:a.lane_inlay(m,*args),lambda *args:a.architecture(m,*args))
    old=m.colliders+m.fixture_colliders;start=len(m.fixture_colliders)
    m.prop=capture(newprops);stage(m,room);new=m.fixture_colliders[start:];allsolid=old+new
    for i,b in enumerate(newprops):
        assert all(overlap(b,c)<=.03 for c in oldprops+newprops[:i]),(room,b)
    for i,b in enumerate(new):
        assert all(overlap(b,c)<=.03 for c in old+new[:i]),(room,b)
    fixed=list(a.ENTRIES)+([(0,.03,0)] if kind==64 else [])+[(0,.025,.33),(-1.85,.025,-.95)]
    if kind in (2,128):fixed+=a.SPAWNS
    if room=='counter':fixed += [(4.84,0,4.55)]
    if room=='supply-trunk':fixed += [(0,0,2.47)]
    if room=='gym-trial':fixed += [(-.93,0,2.42)]
    if room=='mirror':fixed += [(-2.42,0,1.82)]
    for b in new:
        minpoint=min(minpoint,min(clearance(p,b) for p in fixed))
        assert all(clearance(p,b)>=.65 for p in fixed),(room,b)
    for _,p,s in allsolid:
        minx=min(minx,abs(p[0])-s[0]/2);minz=min(minz,abs(p[2])-s[2]/2)
    gb,ga=grid(old),grid(allsolid);seen=reach(ga,nearest(ga,(0,0,0)))
    assert len(ga)>=.65*len(gb) and len(seen)>=.9*len(ga),(room,len(ga),len(gb),len(seen))
    for mask in ([8] if kind==1 else range(1,16)):
        # Every enabled door point maps to the central connected component.
        for i,p in enumerate(a.ENTRIES):
            if mask & (1<<i):assert nearest(ga,p) in seen,(room,mask,i)
        masks+=1
    p=a.ROOT/'Rooms'/f'school1-{room}.prefab';before,after=docs(gitold(p)),docs(p.read_text());extra=set(after)-set(before)
    assert len(extra)==len(new)*3,(room,len(extra),len(new))
    assert all(after[k]==before[k] for k in before if k not in (10002,10006)),room
    for k in sorted(extra):
        if (k-20000)%3==0:
            assert '  m_Layer: 8\n' in after[k] and '  m_IsActive: 1\n' in after[k]
            assert f'{{fileID: {k+1}}}' in children(after[10002])
            assert '  m_IsTrigger: 0\n' in after[k+2] and '  m_Enabled: 1\n' in after[k+2]
    mesh=decode_native_mesh((a.ROOT/'Art'/f'school1-{room}.asset').read_text());n,t=mesh.vertex_count,len(mesh.indices)//3
    assert len(mesh.submeshes)==len(re.findall(r'fileID: 2100000, guid: (\w+)',materials(after[10006])))
    assert n<65536 and t<=45000
    added+=len(newprops);wallprops+=len(newprops)-len(new);maxverts=max(maxverts,n);maxtris=max(maxtris,t);minfree=min(minfree,len(seen))
    results.append(dict(room=room,added_props=len(newprops),new_solids=len(new),vertices=n,triangles=t,free_before=len(gb),free_after=len(ga),central_connected=len(seen)))
print(json.dumps(dict(rooms=len(results),props_added=added,solids_added=added-wallprops,wall_props=wallprops,masks=masks,min_clearance_new_vs_fixed_points_m=minpoint,min_horizontal_cross_width_m=2*minx,min_transverse_cross_width_m=2*minz,peak_vertices=maxverts,peak_triangles=maxtris,min_connected_cells=minfree,details=results),indent=2))

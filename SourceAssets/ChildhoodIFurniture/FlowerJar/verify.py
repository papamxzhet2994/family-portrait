"""Reimport legacy/new FlowerJar; geometry, exact fit, actual opening and individual blossoms."""
import bpy,bmesh,math,sys
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=Path.cwd();kind='FlowerJar'
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 vs=[o.matrix_world@x.co for x in o.data.vertices];return o,vs,[(min(x[i]for x in vs),max(x[i]for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Household/FlowerJar.fbx')
o,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture/FlowerJar/Model.fbx');m=o.data;m.calc_loop_triangles()
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6,(b,ob)
assert len(m.materials)==1 and m.materials[0].name=='FPR_FlowerJar'
assert min(t.area for t in m.loop_triangles)>1e-12
assert len(m.uv_layers)==1 and all(math.isfinite(x)and 0<=x<=1 for l in m.uv_layers[0].data for x in l.uv)
uv=m.uv_layers[0].data;areas=[]
for t in m.loop_triangles:
 a,b0,c=[uv[i].uv for i in t.loops];areas.append(abs((b0.x-a.x)*(c.y-a.y)-(b0.y-a.y)*(c.x-a.x))/2)
assert min(areas)>1e-12,min(areas)
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.transform(bm,matrix=o.matrix_world,verts=bm.verts[:]);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
assert all(e.is_manifold for e in bm.edges),sum(not e.is_manifold for e in bm.edges)
seen=set();parts=[]
for q in bm.verts:
 if q in seen:continue
 st=[q];ss=set([q])
 while st:
  q0=st.pop()
  for e in q0.link_edges:
   k=e.other_vert(q0)
   if k not in ss:ss.add(k);st.append(k)
 seen|=ss;parts.append(ss)
print(kind,'tris',len(m.loop_triangles),'bounds',b,'legacy',ob,'min triangle area',min(t.area for t in m.loop_triangles),'min UV triangle area',min(areas),'all edges manifold; parts',len(parts))
def box(s):return [(min(v.co[k]for v in s),max(v.co[k]for v in s))for k in range(3)]
vessel=next(s for s in parts if len(s)>1000)
lo=(-.054,-.054,0);hi=(.054,.054,.163)
assert max(abs(a-b)for (a,c),b in zip(box(vessel),lo))<2e-6 and max(abs(c-b)for (a,c),b in zip(box(vessel),hi))<2e-6
print('Vessel old individual envelope preserved',box(vessel))
# Separate vessel BVH; cavity depth and inner normals prove true opening, not an opaque cap.
co=[v.co.copy()for v in vessel];idx={v:i for i,v in enumerate(vessel)};poly=[]
for f in bm.faces:
 if all(v in vessel for v in f.verts):poly.append(tuple(idx[v]for v in f.verts))
tree=BVHTree.FromPolygons(co,poly)
for x,y in [(0,0),(.025,0),(-.025,0),(0,.025),(0,-.025)]:
 p,n,*_=tree.ray_cast(Vector((x,y,.2)),Vector((0,0,-1)),.25);assert p and .009<p.z<.012 and n.z>.98,(x,y,p,n)
print('5 real unobstructed ceramic cavity floor rays')
for x,y in [(0,0),(.03,0),(-.03,0),(0,.03),(0,-.03)]:
 p,*_=tree.ray_cast(Vector((x,y,-.02)),Vector((0,0,1)),.25);assert p and abs(p.z)<2e-6,(x,y,p)
print('5 exact tabletop support rays')
# Each flower is a group of independent manifold closed petals, calyx and pollen disk.
for lo,hi in [((-.0855,-.042,.2405),(-.0385,.006,.2795)),((-.0405,-.002,.3095),(.0065,.046,.3485)),((.0235,-.054,.2685),(.0705,-.006,.3075))]:
 ss=[s for s in parts if all(a>=l-2e-6 and c<=h+2e-6 for (a,c),l,h in zip(box(s),lo,hi))]
 assert len(ss)==14,len(ss)
 allv=set().union(*ss);bb=box(allv)
 assert max(abs(a-b)for (a,c),b in zip(bb,lo))<2e-6 and max(abs(c-b)for (a,c),b in zip(bb,hi))<2e-6,(bb,lo,hi)
 print('Individual original blossom envelope exact',bb,'closed petal/calyx/disc parts',len(ss))
print('PASS')

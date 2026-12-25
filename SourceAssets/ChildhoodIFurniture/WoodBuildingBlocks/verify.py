"""Reimport actual legacy/generated FBX; geometry, fit, supports and ring apertures."""
import bpy,bmesh,sys,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
kind=sys.argv[-1];root=Path.cwd()
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 vs=[o.matrix_world@x.co for x in o.data.vertices];return o,vs,[(min(x[i]for x in vs),max(x[i]for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Toys'/f'{kind}.fbx')
o,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture'/kind/'Model.fbx');m=o.data;m.calc_loop_triangles()
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6
assert len(m.materials)==1 and m.materials[0].name=='FPR_'+kind
assert min(t.area for t in m.loop_triangles)>1e-12
assert len(m.uv_layers)==1
assert all(math.isfinite(x)and 0<=x<=1 for l in m.uv_layers[0].data for x in l.uv)
uv=m.uv_layers[0].data
areas=[]
for t in m.loop_triangles:
 a,b0,c=[uv[i].uv for i in t.loops];areas.append(abs((b0.x-a.x)*(c.y-a.y)-(b0.y-a.y)*(c.x-a.x))/2)
assert min(areas)>1e-12,min(areas)
print('Minimum UV triangle area',min(areas))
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
print(kind,'tris',len(m.loop_triangles),'bounds',b,'legacy',ob,'min triangle area',min(t.area for t in m.loop_triangles),'UV finite; all edges manifold; parts',len(parts))
bv=BVHTree.FromBMesh(bm);base=[]
points=[(.122,-.061),(-.125,.052),(-.015,-.091),(.075,.094)] if kind=='WoodBuildingBlocks' else [(0,0),(.07,0),(-.07,0),(0,.07),(0,-.07)]
for x,y in points:
 q,*_=bv.ray_cast(Vector((x,y,-.02)),Vector((0,0,1)),.15);assert q and abs(q.z)<2e-6,(x,y,q);base.append(q.z)
print('support ray hits',base)
def box(s):
 return [(min(v.co[k]for v in s),max(v.co[k]for v in s))for k in range(3)]
for s in parts:print('Part',len(s),box(s))
if kind=='WoodBuildingBlocks':
 assert len(parts)==5
 target=[((.073,-.105,0),(.171,-.017,.110)),((-.174,.008,0),(-.076,.096,.098)),((-.064,-.135,0),(.034,-.047,.096)),((.026,.05,0),(.124,.138,.086))]
 for lo,hi in target:
  assert any(max(abs(a-b)for (a,c),b in zip(box(s),lo))<2e-6 and max(abs(c-b)for (a,c),b in zip(box(s),hi))<2e-6 for s in parts)
 top,*_=bv.ray_cast(Vector((.122,-.061,.2)),Vector((0,0,-1)),.2)
 assert top and abs(top.z-.163)<.002
else:
 assert len(parts)==6
 rings=sorted([s for s in parts if min(v.co.z for v in s)>.06 and max(v.co.z for v in s)<.26],key=lambda s:min(v.co.z for v in s));assert len(rings)==4
 for s in rings:
  co=[v.co.copy()for v in s];idx={v:i for i,v in enumerate(s)};poly=[]
  for f in bm.faces:
   if all(v in s for v in f.verts):poly.append(tuple(idx[v]for v in f.verts))
  # set order deterministic within same iteration; true center aperture ray misses.
  tree=BVHTree.FromPolygons(co,poly)
  zlo,zhi=box(s)[2];rmin=min(math.hypot(v.x,v.y)for v in co);assert rmin>.035
  for x,y in [(0,0),(.025,0),(-.025,0),(0,.025),(0,-.025)]:assert tree.ray_cast(Vector((x,y,zhi+.04)),Vector((0,0,-1)),.12)[0] is None
  rad=max(v.x for v in co)
  q,*_=tree.ray_cast(Vector(((rad+rmin)/2,0,zhi+.04)),Vector((0,0,-1)),.12);assert q
  print('Bore clear 5 rays; support hit',q.z,'radius',rmin)
print('PASS',kind)

"""Reimport legacy/new sleeve; exact envelope, paper support, opening and record edge."""
import bpy,bmesh,math,sys,re
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=Path.cwd();kind='RecordSleeve'
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 vs=[o.matrix_world@x.co for x in o.data.vertices];return o,vs,[(min(x[i]for x in vs),max(x[i]for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Personal/RecordSleeve.fbx')
o,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture/RecordSleeve/Model.fbx');m=o.data;m.calc_loop_triangles()
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6,(b,ob)
assert len(m.materials)==1 and m.materials[0].name=='FPR_RecordSleeve'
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
assert len(parts)==7,len(parts)
def box(s):return [(min(v.co[k]for v in s),max(v.co[k]for v in s))for k in range(3)]
print(kind,'tris',len(m.loop_triangles),'bounds',b,'legacy',ob,'min triangle area',min(t.area for t in m.loop_triangles),'min UV triangle area',min(areas),'all edges manifold; parts',len(parts))
for s in parts:print('Part bounds',box(s))
# Original large vinyl disk exactly preserves center, exposed protruding edge and thickness.
lo=(-.224,-.136,.006);hi=(.064,.152,.010)
assert any(max(abs(a-b)for (a,c),b in zip(box(s),lo))<2e-6 and max(abs(c-b)for (a,c),b in zip(box(s),hi))<2e-6 for s in parts)
lo=(-.123,-.035,.010);hi=(-.037,.051,.012)
assert any(max(abs(a-b)for (a,c),b in zip(box(s),lo))<2e-6 and max(abs(c-b)for (a,c),b in zip(box(s),hi))<2e-6 for s in parts)
print('Original disk and center label envelopes separately exact')
bv=BVHTree.FromBMesh(bm);rear=[]
for x,y in [(0,0),(.12,.12),(-.12,.12),(.12,-.12),(-.12,-.12)]:
 q,*_=bv.ray_cast(Vector((x,y,-.02)),Vector((0,0,1)),.15);assert q and abs(q.z-.0005)<2e-6,(x,y,q);rear.append(q.z)
print('5 bottom support rays',rear)
# Three mouth rays above record/label pass through real sleeve opening, hitting far seam.
for y in [-.10,0,.10]:
 q,*_=bv.ray_cast(Vector((-.26,y,.013)),Vector((1,0,0)),.45);assert q and q.x>.14,(y,q)
print('3 actual opening rays pass to closed far spine')
# Side ray at original play surface hits real exposed vinyl rather than cardboard.
q,*_=bv.ray_cast(Vector((-.26,.008,.008)),Vector((1,0,0)),.45);assert q and abs(q.x+.224)<2e-6,q
print('Exposed vinyl outer edge contact',q)
# Actual broad top at original max height and existing orientation (both UV axes reversed).
q,*_=bv.ray_cast(Vector((.035,0,.1)),Vector((0,0,-1)),.15);assert q and abs(q.z-.0195)<2e-5,q
print('Original cover plane support and exact thickness preserved; PASS')

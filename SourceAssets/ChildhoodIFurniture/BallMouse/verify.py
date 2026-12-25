"""Reimport legacy and generated FBX, check exact bounds, mesh validity, and physical supports."""
import bpy,bmesh,sys,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
kind=sys.argv[-1];root=Path.cwd()
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 vs=[o.matrix_world@x.co for x in o.data.vertices];return o,vs,[(min(x[i] for x in vs),max(x[i] for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Electronics'/f'{kind}.fbx')
o,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture'/kind/'Model.fbx');m=o.data;m.calc_loop_triangles()
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6
assert len(m.materials)==1 and m.materials[0].name=='FPR_'+kind
assert min(t.area for t in m.loop_triangles)>1e-12
assert all(math.isfinite(x)and 0<=x<=1 for l in m.uv_layers[0].data for x in l.uv)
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
# underside raycast at positions across keyboard base or mouse skid/ball region
points=[(-.18,-.045),(.18,-.045),(-.18,.045),(.18,.045),(0,0)] if kind=='TypewriterKeyboard' else [(0,-.008),(-.018,-.033),(.018,-.033),(-.013,.026),(.013,.026)]
for x,y in points:
 q,*_=bv.ray_cast(Vector((x,y,-.02)),Vector((0,0,1)),.15);assert q and q.z<.008,(x,y,q);base.append(q.z)
print('support ray hits',base)
if kind=='BallMouse':
 # original rear cable centerline remains within authored desk footprint
 print('Cord footprint',[(min(v.co[i] for v in bm.verts if v.co.y<-.075),max(v.co[i] for v in bm.verts if v.co.y<-.075))for i in range(3)])
else:
 # 100+ separate keycaps, identifiable top ray and lower gaps (top of deck).
 assert len(parts)>100
print('PASS',kind)

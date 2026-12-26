"""Reimport legacy/new glasses: exact bounds, supports, manifold rim and actual optical openings."""
import bpy,bmesh,math,sys,re
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=Path.cwd();kind='Eyeglasses'
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
 vs=[o.matrix_world@x.co for o in objects for x in o.data.vertices];return objects,vs,[(min(x[i]for x in vs),max(x[i]for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Personal/Eyeglasses.fbx')
objects,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture/Eyeglasses/Model.fbx')
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6,(b,ob)
assert len(objects)==2
print('AABB',b,'legacy',ob)
trees={};total=0
for o in objects:
 m=o.data;m.calc_loop_triangles();name=m.materials[0].name
 assert len(m.materials)==1 and name in ('FPR_Eyeglasses_Frame','FPR_Eyeglasses_Lens')
 assert min(t.area for t in m.loop_triangles)>1e-12
 assert len(m.uv_layers)==1 and all(math.isfinite(x)and 0<=x<=1 for l in m.uv_layers[0].data for x in l.uv)
 uv=m.uv_layers[0].data;areas=[]
 for t in m.loop_triangles:
  a,b0,c=[uv[i].uv for i in t.loops];areas.append(abs((b0.x-a.x)*(c.y-a.y)-(b0.y-a.y)*(c.x-a.x))/2)
 assert min(areas)>1e-12,(name,min(areas))
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.transform(bm,matrix=o.matrix_world,verts=bm.verts[:]);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
 assert all(e.is_manifold for e in bm.edges),sum(not e.is_manifold for e in bm.edges)
 trees[name.split('_')[-1]]=BVHTree.FromBMesh(bm);total+=len(m.loop_triangles)
 print(name,'tris',len(m.loop_triangles),'min triangle area',min(t.area for t in m.loop_triangles),'min UV triangle area',min(areas),'all edges manifold')
 if name.endswith('_Frame'):
  minz=[min((v.co.z for v in bm.verts if s*v.co.x>.04 and v.co.y<-.05),default=100)for s in (-1,1)]
  assert all(abs(z-ob[2][0])<2e-6 for z in minz),minz
  print('Both actual ear-tip supports',minz)
for cx in (-.052,.052):
 for dx,dy in [(0,0),(.018,0),(-.018,0),(0,.014),(0,-.014)]:
  q=Vector((cx+dx,.03+dy,.08));direction=Vector((0,0,-1))
  assert trees['Frame'].ray_cast(q,direction,.12)[0] is None,(cx,dx,dy)
  p,n,*_=trees['Lens'].ray_cast(q,direction,.12);assert p and .010<p.z<.03 and n.z>.65,(p,n)
print('10 actual sight rays clear of opaque frame and hit only optical lens')
a=(root/'Assets/_Game/Resources/ChildhoodIFurniture/Eyeglasses/FPR_Eyeglasses_Lens.mat').read_text()
for expected in ['_ALPHAPREMULTIPLY_ON','_SURFACE_TYPE_TRANSPARENT','m_CustomRenderQueue: 3000','_ZWrite: 0','_Cull: 2','_SrcBlend: 1','_DstBlend: 10','a: 0.05','SHADOWCASTER','DepthOnly']:
 assert expected in a,expected
print('Lens separate transparent renderer with cull back/no depth writes/shadow pass; total',total,'PASS')

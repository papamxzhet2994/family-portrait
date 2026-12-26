import bpy,bmesh,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path
root=Path.cwd()
def imp(p):
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 bpy.ops.import_scene.fbx(filepath=str(root/p));o=next(o for o in bpy.context.selected_objects if o.type=='MESH')
 v=[o.matrix_world@x.co for x in o.data.vertices];o.data.calc_loop_triangles()
 bounds=[(min(x[k] for x in v),max(x[k] for x in v))for k in range(3)]
 return o,v,bounds
o,v,bounds=imp('Assets/_Game/Resources/ChildhoodIFurniture/EntryRunner/Model.fbx')
t=o.data.loop_triangles;uv=o.data.uv_layers.active;print('mesh',o.name,'tris',len(t),'verts',len(v),'min triangle area',min(a.area for a in t))
assert len(t)==5148 and min(a.area for a in t)>1e-12
print('Bounds',bounds)
print('Materials',[m.name for m in o.data.materials]);assert len(o.data.materials)==1
print('UV corners',len(uv.data));assert len(uv.data)==len(o.data.loops) and all(math.isfinite(x) and 0<=x<=1 for l in uv.data for x in l.uv)
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
print('Boundary',sum(e.is_boundary for e in bm.edges),'nonmanifold',sum(not e.is_manifold for e in bm.edges))
assert all(e.is_manifold for e in bm.edges);bm.free()
b=BVHTree.FromPolygons(v,[tuple(a.vertices) for a in t],all_triangles=True)
old,ov,ob=imp('Assets/_Game/Art/Environment/Stage04/Decoration/EntryRunner.fbx')
ot=old.data.loop_triangles;oldb=BVHTree.FromPolygons(ov,[tuple(a.vertices) for a in ot],all_triangles=True)
err=max(abs(a-b) for p,q in zip(bounds,ob) for a,b in zip(p,q));print('Legacy bound delta',err);assert err<1e-6
def probe(tree,x,y,sgn=-1):
 h,*_=tree.ray_cast(Vector((x,y,.15 if sgn==-1 else -.15)),Vector((0,0,sgn)),.3)
 assert h is not None
 return h.z
# 31 sampled support locations in actual old runner versus reimported new.
tests=[(x,y)for x in [-.20,-.11,0,.11,.20]for y in [-1.17,0,1.17]]
tests +=[(x,y)for x in [-.261,.261]for y in [-.99,0,.99]]
tests +=[(x,y)for x in [-.35,.35]for y in [-.9,0,.9]]
tests +=[(x,y)for x in [-.15,.15]for y in [-1.49,1.49]]
delta=[abs(probe(b,x,y)-probe(oldb,x,y))for x,y in tests]
print('Support sample count',len(delta),'maximum height delta',max(delta))
assert max(delta)<.00025
for x,y in [(0,0),(.20,.75),(-.20,.75),(.20,-.75),(-.20,-.75)]:
 z=probe(b,x,y,1);print('Backing bottom contact',x,y,z);assert abs(z)<1e-6

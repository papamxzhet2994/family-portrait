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
o,v,bounds=imp('Assets/_Game/Resources/ChildhoodIFurniture/ToyDumpTruck/Model.fbx')
t=o.data.loop_triangles;uv=o.data.uv_layers.active;print('mesh',o.name,'tris',len(t),'verts',len(v),'min triangle area',min(a.area for a in t))
assert len(t)==11544 and min(a.area for a in t)>1e-12
print('Bounds',bounds)
print('Materials',[m.name for m in o.data.materials]);assert len(o.data.materials)==2
print('UV corners',len(uv.data));assert len(uv.data)==len(o.data.loops) and all(math.isfinite(x) and 0<=x<=1 for l in uv.data for x in l.uv)
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
print('Boundary',sum(e.is_boundary for e in bm.edges),'nonmanifold',sum(not e.is_manifold for e in bm.edges))
assert all(e.is_manifold for e in bm.edges);bm.free()
b=BVHTree.FromPolygons(v,[tuple(a.vertices) for a in t],all_triangles=True)
for sx in [-1,1]:
 for sy in [-1,1]:
  foot=min(p.z for p in v if sx*p.x>.03 and sy*p.y>.04);print('Foot contact',sx,sy,foot);assert abs(foot-bounds[2][0])<1e-6
# Contact all four actual wheels and vertical interior bed support rays.
def fit(x,y,z):
 return(x*.3005/.306,-.224999979+(y+.2310047299)*.4400000/.4520094544,(z-.0003028539)*.2615/.261197147)
def top(x,y):
 h,*_=b.ray_cast(Vector((*fit(x,y,0)[:2],.4)),Vector((0,0,-1)),.4)
 assert h is not None
 return h.z
# Genuine hollow payload bed, not a closed top: inside floor versus rolled rim.
floor=[top(x,y) for x in [-.065,0,.065] for y in [-.145,-.07,0.008]]
rim=[top(x,-.06) for x in [-.116,.116]]
print('Bed floor',floor,'rolled rim top',rim)
assert max(floor)<min(rim)-.07
old,ov,ob=imp('Assets/_Game/Art/Environment/Stage04/Toys/ToyDumpTruck.fbx')
err=max(abs(a-b) for p,q in zip(bounds,ob) for a,b in zip(p,q));print('Legacy bound delta',err);assert err<1e-6

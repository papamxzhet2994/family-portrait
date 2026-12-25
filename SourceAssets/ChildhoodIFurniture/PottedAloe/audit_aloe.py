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
o,v,bounds=imp('Assets/_Game/Resources/ChildhoodIFurniture/PottedAloe/Model.fbx')
t=o.data.loop_triangles;uv=o.data.uv_layers.active;print('mesh',o.name,'tris',len(t),'verts',len(v),'min triangle area',min(a.area for a in t))
assert len(t)==9744 and min(a.area for a in t)>1e-12
print('Bounds',bounds)
print('Materials',[m.name for m in o.data.materials]);assert len(o.data.materials)==2
print('UV corners',len(uv.data));assert len(uv.data)==len(o.data.loops) and all(math.isfinite(x) and 0<=x<=1 for l in uv.data for x in l.uv)
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
print('Boundary',sum(e.is_boundary for e in bm.edges),'nonmanifold',sum(not e.is_manifold for e in bm.edges))
assert all(e.is_manifold for e in bm.edges);bm.free()
b=BVHTree.FromPolygons(v,[tuple(a.vertices) for a in t],all_triangles=True)
# Ceramic foot remains independently unscaled (base support not distorted).
for x,y in [(0,0),(.04,0),(-.04,0),(0,.04),(0,-.04)]:
 h,*_=b.ray_cast(Vector((x,y,-.1)),Vector((0,0,1)),.25)
 print('Foot support ray',x,y,h.z if h else None)
 assert h is not None and abs(h.z)<1e-6
# Soil is genuinely recessed below the rolled outer rim. Rays start between
# soil and leaves to isolate the ceramic assembly / soil rather than blades.
soil=[];rim=[]
for i in range(12):
 a=2*math.pi*i/12
 h,*_=b.ray_cast(Vector((.068*math.cos(a),.068*math.sin(a),.122)),Vector((0,0,-1)),.04)
 assert h is not None
 soil.append(h.z)
 h,*_=b.ray_cast(Vector((.092*math.cos(a),.092*math.sin(a),.15)),Vector((0,0,-1)),.04)
 assert h is not None;rim.append(h.z)
print('Soil samples',min(soil),max(soil),'rim samples',min(rim),max(rim))
assert max(soil)<min(rim)-.020
old,ov,ob=imp('Assets/_Game/Art/Environment/Stage04/Household/PottedAloe.fbx')
err=max(abs(a-b) for p,q in zip(bounds,ob) for a,b in zip(p,q));print('Legacy bound delta',err);assert err<1e-6

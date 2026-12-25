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
o,v,bounds=imp('Assets/_Game/Resources/ChildhoodIFurniture/DesktopTower/Model.fbx')
t=o.data.loop_triangles;uv=o.data.uv_layers.active;print('mesh',o.name,'tris',len(t),'verts',len(v),'min triangle area',min(a.area for a in t))
assert len(t)==10352 and min(a.area for a in t)>1e-12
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
# Front ray sampled through intake slots and rails, proving depth.
def fit(x,y,z):
 return (x*.213/.216,-.230000004+(y+.2347320467)*.49950008/.504232034,z*.55/.55)
def hit(x,z):
 q=fit(x,.5,z);h,*_=b.ray_cast(Vector(q),Vector((0,-1,0)),.65)
 assert h is not None
 return h.y
holes=[hit(.027,.088+(j+.5)*.0092) for j in range(10)]
rails=[hit(.027,.088+j*.0092) for j in range(11)]
print('Intake rays holes/rails',min(holes),max(holes),min(rails),max(rails))
assert max(holes)<min(rails)-.005
# Full-width horizontal top still supports any overlaid existing artwork.
for x,y in [(0,0),(.07,0),(-.07,0),(0,.17),(0,-.17)]:
 h,*_=b.ray_cast(Vector((x,y,.8)),Vector((0,0,-1)),.5)
 print('Top support',x,y,h.z if h else None)
 assert h is not None and h.z>.544
old,ov,ob=imp('Assets/_Game/Art/Environment/Stage04/Electronics/DesktopTower.fbx')
err=max(abs(a-b) for p,q in zip(bounds,ob) for a,b in zip(p,q));print('Legacy bound delta',err);assert err<1e-6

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
o,v,bounds=imp('Assets/_Game/Resources/ChildhoodIFurniture/WallCalendar/Model.fbx')
t=o.data.loop_triangles;uv=o.data.uv_layers.active;print('mesh',o.name,'tris',len(t),'verts',len(v),'min triangle area',min(a.area for a in t))
assert len(t)==6576 and min(a.area for a in t)>1e-12
print('Bounds',bounds)
print('Materials',[m.name for m in o.data.materials]);assert len(o.data.materials)==2
print('UV corners',len(uv.data));assert len(uv.data)==len(o.data.loops) and all(math.isfinite(x) and 0<=x<=1 for l in uv.data for x in l.uv)
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
print('Boundary',sum(e.is_boundary for e in bm.edges),'nonmanifold',sum(not e.is_manifold for e in bm.edges))
assert all(e.is_manifold for e in bm.edges);bm.free()
b=BVHTree.FromPolygons(v,[tuple(a.vertices) for a in t],all_triangles=True)
# Back plane support preserves old mounting standoff. Front is real paper
# curled toward room; inspect lower corner relative to uncurled opposite edge.
for x,z in [(0,.2),(.09,.07),(-.09,.07),(.09,.32),(-.09,.32)]:
 h,*_=b.ray_cast(Vector((x,-.1,z)),Vector((0,1,0)),.3)
 print('Wall back plane',x,z,h.y if h else None)
 assert h is not None and abs(h.y-.014)<1e-6
def front(x,z):
 h,*_=b.ray_cast(Vector((x,.2,z)),Vector((0,-1,0)),.3)
 assert h is not None
 return h.y
corner=front(-.112,.026);other=front(.112,.026)
print('Curl difference',corner-other,corner,other)
assert corner-other>.006
# Printed front triangles have non-mirrored Cyrillic typography in +Y view.
# At least two front left/right vertices use opposite atlas U and valid V.
uv=o.data.uv_layers.active;frontuv=[]
for p in o.data.polygons:
 if p.normal.y>.65:
  for li in p.loop_indices:
   u,vv=uv.data[li].uv
   if .025<=u<=.625 and .025<=vv<=.975:
    q=o.matrix_world@o.data.vertices[o.data.loops[li].vertex_index].co
    frontuv.append((q.x,q.z,u,vv))
print('Printed UV samples',len(frontuv))
assert len(frontuv)>200
assert max(a[2] for a in frontuv if a[0]<-.115)>.60
assert min(a[2] for a in frontuv if a[0]>.115)<.05
old,ov,ob=imp('Assets/_Game/Art/Environment/Stage04/Decoration/WallCalendar.fbx')
err=max(abs(a-b) for p,q in zip(bounds,ob) for a,b in zip(p,q));print('Legacy bound delta',err);assert err<1e-6

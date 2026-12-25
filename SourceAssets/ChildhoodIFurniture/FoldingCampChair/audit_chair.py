"""Reimport and validate the exported FBX from repository root."""
import bpy,sys,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(__import__("pathlib").Path.cwd()/"Assets/_Game/Resources/ChildhoodIFurniture/FoldingCampChair/Model.fbx"));o=bpy.context.selected_objects[0];o.data.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in o.data.vertices];triangles=o.data.loop_triangles
min_area=min(t.area for t in triangles)
bad_area=sum(t.area<1e-10 for t in triangles)
print('mesh',o.name,'tris',len(triangles),'verts',len(coords),'min area',min_area,'degens <1e-10',bad_area)
print('Materials',[(m.name,sum(p.material_index==i for p in o.data.polygons)) for i,m in enumerate(o.data.materials)])
print('Bounds',[(min(v[i] for v in coords),max(v[i] for v in coords)) for i in range(3)])
uv=o.data.uv_layers.active;print('UV',len(uv.data),tuple((min(li.uv[i] for li in uv.data),max(li.uv[i] for li in uv.data)) for i in range(2)),'bad',sum(not all(math.isfinite(x) and 0<=x<=1 for x in l.uv) for l in uv.data))
print('Floor contact vertices',sum(v.z<=.007 for v in coords))
b=BVHTree.FromPolygons(coords,[tuple(t.vertices) for t in triangles],all_triangles=True)
for x,y in [(0,0),(.1,0),(-.1,0),(0,.1),(0,-.1)]:
 h,n,ind,d=b.ray_cast(Vector((x,y,.6)),Vector((0,0,-1)),.25)
 print('seat ray',x,y, h.z if h else None)
assert len(triangles)>1000 and min_area>1e-12
assert len(o.data.materials)==2 and len(uv.data)==len(o.data.loops)
# Reimport original model in same basis and compare componentwise.
bounds=[(min(v[i] for v in coords),max(v[i] for v in coords)) for i in range(3)]
import bmesh
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
print('Welded boundary edges',sum(e.is_boundary for e in bm.edges),'nonmanifold edges',sum(not e.is_manifold for e in bm.edges))
assert all(e.is_manifold for e in bm.edges)
bm.free()
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.import_scene.fbx(filepath=str(__import__('pathlib').Path.cwd()/'Assets/_Game/Art/Environment/Stage04/Furniture/FoldingCampChair.fbx'))
old=bpy.context.selected_objects[0];ov=[old.matrix_world@v.co for v in old.data.vertices]
ob=[(min(v[i] for v in ov),max(v[i] for v in ov)) for i in range(3)]
err=max(abs(a-b) for pair1,pair2 in zip(bounds,ob) for a,b in zip(pair1,pair2));print('Legacy bound delta',err);assert err<1e-6
old.data.calc_loop_triangles();oldtree=BVHTree.FromPolygons(ov,[t.vertices[:] for t in old.data.loop_triangles],all_triangles=True)
for x,y in [(0,0),(.1,0),(-.1,0),(0,.1),(0,-.1)]:
 h,*_=oldtree.ray_cast(Vector((x,y,.6)),Vector((0,0,-1)),.25)
 print('Legacy seat ray',x,y,h.z if h else None)
 assert h is not None
assert all(math.isfinite(x) and 0<=x<=1 for l in uv.data for x in l.uv)
for sx in [-1,1]:
 for sy in [-1,1]:
  point=min(v.z for v in coords if sx*v.x>.13 and sy*v.y>.12)
  print('Foot lowest',sx,sy,point)
  assert point<bounds[2][0]+.008

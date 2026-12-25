"""Reimport and validate the exported FBX from repository root."""
import bpy,sys,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(__import__("pathlib").Path.cwd()/"Assets/_Game/Resources/ChildhoodIFurniture/DeskSwivelChair/Model.fbx"));o=bpy.context.selected_objects[0];o.data.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in o.data.vertices];triangles=o.data.loop_triangles
min_area=min(t.area for t in triangles)
bad_area=sum(t.area<1e-10 for t in triangles)
print('mesh',o.name,'tris',len(triangles),'verts',len(coords),'min area',min_area,'degens <1e-10',bad_area)
print('Materials',[(m.name,sum(p.material_index==i for p in o.data.polygons)) for i,m in enumerate(o.data.materials)])
print('Bounds',[(min(v[i] for v in coords),max(v[i] for v in coords)) for i in range(3)])
uv=o.data.uv_layers.active;print('UV',len(uv.data),tuple((min(li.uv[i] for li in uv.data),max(li.uv[i] for li in uv.data)) for i in range(2)),'bad',sum(not all(math.isfinite(x) and 0<=x<=1 for x in l.uv) for l in uv.data))
print('Floor contact vertices',sum(v.z<=1e-5 for v in coords))
b=BVHTree.FromPolygons(coords,[tuple(t.vertices) for t in triangles],all_triangles=True)
for x,y in [(0,0),(.1,0),(-.1,0),(0,.1),(0,-.1)]:
 h,n,ind,d=b.ray_cast(Vector((x,y,.6)),Vector((0,0,-1)),.25)
 print('seat ray',x,y, h.z if h else None)
assert len(triangles)==11496 and min_area>1e-10
assert len(o.data.materials)==2 and len(uv.data)==len(o.data.loops)

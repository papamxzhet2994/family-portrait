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
o,v,bounds=imp('Assets/_Game/Resources/ChildhoodIFurniture/AddressBook/Model.fbx')
t=o.data.loop_triangles;uv=o.data.uv_layers.active;print('mesh',o.name,'tris',len(t),'verts',len(v),'min triangle area',min(a.area for a in t))
assert len(t)==4180 and min(a.area for a in t)>1e-12
print('Bounds',bounds)
print('Materials',[m.name for m in o.data.materials]);assert len(o.data.materials)==1
print('UV corners',len(uv.data));assert len(uv.data)==len(o.data.loops) and all(math.isfinite(x) and 0<=x<=1 for l in uv.data for x in l.uv)
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
print('Boundary',sum(e.is_boundary for e in bm.edges),'nonmanifold',sum(not e.is_manifold for e in bm.edges))
assert all(e.is_manifold for e in bm.edges);bm.free()
b=BVHTree.FromPolygons(v,[tuple(a.vertices) for a in t],all_triangles=True)
# Five underside support points are on old flat board or original base.
for x,y in [(0,0),(.04,.06),(-.04,.06),(.04,-.06),(-.04,-.06)]:
 h,*_=b.ray_cast(Vector((x,y,-.1)),Vector((0,0,1)),.25)
 print('Support ray',x,y,h.z if h else None)
 assert h is not None and abs(h.z+.001)<1e-6
# Exposed index tabs are real thin paper patches below the top board.
tabs=[]
for i in range(6):
 y=-.066+i*.0264
 h,*_=b.ray_cast(Vector((-.058,y,.10)),Vector((0,0,-1)),.1)
 assert h is not None
 tabs.append(h.z)
print('Index paper tab rays',tabs)
assert all(a<b for a,b in zip(tabs,tabs[1:]))
assert min(tabs)>.01 and max(tabs)<.026
# Cover texture orientation: world +X viewer-left, so U must reverse X.
topuv=[]
for p in o.data.polygons:
 if p.normal.z>.65:
  for li in p.loop_indices:
   u,vv=uv.data[li].uv
   if .025<=u<=.625:
    q=o.matrix_world@o.data.vertices[o.data.loops[li].vertex_index].co;topuv.append((q.x,q.y,u,vv))
print('Printed UV corners',len(topuv));assert len(topuv)>300
assert max(a[2]for a in topuv if a[0]<-.045)>.58 and min(a[2]for a in topuv if a[0]>.045)<.07
old,ov,ob=imp('Assets/_Game/Art/Environment/Stage04/Personal/AddressBook.fbx')
err=max(abs(a-b) for p,q in zip(bounds,ob) for a,b in zip(p,q));print('Legacy bound delta',err);assert err<1e-6
extents=[p[1]-p[0] for p in bounds];print('Thin-fit extents',extents);assert .02<min(extents)<.05

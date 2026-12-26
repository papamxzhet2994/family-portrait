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
for name,legacy,tris,support in [('Model','Assets/_Game/Art/Environment/Stage04/Personal/FamilyAlbum.fbx',3000,-.00108),('Open','Assets/_Game/Resources/FamilyAlbumOpen.fbx',8168,.0005)]:
 o,v,bounds=imp('Assets/_Game/Resources/ChildhoodIFurniture/FamilyAlbum/'+name+'.fbx')
 t=o.data.loop_triangles;uv=o.data.uv_layers.active;print('mesh',o.name,'tris',len(t),'verts',len(v),'min triangle area',min(a.area for a in t))
 assert len(t)==tris and min(a.area for a in t)>1e-12
 print('Bounds',bounds)
 print('Materials',[m.name for m in o.data.materials]);assert len(o.data.materials)==1
 print('UV corners',len(uv.data));assert len(uv.data)==len(o.data.loops) and all(math.isfinite(x) and 0<=x<=1 for l in uv.data for x in l.uv)
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
 print('Boundary',sum(e.is_boundary for e in bm.edges),'nonmanifold',sum(not e.is_manifold for e in bm.edges))
 assert all(e.is_manifold for e in bm.edges);bm.free()
 b=BVHTree.FromPolygons(v,[tuple(a.vertices) for a in t],all_triangles=True)
 for x,y in [(0,0),(.09,.08),(-.09,.08),(.09,-.08),(-.09,-.08)]:
  h,*_=b.ray_cast(Vector((x,y,-.1)),Vector((0,0,1)),.25)
  print('Underside surface support',x,y,h.z if h else None)
  assert h is not None and abs(h.z-support)<.00015
 if name=='Open':
  def ztop(x,y):
   h,*_=b.ray_cast(Vector((x,y,.2)),Vector((0,0,-1)),.2)
   assert h is not None;return h.z
  centers=[ztop(x,0) for x in [-.12,.12]]
  page=[ztop(x,-.10) for x in [-.12,.12]]
  gutter=ztop(0,0)
  print('Mounted photo centers',centers,'page surface samples',page,'binding gutter',gutter)
  assert min(centers)>max(page)+.002 and min(page)>gutter+.010
 # Original exact envelope with new authored photo surfaces / pages.
 old,ov,ob=imp(legacy)
 err=max(abs(a-b) for p,q in zip(bounds,ob) for a,b in zip(p,q));print('Legacy bound delta',err);assert err<1e-6

import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objs)==1
o=objs[0];m=o.data;m.calc_loop_triangles()
v=[o.matrix_world@p.co for p in m.vertices]
bbox=tuple(min(p[i] for p in v) for i in range(3))+tuple(max(p[i] for p in v) for i in range(3))
target=(-.1592769026756,-.1000459119678,0,.1592769026756,.1000459417701,.2200000137091)
assert max(abs(a-b) for a,b in zip(bbox,target))<2e-6,(bbox,target)
assert len(m.materials)==1 and m.materials[0].name=='FPR_KenneySchoolbooks'
assert all(t.area>1e-12 for t in m.loop_triangles)
assert len(m.uv_layers)==1 and all(math.isfinite(x) and 0<=x<=1 for uv in m.uv_layers.active.data for x in uv.uv)
tree=BVHTree.FromPolygons(v,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
contacts=[];tops=[];page_tops=[]
for x0,x1,h in [(-.054154,-.000797,.213431),(-.000797,.052561,.186752),(.052561,.105919,.213431),(.105919,.159277,.200092)]:
 for x in (x0+.002,x1-.002):
  for y in (-.05,.025):
   p,*_=tree.ray_cast(Vector((x,y,-.04)),Vector((0,0,1)),1)
   assert p and abs(p.z)<.0008,(x,y,p)
   contacts.append(round(p.z,6))
   p,*_=tree.ray_cast(Vector((x,y,.3)),Vector((0,0,-1)),1)
   assert p and abs(p.z-h)<.0012,(x,y,p,h)
   tops.append(round(p.z,6))
 for y in (-.05,.025):
  p,*_=tree.ray_cast(Vector(((x0+x1)/2,y,.3)),Vector((0,0,-1)),1)
  assert p and abs(p.z-h)<.0035,(x0,x1,y,p,h)
  page_tops.append(round(p.z,6))
# Leaning book rests on lower right board edge; measure its floor contact through several rays.
for y in (-.05,.025):
 p,*_=tree.ray_cast(Vector((-.1085,y,-.04)),Vector((0,0,1)),1)
 assert p and abs(p.z)<.002,(y,p)
 contacts.append(round(p.z,6))
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
bad=sum(not e.is_manifold for e in bm.edges);assert bad==0,bad
seen=set();parts=[]
for vert in bm.verts:
 if vert in seen:continue
 q=[vert];seen.add(vert)
 for n in q:
  for e in n.link_edges:
   x=e.other_vert(n)
   if x not in seen:seen.add(x);q.append(x)
 parts.append(q)
bm.free()
assert len(parts)==20,len(parts)
print('Bounds',bbox,'triangles',len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),'base board contacts',contacts,'top board contacts',tops,'page top heights',page_tops,'components',len(parts),'nonmanifold',bad)

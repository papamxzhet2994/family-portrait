import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objs)==1
o=objs[0];m=o.data;m.calc_loop_triangles()
v=[o.matrix_world@p.co for p in m.vertices]
bbox=tuple(min(p[i] for p in v) for i in range(3))+tuple(max(p[i] for p in v) for i in range(3))
target=(-.31,-.225,0,.31,.2812812924,1.86)
assert max(abs(a-b) for a,b in zip(bbox,target))<2e-6,(bbox,target)
assert len(m.materials)==1 and m.materials[0].name=='FPR_SchoolLocker'
assert all(t.area>1e-12 for t in m.loop_triangles)
assert len(m.uv_layers)==1 and all(math.isfinite(x) and 0<=x<=1 for uv in m.uv_layers.active.data for x in uv.uv)
tree=BVHTree.FromPolygons(v,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
contacts=[]
for x in (-.20,0,.20):
 for y in (-.15,0,.15):
  p,*_=tree.ray_cast(Vector((x,y,1.95)),Vector((0,0,-1)),1)
  assert p and abs(p.z-1.86)<.001,(x,y,p)
  contacts.append(round(p.z,6))
slots=[]
for z in (1.54,1.60,1.66):
 for x in (-.1,0,.1):
  p,*_=tree.ray_cast(Vector((x,.4,z-.004)),Vector((0,-1,0)),1)
  assert p and p.y<.223,(x,z,p)
  slots.append(round(p.y,6))
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
bad=sum(not e.is_manifold for e in bm.edges);bm.free()
assert bad==0,bad
print('Bounds',bbox,'triangles',len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),'top z',contacts,'slot interior hit Y',slots,'nonmanifold edges',bad)

import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objs)==1
o=objs[0];m=o.data;m.calc_loop_triangles()
v=[o.matrix_world@p.co for p in m.vertices]
bbox=tuple(min(p[i] for p in v) for i in range(3))+tuple(max(p[i] for p in v) for i in range(3))
target=(-.146,-.146,0,.146,.161307737,.473461539)
assert max(abs(a-b) for a,b in zip(bbox,target))<2e-6,(bbox,target)
assert len(m.materials)==1 and m.materials[0].name=='FPR_AngleDeskLamp'
assert all(t.area>1e-12 for t in m.loop_triangles)
assert len(m.uv_layers)==1 and all(math.isfinite(x) and 0<=x<=1 for uv in m.uv_layers.active.data for x in uv.uv)
tree=BVHTree.FromPolygons(v,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
contacts=[]
for x in (-.08,0,.08):
 for y in (-.08,0,.08):
  p,*_=tree.ray_cast(Vector((x,y,-.04)),Vector((0,0,1)),1)
  assert p and abs(p.z)<.0003,(x,y,p)
  contacts.append(round(p.z,6))
# Rays enter legacy shade mouth instead of striking a closure disc. Center hits real bulb,
# radial rays penetrate into reflector; no point within .015m behind lip.
A=Vector((-.010,.002,.460));D=Vector((0,.384615194,-.923077002)).normalized()
r=Vector((1,0,0));b=D.cross(r).normalized()
depths=[]
for x,y in [(0,0),(.050,0),(-.050,0),(0,.045),(0,-.045)]:
 start=A+D*.18+x*r+y*b
 p,*_=tree.ray_cast(start,-D,.25)
 assert p is not None,(x,y)
 d=(p-A).dot(D)
 assert .015<d<.130,(x,y,d,p)
 depths.append(round(d,6))
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
bad=sum(not e.is_manifold for e in bm.edges);bm.free()
assert bad==0,bad
print('Bounds',bbox,'triangles',len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),'base z',contacts,'open shade entry depths',depths,'nonmanifold',bad)

import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objs)==1
o=objs[0];m=o.data;m.calc_loop_triangles()
vs=[o.matrix_world@v.co for v in m.vertices]
bbox=tuple(min(v[i] for v in vs) for i in range(3))+tuple(max(v[i] for v in vs) for i in range(3))
target=(-.2125,-.21,0,.2125,.26,.4775)
assert max(abs(a-b) for a,b in zip(bbox,target))<2e-6,(bbox,target)
assert len(m.materials)==1 and m.materials[0].name=='FPR_StepStool'
assert all(t.area>1e-12 for t in m.loop_triangles)
assert all(math.isfinite(x) and 0<=x<=1 for uv in m.uv_layers.active.data for x in uv.uv)
tree=BVHTree.FromPolygons(vs,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
contacts=[]
for x in (-.12,0,.12):
 for y,z in [(-.16,.4775),(-.07,.4775),(.035,.4775),(.12,.2475),(.20,.2475)]:
  p,*_=tree.ray_cast(Vector((x,y,.6)),Vector((0,0,-1)),1)
  assert p and abs(p.z-z)<.001,(x,y,p,z)
  contacts.append(round(p.z,6))
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
bad=sum(not e.is_manifold for e in bm.edges);bm.free()
assert bad==0,bad
print('Bounds',bbox,'triangles',len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),'contact z',contacts,'nonmanifold edges',bad)

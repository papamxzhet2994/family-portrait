import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objs)==1
o=objs[0];m=o.data;m.calc_loop_triangles()
v=[o.matrix_world@p.co for p in m.vertices]
bbox=tuple(min(p[i] for p in v) for i in range(3))+tuple(max(p[i] for p in v) for i in range(3))
target=(-.043,-.1111268028617,.0022728983313,.043,.1281980872154,.0810338556767)
assert max(abs(a-b) for a,b in zip(bbox,target))<2e-6,(bbox,target)
assert sorted(x.name for x in m.materials)==['FPR_Flashlight','FPR_Flashlight_Glass']
assert all(t.area>1e-12 for t in m.loop_triangles)
assert len(m.uv_layers)==1 and all(math.isfinite(x) and 0<=x<=1 for uv in m.uv_layers.active.data for x in uv.uv)
tree=BVHTree.FromPolygons(v,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
contacts=[]
for y in (-.105,-.075,-.04,.0,.04,.06,.12):
 p,*_=tree.ray_cast(Vector((0,y,-.04)),Vector((0,0,1)),1)
 assert p and .0022<=p.z<.0085,(y,p)
 contacts.append(round(p.z,6))
# Independent optical glass and reflector trees. Observe a real recessed bowl and separate protective lens.
glass_id=next(i for i,x in enumerate(m.materials) if x.name.endswith('_Glass'))
gt=BVHTree.FromPolygons(v,[tuple(t.vertices) for t in m.loop_triangles if t.material_index==glass_id],all_triangles=True)
rt=BVHTree.FromPolygons(v,[tuple(t.vertices) for t in m.loop_triangles if t.material_index!=glass_id],all_triangles=True)
H=Vector((0,.068,.027));E=Vector((0,.954479,.298274)).normalized();a=Vector((1,0,0));b=E.cross(a).normalized()
lens=[];recess=[]
for x,z in [(0,0),(.016,0),(-.016,0),(0,.014),(0,-.014)]:
 start=H+E*.09+a*x+b*z;p,*_=gt.ray_cast(start,-E,.2);q,*_=rt.ray_cast(start,-E,.2)
 assert p and q,(x,z,p,q)
 gap=(p-q).dot(E);assert gap>.002,(x,z,gap,p,q)
 lens.append(round((p-H).dot(E),6));recess.append(round(gap,6))
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
bad=sum(not e.is_manifold for e in bm.edges);bm.free()
assert bad==0,bad
print('Bounds',bbox,'triangles',len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),'resting contacts',contacts,'lens ray depth',lens,'reflector recess gap',recess,'nonmanifold',bad)

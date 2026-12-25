"""Reimport and audit coordinates, closed mesh edges, materials, UV and triangles."""
import bpy,sys,math,bmesh
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1]);meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(meshes)==1
o=meshes[0];d=o.data;d.calc_loop_triangles();co=[o.matrix_world@v.co for v in d.vertices]
lo=[min(x[i] for x in co) for i in range(3)];hi=[max(x[i] for x in co) for i in range(3)]
target=[-.638607382774353,-.02199995145201683,.01499997265636921,.5299999713897705,.17500007152557373,.5049999952316284]
assert max(abs(x-y) for x,y in zip(lo+hi,target))<1e-6,(lo,hi)
assert min(x.area for x in d.loop_triangles)>1e-12
assert len(d.uv_layers)==1 and all(math.isfinite(x) and 0<=x<=1 for uv in d.uv_layers[0].data for x in uv.uv)
assert [m.name for m in d.materials]==['FPR_WallRadiator']
b=bmesh.new();b.from_mesh(d);bmesh.ops.transform(b,matrix=o.matrix_world,verts=b.verts[:]);bmesh.ops.remove_doubles(b,verts=b.verts[:],dist=.00000005)
nonmanifold=sum(not e.is_manifold for e in b.edges)
assert nonmanifold==0,nonmanifold
print('RADIATOR_QA',dict(lo=lo,hi=hi,triangles=len(d.loop_triangles),vertices=len(d.vertices),minArea=min(x.area for x in d.loop_triangles),nonmanifold=nonmanifold,UVloops=len(d.uv_layers[0].data),material=[m.name for m in d.materials]))

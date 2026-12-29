import bpy,sys,collections
from pathlib import Path
from mathutils import Vector
p=Path(sys.argv[sys.argv.index('--')+1])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(p/'Model.fbx'))
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(meshes)==1
o=meshes[0];m=o.data;m.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in m.vertices]
lo=[min(c[i] for c in coords) for i in range(3)];hi=[max(c[i] for c in coords) for i in range(3)]
dims=[hi[i]-lo[i] for i in range(3)]; print('bounds',lo,hi,'dimensions',dims)
assert all(abs(a-b)<.00025 for a,b in zip(dims,(1.22,.58,.921480803)))
assert abs(lo[2]+.001480727)<.00025
print('mesh',len(m.vertices),'triangles',len(m.loop_triangles),'material',o.active_material.name)
assert len(m.materials)==1
assert min(t.area for t in m.loop_triangles)>1e-10
for v in m.uv_layers.active.data:
    assert all(0<=a<=1 for a in v.uv)
edges=collections.Counter(tuple(sorted((f.vertices[i],f.vertices[(i+1)%len(f.vertices)]))) for f in m.polygons for i in range(len(f.vertices)))
print('edge incidence',collections.Counter(edges.values()))
assert all(n==2 for n in edges.values())

# RecordedFamilyTapes is authored at x=-.19, Unity z=-.06, y=.922,
# i.e. x=+.19,y=+.06 in Blender export. Test full generous support area.
oinv=o.matrix_world.inverted()
for x in [.01,.19,.37]:
 for y in [-.04,.06,.16]:
    hit,pos,norm,face=o.ray_cast(oinv@Vector((x,y,2.0)),oinv.to_3x3()@Vector((0,0,-1)))
    assert hit
    z=(o.matrix_world@pos).z;print('support',x,y,z)
    assert abs(z-.920)<.003
# Two cassette transport units face player, not the wall.
for x in [-.277,.277]:
    hit,pos,norm,face=o.ray_cast(oinv@Vector((x,1.0,.839)),oinv.to_3x3()@Vector((0,-1,0)))
    assert hit
    y=(o.matrix_world@pos).y;print('front transport face',x,y)
    assert y>.25
print('PASS')

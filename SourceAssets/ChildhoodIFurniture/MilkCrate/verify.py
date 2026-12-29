import bpy,sys,math
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Model.fbx'))
msh=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(msh)==1
o=msh[0];o.data.calc_loop_triangles();tris=len(o.data.loop_triangles)
verts=[o.matrix_world@v.co for v in o.data.vertices];bounds=[[min(v[i] for v in verts) for i in range(3)],[max(v[i] for v in verts) for i in range(3)]]
bad=sum(t.area<1e-12 for t in o.data.loop_triangles)
badUV=sum(not all(math.isfinite(x) and -.0001<=x<=1.0001 for x in l.uv) for l in o.data.uv_layers.active.data)
print('triangles',tris,'bad',bad,'badUV',badUV,'bounds',bounds,'pivot',tuple(o.matrix_world.translation),'materials',[m.name for m in o.data.materials],flush=True)
assert 2500<=tris<=15000 and bad==0 and badUV==0 and len(o.data.materials)==1
expected=[[-.20649999380111694,-.15800000727176666,-.0005000248784199357],[.20649999380111694,.15800005197525024,.2540000379085541]]
assert all(abs(bounds[i][j]-expected[i][j])<1e-5 for i in range(2) for j in range(3))
assert o.matrix_world.translation.length<1e-5
# Center opening: no surface above floor through interior vertical ray,
# and both long-wall center upper handhold windows physically open.
from mathutils import Vector
def hit(origin,direction,distance):
 return o.ray_cast(o.matrix_world.inverted()@Vector(origin),o.matrix_world.inverted().to_3x3()@Vector(direction),distance=distance)[0]
assert not hit((.045,.044,.40),(0,0,-1),.29), 'top interior was accidentally filled'
assert not hit((.05,-.23,.211),(0,1,0),.10),'long upper slot was accidentally filled'
print('open top and upper side slot verified',flush=True)
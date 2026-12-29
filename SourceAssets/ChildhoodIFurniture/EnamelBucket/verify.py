import bpy,sys,math
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Model.fbx'))
msh=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(msh)==1
o=msh[0];o.data.calc_loop_triangles();tris=len(o.data.loop_triangles)
verts=[o.matrix_world@v.co for v in o.data.vertices]
bounds=[[min(v[i] for v in verts) for i in range(3)],[max(v[i] for v in verts) for i in range(3)]]
bad=sum(t.area<1e-12 for t in o.data.loop_triangles)
badUV=sum(not all(math.isfinite(x) and -.0001<=x<=1.0001 for x in l.uv) for l in o.data.uv_layers.active.data)
print('triangles',tris,'bad',bad,'badUV',badUV,'bounds',bounds,'pivot',tuple(o.matrix_world.translation),'materials',[m.name for m in o.data.materials],flush=True)
expected=[[-.14062249660491943,-.13551492989063263,-1.4295233441430355e-08],
          [ .14062249660491943, .1355150192975998, .4129068851470947]]
assert 4000<=tris<=8000 and bad==0 and badUV==0 and len(o.data.materials)==1
assert all(abs(bounds[i][j]-expected[i][j])<1e-5 for i in range(2) for j in range(3))
assert o.matrix_world.translation.length<1e-5
inv=o.matrix_world.inverted()
def cast(origin,direction,distance):
 ok,p,n,i=o.ray_cast(inv@Vector(origin),inv.to_3x3()@Vector(direction),distance=distance)
 return ok,o.matrix_world@p
# Inside vertical probe misses any solid cap (away from bail plane).
ok,p=cast((.025,.045,.48),(0,0,-1),.6)
assert ok and .003<p.z<.02, ('cavity closed or base too thick',tuple(p))
ok,p0=cast((.025,.045,-.02),(0,0,1),.04)
assert ok and abs(p0.z)<.001, ('underside missing',tuple(p0))
# Side wall has real inner and outer surfaces, no solid fill.
ok,p1=cast((.20,.04,.15),(-1,0,0),.15)
assert ok
ok,p2=cast((p1.x-.00015,p1.y,p1.z),(-1,0,0),.025)
thickness=p1.x-p2.x
assert ok and .001<thickness<.015, ('wall is not a thin shell',thickness)
# Preserve upright X/Z-plane bail with no handle turned sideways.
high=[v for v in verts if v.z>.32]
assert high and max(abs(v.y) for v in high)<.009
assert abs(max(v.z for v in high)-expected[1][2])<1e-5
print('open cavity, sealed base, side-wall thickness',round(thickness*1000,3),'mm; upright handle plane verified',flush=True)

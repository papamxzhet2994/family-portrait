import bpy,sys,math
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Model.fbx'))
msh=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(msh)==1
o=msh[0];o.data.calc_loop_triangles();tris=len(o.data.loop_triangles)
verts=[o.matrix_world@v.co for v in o.data.vertices];bounds=[[min(v[i] for v in verts) for i in range(3)],[max(v[i] for v in verts) for i in range(3)]]
bad=sum(t.area<1e-12 for t in o.data.loop_triangles)
badUV=sum(not all(math.isfinite(x) and -.0001<=x<=1.0001 for x in l.uv) for l in o.data.uv_layers.active.data)
print('triangles',tris,'bad',bad,'badUV',badUV,'bounds',bounds,'pivot',tuple(o.matrix_world.translation),'materials',[m.name for m in o.data.materials])
assert tris==11676 and bad==0 and badUV==0 and len(o.data.materials)==1
assert all(abs(bounds[i][j]-[[-.4596880376,-.3089876771,.0024998847],[.20710000396,.7149999738,.8196642399]][i][j])<1e-5 for i in range(2) for j in range(3))
assert o.matrix_world.translation.length<1e-5
for desc,fn in [('body/wheel',lambda q:q.y<.10 and q.z<.35),('hose top',lambda q:q.z>.55),('nozzle',lambda q:q.y>.50 and q.z<.14)]:
 t=[q for q in verts if fn(q)];b=[[min(q[i] for q in t) for i in range(3)],[max(q[i] for q in t) for i in range(3)]]
 print(desc,b)
 if desc=='body/wheel':assert b[0][0]>-.24 and b[1][0]<.23 and b[0][1]<-.28
 if desc=='hose top':assert b[1][0]<-.28 and b[0][1]>.08
 if desc=='nozzle':assert b[0][0]<-.40 and b[1][0]<-.08 and b[1][1]>.7

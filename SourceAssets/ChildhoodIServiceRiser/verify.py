import bpy,sys,math
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Model.fbx'))
msh=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(msh)==1
o=msh[0];o.data.calc_loop_triangles();tris=len(o.data.loop_triangles)
verts=[o.matrix_world@v.co for v in o.data.vertices];bounds=[[min(v[i] for v in verts) for i in range(3)],[max(v[i] for v in verts) for i in range(3)]]
bad=sum(t.area<1e-12 for t in o.data.loop_triangles)
badUV=sum(not all(math.isfinite(x) and -.0001<=x<=1.0001 for x in l.uv) for l in o.data.uv_layers.active.data)
print('triangles',tris,'bad',bad,'badUV',badUV,'bounds',bounds,'materials',[m.name for m in o.data.materials]);assert tris==7108 and bad==0 and badUV==0 and len(o.data.materials)==1

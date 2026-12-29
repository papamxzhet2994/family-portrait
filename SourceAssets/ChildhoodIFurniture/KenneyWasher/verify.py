import bpy,sys,math
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Model.fbx'))
msh=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(msh)==1
o=msh[0];o.data.calc_loop_triangles();tris=len(o.data.loop_triangles)
verts=[o.matrix_world@v.co for v in o.data.vertices];bounds=[[min(v[i] for v in verts) for i in range(3)],[max(v[i] for v in verts) for i in range(3)]]
bad=sum(t.area<1e-12 for t in o.data.loop_triangles)
badUV=sum(not all(math.isfinite(x) and -.0001<=x<=1.0001 for x in l.uv) for l in o.data.uv_layers.active.data)
front=sum(v.y>.28 and .20<v.z<.80 for v in verts);rear=sum(v.y<-.28 and .20<v.z<.80 for v in verts)
print('triangles',tris,'bad',bad,'badUV',badUV,'bounds',bounds,'materials',[m.name for m in o.data.materials],'front/rear detail count',front,rear)
assert tris==9920 and bad==0 and badUV==0 and len(o.data.materials)==1
assert all(abs(bounds[i][j]-[[-.360957444,-.360957444,0],[.360957444,.360957444,.87]][i][j])<1e-5 for i in range(2) for j in range(3))
assert front>rear*3

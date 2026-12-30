import bpy,sys,math
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1])
for k,count in [('DinnerFork',840),('TeaSpoon',1112)]:
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(out/(k+'.fbx')))
 objects=[o for o in bpy.data.objects if o.type=='MESH'];assert len(objects)==1
 o=objects[0];m=o.data;m.calc_loop_triangles();uv=m.uv_layers.active;verts=[o.matrix_world@v.co for v in m.vertices]
 assert len(m.loop_triangles)==count and len(m.materials)==1 and min(t.area for t in m.loop_triangles)>1e-12
 assert all(math.isfinite(c) and 0<=c<=1 for d in uv.data for c in d.uv)
 print(k,'triangles',len(m.loop_triangles),'bounds',[(min(v[i] for v in verts),max(v[i] for v in verts)) for i in range(3)],'UV',len(uv.data),'min area',min(t.area for t in m.loop_triangles),flush=True)
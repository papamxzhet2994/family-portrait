import bpy, sys, math
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1])
old=Path(sys.argv[sys.argv.index('--')+2])
def check(p):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(p))
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
 pts=[o.matrix_world@v.co for o in meshes for v in o.data.vertices]
 tris=0;bad=0;invalid=0
 for o in meshes:
  m=o.data;m.calc_loop_triangles();tris+=len(m.loop_triangles)
  bad+=sum(t.area<1e-12 for t in m.loop_triangles)
  if m.uv_layers.active:
   invalid+=sum(not all(math.isfinite(x) and -.0001<=x<=1.0001 for x in l.uv) for l in m.uv_layers.active.data)
 print(p.name,'meshCount',len(meshes),'triangles',tris,'badTri',bad,'badUV',invalid,'bounds',[[min(v[i] for v in pts) for i in range(3)],[max(v[i] for v in pts) for i in range(3)]],'materials',[[m.name for m in o.data.materials] for o in meshes])
 return tris,bad,invalid
t,b,u=check(out/'Model.fbx');assert t==5852 and not b and not u
check(old)

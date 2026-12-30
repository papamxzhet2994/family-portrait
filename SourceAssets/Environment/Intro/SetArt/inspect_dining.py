import bpy,sys
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
for o in bpy.data.objects:
 if o.type=='MESH':
  v=[o.matrix_world@x.co for x in o.data.vertices];o.data.calc_loop_triangles()
  print(o.name,len(o.data.loop_triangles),[(min(x[i] for x in v),max(x[i] for x in v))for i in range(3)])
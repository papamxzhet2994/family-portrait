import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
for o in bpy.data.objects:
 if o.type=='MESH' and o.name in ('Fork','Knife'):
  v=[o.matrix_world@x.co for x in o.data.vertices]
  for y in [-.085,-.06,.06,.085]:
   q=[p for p in v if abs(p.y-y)<.014]
   print(o.name,y,len(q),min(p.x for p in q) if q else 0,max(p.x for p in q) if q else 0)
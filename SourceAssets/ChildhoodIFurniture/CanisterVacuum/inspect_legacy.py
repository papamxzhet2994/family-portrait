import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
p=[o.matrix_world @ v.co for v in o.data.vertices]
print('BOUNDS',[[min(v[i] for v in p) for i in range(3)],[max(v[i] for v in p) for i in range(3)]],'PIVOT',tuple(o.matrix_world.translation))
for axis in range(3):
 for sign in (-1,1):
  q=max(p,key=lambda q:q[axis]*sign)
  print('EXTREME',axis,sign,tuple(q))
for desc,fn in [('body/wheel',lambda q:q.y<.10 and q.z<.35),('hose top',lambda q:q.z>.55),('nozzle',lambda q:q.y>.50 and q.z<.14)]:
 t=[q for q in p if fn(q)];print(desc,[[min(q[i] for q in t) for i in range(3)],[max(q[i] for q in t) for i in range(3)]])

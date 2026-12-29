import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
p=[o.matrix_world @ v.co for v in o.data.vertices]
print('BOUNDS',[[min(v[i] for v in p) for i in range(3)],[max(v[i] for v in p) for i in range(3)]],'PIVOT',tuple(o.matrix_world.translation))
for s in [-1,1]:
 print('SIGN',s,'upper head vertices',sum(v.y*s>.10 and v.z>.34 for v in p),'upper sample',[(round(v.x,3),round(v.y,3),round(v.z,3)) for v in p if v.y*s>.10 and v.z>.45][:10])
for i in range(3):
 for s in [-1,1]:print(i,s,tuple(max(p,key=lambda q:q[i]*s)))

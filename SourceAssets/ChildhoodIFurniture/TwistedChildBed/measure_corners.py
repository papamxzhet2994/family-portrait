import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
v=[o.matrix_world@x.co for o in bpy.context.scene.objects if o.type=='MESH' for x in o.data.vertices]
for side in [-1,1]:
 for end in [-1,1]:
    p=[q for q in v if side*q.x>.25 and end*q.y>.65]
    print('corner',side,end,'max',max(p,key=lambda q:q.z))
for end in [-1,1]:
    p=[q for q in v if end*q.y>.65]
    print('top end',end,max(p,key=lambda q:q.z))

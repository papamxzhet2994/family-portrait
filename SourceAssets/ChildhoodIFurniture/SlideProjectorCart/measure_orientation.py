import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
v=[o.matrix_world@x.co for o in bpy.context.scene.objects if o.type=='MESH' for x in o.data.vertices]
near=[p for p in v if p.y<-.265 and p.z>.78]
print('lens bounds',[(min(p[i] for p in near),max(p[i] for p in near)) for i in range(3)])
print('control bounds',[(min(p[i] for p in v if p.y>.19 and p.z>.78),max(p[i] for p in v if p.y>.19 and p.z>.78)) for i in range(3)])

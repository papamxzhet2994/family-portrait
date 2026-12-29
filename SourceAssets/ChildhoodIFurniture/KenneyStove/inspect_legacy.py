import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
p=[o.matrix_world @ v.co for v in o.data.vertices]
print('BOUNDS',[[min(v[i] for v in p) for i in range(3)],[max(v[i] for v in p) for i in range(3)]])
for s in [-1,1]:
 print('SIGN',s,'front verts below .75',sum(v.y*s>.33 and v.z<.75 for v in p),'front centres',[(round(v.x,3),round(v.y,3),round(v.z,3)) for v in p if v.y*s>.43 and .25<v.z<.75][:20])

import bpy,sys,os,json
o=sys.argv[sys.argv.index('--')+1]
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=os.path.join(o,'RepairCart.fbx'))
meshes=[x for x in bpy.context.scene.objects if x.type=='MESH']
assert len(meshes)==1
m=meshes[0];m.data.calc_loop_triangles()
r=dict(name=m.name,mesh=m.data.name,triangles=len(m.data.loop_triangles),materials=[x.name for x in m.data.materials],matrix=[list(x) for x in m.matrix_world],bounds=[[min((m.matrix_world@v.co)[i] for v in m.data.vertices),max((m.matrix_world@v.co)[i] for v in m.data.vertices)] for i in range(3)],uv=len(m.data.uv_layers))
print('FP_IMPORT_VERIFY',json.dumps(r))
with open(os.path.join(o,'import_audit.json'),'w') as f:json.dump(r,f,indent=2)

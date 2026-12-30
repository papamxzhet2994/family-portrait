import bpy,sys,os,json
o=sys.argv[sys.argv.index('--')+1]
expected=json.load(open(os.path.join(o,'audit.json')))['meshes'];result={}
for name,meta in expected.items():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=os.path.join(o,name+'.fbx'))
    objs=[x for x in bpy.context.scene.objects if x.type=='MESH'];assert len(objs)==1
    m=objs[0];m.data.calc_loop_triangles()
    bounds=[[min((m.matrix_world@v.co)[i] for v in m.data.vertices),max((m.matrix_world@v.co)[i] for v in m.data.vertices)] for i in range(3)]
    names=[x.name.split('.')[0] for x in m.data.materials]
    assert m.name==m.data.name==name and len(m.data.loop_triangles)==meta['triangles'] and names==meta['materials']
    assert all(abs(bounds[i][j]-meta['bounds'][i][j])<.00001 for i in range(3) for j in range(2))
    result[name]={'bounds':bounds,'triangles':len(m.data.loop_triangles),'materials':names,'uv':len(m.data.uv_layers)}
open(os.path.join(o,'import_audit.json'),'w').write(json.dumps(result,indent=2));print('FP_PAINTED_PIPE_ROUNDTRIP',len(result),'passed')

import bpy,json,os,math
from pathlib import Path
base=Path(r'C:\Users\papamxzhet\FamilyPortrait\Builds')
for folder,names in [('FP_DotQuietNookWindowsill_20261230',['QuietNook','QuietWindowsill']),('FP_DotTwinStandTapePractice_20261230',['TwinStandLeft','TwinStandRight','TapePractice']),('FP_DotPaperLayersFoldedEnvelope_V2_20261230',['PaperLayers','FoldedEnvelope'])]:
    root=base/folder; source=json.loads((root/'audit.json').read_text()); output={}
    for n in names:
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
        for m in list(bpy.data.materials):bpy.data.materials.remove(m,do_unlink=True)
        bpy.ops.import_scene.fbx(filepath=str(root/(n+'.fbx')))
        ms=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(ms)==1,(n,ms)
        o=ms[0];o.data.calc_loop_triangles();co=[o.matrix_world@v.co for v in o.data.vertices]
        bounds=[[min(v[i] for v in co),max(v[i] for v in co)] for i in range(3)]
        actual={'mesh':o.name,'triangles':len(o.data.loop_triangles),'bounds':bounds,'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers]}
        expected=source['meshes'][n] if 'meshes' in source else source
        assert actual['triangles']==expected['triangles'],(n,actual,expected)
        assert actual['materials']==(expected['materials'] if 'materials' in expected else [expected['material']])
        box=expected.get('normalized_bounds',expected.get('bounds'))
        assert max(abs(bounds[i][j]-box[i][j]) for i in range(3) for j in range(2))<.00005,(n,bounds,box)
        assert len(o.data.uv_layers)==1
        output[n]=actual;print('PASS',n,actual)
    (root/'import_audit.json').write_text(json.dumps(output,indent=2))
    if (root/'Integration').exists():
        target=list((root/'Integration'/'SourceAssets'/'Environment'/'ChildhoodII').iterdir())[0]
        (target/'import_audit.json').write_text(json.dumps(output,indent=2))
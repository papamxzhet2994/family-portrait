import os
from pathlib import Path
import bpy
from mathutils import Vector

src=Path(os.environ['FP_VFX_SOURCE'])
dest=Path(os.environ['FP_VFX_DEST'])
for file in sorted(src.glob('*.glb')):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(file))
    parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert parts
    colors=[]
    for o in parts:
        # Keep the original material value as contrast, but let the game choose hue.
        c=o.data.color_attributes.new(name='CombatValue',type='BYTE_COLOR',domain='CORNER')
        for face in o.data.polygons:
            mat=o.data.materials[face.material_index] if o.data.materials else None
            if mat is not None and mat.use_nodes:
                principal=next((x for x in mat.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None)
                rgb=principal.inputs['Base Color'].default_value[:3] if principal else mat.diffuse_color[:3]
            else:
                rgb=mat.diffuse_color[:3] if mat else (1,1,1)
            value=.42+.58*max(rgb)
            colors.append(value)
            for loop in face.loop_indices:c.data[loop].color=(value,value,value,1.)
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    art=bpy.context.object
    art.name=file.stem
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    art.data.materials.clear()
    # Import the xy crescent as x-y cross-section facing +Z; one roll controls the local swing.
    if file.stem in ('ClawArc','PressureCrescent'):
        for v in art.data.vertices:
            x,y,z=v.co
            v.co=(z,y-.28*x,-x)
    mesh=art.data
    mesh.calc_loop_triangles()
    pts=[v.co for v in mesh.vertices]
    sides=tuple(round(max(v[i] for v in pts)-min(v[i] for v in pts),3) for i in range(3))
    assert len(mesh.loop_triangles)>0 and mesh.color_attributes.get('CombatValue')
    bpy.ops.export_scene.fbx(filepath=str(dest/(file.stem+'.fbx')),use_selection=True,
        object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',
        mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',colors_type='LINEAR')
    print('PACK',file.stem,len(mesh.loop_triangles),sides,round(min(colors),3),round(max(colors),3))

"""Re-export the edited neutral Clockmaker.blend with Blender -b ... --python fbx.py."""
import bpy
from pathlib import Path

def export_neutral():
    if not bpy.app.background or Path(bpy.data.filepath).name!='Clockmaker.blend':
        raise RuntimeError('Run in background with the neutral Clockmaker.blend.')
    pieces=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.name.startswith('FP_CM_')]
    required={'Belt','Chest','Clock','Rosette','Yoke','Mask','Cheek','Jaw'}
    required.update(part+side for side in 'LR' for part in ('Arm','Elbow','Palm','Hip','Knee','Boot','Wing'))
    required.update(part+str(i) for i in range(3) for part in ('Knuckle','Hook'))
    if set(o.name[6:] for o in pieces)!=required:
        raise ValueError('The 28 mechanical joints must keep their original names.')
    target=Path(bpy.data.filepath).parents[3]/'Assets/_Game/Art/Bosses/PuppetMaster/Resources/Clockmaker/Clockmaker.fbx'
    if not target.parent.is_dir():raise RuntimeError('Expected the Family Portrait source directory.')
    bpy.ops.object.select_all(action='DESELECT')
    for item in pieces:item.select_set(True)
    status=bpy.ops.export_scene.fbx(use_selection=True,filepath=str(target),object_types={'MESH'},
        bake_anim=False,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,
        apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP',add_leaf_bones=False)
    if 'FINISHED' not in status:raise RuntimeError('FBX export did not finish.')
    bpy.ops.object.select_all(action='DESELECT')

export_neutral()

import bpy,sys,json
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
scene=bpy.context.scene;scene.render.fps=30;scene.render.fps_base=1;scene.frame_start=1;scene.frame_end=104;scene.frame_set(1)
assert rig.animation_data.action.name=='Sonya_Hallway_FullBody_3p43'
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
# Animation-only: same axis/unit convention as the final SonyaPortrait art.
# Full 30Hz samples, no simplification/other actions, no duplicate visual asset.
bpy.ops.export_scene.fbx(filepath=str(out/'SonyaHallwayMotion.fbx'),use_selection=True,object_types={'ARMATURE'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_force_startend_keying=True,bake_anim_step=1.0,bake_anim_simplify_factor=0.0,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
print('FULL MOTION FBX',rig.animation_data.action.name,len(rig.pose.bones),scene.render.fps)
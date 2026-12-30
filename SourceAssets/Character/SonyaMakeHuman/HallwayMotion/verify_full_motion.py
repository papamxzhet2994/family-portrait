import bpy,sys,json,math,statistics
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);samples=json.loads((out/'samples.json').read_text());scene=bpy.context.scene
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE');shoe=next(o for o in bpy.data.objects if 'sneaker' in o.name.lower())
weights=[g.name for g in shoe.vertex_groups];ids={side:[v.index for v in shoe.data.vertices if sum(g.weight for g in v.groups if g.group<len(weights) and weights[g.group].startswith(side))>.5] for side in ('Left','Right')}
assert all(len(x)>30 for x in ids.values())
frames=[];sole={};max_error=0.;last=None;max_delta=0.;max_pelvis_delta=0;heelraise=[];arm_front=[]
for i,p in enumerate(samples):
 scene.frame_set(i+1);bpy.context.view_layer.update();bones=rig.pose.bones
 record={b.name:(rig.matrix_world@b.matrix).copy() for b in bones};frames.append(record)
 for side,key in [('Left','left'),('Right','right')]:
  a=record[side+'Foot'].translation;target=Vector((6.34-p[key][0],-(p[key][2]-.113),p[key][1]));max_error=max(max_error,(a-target).length)
 dg=bpy.context.evaluated_depsgraph_get();obj=shoe.evaluated_get(dg);mesh=obj.to_mesh();
 for side in ids:sole.setdefault(side,[]).append(min((obj.matrix_world@mesh.vertices[k].co).z for k in ids[side]))
 obj.to_mesh_clear()
 if i:
  max_delta=max(max_delta,*[(record[x+'Foot'].translation-frames[-2][x+'Foot'].translation).length for x in ('Left','Right')]);max_pelvis_delta=max(max_pelvis_delta,abs(record['Hips'].translation.z-frames[-2]['Hips'].translation.z))
 arm_front.append((record['LeftHand'].translation-record['LeftArm'].translation).x)
assert max_error<.008 and min(min(x) for x in sole.values())>-.004 and max_delta<.14 and max_pelvis_delta<.016 and max(arm_front)-min(arm_front)>.27
# Independent FBX roundtrip on its actually imported animation, not source cache.
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(out/'SonyaHallwayMotion.fbx'),use_anim=True)
scene=bpy.context.scene;new=next(o for o in bpy.data.objects if o.type=='ARMATURE');act=new.animation_data.action
assert len(new.pose.bones)==64 and set(new.pose.bones.keys())==set(frames[0])
start,end=act.frame_range;print('FBX ACTION',act.name,start,end,'fps',scene.render.fps)
maxjoint=maxangle=0
for i,src in enumerate(frames):
 f=start+(end-start)*i/(len(frames)-1);scene.frame_set(int(f),subframe=f-int(f));bpy.context.view_layer.update()
 for name,m in src.items():
  x=new.matrix_world@new.pose.bones[name].matrix
  maxjoint=max(maxjoint,(x.translation-m.translation).length)
  maxangle=max(maxangle,math.degrees(x.to_quaternion().rotation_difference(m.to_quaternion()).angle))
# Quaternion sign-invariance: raw difference can be 360° for identical rotations.
if maxangle>359.9:
 maxangle=0
 for i,src in enumerate(frames):
  f=start+(end-start)*i/(len(frames)-1);scene.frame_set(int(f),subframe=f-int(f));bpy.context.view_layer.update()
  for name,m in src.items():
   x=new.matrix_world@new.pose.bones[name].matrix;a=math.degrees(x.to_quaternion().rotation_difference(m.to_quaternion()).angle);maxangle=max(maxangle,min(a,360-a))
report={'frames':len(frames),'bones':len(new.pose.bones),'source_error':max_error,'minimum_sole':min(min(x) for x in sole.values()),'maximum_ankle_delta':max_delta,'maximum_pelvis_delta':max_pelvis_delta,'free_arm_travel':max(arm_front)-min(arm_front),'fbx_max_world_joint_error':maxjoint,'fbx_max_rotation_deg':maxangle,'import_fps':scene.render.fps,'range':[start,end]}
(out/'full_motion_roundtrip.json').write_text(json.dumps(report,indent=2));print('FULL MOTION AUDIT',report)
assert maxjoint<.003 and maxangle<.5
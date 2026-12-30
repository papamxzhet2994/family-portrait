"""Author the hallway walk on Sonya's original rig, with fixed world contacts.
Run Blender -b SonyaPortrait.blend -t 1 --python this.py -- OUTPUT_DIRECTORY [--render].
The baked pose table is consumed by the procedural Unity film; mesh/rest rig unchanged.
"""
import bpy, math, sys, json, statistics
from pathlib import Path
from mathutils import Vector, Quaternion, Matrix
from math import sin, pi, radians
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
assert rig.name=='Sonya_Rig'
rig.animation_data_clear()
bones=rig.pose.bones
rest={b.name:b.matrix_local.copy() for b in rig.data.bones}
shoe=next(o for o in bpy.data.objects if any(k in o.name.lower() for k in ('sneaker','trainer','shoe')))
for pb in bones:pb.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update()
deps=bpy.context.evaluated_depsgraph_get();shoe_eval=shoe.evaluated_get(deps);evaluated=shoe_eval.to_mesh()
weights=[g.name for g in shoe.vertex_groups]
def indices(side):
 return [v.index for v in evaluated.vertices if sum(g.weight for g in v.groups if g.group<len(weights) and weights[g.group].startswith(side))>.5]
left_indices=indices('Left');right_indices=indices('Right')
assert len(left_indices)>30 and len(right_indices)>30
sole_left=min((shoe_eval.matrix_world@evaluated.vertices[i].co).z for i in left_indices)
sole_right=min((shoe_eval.matrix_world@evaluated.vertices[i].co).z for i in right_indices)
sole_rest=(sole_left+sole_right)/2
ankle=(rig.matrix_world@rest['LeftFoot'].translation+rig.matrix_world@rest['RightFoot'].translation)*.5
toe=(rig.matrix_world@rest['LeftToeBase'].translation+rig.matrix_world@rest['RightToeBase'].translation)*.5
SOLE_OFFSET=ankle.z-sole_rest
TOE_PIVOT=ankle.y-toe.y+.008
HEEL_PIVOT=min(ankle.y-(shoe_eval.matrix_world@v.co).y for v in evaluated.vertices)
hip_rest=(rig.matrix_world@rest['Hips'].translation).z
PELVIS_BASE=hip_rest-sole_rest-(.856105983-.846)
shoe_eval.to_mesh_clear()
calibration={'shoe':shoe.name,'sole_rest':sole_rest,'root_ground_lift':-sole_rest,'rest_hip':hip_rest,
 'flat_ankle':SOLE_OFFSET,'heel_pivot':HEEL_PIVOT,'ball_pivot':TOE_PIVOT,'hall_neutral_pelvis':PELVIS_BASE,
 'hall_pelvis_delta_from_old':PELVIS_BASE-.846,'source':Path(bpy.data.filepath).name,'bone_count':len(bones)}
(out/'retarget_calibration.json').write_text(json.dumps(calibration,indent=2));print('CALIBRATION',calibration)
steps=[('L',.12,.60,6.83,.190,98),('R',.76,1.24,7.30,.036,102),
       ('L',1.40,1.88,7.77,.190,98),('R',2.04,2.52,8.275,.022,101),
       ('L',2.68,3.16,8.275,.237,100)]
duration=3.43; intervals=103
def clamp(x,a=0,b=1):return min(b,max(a,x))
def ease(x):x=clamp(x);return x*x*(3-2*x)
def lerp(a,b,t):return a+(b-a)*t
def curve(keys,t):
 # Shape-preserving Hermite. Do not stop at each intermediate key: velocity
 # is continuous through monotone portions, and zero only at true extrema.
 if t<=keys[0][0]:return keys[0][1]
 spans=[b[0]-a[0] for a,b in zip(keys,keys[1:])]
 sec=[(b[1]-a[1])/h for a,b,h in zip(keys,keys[1:],spans)]
 slopes=[0.]
 for i in range(1,len(keys)-1):
  d0,d1=sec[i-1],sec[i]
  if d0*d1<=0:slopes.append(0.)
  else:
   h0,h1=spans[i-1],spans[i]
   w0=2*h1+h0;w1=h1+2*h0
   slopes.append((w0+w1)/(w0/d0+w1/d1))
 slopes.append(0.)
 for i,((a,x),(b,y)) in enumerate(zip(keys,keys[1:])):
  if t<=b:
   h=b-a;u=clamp((t-a)/h);m,n=slopes[i],slopes[i+1]
   return (2*u**3-3*u*u+1)*x+(u**3-2*u*u+u)*h*m+(-2*u**3+3*u*u)*y+(u**3-u*u)*h*n
 return keys[-1][1]
def root_x(t):
 return curve([(0,6.34),(.12,6.365),(.36,6.46),(.60,6.65),(1.00,6.88),(1.24,7.10),(1.64,7.35),(1.88,7.57),(2.28,7.82),(2.52,8.02),(2.92,8.245),(3.16,8.27),(3.43,8.27)],t)
def anchor_pose(contact,roll,pivot):
 x,z,yaw=contact
 # The shoe rocks about a stationary ground point. Forefoot/heel offset is
 # measured from the real source trainer relative to the ankle. Rotating
 # about the actual ground point also advances/lifts the ankle naturally.
 forward=(sin(radians(yaw)),math.cos(radians(yaw)))
 h=SOLE_OFFSET; a=radians(roll)
 ahead=pivot-pivot*math.cos(a)+h*math.sin(a)
 y=pivot*math.sin(a)+h*math.cos(a)+.002
 return [x+forward[0]*ahead,y,z+forward[1]*ahead]
def foot(t,side):
 contact=(6.37,.237 if side=='L' else .022,100.)
 last_strike=-1.;last_heel=0.
 for leg,a,b,new,lane,yaw in steps:
  if leg!=side:continue
  # The rear foot unloads before lift: ball/toe stays fixed, heel rises.
  toe_start=max(0,a-.15)
  toe_roll=23 if b<3.1 else 20
  heel_roll=-17 if b<3.1 else -13
  target=(new,lane,float(yaw))
  if t<toe_start:
   # The landing foot accepts weight through heel, then rolls onto sole.
   if last_strike>=0 and t<last_strike+.12:
    roll=last_heel*(1-ease((t-last_strike)/.12))
    return anchor_pose(contact,roll,HEEL_PIVOT),roll,contact[2],'heel_load'
   return anchor_pose(contact,0,0),0.,contact[2],'flat'
  if t<a:
   roll=toe_roll*ease((t-toe_start)/(a-toe_start))
   return anchor_pose(contact,roll,TOE_PIVOT),roll,contact[2],'toe_off'
  if t<b:
   q=(t-a)/(b-a);f=ease(q)
   p=anchor_pose(contact,toe_roll,TOE_PIVOT);goal=anchor_pose(target,heel_roll,HEEL_PIVOT)
   # Keep the swing natural: the knee leads the free foot, then reaches
   # the heel contact on the established next footprint.
   pos=[lerp(p[i],goal[i],f) for i in range(3)]
   pos[1]=curve([(0,p[1]),(.23,p[1]+.027),(.48,max(p[1],goal[1])+.041),(.76,goal[1]+.018),(1,goal[1])],q)
   roll=curve([(0,toe_roll),(.14,toe_roll+2),(.42,2),(.73,-8),(1,heel_roll)],q)
   return pos,roll,lerp(contact[2],target[2],f),'swing'
  contact=target;last_strike=b;last_heel=heel_roll
 if last_strike>=0 and t<last_strike+.12:
  roll=last_heel*(1-ease((t-last_strike)/.12))
  return anchor_pose(contact,roll,HEEL_PIVOT),roll,contact[2],'heel_load'
 return anchor_pose(contact,0,0),0.,contact[2],'flat'
def sample(t):
 # Authored whole-body key poses, not a repeating oscillator. Five footsteps,
 # explicit weight-bearing transitions, asymmetry confined to the occupied arm.
 # Coordinates remain the original 1.93m scene path and 3.43s story beat.
 def k(values):return curve(values,t)
 lateral=k([(0,.113),(.12,.094),(.36,.054),(.60,.105),(.76,.140),(1.00,.172),(1.24,.116),(1.40,.085),(1.64,.054),(1.88,.104),(2.04,.139),(2.28,.172),(2.52,.118),(2.68,.088),(2.92,.066),(3.16,.111),(3.43,.113)])
 drop=k([(0,0),(.12,-.010),(.36,.003),(.60,-.037),(.76,-.025),(1.00,.004),(1.24,-.037),(1.40,-.025),(1.64,.004),(1.88,-.037),(2.04,-.025),(2.28,.004),(2.52,-.037),(2.68,-.027),(2.92,-.005),(3.16,-.007),(3.43,0)])
 hipYaw=k([(0,0),(.22,-2),(.60,5.5),(1.24,-5.5),(1.88,5.5),(2.52,-5.5),(2.92,1.4),(3.43,0)])
 hipRoll=k([(0,0),(.36,3.5),(.60,.4),(1.00,-3.5),(1.24,-.4),(1.64,3.5),(1.88,.4),(2.28,-3.5),(2.52,-.4),(2.92,2.4),(3.43,0)])
 spineTwist=k([(0,0),(.30,2),(.68,-6.8),(1.32,6.8),(1.96,-6.8),(2.60,6.8),(3.10,-1.5),(3.43,0)])
 spineTilt=k([(0,0),(.36,-2.5),(.60,.7),(1.00,2.5),(1.24,-.7),(1.64,-2.5),(1.88,.7),(2.28,2.5),(2.52,-.7),(2.92,-1.5),(3.43,0)])
 pitch=k([(0,0),(.18,3),(.36,2.2),(.60,3.8),(1.00,2.1),(1.24,3.8),(1.64,2.1),(1.88,3.8),(2.28,2.1),(2.52,3.3),(2.92,1.4),(3.43,0)])
 leftfront=k([(0,.04),(.24,-.04),(.62,-.155),(.96,.025),(1.28,.205),(1.60,.045),(1.92,-.155),(2.24,.025),(2.56,.205),(2.90,.03),(3.16,-.018),(3.43,.09)])
 rightfront=k([(0,.04),(.27,.073),(.78,.117),(1.40,-.040),(2.05,.117),(2.69,-.040),(3.13,.052),(3.43,.058)])
 bagroll=k([(0,0),(.28,-1),(.85,5.5),(1.48,-5.5),(2.12,5.5),(2.76,-5.5),(3.10,1.5),(3.43,0)])
 bagyaw=k([(0,0),(.4,-1.5),(.87,2.0),(1.51,-2.0),(2.15,2.0),(2.79,-2.0),(3.43,0)])
 gaze=k([(0,0),(.25,.55),(.8,.3),(1.65,.55),(2.4,.75),(3.02,1.0),(3.43,1.0)])
 left,leftroll,leftyaw,lphase=foot(t,'L');right,rightroll,rightyaw,rphase=foot(t,'R')
 for pos in (left,right): pos[1]-=.002*(1-ease(t/.055)*ease((duration-t)/.055))
 return dict(t=t,pelvis=[root_x(t),PELVIS_BASE+drop,lateral],yaw=100.,pelvisyaw=hipYaw,pelvispitch=1.5*pitch/3.8,pelvisroll=hipRoll,pitch=pitch,twist=spineTwist,tilt=spineTilt,
  left=left,right=right,leftroll=leftroll,rightroll=rightroll,leftyaw=leftyaw,rightyaw=rightyaw,
  leftphase=lphase,rightphase=rphase,leftplant=lphase=='flat',rightplant=rphase=='flat',
  leftfront=leftfront,rightfront=rightfront,gaze=gaze,bagroll=bagroll,bagyaw=bagyaw)
def v(unity):return Vector((6.34-unity[0],-(unity[2]-.113),unity[1]))
up=Vector((0,0,1))
def Q(axis,degrees):return Quaternion(axis,radians(degrees))
def facing(degrees):return Q(up,-degrees)@Vector((0,-1,0))
def update():bpy.context.view_layer.update()
def rot(b,q):
 m=b.matrix.copy(); b.matrix=Matrix.Translation(m.translation)@(q@m.to_quaternion()).to_matrix().to_4x4()
def solve(a,b,e,goal,pole):
 A,B,E=(bones[n] for n in (a,b,e))
 start=A.head.copy();first=B.head-start;second=E.head-B.head
 aa=first.length;bb=second.length; delta=goal-start; axis=delta.normalized()
 d=clamp(delta.length,abs(aa-bb)+.001,aa+bb-.001)
 bend=pole-axis*pole.dot(axis)
 if bend.length<.0001:bend=first-axis*first.dot(axis)
 bend.normalize()
 along=(aa*aa-bb*bb+d*d)/(2*d)
 elbow=axis*along+bend*math.sqrt(max(0,aa*aa-along*along))
 rot(A,first.rotation_difference(elbow)); update()
 rot(B,(E.head-B.head).rotation_difference(start+axis*d-B.head));update()
 return (E.head-goal).length
def reset(p):
 for b in bones:b.matrix_basis=Matrix.Identity(4)
 r=Q(up,-p['yaw']); root=bones['Root']
 target=v(p['pelvis']); shift=target-r@rest['Hips'].translation
 root.matrix=Matrix.Translation(shift)@r.to_matrix().to_4x4()@rest['Root']
 update()
 front=facing(p['yaw']);side=front.cross(up).normalized()
 # Blender side matches the imported Unity side after the axis conversion.
 rot(bones['Hips'],Q(up,-p['pelvisyaw'])@Q(side,-p['pelvispitch'])@Q(front,-p['pelvisroll']))
 update()
 # Deliberate spine and torso counter-rotation distributed across real vertebrae.
 for name,w in [('Spine',.22),('Spine1',.33),('Spine2',.45)]:
  rot(bones[name],Q(up,-p['twist']*w)@Q(side,-p['pitch']*w)@Q(front,-p['tilt']*w));update()
 return front,side
def set_foot(p,name,goal,roll,yaw):
 front=facing(yaw);side=front.cross(up).normalized()
 # Knee bends in the actual walking direction while sole orientation is independent
 # of pelvis twist. The original bind foot includes the trainer's heel/sole pitch.
 err=solve(name+'UpLeg',name+'Leg',name+'Foot',v(goal),front)
 b=bones[name+'Foot']; q=Q(side,-roll)@Q(up,-yaw)@rest[name+'Foot'].to_quaternion()
 b.matrix=Matrix.Translation(b.head)@q.to_matrix().to_4x4();update()
 return err
def sole_min(indices):
 deps=bpy.context.evaluated_depsgraph_get();obj=shoe.evaluated_get(deps);me=obj.to_mesh()
 try:return min((obj.matrix_world@me.vertices[i].co).z for i in indices)
 finally:obj.to_mesh_clear()
def pose(p,calibrate=True):
 front,side=reset(p)
 # Lower pelvis only if actual anatomical reach requires it.
 correction=0.
 for key,name in [('left','Left'),('right','Right')]:
  hip=bones[name+'UpLeg'].head;target=v(p[key]);delta=hip-target
  reach=(bones[name+'Leg'].head-hip).length+(bones[name+'Foot'].head-bones[name+'Leg'].head).length-.0035
  drop=delta.z-math.sqrt(max(.001,reach*reach-delta.x*delta.x-delta.y*delta.y))
  correction=max(correction,drop)
 if correction>0 and .00001<p['t']<duration-.00001:
  p['pelvis'][1]-=correction;front,side=reset(p)
 p['reachCorrection']=correction
 # Animate shoulder girdle, bend elbow and orient palm through actual anatomical
 # hand axes. Free arm has full visible pendulum; bag arm is smaller and delayed.
 for name,key,sgn in [('Left','leftfront',-1),('Right','rightfront',1)]:
  sway=p[key]; cl=bones[name+'Shoulder']; out=side*sgn
  angle=clamp(sway/.205,-1,1)*(4.7 if name=='Left' else 2.4)
  rot(cl,Q(up,-sgn*angle)@Q(front,sgn*abs(angle)*.2));update()
  shoulder=bones[name+'Arm'].head
  wrist=shoulder+front*sway+out*(.105 if name=='Right' else .082)-up*(.416-.045*abs(sway)/.205)
  solve(name+'Arm',name+'ForeArm',name+'Hand',wrist,-front*.65+out*.52-up*.18)
  hand=bones[name+'Hand']; middle=bones[name+'HandMiddle1']; index=bones[name+'HandIndex1']; pinky=bones[name+'HandPinky1']
  finger=(middle.head-hand.head).normalized(); palm=finger.cross(index.head-pinky.head).normalized()*sgn
  fore=(hand.head-bones[name+'ForeArm'].head).normalized()
  desired=(fore*.9-up*.10+front*(.13 if name=='Right' else .045)).normalized()
  swing=finger.rotation_difference(desired);rot(hand,swing);update()
  palm=(swing@palm);want=-out
  a=palm-desired*palm.dot(desired);b=want-desired*want.dot(desired)
  if a.length>.001 and b.length>.001:
   a.normalize();b.normalize();roll=math.atan2(desired.dot(a.cross(b)),a.dot(b));rot(hand,Quaternion(desired,roll));update()
  # The source model's hand shapes include neutral anatomical curl; no straight,
  # stiff fingers. Grip fingers curl around the two real leather handles.
  for digit in ('Index','Middle','Ring','Pinky','Thumb'):
   for joint in range(1,4):
    n=name+'Hand'+digit+str(joint)
    if n in relaxed: bones[n].matrix_basis=relaxed[n].copy()
  update()
  if name in ('Right','Left'):
   for digit in ('Index','Middle','Ring','Pinky'):
    for joint,amount in enumerate((24,37,18) if name=='Right' else (9,17,8),start=1):
     b=bones[name+'Hand'+digit+str(joint)];direction=(b.tail-b.head).normalized();toward=-out
     axis=direction.cross(toward)
     if axis.length>.001:rot(b,Q(axis.normalized(),amount));update()
 for footkey,name,indices in [('left','Left',left_indices),('right','Right',right_indices)]:
  goal=p[footkey];err=set_foot(p,name,goal,p[footkey+'roll'],p[footkey+'yaw'])
  minimum=sole_min(indices)
  # Exact endpoint contact equals the existing farewell poses. Interior samples
  # are calibrated against the actual skinned trainer geometry, not an empty rig.
  if calibrate and .00001<p['t']<duration-.00001:
   floor=.002
   correction=(floor-minimum) if p[footkey+'phase']!='swing' else max(0,floor-minimum)
   if abs(correction)>.0005:
    goal[1]+=correction;err=set_foot(p,name,goal,p[footkey+'roll'],p[footkey+'yaw'])
    minimum=sole_min(indices)
  p[footkey+'error']=err;p[footkey+'sole']=minimum
 # Head stays aware of Adam while the shoulder girdle counter-rotates. A real
 # visual target and explicit neck/head split avoid puppet-like head oscillation.
 head=bones['Head'];neck=bones['Neck'];to=v([8.91,1.48,-.062])-head.head
 flat=Vector((to.x,to.y,0)).normalized();yaw=math.degrees(math.atan2(up.dot(front.cross(flat)),front.dot(flat)))
 yaw=clamp(yaw,-15,15)*(.60+.40*p['gaze'])
 pitch=clamp(math.degrees(math.atan2(to.z,math.hypot(to.x,to.y))),-7,7)*.7
 headTarget=Q(up,yaw)@Q(side,-pitch)@Q(up,-p['yaw'])@rest['Head'].to_quaternion()
 neckTarget=Q(up,yaw*.48)@Q(side,-pitch*.35)@Q(up,-p['yaw'])@rest['Neck'].to_quaternion()
 neck.matrix=Matrix.Translation(neck.head)@neckTarget.to_matrix().to_4x4();update()
 head.matrix=Matrix.Translation(head.head)@headTarget.to_matrix().to_4x4();update()
 # Exact bag grip, tied to the palm centre and the actual .233m padded handles.
 wrist=bones['RightHand'];middle=bones['RightHandMiddle1'];ring=bones['RightHandRing1']
 grip=wrist.head.lerp((middle.head+ring.head)*.5,.84)-side*.011
 bagBasis=Q(up,-p['yaw']-90);bagRotation=bagBasis@Q(up,-p['bagyaw'])@Q(Vector((0,-1,0)),-p['bagroll'])
 p['bag_position']=list(grip-bagRotation@Vector((0,0,.233)))
 p['bag_rotation']=list(bagRotation)
# Take the modeler's authentic relaxed finger pose, before building this new action.
rig.animation_data_create();rig.animation_data.action=bpy.data.actions.get('Sonya_RelaxedNeutral');bpy.context.scene.frame_set(1);update()
relaxed={b.name:b.matrix_basis.copy() for b in bones if 'Hand' in b.name and b.name not in ('LeftHand','RightHand')}
rig.animation_data_clear()
scene=bpy.context.scene
scene.render.fps=30
scene.frame_start=1;scene.frame_end=intervals+1
for b in bones:b.rotation_mode='QUATERNION'
samples=[]
previous_quaternions={}
for i in range(intervals+1):
 t=duration*i/intervals;p=sample(t);pose(p)
 samples.append(p)
 for b in bones:
  # Full 64-bone action; no runtime reconstruction of individual arms or torso.
  q=b.rotation_quaternion.copy()
  if b.name in previous_quaternions and q.dot(previous_quaternions[b.name])<0:q.negate();b.rotation_quaternion=q
  previous_quaternions[b.name]=q.copy()
  b.keyframe_insert('location',frame=i+1,group=b.name)
  b.keyframe_insert('rotation_quaternion',frame=i+1,group=b.name)
if rig.animation_data and rig.animation_data.action:
 rig.animation_data.action.name='Sonya_Hallway_FullBody_3p43'
 # Every frame is explicitly authored; no interpolation overshoot at planted foot beats.
 for slot in rig.animation_data.action.slots:
  try:
   for layer in rig.animation_data.action.layers:
    for strip in layer.strips:
     cb=strip.channelbag(slot)
     if cb:
      for fc in cb.fcurves:
       for k in fc.keyframe_points:k.interpolation='LINEAR'
  except Exception:pass
(out/'samples.json').write_text(json.dumps(samples,indent=2))
metrics=dict(left_error_max=max(p['left'+'error'] for p in samples),right_error_max=max(p['right'+'error'] for p in samples),
 left_sole_min=min(p['leftsole'] for p in samples),right_sole_min=min(p['rightsole'] for p in samples),
 planted_left_max=max(p['leftsole'] for p in samples if p['leftplant']),planted_right_max=max(p['rightsole'] for p in samples if p['rightplant']),
 root_distance=samples[-1]['pelvis'][0]-samples[0]['pelvis'][0],frames=len(samples))
for side in ('left','right'):
 drift=[math.dist(a[side],b[side]) for a,b in zip(samples,samples[1:]) if a[side+'plant'] and b[side+'plant']]
 metrics[side+'_max_planted_frame_drift']=max(drift)
 metrics[side+'_max_toe_roll']=max(p[side+'roll'] for p in samples)
 metrics[side+'_max_heel_roll']=min(p[side+'roll'] for p in samples)
metrics['max_anatomical_pelvis_correction']=max(p['reachCorrection'] for p in samples)
(out/'rig_metrics.json').write_text(json.dumps(metrics,indent=2));print('METRICS',metrics)
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'SonyaHallwayWalk.blend'))
if '--render' in sys.argv:
 # A neutral studio motion check, not the Unity hallway. Fixed wide camera and
 # checker floor reveal any feet sliding relative to the ground.
 scene.render.engine='BLENDER_WORKBENCH'
 scene.render.resolution_x=720;scene.render.resolution_y=480;scene.render.resolution_percentage=100
 scene.render.threads_mode='FIXED';scene.render.threads=1
 sh=scene.display.shading
 sh.light='STUDIO';sh.studiolight_rotate_z=.45;sh.color_type='MATERIAL';sh.show_shadows=True
 sh.show_cavity=True;sh.cavity_type='BOTH';sh.show_specular_highlight=True
 sh.background_type='WORLD'; scene.world.color=(.075,.075,.075)
 # Floor has tiled strips along the actual direction of progression.
 for ix in range(-8,3):
  for iy in range(-2,3):
   bpy.ops.mesh.primitive_cube_add(size=1,location=(ix*.34,iy*.34,-.025))
   tile=bpy.context.object;tile.scale=(.337,.337,.048)
   mat=bpy.data.materials.new('floor tile');mat.diffuse_color=(.21,.23,.25,1) if (ix+iy)%2 else (.29,.31,.33,1)
   tile.data.materials.append(mat)
 camdata=bpy.data.cameras.new('Walk review');cam=bpy.data.objects.new('Walk review',camdata);scene.collection.objects.link(cam);scene.camera=cam
 cam.location=(-2.65,-4.5,2.0);look=Vector((-.93,0,.81));cam.rotation_euler=(look-cam.location).to_track_quat('-Z','Y').to_euler()
 camdata.type='ORTHO';camdata.ortho_scale=3.65
 frames=out/'preview_frames';frames.mkdir(exist_ok=True)
 for i in range(1,intervals+2,4):
  scene.frame_set(i);scene.render.filepath=str(frames/f'walk-{i:03}.png');bpy.ops.render.render(write_still=True)
print('COMPLETE',out)
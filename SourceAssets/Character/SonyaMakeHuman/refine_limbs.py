"""Sonya MakeHuman V3 limb refinement. Face/hair/hoodie remain bit-exact.
Only jeans envelope and minor sneaker weight normalization change in rest geometry.
The two relaxed standing poses are real saved rig actions, not a camera illusion.
"""
import bpy,sys,math,json,hashlib,struct
from pathlib import Path
from mathutils import Vector,Matrix,Quaternion
from math import sin,cos,pi,sqrt,atan2
v=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.open_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V2.blend'))
rig=bpy.data.objects['Sonya_Rig'];body=bpy.data.objects['Anatomical head, neck and hands'];pants=bpy.data.objects['Casual denim and tee'];shoes=bpy.data.objects['Ivory sneakers'];
for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update()
def digest(o):
 h=hashlib.sha256()
 for p in o.data.vertices:
  h.update(struct.pack('fff',*p.co))
  for g in p.groups:h.update(struct.pack('If',g.group,g.weight))
 if o.data.shape_keys:
  for k in o.data.shape_keys.key_blocks:
   h.update(k.name.encode())
   for p in k.data:h.update(struct.pack('fff',*p.co))
 return h.hexdigest()
locked={o.name:digest(o) for o in bpy.context.scene.objects if o.type=='MESH' and o not in [pants,shoes]}
rest={b.name:tuple(tuple(x for x in row) for row in b.matrix_local) for b in rig.data.bones}
# Measured rest cross sections of the licensed denim: its fabric centre had
# 1–1.5 cm inward displacement above knee and outward displacement below knee.
# Retain worn texture and all topology, recenter the actual pants around the
# leg chain and smoothly interpolate near-symmetric straight leg widths.
W=pants.matrix_world;inv=W.inverted(); orig=[W@p.co for p in pants.data.vertices]
def center(x,z):
 side='Left' if x>0 else 'Right';u=rig.data.bones[side+'UpLeg'];l=rig.data.bones[side+'Leg'];f=rig.data.bones[side+'Foot']
 A,B=(u.head_local,l.head_local) if z>l.head_local.z else (l.head_local,f.head_local)
 t=max(0,min(1,(z-A.z)/(B.z-A.z)));return A.lerp(B,t).x
# Smooth cross-section fit from original actual widths. Use a single shared
# monotonic width envelope; preserve cloth asymmetry 20% and avoid pinching.
Z=[.09,.13,.19,.25,.31,.37,.43,.49,.55,.61,.67,.73,.79]
width=[.115,.119,.122,.125,.129,.132,.136,.140,.148,.157,.171,.187,.192]
def interp(xs,ys,x):
 if x<=xs[0]:return ys[0]
 if x>=xs[-1]:return ys[-1]
 for i in range(len(xs)-1):
  if xs[i]<=x<=xs[i+1]:
   t=(x-xs[i])/(xs[i+1]-xs[i]);t=t*t*(3-2*t);return ys[i]*(1-t)+ys[i+1]*t
samples={}
for side in [-1,1]:
 rows=[]
 for z in Z:
  ps=[p for p in orig if p.x*side>0 and abs(p.z-z)<.038 and p.z<.82]
  if not ps:rows.append(None);continue
  left=min(p.x for p in ps);right=max(p.x for p in ps);rows.append(((right+left)*.5,right-left))
 # For empty extreme bins use nearest valid; all central bins should be valid.
 for i,q in enumerate(rows):
  if q is None:rows[i]=next(rows[j] for j in sorted(range(len(rows)),key=lambda j:abs(j-i)) if rows[j] is not None)
 oldcenter=[q[0] for q in rows];oldwidth=[q[1] for q in rows];samples[side]=(oldcenter,oldwidth)
maxdelta=0
for p in pants.data.vertices:
 q=orig[p.index].copy();x,y,z=q
 if z<.085 or z>.785 or abs(x)<.012:continue
 side=1 if x>0 else -1;centers,oldwidth=samples[side];oldc=interp(Z,centers,z);oldw=interp(Z,oldwidth,z);desired=interp(Z,width,z);newc=center(x,z)
 # Keep hem and upper thigh waist transitions intact, distribute smoothly.
 blend=max(0,min(1,(z-.084)/.06))*max(0,min(1,(.785-z)/.105));blend=blend*blend*(3-2*blend)
 correction=blend*.82*(newc-oldc);scale=1+blend*.82*(max(.86,min(1.25,desired/max(.07,oldw)))-1)
 q.x=oldc+(x-oldc)*scale+correction;maxdelta=max(maxdelta,(q-orig[p.index]).length);p.co=inv@q
pants.data.update()
# Official MPFB weights already align 4168 sampled hand vertices and 486 denim
# limb vertices without opposite-side weights. Normalize the two tiny shoe
# rounding discrepancies without changing bone ownership.
shoe_norm=0
for p in shoes.data.vertices:
 gs=[g for g in p.groups if shoes.vertex_groups[g.group].name in rig.data.bones];total=sum(g.weight for g in gs)
 if total>1e-8 and abs(total-1)>.0009:
  vals=[(g.group,g.weight/total) for g in gs]
  for i,w in vals:shoes.vertex_groups[i].add([p.index],w,'REPLACE')
  shoe_norm+=1
assert all(digest(bpy.data.objects[n])==q for n,q in locked.items())
assert all(tuple(tuple(x for x in row) for row in rig.data.bones[n].matrix_local)==q for n,q in rest.items())
# Correct shoulder, wrist and foot alignment in actual saved articulated pose.
# Bone geometry remains the official MakeHuman rest skeleton; both poses are
# usable by the locomotion/retargeting author without further bone edits.
def rotate_at(rig,name,q):
 p=rig.pose.bones[name];a=p.head.copy();p.matrix=Matrix.Translation(a)@q.to_matrix().to_4x4()@Matrix.Translation(-a)@p.matrix;bpy.context.view_layer.update()
def align(rig,name,direction):
 p=rig.pose.bones[name];q=(p.tail-p.head).normalized().rotation_difference(Vector(direction).normalized());rotate_at(rig,name,q)
def palm_data(side,s):
 p=rig.pose.bones;w=p[side+'Hand'].head;idx=p[side+'HandIndex1'].head;pin=p[side+'HandPinky1'].head;mid=p[side+'HandMiddle1'].head
 along=(mid-w).normalized();across=(idx-pin).normalized();normal=along.cross(across).normalized()*s
 return along,normal,across

def pose(openhands=False):
 for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
 bpy.context.view_layer.update();report={}
 for side,s in [('Left',1),('Right',-1)]:
  # Let the clavicle sink slightly, elbows loose, forearms aligned down.
  align(rig,side+'Shoulder',(s*.134,-.002,-.027))
  align(rig,side+'Arm',(s*(.057 if openhands else .052),-.008,-.240))
  align(rig,side+'ForeArm',(s*(.028 if openhands else .026),-.016,-.224))
  along,n,across=palm_data(side,s)
  d=Vector((s*.018,-.012,-1.)).normalized();want=Vector((-s,-.08,0));want=(want-d*want.dot(d)).normalized()
  q0=along.rotation_difference(d);n0=q0@n;n0=(n0-d*n0.dot(d)).normalized();angle=atan2(d.dot(n0.cross(want)),n0.dot(want));q=Quaternion(d,angle)@q0;rotate_at(rig,side+'Hand',q)
  # Use the actual palm plane and preserve each digit's natural spread, with
  # graduated gentle flex instead of the original overly curved wrist/claw.
  d,pn,ac=palm_data(side,s);flexes={'Index':(7,14,20),'Middle':(8,16,24),'Ring':(10,19,27),'Pinky':(12,21,30)}
  for finger,angles in flexes.items():
   p=rig.pose.bones[side+'Hand'+finger+'1'];f=(p.tail-p.head).normalized();flat=(f-pn*f.dot(pn)).normalized()
   # Keep original anatomical knuckle spread; use actual palm axis rather than
   # a global guessed bone rotation axis.
   if flat.dot(d)<.8:flat=flat.lerp(d,.28).normalized()
   for i,ang in enumerate(angles,1):
    rad=math.radians(ang*(.64 if openhands else 1));align(rig,side+'Hand'+finger+str(i),flat*cos(rad)+pn*sin(rad))
  # Thumb is anatomically distinct. Retain its origin and natural opposition,
  # reduce hyperextension only; do not force it into the four-finger plane.
  for i in (1,2,3):
   p=rig.pose.bones[side+'HandThumb'+str(i)];f=(p.tail-p.head).normalized();align(rig,p.name,(f*.97+pn*.06+d*.045).normalized())
  # Anatomical leg alignment: knee in the actual hip-to-ankle plane, 7–9°
  # natural flex, feet planted and toes turned slightly outward symmetrically.
  up=rig.pose.bones[side+'UpLeg'];lo=rig.pose.bones[side+'Leg'];foot=rig.pose.bones[side+'Foot'];toe=rig.pose.bones[side+'ToeBase'];A=up.head.copy();l1=up.length;l2=lo.length;fv=foot.tail-foot.head;tv=toe.tail-toe.head
  x=s*(.122 if openhands else .111);y=A.y-.004;dist=(l1+l2)*(.9978 if openhands else .9983);horizontal=(x-A.x)**2+(y-A.y)**2;target=Vector((x,y,A.z-sqrt(max(.01,dist*dist-horizontal))))
  axis=(target-A).normalized();r=(l1*l1-l2*l2+dist*dist)/(2*dist);h=sqrt(max(0,l1*l1-r*r));bend=Vector((0,-1,0));bend=(bend-axis*bend.dot(axis)).normalized();K=A+r*axis+h*bend
  align(rig,side+'UpLeg',K-A);align(rig,side+'Leg',target-rig.pose.bones[side+'Leg'].head)
  yaw=Quaternion((0,0,1),s*math.radians(7));align(rig,side+'Foot',yaw@fv);align(rig,side+'ToeBase',yaw@tv)
  up=rig.pose.bones[side+'UpLeg'];lo=rig.pose.bones[side+'Leg'];foot=rig.pose.bones[side+'Foot'];wrist=rig.pose.bones[side+'Hand'];fore=rig.pose.bones[side+'ForeArm'];d,pn,ac=palm_data(side,s)
  report[side]={'hip':list(up.head),'knee':list(lo.head),'ankle':list(foot.head),'knee_flex_deg':math.degrees((up.tail-up.head).angle(lo.tail-lo.head)),'frontal_knee_deviation_m':abs(lo.head.x-(up.head.x+(foot.head.x-up.head.x)*(up.head.z-lo.head.z)/(up.head.z-foot.head.z))),'wrist_deviation_deg':math.degrees((fore.tail-fore.head).angle(d)),'palmar_inward_dot':pn.dot(Vector((-s,0,0))),'foot_direction':list((foot.tail-foot.head).normalized()),'finger_tip':{f:list(rig.pose.bones[side+'Hand'+f+'3'].tail) for f in flexes}}
 return report

def make_action(name,opened):
 rig.animation_data_create();rig.animation_data.action=None;report=pose(opened);bpy.context.scene.frame_set(1)
 for p in rig.pose.bones:
  # MPFB rig uses XYZ, preserve the current rotation mode and zero positions.
  p.keyframe_insert(data_path='location',frame=1,group=p.name);p.keyframe_insert(data_path='rotation_euler' if p.rotation_mode!='QUATERNION' else 'rotation_quaternion',frame=1,group=p.name);p.keyframe_insert(data_path='scale',frame=1,group=p.name)
 action=rig.animation_data.action;action.name=name;action.use_fake_user=True
 return report
report={'neutral':make_action('Sonya_RelaxedNeutral',False),'hands_open':make_action('Sonya_RelaxedHandsOpen',True),'max_jeans_vertex_adjustment_m':maxdelta,'normalized_shoe_vertices':shoe_norm,'locked_identity_meshes':locked,'rest_bones_exact':len(rest)}
rig.animation_data.action=None
for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update();bpy.context.preferences.filepaths.save_version=0
(v/'Source'/'limb_audit_v3.json').write_text(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V3.blend'),compress=True)
print('COMPLETE',json.dumps(report,indent=2))

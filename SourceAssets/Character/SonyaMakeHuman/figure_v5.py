import bpy,sys,addon_utils,math,json,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.kdtree import KDTree
import numpy as np
v=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.open_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V4.blend'))
tools=v.parent/'FP_DotSonyaPortrait_MakeHuman_20261229'/'Tools';import bl_ext.user_default
bl_ext.user_default.__path__.append(str(tools));addon_utils.enable('bl_ext.user_default.mpfb',default_set=True,persistent=True)
from bl_ext.user_default.mpfb.services.targetservice import TargetService
body=bpy.data.objects['Anatomical head, neck and hands'];rig=bpy.data.objects['Sonya_Rig'];targets={'breast/female-young-averagemuscle-averageweight-maxcup-averagefirmness':.30,'torso/measure-bust-circ-incr':.12,'torso/measure-hips-circ-incr':.30,'torso/measure-waist-circ-decr':.45};basis=body.data.shape_keys.key_blocks[0];orig=[a.co.copy() for a in basis.data];offsets=[Vector((0,0,0)) for a in orig]
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
def fade(p):return smooth((p.z-.745)/.105)*smooth((1.405-p.z)/.1)*smooth((.25-abs(p.x))/.065)
for target,weight in targets.items():
 k=TargetService.load_target(body,str(tools/'mpfb'/'data'/'targets'/(target+'.target.gz')),weight=0)
 for i,(p,kp) in enumerate(zip(orig,k.data)):
  offsets[i] += (kp.co-p)*weight*fade(p)
 body.shape_key_remove(k)
# Transfer the actual official local target displacements using a spatial field
# from the nearest 8 surface/helper vertices; preserve all non-torso geometry.
tree=KDTree(len(orig));
for i,p in enumerate(orig):tree.insert(p,i)
tree.balance()
changed={'Anatomical head, neck and hands','Casual denim and tee','Relaxed zip hoodie'}
def digest(o):return hashlib.sha256(np.asarray([tuple(v.co) for v in o.data.vertices],dtype=np.float64).tobytes()).hexdigest()
locked={o.name:digest(o) for o in bpy.context.scene.objects if o.type=='MESH' and o.name not in changed};bones={b.name:[list(r) for r in b.matrix_local] for b in rig.data.bones};stats={}
for o in [bpy.data.objects['Casual denim and tee'],bpy.data.objects['Relaxed zip hoodie']]:
 maxd=0;count=0
 for vert in o.data.vertices:
  p=o.matrix_world@vert.co;x,y,z=p
  if fade(p)==0:continue
  arm=sum(g.weight for g in vert.groups if any(t in o.vertex_groups[g.group].name for t in ('Arm','Hand','Shoulder')))
  if arm>.20:continue
  pairs=tree.find_n(p,8);weights=[1/(d+.012)**2 for _,i,d in pairs];delta=Vector((0,0,0))
  for (_,i,d),w in zip(pairs,weights):delta+=offsets[i]*w
  delta*=fade(p)*(1-smooth(arm/.20))/sum(weights)
  vert.co += o.matrix_world.inverted().to_3x3()@delta
  maxd=max(maxd,delta.length);count+=delta.length>1e-6
 o.data.update();stats[o.name]={'changed_vertices':count,'max_delta_m':maxd}
# Every pre-existing expression target gets the identical offset; its relative
# shape is exactly preserved; face, neck, arms, hand, leg geometry excluded.
for key in body.data.shape_keys.key_blocks:
 for i,delta in enumerate(offsets):
  if delta.length>1e-8:key.data[i].co+=delta
body.data.update();stats[body.name]={'changed_vertices':sum(d.length>1e-8 for d in offsets),'max_delta_m':max(d.length for d in offsets)}
assert locked=={o.name:digest(o) for o in bpy.context.scene.objects if o.type=='MESH' and o.name not in changed};assert bones=={b.name:[list(r) for r in b.matrix_local] for b in rig.data.bones};assert all(d.length==0 for p,d in zip(orig,offsets) if p.z<=.745 or p.z>=1.405 or abs(p.x)>=.25)
(v/'Source'/'figure_audit.json').write_text(json.dumps({'official_mpfb_targets':targets,'locked_meshes':locked,'rest_bones_exact':len(bones),'morphs':stats},indent=2));bpy.ops.file.pack_all();bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V5.blend'),compress=True);print('COMPLETE',stats)

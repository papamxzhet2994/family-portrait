import bpy,json,math,random,os,numpy as np
from pathlib import Path
from mathutils import Vector,Matrix,Quaternion
from mathutils.bvhtree import BVHTree
p=Path(__file__).parent;base=Path(os.environ.get('FP_PROJECT_ROOT', str(p.parents[3])))
D=json.loads((p/'legacy_geometry.json').read_text())
M=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
B={x['name']:M@Vector(x['world']) for x in D['bones']}
names=list(B);parent={x['name']:x['parent'] for x in D['bones']}
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def srgb(a):return a/12.92 if a<=.04045 else ((a+.055)/1.055)**2.4
def oldtexture(name,emission=False):
 data=np.frombuffer((p/(name+('_emission' if emission else '_color')+'.rgba')).read_bytes(),dtype=np.uint8).astype(np.float32)/255
 im=bpy.data.images.new(name+(' emission' if emission else ' atlas'),128,128,alpha=True)
 im.pixels.foreach_set(data);im.pack()
 im.colorspace_settings.name='Non-Color' if emission else 'sRGB'
 return im
def mat_old(echo=False):
 name='old_echo' if echo else 'old_real';m=bpy.data.materials.new(name);m.use_nodes=True
 n=m.node_tree.nodes;l=m.node_tree.links;bs=next(node for node in n if node.type=='BSDF_PRINCIPLED');bs.inputs['Roughness'].default_value=.77
 im=n.new('ShaderNodeTexImage');im.image=oldtexture(name);im.interpolation='Closest';l.new(im.outputs['Color'],bs.inputs['Base Color'])
 em=n.new('ShaderNodeTexImage');em.image=oldtexture(name,True);em.interpolation='Closest';l.new(em.outputs['Color'],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=1
 if echo: l.new(im.outputs['Alpha'],bs.inputs['Alpha']);m.surface_render_method='DITHERED'
 return m
oldmat=mat_old()
def artmat(name,albedo,normal=None,saturation=.75,value=.91,echo=False,headset=False):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;bs=next(node for node in n if node.type=='BSDF_PRINCIPLED')
 bs.inputs['Roughness'].default_value=.78 if not headset else .56
 im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(albedo),check_existing=True);im.image.pack()
 h=n.new('ShaderNodeHueSaturation');h.inputs['Saturation'].default_value=.20 if echo else saturation;h.inputs['Value'].default_value=.82 if echo else value;l.new(im.outputs['Color'],h.inputs['Color'])
 mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
 l.new(h.outputs['Color'],mix.inputs[1]);mix.inputs[2].default_value=(.48,.76,1,1) if echo else (1,1,1,1)
 if not echo and not headset:
  attr=n.new('ShaderNodeVertexColor');attr.layer_name='OtherMeWear';l.new(attr.outputs['Color'],mix.inputs[2])
 l.new(mix.outputs[0],bs.inputs['Base Color'])
 if normal:
  nm=n.new('ShaderNodeTexImage');nm.image=bpy.data.images.load(str(normal),check_existing=True);nm.image.colorspace_settings.name='Non-Color';nm.image.pack()
  nm2=n.new('ShaderNodeNormalMap');nm2.inputs['Strength'].default_value=.7;l.new(nm.outputs['Color'],nm2.inputs['Color']);l.new(nm2.outputs['Normal'],bs.inputs['Normal'])
 if echo: bs.inputs['Alpha'].default_value=.55;m.surface_render_method='DITHERED'
 if headset and not echo:bs.inputs['Emission Color'].default_value=(.22,.025,.006,1);bs.inputs['Emission Strength'].default_value=.12
 return m
ap=base/'Assets/_Game/Art/Models/AdamPlayable'
bodymat=artmat('Other Me worn Adam body',ap/'Adam_Color.jpg',ap/'Adam_Normal.png',.66,.86)
padmat=artmat('Other Me damaged actual headphones',ap/'Adam_Rebuild_Atlas.png',None,.92,.89,headset=True)
bodyecho=artmat('Other Me cold reflective body',ap/'Adam_Color.jpg',ap/'Adam_Normal.png',.66,.86,echo=True)
padecho=artmat('Other Me cold reflective pads',ap/'Adam_Rebuild_Atlas.png',None,.92,.89,echo=True,headset=True)
oldecho=mat_old(True)
def simple(name,col,rough=.8):
 m=bpy.data.materials.new(name);m.diffuse_color=col;m.use_nodes=True;b=next(node for node in m.node_tree.nodes if node.type=='BSDF_PRINCIPLED');b.inputs['Base Color'].default_value=col;b.inputs['Roughness'].default_value=rough;return m
scar_mat=simple('Dark uneven facial fault',(.009,.014,.017,1),.64)
scar_edge=simple('Silvered broken mirror edge',(.34,.42,.45,1),.31)
metal_mat=simple('Headband damaged exposed metal',(.18,.16,.13,1),.58)
# Solid volumetric absence, not skin, smoke, or a face texture. The cold grazing
# rim is very subtle; most of the material is near-black in normal incident light.
def voidmat(name,echo=False,reflective=False):
 m=simple(name,(.003,.005,.009,1) if not echo else (.015,.038,.057,1),.70 if not reflective else .42)
 n=m.node_tree.nodes;l=m.node_tree.links;bs=next(x for x in n if x.type=='BSDF_PRINCIPLED')
 fresnel=n.new('ShaderNodeFresnel');fresnel.inputs['IOR'].default_value=1.19
 ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.0;ramp.color_ramp.elements[0].color=(.0003,.0005,.0009,1) if not echo else (.004,.012,.020,1);ramp.color_ramp.elements[1].position=.93;ramp.color_ramp.elements[1].color=(.019,.032,.048,1) if not echo else (.040,.095,.15,1)
 l.new(fresnel.outputs['Fac'],ramp.inputs[0]);l.new(ramp.outputs['Color'],bs.inputs['Base Color'])
 bs.inputs['Specular IOR Level'].default_value=.10 if not reflective else .25
 bs.inputs['Metallic'].default_value=.20 if reflective else .0
 bs.inputs['Roughness'].default_value=.84 if not reflective else .46
 # Dense felt-like spectral surface: very low contrast roughness variation,
 # only breaks up the grazing light, never creates facial markings.
 noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=38;noise.inputs['Detail'].default_value=3;noise.inputs['Roughness'].default_value=.75
 bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.16;bump.inputs['Distance'].default_value=.012;l.new(noise.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],bs.inputs['Normal'])
 if echo:bs.inputs['Alpha'].default_value=.55;m.surface_render_method='DITHERED'
 return m
shadow=voidmat('Empty shadow — solid void')
shadowEcho=voidmat('Empty shadow — cold false reflection',True)
fragmentMat=voidmat('Split mirror — dark floating fracture',reflective=True)
fragmentEcho=voidmat('Split mirror — cold false fracture',True,True)
# Cloth material is tactile and directional, not painted-on postprocessing.
def woven(name,col,echo=False,thread=False):
 m=simple(name,col,.91);n=m.node_tree.nodes;l=m.node_tree.links;bs=next(x for x in n if x.type=='BSDF_PRINCIPLED')
 tex=n.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=155 if not thread else 220;tex.inputs['Detail'].default_value=2.2;tex.inputs['Roughness'].default_value=.75
 ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].color=tuple(x*.55 for x in col[:3])+(1,);ramp.color_ramp.elements[1].color=tuple(x*1.35 for x in col[:3])+(1,);l.new(tex.outputs['Fac'],ramp.inputs[0]);l.new(ramp.outputs['Color'],bs.inputs['Base Color'])
 bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.30;bump.inputs['Distance'].default_value=.009 if not thread else .003;l.new(tex.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],bs.inputs['Normal'])
 if echo:bs.inputs['Alpha'].default_value=.55;m.surface_render_method='DITHERED'
 return m
collarmat=woven('Faded torn rib-knit collar',(.040,.041,.039,1))
patchmat=woven('Weathered dark brown-grey canvas repair',(.029,.031,.026,1))
threadmat=woven('Faded repair thread',(.175,.153,.113,1),thread=True)
collarEcho=woven('Echo rib-knit collar',(.023,.045,.062,1),True)
patchEcho=woven('Echo repair canvas',(.026,.05,.068,1),True)
threadEcho=woven('Echo repair thread',(.09,.14,.18,1),True,True)
sleevemat=artmat('Sagging sleeve — actual Adam worn fabric',ap/'Adam_Color.jpg',ap/'Adam_Normal.png',.66,.86)
sleeveEcho=artmat('Sagging sleeve — cold copied fabric',ap/'Adam_Color.jpg',ap/'Adam_Normal.png',.66,.86,echo=True)
# Layer cloth micro detail on the actual Adam map, retaining its original Normal.
for cloth in (bodymat,bodyecho,sleevemat,sleeveEcho):
 n=cloth.node_tree.nodes;l=cloth.node_tree.links;bs=next(x for x in n if x.type=='BSDF_PRINCIPLED');tex=n.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=145;tex.inputs['Detail'].default_value=2.3
 bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.20;bump.inputs['Distance'].default_value=.005;l.new(tex.outputs['Fac'],bump.inputs['Height'])
 old=next((x for x in list(l) if x.to_socket==bs.inputs['Normal']),None)
 if old:l.new(old.from_socket,bump.inputs['Normal'])
 l.new(bump.outputs['Normal'],bs.inputs['Normal'])

# Actual original C# rest mesh and exact rigid skin data.
class Geo:
 def __init__(self,n,materials):self.name=n;self.v=[];self.f=[];self.uv=[];self.w=[];self.m=[];self.c=[];self.materials=materials
 def vertex(self,v,w,color=(1,1,1,1)):
  self.v.append(Vector(v));self.w.append(w);self.c.append(color);return len(self.v)-1
 def face(self,ids,uv=None,material=0):self.f.append(tuple(ids));self.uv.append(uv or [(0,0)]*len(ids));self.m.append(material)
 def obj(self,name=None,verts=None,weights=True):
  me=bpy.data.meshes.new(name or self.name);me.from_pydata(verts or self.v,[],self.f);me.update()
  ob=bpy.data.objects.new(name or self.name,me);bpy.context.collection.objects.link(ob)
  for m in self.materials:me.materials.append(m)
  uv=me.uv_layers.new(name='SurfaceUV')
  colors=me.color_attributes.new(name='OtherMeWear',type='FLOAT_COLOR',domain='POINT')
  for i,c in enumerate(self.c):colors.data[i].color=c
  for i,poly in enumerate(me.polygons):
   poly.material_index=self.m[i];poly.use_smooth=not self.name.startswith('Old')
   for k,l in enumerate(poly.loop_indices):uv.data[l].uv=self.uv[i][k]
  if weights:
   vg={n:ob.vertex_groups.new(name=n) for n in names}
   for i,ws in enumerate(self.w):
    for n,wt in ws.items():vg[n].add([i],wt,'REPLACE')
  return ob

oldg=Geo('Old original sculpt', [oldmat])
for v,idx in zip(D['vertices'],D['weights']):oldg.vertex(M@Vector(v),{names[idx]:1.})
for i in range(0,len(D['indices']),3):
 ids=D['indices'][i:i+3];oldg.face(ids,[D['uv'][j] for j in ids])
# Donor: exact current player actor, not an archived or alternate portrait.
bpy.ops.import_scene.fbx(filepath=str(base/'Assets/_Game/Art/Models/YoungMan/YoungMan.fbx'))
donor=bpy.data.objects['Body'];rig0=bpy.data.objects['Hero_Rig']
S={b.name:rig0.matrix_world@b.head_local for b in rig0.data.bones}
T={b.name:rig0.matrix_world@b.tail_local for b in rig0.data.bones}
key=donor.data.shape_keys.key_blocks
basis=key['Basis'];morph=key['Anger'];fear=key['Fear'];scream=key['Scream']
# Torso maps explicit canonical anatomical landmarks; limb segments use rest-axis swing,
# not a uniform stretch. Bone influence interpolation keeps shoulders/elbows/knees welded.
def clamp(a):return max(0.,min(1.,a))
def smooth(a):a=clamp(a);return a*a*(3-2*a)
def lerp(a,b,t):return a+(b-a)*t
def axisfit(v,src,dst,snext,dnext,radscale,axscale=None):
 a=S[src];b=B[dst];sv=(snext-a);dv=(dnext-b);sl=sv.length;dl=dv.length
 sn=sv.normalized();dn=dv.normalized();t=(v-a).dot(sn);r=v-a-sn*t
 q=sn.rotation_difference(dn)
 return b + dn*t*(dl/sl if axscale is None else axscale)+(q@r)*radscale
def map_head(v):
 h=B['Head'];d=v-S['Head']
 # Real face shape retained; one compressed cheek and a subtle asymmetric brow.
 x=d.x*1.82; y=d.y*1.85; z=d.z*1.95+.087
 face=smooth((-d.y-.018)/.10)
 deform=smooth((d.x+.01)/.13)*face
 x-=.027*deform; z+=.018*deform
 y+=.029*deform*smooth((.18-abs(d.z-.065))/.18)
  # Left/right skull mismatch, one half appears drawn down toward the mirror crack.
 # Neck fold and head shift are art-only; all 37 joint anchors remain untouched.
 split=smooth((d.x-.006)/.082)*face
 x+=.027*split; z-=.040*split; y+=.041*split
 eye=math.exp(-((d.z-.118)/.032)**2)*face
 y+=.018*eye*(.4+.6*deform)
 tilt=Quaternion(Vector((0,1,0)),math.radians(-6))@Quaternion(Vector((1,0,0)),math.radians(-15))
 return h+Vector((-.010,-.014,.055))+tilt@Vector((x*1.03,y,z*1.04))
def torso(v):
 z=float(np.interp(v.z,[.55,.70,.87,1.017,1.206,1.452,1.545,1.70],[.64,.85,1.055,1.19,1.275,1.755,1.89,2.13]))
 w=2.06+ .24*smooth((v.z-.95)/.4)
 shift=-.018*smooth((v.z-1.14)/.42)
  # Pinched waist, curved thoracic silhouette and uneven cloth tension.
 waist=math.exp(-((v.z-.94)/.13)**2)
 upper=smooth((v.z-1.04)/.40)
 w*=1-.035*waist+.045*upper
  # Uneven hem and fabric drape, bound to existing pelvis/chest weights.
 hem=math.exp(-((v.z-.94)/.062)**2);fold=.022*hem*math.sin(21*v.x+5*v.y)+.015*hem*math.sin(39*v.x)
 # Keep mass but pull one cloth edge down as if supported by an unseen body.
 return Vector((v.x*w+shift-.012*upper,(v.y-.041)*2.12-.018*upper+.018*hem*math.sin(37*v.x),z+.017*upper*clamp(v.x/.15)+fold-.027*hem*smooth((v.x+.02)/.1)))
def hipmap(v,src,side):
 dest=side+'Hip';return axisfit(v,src,dest,S['Shin_'+src[-1]],B[side+'Knee'],2.00)
def shinmap(v,src,side):
 dest=side+'Knee';return axisfit(v,src,dest,S['Foot_'+src[-1]],B[side+'Ankle'],1.83)
def footmap(v,src,side):
 d=v-S[src];return B[side+'Ankle']+Vector((d.x*1.42,d.y*1.26,d.z*1.04))
def armmap(v,src,side,part):
 dest={'UpperArm':side+'Shoulder','Forearm':side+'Elbow','Hand':side+'Hand'}[part]
 if part=='UpperArm':return axisfit(v,src,dest,S['Forearm_'+src[-1]],B[side+'Elbow'],2.42 if side=='Left' else 2.51)
 if part=='Forearm':return axisfit(v,src,dest,S['Hand_'+src[-1]],B[side+'Hand'],2.02 if side=='Left' else 2.15)
 return axisfit(v,src,dest,T[src],B[dest]+Vector((0,.018,-.13)),1.64 if side=='Left' else 1.72,1.31 if side=='Left' else 1.43)
def convert(v,src):
 if src=='Head':return map_head(v),{'Head':1.}
 if src in ('Pelvis','Spine','Chest','Neck'):
  if src=='Neck':
   t=smooth((v.z-1.445)/.08);return torso(v).lerp(map_head(v),t),{'Throat':1-t,'Head':t}
  if src=='Spine':
   t=smooth((v.z-1.02)/.19);return torso(v),{'Pelvis':1-t,'Chest':t}
  return torso(v),{src:1.}
 part=src.rsplit('_',1)[0];side='Left' if src.endswith('_R') else 'Right'
 if part=='Clavicle':return torso(v),{side+'Collar':1}
 if part=='Thigh':return hipmap(v,src,side),{side+'Hip':1}
 if part=='Shin':return shinmap(v,src,side),{side+'Knee':1}
 if part=='Foot':
  x=footmap(v,src,side);t=smooth((-v.y-.025)/.12)
  return x,{side+'Ankle':1-t,side+'Toe':t}
 x=armmap(v,src,side,part)
 if part in ('Forearm','Hand') and side=='Right':
  # Reflected arm: tapered distal silhouette and slightly enlarged tired fingers.
  a=B[side+'Elbow'] if part=='Forearm' else B[side+'Hand']; r=x-a; x=a+Vector((r.x*1.00,r.y*1.00,r.z*(1.08 if part=='Hand' else 1.0)))
 dest={'UpperArm':side+'Shoulder','Forearm':side+'Elbow','Hand':side+'Hand'}[part]
 if part=='Hand':
  a=S[src];down=max(0,a.z-v.z);inside=(v.x-a.x)*(1 if side=='Left' else -1)
  thumb=.65*smooth((inside-.008)/.038)*smooth((.115-down)/.07)
  fingers=.70*smooth((down-.06)/.095)*(1-thumb)
  return x,{dest:1-thumb-fingers,side+'Thumb':thumb,side+'Claw':fingers}
 return x,{dest:1.}
newg=Geo('Adam clothing and shadow held form', [bodymat,shadow,collarmat,patchmat,threadmat,sleevemat])
for v in donor.data.vertices:
 # Add a restrained permanent expression from actual supplied mouth/face geometry.
 co=basis.data[v.index].co.copy()
 co+=.24*(morph.data[v.index].co-basis.data[v.index].co)+.14*(fear.data[v.index].co-basis.data[v.index].co)+.19*(scream.data[v.index].co-basis.data[v.index].co)+.19*(key['Mutation_JawDistention'].data[v.index].co-basis.data[v.index].co)+.42*(key['Mutation_SunkenCheeks'].data[v.index].co-basis.data[v.index].co)
 src=donor.matrix_world@co
 w0=donor.matrix_world@basis.data[v.index].co
 w={};dst=Vector((0,0,0));total=sum(g.weight for g in v.groups)
 for g in v.groups:
  if g.weight<=1e-5:continue
  bone=donor.vertex_groups[g.group].name
  pt,ws=convert(src,bone);wt=g.weight/total;dst+=pt*wt
  for n,a in ws.items():w[n]=w.get(n,0)+wt*a
 # A real mandible now follows the exact existing jaw. Brows deform narrowly.
 if 'Head' in w:
  face=smooth((-w0.y-.010)/.075)
  jaw=.75*smooth((1.610-w0.z)/.086)*face
  brow=.18*smooth((.035-abs(w0.z-1.655))/.035)*face
  hw=w['Head'];w['Head']*=1-jaw-brow;w['Jaw']=w.get('Jaw',0)+hw*jaw
  browbone='LeftBrow' if w0.x<.016 else 'RightBrow';w[browbone]=w.get(browbone,0)+hw*brow
 # Tint physical surface: bruised asymmetrical face, faded cloth, untouched UV.
 ishead=sum(w.get(n,0) for n in ('Head','Jaw','LeftBrow','RightBrow'))
 face=smooth((-w0.y-.022)/.08)
 patch=smooth((w0.x+.02)/.125)*face*ishead
 eye=math.exp(-((w0.z-1.652)/.027)**2)*face*ishead*.32
  # Almost-black silvered side of the face; another eye remains human.
 glass=smooth((w0.x+.015)/.095)*face*ishead
 glass*=.65+.35*smooth((w0.z-1.55)/.12)
 eye2=math.exp(-((w0.z-1.657)/.017)**2)*face*ishead
 darkeye=eye2*(.30+.68*glass)
 # Deliberately washed-out hand and neck skin, broken dark seam on shirt.
 fabric=smooth((1.45-w0.z)/.12)*smooth((w0.z-.78)/.10)*smooth((-w0.y-.065)/.10)
 torn=math.exp(-((w0.x-.065-.09*(w0.z-1.07))/.024)**2)*fabric
 col=(max(.08,1-.77*glass-.28*darkeye-.58*torn),max(.10,1-.72*glass-.32*darkeye-.62*torn),max(.15,1-.50*glass-.27*darkeye-.58*torn),1)
 ordered=sorted(((n,t) for n,t in w.items() if t>1e-4),key=lambda q:q[1],reverse=True)[:4];total=sum(t for n,t in ordered);w={n:t/total for n,t in ordered}
 newg.vertex(dst,w,col)
uv=donor.data.uv_layers.active.data
# Remove all human face/hair/neck above the neckline, keeping actual current
# Adam shirt/trousers/shoes topology. Forearm/hand skin becomes shadow.
source_pos=[donor.matrix_world@basis.data[v.index].co for v in donor.data.vertices]
face_flags=[];use_edges={}
tex=bpy.data.images.load(str(ap/'Adam_Color.jpg'),check_existing=True);texw,texh=tex.size;raw=np.empty(texw*texh*4,dtype=np.float32);tex.pixels.foreach_get(raw);skinPixels=raw.reshape(texh,texw,4)
for f in donor.data.polygons:
 ids=list(f.vertices);c=sum((source_pos[i] for i in ids),Vector())/len(ids)
 head=sum(sum(newg.w[i].get(k,0) for k in ('Head','Jaw','LeftBrow','RightBrow','Throat')) for i in ids)/len(ids)
 # Keep collar fabric around the neck. All remaining head-weighted geometry
 # above this seam is removed entirely, including mouth, teeth, eyes and hair.
 remove=(c.z>1.515 and head>.40) or (c.z>1.460 and abs(c.x)<.102 and head>.56)
 face_flags.append(remove)
 if not remove:
  arm=sum(sum(newg.w[i].get(k,0) for k in ('LeftElbow','RightElbow','LeftHand','RightHand','LeftThumb','RightThumb','LeftClaw','RightClaw')) for i in ids)/len(ids)
    # The old source has some skin just below the sleeve weighted only to UpperArm.
  # Distinguish such regions by real UV color and shoulder influence, not angle.
  shoulder=sum(sum(newg.w[i].get(k,0) for k in ('LeftShoulder','RightShoulder','LeftCollar','RightCollar')) for i in ids)/len(ids)
  uvs=[uv[l].uv for l in f.loop_indices];q=sum(uvs,Vector((0,0)))/len(uvs);px=min(texw-1,max(0,int(q.x*texw)));py=min(texh-1,max(0,int(q.y*texh)));sample=skinPixels[py,px,:3]
  skinColor=float(sample.mean())>.23 and float(sample[0])>float(sample[2])*.90
  skin=arm>.065 or (shoulder>.34 and abs(c.x)>.17 and c.z<1.38 and skinColor) or (head>.25 and abs(c.x)<.115 and c.z>1.375)
  newg.face(ids,[tuple(uv[l].uv) for l in f.loop_indices],1 if skin else 0)
 for i,j in zip(ids,ids[1:]+ids[:1]):
  e=tuple(sorted((i,j)));use_edges.setdefault(e,set()).add(remove)
# Real interior collar: short inward/downward band at the actual cut boundary,
# no floating skin cap. All source weights preserved at the seam.
seam={}
for (i,j),status in use_edges.items():
 if len(status)!=2:continue
 for k in (i,j):
  if k not in seam:
   v=newg.v[k];inside=v.lerp(Vector((-.03,.01,v.z-.075)),.30);inside.z-=.032
   seam[k]=newg.vertex(inside,newg.w[k],(1,1,1,1))
 newg.face((i,j,seam[j],seam[i]),material=1)
# Original body silhouette continues to use the exact same actor rig. No Adam project asset edited.
assert len(newg.f)<11816 and len(seam)>0
# Bound core within old authored horizontal footprint. This leaves articulated limbs
# as before, and preserves shoulder/hip/socket/joint coordinates exactly.
# Smoothly cap only skin width at old actual silhouette envelope +/- .58 metres.
for i,v in enumerate(newg.v):
 if abs(v.x)>.565:
  sign=1 if v.x>0 else -1
  v.x=sign*(.565+.018*math.tanh((abs(v.x)-.565)/.018))
# Real new folded knit collar and worn canvas repairs. These are actual 3D
# surface-following mesh pieces, not floating sprites; weights are interpolated
# from the nearest existing body polygon and remain within the original rig.
clothBVH=BVHTree.FromPolygons(newg.v,newg.f,all_triangles=False)
def blendweights(face):
 ids=newg.f[face];w={}
 for i in ids:
  for n,a in newg.w[i].items():w[n]=w.get(n,0)+a/len(ids)
 seq=sorted(w.items(),key=lambda x:-x[1])[:4];total=sum(a for n,a in seq);return {n:a/total for n,a in seq}
def topPoint(x,y):
 loc,n,fi,d=clothBVH.ray_cast(Vector((x,y,2.10)),Vector((0,0,-1)),.63)
 if loc is None:return Vector((x,y,1.71)),{'Chest':1.}
 return loc+Vector((0,0,.0055)),blendweights(fi)
# Open collar band: outer edge rests on actual existing shoulder/neckline,
# inward edge folds down into the negative space and never caps the hole.
cn=32;outer=[];inner=[];cx=-.025;cy=-.018
for i in range(cn):
 a=2*math.pi*i/cn;r=1+.025*math.sin(7*a+.5)
 v,w=topPoint(cx+.224*math.cos(a)*r,cy+.152*math.sin(a)*r);outer.append(newg.vertex(v,w))
 v=v.lerp(Vector((cx,cy,v.z-.04)),.23);v.z-=.026+.009*math.sin(7*a+.2);inner.append(newg.vertex(v,w))
for i in range(cn):j=(i+1)%cn;newg.face((outer[i],outer[j],inner[j],inner[i]),material=2)
# Tiny paired thread traces follow each half of the rim, not a luminous ring.
for i in (0,3,6,9,12,15,18,21,24,27,30):
 j=(i+1)%cn;a=newg.v[outer[i]].lerp(newg.v[inner[i]],.25);b=newg.v[outer[j]].lerp(newg.v[inner[j]],.25);a.z+=.002;b.z+=.002
 c=a.lerp(b,.55);width=(b-a).cross(Vector((0,0,1))).normalized()*.0022;ids=[newg.vertex(a-width,newg.w[outer[i]]),newg.vertex(a+width,newg.w[outer[i]]),newg.vertex(c+width,newg.w[outer[j]]),newg.vertex(c-width,newg.w[outer[j]])];newg.face(ids,material=4)
def frontPoint(x,z,off=.006):
 loc,n,fi,d=clothBVH.ray_cast(Vector((x,-1.25,z)),Vector((0,1,0)),2.)
 if loc is None:return None
 return loc+n*off,blendweights(fi)
def patch(x0,x1,z0,z1):
 nx=5;nz=6;grid={}
 for iz in range(nz):
  for ix in range(nx):
   x=lerp(x0,x1,ix/(nx-1));z=lerp(z0,z1,iz/(nz-1));edge=ix in (0,nx-1) or iz in (0,nz-1)
   if edge:x+=.013*math.sin(ix*2.7+iz*1.9);z+=.012*math.cos(ix*2.1+iz*3.1)
   hit=frontPoint(x,z,.008)
   if hit is None:return
   loc,w=hit;grid[(ix,iz)]=(newg.vertex(loc,w),loc,w)
 for iz in range(nz-1):
  for ix in range(nx-1):newg.face(tuple(grid[k][0] for k in ((ix,iz),(ix+1,iz),(ix+1,iz+1),(ix,iz+1))),material=3)
 ring=[(i,0) for i in range(nx)]+[(nx-1,i) for i in range(1,nz)]+[(i,nz-1) for i in reversed(range(nx-1))]+[(0,i) for i in reversed(range(1,nz-1))]
 for k in range(len(ring)):
  a=grid[ring[k]];b=grid[ring[(k+1)%len(ring)]];v=a[1].lerp(b[1],.25);w=a[1].lerp(b[1],.72);v.y-=.003;w.y-=.003;side=(w-v).cross(Vector((0,-1,0))).normalized()*.0026
  newg.face((newg.vertex(v-side,a[2]),newg.vertex(v+side,a[2]),newg.vertex(w+side,b[2]),newg.vertex(w-side,b[2])),material=4)
# Restrained visible repairs: one shoulder tear and a knee patch. Real worn fabric,
# not additional floating accessories, leave the original shirt emblem readable.
patch(.20,.355,1.49,1.69)
patch(-.255,-.12,.47,.61)
# Oversized sleeve visibly hangs from the long side of the hollow costume.
# It continues the actual upper-shirt sleeve as a woven repair garment, with
# folds, open inner lining and an irregular lower hem. No detached accessory.
# Rigid endpoints stay aligned to exact original shoulder/elbow/hand anchors.
Nsl=36; sleeve=[];center=B['RightShoulder'];elbow=B['RightElbow'];hand=B['RightHand']
# top rows embedded within actual original dark shirt sleeve, lower rows hang
# outside as a real hollow cuff with additional fabric mass but no new hitbox.
slRows=[(1.47,.102,.107),(1.40,.120,.123),(1.33,.145,.145),(1.255,.153,.152),(1.18,.145,.148),(1.11,.137,.141),(1.045,.128,.132)]
for j,(z,rx,ry) in enumerate(slRows):
 ring=[];t=smooth((1.45-z)/.31);w={'RightShoulder':1-t,'RightElbow':t} if 0<t<1 else {'RightElbow' if t>=1 else 'RightShoulder':1.}
 for i in range(Nsl):
  a=2*math.pi*i/Nsl;fold=1+.145*math.sin(3*a+j*.43)+.055*math.sin(7*a-j*.33);sag=smooth((1.31-z)/.25);zz=z-sag*.038*(.5+.5*math.sin(3*a+.9))
  v=Vector((center.x+rx*math.cos(a)*fold,center.y+ry*math.sin(a)*fold+.018*sag,zz))
  v.x=min(.582,v.x);ring.append(newg.vertex(v,w))
 sleeve.append(ring)
for j in range(len(sleeve)-1):
 for i in range(Nsl):k=(i+1)%Nsl;newg.face((sleeve[j][i],sleeve[j+1][i],sleeve[j+1][k],sleeve[j][k]),[(.36+.13*i/Nsl,.125+.22*j/6),(.36+.13*i/Nsl,.125+.22*(j+1)/6),(.36+.13*(i+1)/Nsl,.125+.22*(j+1)/6),(.36+.13*(i+1)/Nsl,.125+.22*j/6)],5)
# Inner cuff folds inward/upwards; open tube reveals black shadow arm.
lining=[]
for i in range(Nsl):
 v=newg.v[sleeve[-1][i]];w=newg.w[sleeve[-1][i]];inner=Vector((center.x+(v.x-center.x)*.83,center.y+(v.y-center.y)*.83,v.z+.05));lining.append(newg.vertex(inner,w))
for i in range(Nsl):k=(i+1)%Nsl;newg.face((sleeve[-1][i],lining[i],lining[k],sleeve[-1][k]),material=2)
# Deliberate stitched seam couples old sleeve to long repair cloth. A dozen
# short thread strips conform to actual fold geometry, no floating outlines.
for row in (1,5):
 for i in range(0,Nsl,3):
  j=(i+1)%Nsl;a=newg.v[sleeve[row][i]].copy();b=newg.v[sleeve[row][j]].copy();r=Vector((a.x-center.x,a.y-center.y,0)).normalized()*.0025;a+=r;b+=r;c=a.lerp(b,.55);side=Vector((0,0,.0027));newg.face((newg.vertex(a-side,newg.w[sleeve[row][i]]),newg.vertex(a+side,newg.w[sleeve[row][i]]),newg.vertex(c+side,newg.w[sleeve[row][j]]),newg.vertex(c-side,newg.w[sleeve[row][j]])),material=4)
# Add actual authored headphones from the same donor identity; each connected
# mechanical part is bound to the existing independently animated joints.
bpy.ops.import_scene.fbx(filepath=str(ap/'AdamHeadphonesWorn.fbx'))
h=next(o for o in bpy.context.selected_objects if o.type=='MESH')
headg=Geo('Reflected Adam headphones',[padmat,metal_mat])
adj={v.index:set() for v in h.data.vertices}
for e in h.data.edges:
 u,v=e.vertices;adj[u].add(v);adj[v].add(u)
components=[];seen=set()
for v in adj:
 if v in seen:continue
 stack=[v];seen.add(v);c=[]
 while stack:
  a=stack.pop();c.append(a)
  for n in adj[a]:
   if n not in seen:seen.add(n);stack.append(n)
 components.append(c)
cm={v:i for i,c in enumerate(components) for v in c};centers=[sum((h.matrix_world@h.data.vertices[i].co for i in c),Vector())/len(c) for c in components]
ids={}
for v in h.data.vertices:
 a=h.matrix_world@v.co;center=centers[cm[v.index]]
 joint='Headband' if abs(center.x)<.035 else ('Cable' if center.z<-.10 else ('LeftPad' if center.x<0 else 'RightPad'))
 # Widen actual headset to match the distorted skull, not the player scale.
 tilt=Quaternion(Vector((0,1,0)),math.radians(-6))@Quaternion(Vector((1,0,0)),math.radians(-15))
 pos=B['Head']+Vector((-.010,-.014,.055))+tilt@Vector((a.x*2.43,a.y*2.34+.017,(a.z*2.20+.325)*1.04))
 if joint=='RightPad':pos+=Vector((.006,.015,.020))
 if joint=='Cable':pos+=Vector((-.006,.008,-.020))
 ids[v.index]=headg.vertex(pos,{joint:1.})
huv=h.data.uv_layers.active.data
for f in h.data.polygons:
 vs=[h.matrix_world@h.data.vertices[i].co for i in f.vertices]
 c=sum(vs,Vector())/len(vs)
 # Broken right crown strip: narrow gap in upper band, true geometry, not plate.
 if abs(centers[cm[f.vertices[0]]].x)<.035 and .025<c.x<.068 and c.z>.068:continue
 headg.face(tuple(ids[i] for i in f.vertices),[tuple(huv[l].uv) for l in f.loop_indices])
# Retain the original animated fracture pieces as they unfold only in final phase.
fracture=Geo('Original phase fracture geometry',[fragmentMat]);wanted={'CrownSplinter','LeftSplinter','RightSplinter','BackSplinter','RibFan','SplitSeam'}
for i in range(0,len(D['indices']),3):
 idx=D['indices'][i:i+3];n=names[D['weights'][idx[0]]]
 if n in wanted:
  js=[fracture.vertex(M@Vector(D['vertices'][j]),{n:1.}) for j in idx];fracture.face(js,[D['uv'][j] for j in idx])
# Original new shadow head: smooth irregular loft, no face, hair or facial
# markings. Floating black silhouette contracts into the hollow collar.
# Bone anchors remain exactly unchanged; lower ring follows the Throat.
scarg=Geo('Empty shadow — nonhuman head',[shadow])
rings=[(1.775,.029,.035,-.017,-.015),(1.825,.051,.056,-.020,-.022),(1.89,.082,.090,-.029,-.035),(1.96,.135,.131,-.043,-.050),(2.065,.194,.164,-.045,-.065),(2.18,.220,.178,-.065,-.073),(2.30,.239,.181,-.091,-.064),(2.40,.204,.156,-.105,-.055),(2.495,.145,.108,-.127,-.050),(2.545,.075,.061,-.099,-.045),(2.568,.011,.014,-.106,-.043)]
N=40;rr=[]
for j,(z,rx,ry,cx,cy) in enumerate(rings):
 ring=[];h=smooth((z-2.27)/.25)
 for i in range(N):
  a=2*math.pi*i/N;rad=1+.045*math.sin(3*a+j*.43)+h*(.13*math.sin(5*a+.6)+.065*math.cos(9*a-j*.21)); dent=.25*math.exp(-((z-2.21)/.15)**2)*max(0,math.cos(a-.10))**3;rad-=dent
  zz=z+h*.032*math.sin(5*a+.7)*(rx/.23)
  v=Vector((cx+rx*math.cos(a)*rad,cy+ry*math.sin(a)*rad,zz))
  t=smooth((z-1.80)/.16);ring.append(scarg.vertex(v,{'Head':t,'Throat':1-t} if 0<t<1 else {'Head' if t>=1 else 'Throat':1.}))
 rr.append(ring)
for j in range(len(rr)-1):
 for i in range(N):scarg.face((rr[j][i],rr[j][(i+1)%N],rr[j+1][(i+1)%N],rr[j+1][i]),[(i/N,j/(len(rr)-1)),((i+1)/N,j/(len(rr)-1)),((i+1)/N,(j+1)/(len(rr)-1)),(i/N,(j+1)/(len(rr)-1))])
bot=scarg.vertex((-.017,-.015,1.768),{'Throat':1.});top=scarg.vertex((-.106,-.043,2.573),{'Head':1.})
for i in range(N):
 scarg.face((bot,rr[0][(i+1)%N],rr[0][i]))
 scarg.face((top,rr[-1][i],rr[-1][(i+1)%N]))
# Remove donor objects only from this isolated Blender scene.
for ob in list(bpy.context.scene.objects):bpy.data.objects.remove(ob,do_unlink=True)
# Exact target rig, all names/rest anchors preserved; uniform bone orientation with Blender Y along Unity Y.
ad=bpy.data.armatures.new('OtherMe37ExactRest');arm=bpy.data.objects.new('OtherMe37ExactRest',ad);bpy.context.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm;arm.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for n in names:
 b=ad.edit_bones.new(n);b.head=B[n];b.tail=B[n]+Vector((0,0,.13));b.roll=0
 if parent[n] in B:b.parent=ad.edit_bones[parent[n]]
bpy.ops.object.mode_set(mode='OBJECT')
source_objs=[]
for g in [newg,headg,fracture,scarg]:
 ob=g.obj();mod=ob.modifiers.new('Exact existing bone skin','ARMATURE');mod.object=arm;ob.parent=arm;source_objs.append(ob)
# Export isolated game-ready donor for subsequent approved native binding. Old bone names/anchors exact.
bpy.ops.object.select_all(action='DESELECT');arm.select_set(True)
for ob in source_objs:ob.select_set(True)
bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath=str(p/'OtherMe_ShadowTextile_V7c.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_armature_deform_only=False)
for ob in [arm]+source_objs:ob.hide_render=True
# Exact offline pose from the original C# generator, not a Unity capture.
def mats(pose):
 out={}
 for q in D['poses'][pose]:
  n=q['name'];tr=M@Vector(q['local']);rot=Quaternion((q['rot'][3],*q['rot'][:3])).to_matrix()
  rb=M@rot@M.transposed();rs=Matrix.Diagonal(Vector((q['scale'][0],q['scale'][2],q['scale'][1])))
  ma=(rb@rs).to_4x4();ma.translation=tr
  out[n]=(out[parent[n]]@ma) if parent[n] in out else ma
 return {n:m@Matrix.Translation(-B[n]) for n,m in out.items()}
def deform(g,pose):
 mm=mats(pose)
 return [sum((mm[n]@v*t for n,t in w.items()),Vector()) for v,w in zip(g.v,g.w)]
old_pose={};new_pose={}
for pose in ('Idle','Rush','Late','Echo'):
 old_pose[pose]=[oldg.obj('Original '+pose,deform(oldg,pose),False)]
 new_pose[pose]=[g.obj(g.name+' '+pose,deform(g,pose),False) for g in [newg,headg,fracture,scarg]]
 if pose=='Echo':
  old_pose[pose][0].data.materials[0]=oldecho
  new_pose[pose][0].data.materials[0]=bodyecho
  new_pose[pose][0].data.materials[1]=shadowEcho
  new_pose[pose][0].data.materials[2]=collarEcho
  new_pose[pose][0].data.materials[3]=patchEcho
  new_pose[pose][0].data.materials[4]=threadEcho
  new_pose[pose][0].data.materials[5]=sleeveEcho
  new_pose[pose][1].data.materials[0]=padecho
  new_pose[pose][2].data.materials[0]=fragmentEcho
  new_pose[pose][3].data.materials[0]=shadowEcho
 for ob in old_pose[pose]+new_pose[pose]:ob.hide_render=True
# Save actual rest rig/source and baked identical poses for visual inspection.
audit={'source':'User supplied current gameplay YoungMan.fbx + AdamHeadphonesWorn.fbx; original 89ab571 C# mesh port exact; no project edits',
 'old_triangles':len(oldg.f),'new_body_triangles':len(newg.f),'new_headphone_faces':len(headg.f),'fracture_faces':len(fracture.f),'shadow_head_faces':len(scarg.f),'removed_human_faces':sum(face_flags),'collar_boundary_vertices':len(seam),
 'bones':D['bones'],'all_bones_count':len(names),'weighted':sum(len(v)>0 for v in newg.w),'max_influences':max(len(v) for v in newg.w),'max_weight_sum_error':max(abs(sum(v.values())-1) for v in newg.w),
 'body_bounds_blender':[[min(v[i] for v in newg.v),max(v[i] for v in newg.v)] for i in range(3)],
 'old_core_bounds_blender':[[min(v[i] for v,w in zip(oldg.v,oldg.w) if next(iter(w)) not in wanted|{'Cable','Headband','LeftPad','RightPad'}),max(v[i] for v,w in zip(oldg.v,oldg.w) if next(iter(w)) not in wanted|{'Cable','Headband','LeftPad','RightPad'})] for i in range(3)],
 'hurtbox_radius_m':.57,'hurtbox_height_m':2.12,'hurtbox_y_m':1.02,
 'body_bounds_by_height':{str(a):[[min(v[i] for v in newg.v if a<=v.z<a+.20),max(v[i] for v in newg.v if a<=v.z<a+.20)] for i in range(2)] for a in [.20,.40,.60,.80,1.,1.2,1.4,1.6,1.8,2.0]}}
(p/'model_audit.json').write_text(json.dumps(audit,indent=2))
# Preview: original old C# mesh and new exact same 37-bone pose, same neutral lighting, 2 cameras.
for ob in old_pose['Idle']:ob.hide_render=False;ob.location.x=-.95
for ob in new_pose['Idle']:ob.hide_render=False;ob.location.x=.95
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.001));floor=bpy.context.object;floor.data.materials.append(simple('Review neutral floor',(.13,.12,.11,1),.86))
scene=bpy.context.scene;scene.world.color=(.27,.27,.27)
def area(n,pos,power,sz,col,target=(0,0,1.35)):
 bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.name=n;o.data.energy=power;o.data.shape='DISK';o.data.size=sz;o.data.color=col;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,-4,5),440,3.8,(1,.86,.75));area('Fill',(3,-3,3),245,3,(.76,.86,1));area('Rim',(0,3,4),310,3,(.8,.85,1))
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
scene.render.engine='CYCLES';scene.cycles.samples=15;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=1050;scene.render.resolution_y=800;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG'
def view(label,az,el,scale,pose):
 for k,objects in old_pose.items():
  for o in objects:o.hide_render=k!=pose;o.location.x=-(1.65 if pose=='Late' else 1.35 if pose=='Rush' else 1.05)
 for k,objects in new_pose.items():
  for o in objects:o.hide_render=k!=pose;o.location.x=1.65 if pose=='Late' else 1.35 if pose=='Rush' else 1.05
 a=math.radians(az);e=math.radians(el);target=Vector((0,0,1.25));cam.location=target+Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)))*8;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
 scene.render.filepath=str(p/(label+'.png'));bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(p/'OtherMe_ShadowTextile_V7c.blend'))
view('OtherMe_Idle_Compare_ThreeQuarter',-72,20,4.3,'Idle')




# Additional exact stock poses. Their pivots/time/attack ranges are unchanged.
view('OtherMe_Rush_Compare_ThreeQuarter',-71,20,6.0,'Rush')


print('V7c exact silhouette sleeve UV cleanup done')

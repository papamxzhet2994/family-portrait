"""Original adult Sonya built with official MakeHuman MPFB 2.0.18 and CC0 system assets.
This design pass intentionally uses a newly generated body and fitted Mixamo Unity rig.
The old portrait is not modified. No Unity runtime compatibility is claimed at this stage.
"""
import bpy,sys,os,math,json,addon_utils,importlib
from pathlib import Path
from mathutils import Vector,Matrix
from math import sin,cos,pi,exp
repo=Path(sys.argv[sys.argv.index('--')+1]);stage=Path(sys.argv[sys.argv.index('--')+2]);assets=stage/'Tools'/'SystemAssets'; data=stage/'Tools'/'mpfb'/'data'
bpy.ops.wm.read_factory_settings(use_empty=True)
import bl_ext.user_default
bl_ext.user_default.__path__.append(str(stage/'Tools'))
addon_utils.enable('bl_ext.user_default.mpfb',default_set=True,persistent=True)
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService
from bl_ext.user_default.mpfb.services.locationservice import LocationService
from bl_ext.user_default.mpfb.services.rigservice import RigService
from bl_ext.user_default.mpfb.services.faceservice import FaceService
macro=TargetService.get_default_macro_info_dict();macro.update(gender=.015,age=.43,muscle=.38,weight=.47,proportions=.53,height=.51,cupsize=.40,firmness=.49,race=dict(caucasian=.90,asian=.08,african=.02))
body=HumanService.create_human(macro_detail_dict=macro,mask_helpers=True,scale=.109)
body.name='Sonya'
# Respect anatomically believable proportions, avoiding caricature. Every feature
# here is an official MakeHuman target, not a hand-warped facial mesh.
details={'head/head-oval':.25,'head/head-scale-vert-decr':.08,'head/head-fat-decr':.075,'chin/chin-width-decr':.08,'chin/chin-height-decr':.09,'chin/chin-prominent-incr':.085,'nose/nose-width1-decr':.11,'nose/nose-hump-decr':.10,'nose/nose-scale-depth-incr':.10,'mouth/mouth-scale-horiz-incr':.11,'mouth/mouth-upperlip-volume-incr':.085,'mouth/mouth-lowerlip-volume-incr':.11,'mouth/mouth-angles-up':.12,'cheek/*-cheek-bones-incr':.14,'cheek/*-cheek-volume-incr':.095,'eyes/*-eye-height2-decr':.06,'eyes/*-eye-scale-decr':.07,'eyes/*-eye-corner2-up':.07,'eyes/*-eye-bag-decr':.07,'eyebrows/eyebrows-angle-up':.08}
for name,w in details.items():
    for side in ['l','r'] if '*' in name else ['']:
        f=data/'targets'/(name.replace('*',side)+'.target.gz');assert f.is_file(),f
        TargetService.load_target(body,str(f),weight=w)
bpy.context.view_layer.update()
rig=HumanService.add_builtin_rig(body,'mixamo_unity',import_weights=True)
rig.name='Sonya_Rig'
def search(pattern,folder=None):
    lst=list(assets.rglob(pattern));
    if folder:lst=[p for p in lst if folder.lower() in str(p.parent).lower()]
    if not lst:raise FileNotFoundError(pattern)
    return lst[0]
def add_file(filename,kind,newname,folder=None,levels=1):
    p=search(filename,folder)
    obj=HumanService.add_mhclo_asset(str(p),body,asset_type=kind,subdiv_levels=levels,material_type='GAMEENGINE')
    obj.name=newname; print('ASSET',kind,p,obj.name,len(obj.data.vertices))
    return obj
skin=search('young_caucasian_female2.mhmat');HumanService.set_character_skin(str(skin),body,skin_type='GAMEENGINE',material_instances=False)
body.name='Anatomical head, neck and hands'
eye=add_file('high-poly.mhclo','Eyes','Irises and sclera','eyes',1)
# Select natural grey/green or hazel eyes without exaggerated iris scale.
# Direct independent game-engine material from the supplied licensed texture.
from bl_ext.user_default.mpfb.entities.material.mhmaterial import MhMaterial
from bl_ext.user_default.mpfb.entities.nodemodel.v2.materials.nodewrappergameengine import NodeWrapperGameEngine
m=eye.data.materials[0]
try:
    iris=search('brownlight.mhmat','eyes'); mh=MhMaterial();mh.populate_from_mhmat(str(iris));NodeWrapperGameEngine.create_instance(m.node_tree,mhmat=mh)
except Exception as e:print('Eye material default retained',e)
brows=add_file('eyebrow001.mhclo','Eyebrows','Eyebrows','eyebrows',0)
lashes=add_file('eyelashes01.mhclo','Eyelashes','Eyelashes','eyelashes',0)
teeth=add_file('teeth_base.mhclo','Teeth','Teeth','teeth',1)
tongue=add_file('tongue01.mhclo','Tongue','Tongue','tongue',1)
hair=add_file('long01.mhclo','Hair','Sonya soft layered hair','hair',1)
clothes=add_file('female_casualsuit01.mhclo','Clothes','Casual denim and tee','clothes',1)
shoes=add_file('shoes05.mhclo','Clothes','Ivory sneakers','clothes',1)
# Stylize only the original licensed garment, not body anatomy. Distinguish the
# torso and full-length blue denim (a common everyday outfit, no logo).
# The shirt is a neutral warm ivory cotton with woven bump and collar edge.
shirt=bpy.data.materials.new('Sonya_CottonTee');shirt.use_nodes=True
nds=shirt.node_tree.nodes; links=shirt.node_tree.links; bs=next(n for n in nds if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(.53,.47,.38,1);bs.inputs['Roughness'].default_value=.85;bs.inputs['Sheen Weight'].default_value=.20
noise=nds.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=370;noise.inputs['Detail'].default_value=2
bump=nds.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.20;bump.inputs['Distance'].default_value=.0008;links.new(noise.outputs['Fac'],bump.inputs['Height']);links.new(bump.outputs['Normal'],bs.inputs['Normal'])
clothes.data.materials.append(shirt);idx=len(clothes.data.materials)-1
# Find connected mesh islands; original casual suit combines separate shirt and jeans.
adj={i:[] for i in range(len(clothes.data.vertices))}
for e in clothes.data.edges:
    a,b=e.vertices;adj[a].append(b);adj[b].append(a)
seen=set();islands=[]
for i in range(len(clothes.data.vertices)):
    if i in seen:continue
    stack=[i];seen.add(i);seq=[]
    while stack:
        j=stack.pop();seq.append(j)
        for k in adj[j]:
            if k not in seen:seen.add(k);stack.append(k)
    islands.append(seq)
print('CLOTHING ISLANDS',[(len(s),min((clothes.matrix_world@clothes.data.vertices[i].co).z for i in s),max((clothes.matrix_world@clothes.data.vertices[i].co).z for i in s)) for s in sorted(islands,key=len,reverse=True)[:20]])
shirt_ids=set(i for seq in islands if sum((clothes.matrix_world@clothes.data.vertices[j].co).z for j in seq)/len(seq)>.97 for i in seq)
for face in clothes.data.polygons:
    if all(i in shirt_ids for i in face.vertices):face.material_index=idx
# Straight-leg denim: widen only lower leg garment, following its own local
# leg centre rather than modifying the body or footwear. Preserve waist seams.
W=clothes.matrix_world; inv=W.inverted()
orig=[W@v.co for v in clothes.data.vertices]
# Straight-leg tailoring uses measured garment cross-sections, not an arbitrary
# widening wave. Follow the actual MPFB leg centerline, smooth the silhouette.
def leg_center(p):
    side='Left' if p.x>0 else 'Right'; pre='mixamorig:'
    u=rig.data.bones[pre+side+'UpLeg'];l=rig.data.bones[pre+side+'Leg'];f=rig.data.bones[pre+side+'Foot']
    A,B=(u.head_local,l.head_local) if p.z>l.head_local.z else (l.head_local,f.head_local)
    t=max(0,min(1,(p.z-A.z)/(B.z-A.z)))
    return A.lerp(B,t)
for v in clothes.data.vertices:
    p=orig[v.index].copy();x,y,z=p
    if v.index in shirt_ids or z>.79 or z<.075:continue
    c=leg_center(p);near=[q for i,q in enumerate(orig) if i not in shirt_ids and q.x*x>0 and abs(q.z-z)<.038]
    if not near:continue
    rad=max(abs(q.x-leg_center(q).x) for q in near)
    target=.065+.009*max(0,min(1,(z-.23)/.25));blend=max(0,min(1,(.68-z)/.20))
    scale=1+(max(.84,min(1.70,target/max(.018,rad)))-1)*blend
    p.x=c.x+(x-c.x)*scale;p.y=c.y+(y-c.y)*(1+(scale-1)*.52);v.co=inv@p
clothes.data.update()
# Keep the long CC0 hair's individual swept strands, but shorten the very long
# rear curtain to a natural shoulder-level style. Preserve its skin binding.
for vertex in hair.data.vertices:
    p=hair.matrix_world@vertex.co
    if p.z<1.46:
        t=max(0,min(1,(1.46-p.z)/.32));p.z+=.125*t*t;p.x+=.004*math.sin(27*p.z+19*p.y)*t
        vertex.co=hair.matrix_world.inverted()@p
hair.data.update()
# Real author-fitted CC-BY hoodie with geometry, UV and material from the
# official MakeHuman asset pack. The official shirt underneath will be masked
# by the jacket; remove only upper suit island faces, retain the denim.
import bmesh
b=bmesh.new();b.from_mesh(clothes.data);b.verts.ensure_lookup_table()
remove=[f for f in b.faces if all(v.index in shirt_ids for v in f.verts) and (f.calc_center_median().z<1.29 or abs(f.calc_center_median().x)>.067 or f.calc_center_median().y>-.028)]
bmesh.ops.delete(b,geom=remove,context='FACES');b.to_mesh(clothes.data);b.free();clothes.data.update()
hoodie=add_file('elvs_hooded_sweat_jacket1.mhclo','Clothes','Relaxed zip hoodie','clothes',1)
# Art direction: worn matte slate cotton, not shiny synthetic rubber. Keep the
# licensed source seams/zip/drawstring atlas but recolour its dark woven pixels.
import numpy as np
hm=hoodie.data.materials[0];bs=next(n for n in hm.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Roughness'].default_value=.90;bs.inputs['Specular IOR Level'].default_value=.17;bs.inputs['Sheen Weight'].default_value=.16;bs.inputs['Sheen Roughness'].default_value=.82
for n in hm.node_tree.nodes:
    if n.type=='NORMAL_MAP':n.inputs['Strength'].default_value=.24
tex=hm.node_tree.nodes.get('DiffuseTexture');src=tex.image;w,h=src.size;pixels=np.empty(w*h*4,dtype=np.float32);src.pixels.foreach_get(pixels);rgba=pixels.reshape(h,w,4);lum=rgba[:,:,:3]@np.array([.2126,.7152,.0722]);
# A natural charcoal-slate garment. Dark zipper texture values and woven detail
# remain distinguishable; alpha/padding stays intact.
fabric=np.array([.074,.095,.113]);variation=.83+np.clip(np.sqrt(np.maximum(lum,0))*2.2,0,.62);color=fabric[None,None,:]*variation[:,:,None]+rgba[:,:,:3]*.26
mask=np.clip((.46-lum)/.16,0,1);out=rgba.copy();out[:,:,:3]=color*mask[:,:,None]+rgba[:,:,:3]*(1-mask[:,:,None]);out[:,:,:3]=np.clip(out[:,:,:3],0,1)
new=bpy.data.images.new('Sonya_HoodieSlate',width=w,height=h,alpha=True);new.pixels.foreach_set(out.ravel());new.file_format='PNG';new.filepath_raw=str(stage/'Source'/'Sonya_HoodieSlate.png');new.save();tex.image=new
alpha=hm.node_tree.nodes.get('AlphaMapTexture')
if alpha:alpha.image=new
# Fold the outer hood rim down toward the shoulders, reducing angular points.
for vertex in hoodie.data.vertices:
    p=hoodie.matrix_world@vertex.co;x,y,z=p
    t=max(0,min(1,(z-1.30)/.09))*max(0,min(1,(abs(x)-.10)/.055))
    p.z-=.026*t;p.y+=.007*t;vertex.co=hoodie.matrix_world.inverted()@p
hoodie.data.update()
# Natural satin hair, no plastic highlight.
for mat in hair.data.materials:
    p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Roughness'].default_value=.75;p.inputs['Specular IOR Level'].default_value=.21
# Keep all official MakeHuman base/asset weights and anatomical joints.
# Bake macro targets onto the rest mesh; add speech/blink expressions separately.
rig_bones={b.name:tuple(b.head_local) for b in rig.data.bones}
TargetService.bake_targets(body)
# Attach standard expression targets to the new anatomical topology.
expr=data/'targets'/'expression'/'units'/'caucasian'
for name,files in [('MouthOpen',['mouth-open.target.gz']),('Blink',['eye-left-closure.target.gz','eye-right-closure.target.gz'])]:
    keys=[]
    for fn in files:
        k=TargetService.load_target(body,str(expr/fn),weight=1);keys.append(k)
    bpy.context.view_layer.update();key=body.shape_key_add(name=name,from_mix=True)
    for k in keys:
        if k is not None:k.value=0
    key.value=0
    # Keep target keys at zero for source audit, not part of gameplay preview.
# Rename all Mixamo bones/groups to existing game names; preserve 64-bone rig.
for b in rig.data.bones:
    if b.name.startswith('mixamorig:'):b.name=b.name.split(':',1)[1]
# Blender propagates bone rename to bound groups; guard each mesh group if needed.
for obj in bpy.context.scene.objects:
    if obj.type=='MESH':
        for g in obj.vertex_groups:
            if g.name.startswith('mixamorig:'):g.name=g.name.split(':',1)[1]
        if obj.data and obj.data.vertices:
            for f in obj.data.polygons:f.use_smooth=True
# Preview uses a neutral natural relaxed standing pose; the exported asset remains
# a standard anatomically correct rest rig. No Unity retarget claim here.
# Pack source textures, preserving licensed asset attribution and morph settings.
for img in bpy.data.images:
    if img.source=='FILE' and img.filepath:img.filepath=bpy.path.abspath(img.filepath)
bpy.ops.file.pack_all();bpy.context.preferences.filepaths.save_version=0
(stage/'Source'/'phenotype_v2.json').write_text(json.dumps({'MPFB_version':'2.0.18','macro':macro,'details':details,'bones':{b.name:{'head':list(b.head_local),'tail':list(b.tail_local),'parent':b.parent.name if b.parent else None} for b in rig.data.bones},'meshes':[(o.name,len(o.data.vertices),len(o.data.polygons)) for o in bpy.context.scene.objects if o.type=='MESH']},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(stage/'Source'/'Sonya_MakeHuman_V2.blend'),compress=True)
print('COMPLETE',len(rig.data.bones),list(body.data.shape_keys.key_blocks.keys()) if body.data.shape_keys else [])

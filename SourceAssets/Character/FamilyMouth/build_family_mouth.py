"""Add MouthOpen to three approved Family V4.2 assets from the original rigged Blender archive.
CC0 mouth-open target and base topology from MakeHuman System Assets (data/).
"""
import sys
import argparse
import collections
import math
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector, Quaternion

NAMES=('Sonya','Elena','Viktor')
WIDTHS=(.022,.023,.025)
# MakeHuman's full open target is a physiologically wide pose. Use a moderate articulation in game.
PART=.65
JAW_DEGREES=9.0

def args():
    p=argparse.ArgumentParser()
    p.add_argument('--blend',type=Path,required=True)
    p.add_argument('--makehuman-data',type=Path,required=True)
    p.add_argument('--out',type=Path,required=True)
    p.add_argument('--preview',type=Path)
    p.add_argument('--strength',type=float,default=PART)
    return p.parse_args(sys.argv[sys.argv.index('--')+1:])

def signature(uv):
    return tuple(round(float(c)*1_000_000) for c in uv)

def uv_lookup(path):
    uvs=[]; table=collections.defaultdict(set)
    with path.open() as f:
        group=''
        for line in f:
            a=line.split()
            if not a:
                continue
            if a[0]=='vt':
                uvs.append(signature(a[1:3]))
            if a[0]=='g':
                group=a[1]
            if a[0]=='f' and group=='body':
                for token in a[1:]:
                    v,uv,*_=token.split('/')
                    table[uvs[int(uv)-1]].add(int(v)-1)
    return table

def on_mesh(m,lookup):
    support=collections.defaultdict(collections.Counter)
    for loop,value in zip(m.loops,m.uv_layers.active.data):
        guesses=lookup.get(signature(value.uv),set())
        for g in guesses:
            support[loop.vertex_index][g]+=1
    matches={i:c.most_common(1)[0][0] for i,c in support.items() if len(c)==1 or c.most_common(2)[0][1]>c.most_common(2)[1][1]}
    assert len(matches)>len(m.vertices)*.98,(m.name,len(matches),len(m.vertices))
    return matches

def target(path):
    data={}
    for line in path.read_text().splitlines():
        p=line.split()
        if len(p)==4 and p[0].isdigit():
            data[int(p[0])]=np.array([float(i) for i in p[1:]])
    return data

def rotation(pb, angle):
    q=pb.bone.matrix_local.to_quaternion()
    pb.rotation_mode='QUATERNION'
    pb.rotation_quaternion=q.inverted() @ Quaternion((1,0,0),math.radians(angle)) @ q

def arm_of(c):
    return next(o for o in c.objects if o.type=='ARMATURE')

def mesh_of(c,prefix):
    return next(o for o in c.objects if o.type=='MESH' and o.name.startswith(prefix))

def create_face(c,lookup,delta,k,strength):
    body=mesh_of(c,'Anatomical')
    matches=on_mesh(body.data,lookup)
    arm=arm_of(c)
    teeth=mesh_of(c,'Teeth')
    tongue=mesh_of(c,'Tongue')
    # Restore pre-existing jaw influences later only where the new correction does not own the face.
    groups=body.vertex_groups
    jaw=groups.get('Jaw')
    head=groups.get('Head')
    assert jaw and head
    basis=body.data.shape_keys.key_blocks[0] if body.data.shape_keys else body.shape_key_add(name='Basis',from_mix=False)
    open_key=body.shape_key_add(name='MouthOpen',from_mix=False)
    open_key.slider_min=0;open_key.slider_max=1
    count=0;shift=0
    # Character units: original height ~16.8 dm, scaled in the previous rig pass.
    scl=(.0967,.1010,.1050)[k]
    jaw_pos=arm.data.bones['Jaw'].head_local
    for v in body.data.vertices:
        displacement=delta.get(matches.get(v.index,-1))
        if displacement is None:
            continue
        x,y,z=v.co
        # The CC0 target includes brows/skull and helper vertices; avoid changing the approved upper face.
        top=max(0.,min(1.,(jaw_pos.z+.071-z)/.029))
        front=max(0.,min(1.,(jaw_pos.y+.017-y)/.035))
        factor=top*front*strength*scl
        if factor<=.00005:
            continue
        # MakeHuman axes x-right, y-up, z-forward; asset faces Blender -Y.
        mv=Vector((displacement[0],-displacement[2],displacement[1]))*factor
        open_key.data[v.index].co=basis.data[v.index].co+mv
        shift=max(shift,mv.length)
        count+=1
    # The blend shape includes skin/chin depression; make the outer shell independent of Jaw.
    # Retain exact rest vertices and neutral silhouette — only remap this one skin influence.
    for v in body.data.vertices:
        ww={g.group:g.weight for g in v.groups}
        if jaw.index in ww:
            new=min(1.,ww.get(head.index,0.)+ww[jaw.index])
            jaw.remove([v.index])
            head.add([v.index],new,'REPLACE')
    assert count>350 and shift>.010
    assert any(g.name=='Jaw' for g in teeth.vertex_groups) and any(g.name=='Jaw' for g in tongue.vertex_groups)
    print(c.name,'MOUTH_OPEN',count,'vertex deltas, max',f'{shift*1000:.2f} mm',flush=True)
    # The unmodified tongue is tall enough to fill the whole aperture in some oblique shots.
    # Withdraw its tip as the lips part; keep the rear anchored and let Jaw carry the whole mesh.
    tongue.shape_key_add(name='Basis',from_mix=False)
    tongue_key=tongue.shape_key_add(name='MouthOpen',from_mix=False)
    deep=max(v.co.y for v in tongue.data.vertices)
    shallow=min(v.co.y for v in tongue.data.vertices)
    for v in tongue.data.vertices:
        x,y,z=v.co
        w=max(0.,min(1.,(deep-y)/max(.001,deep-shallow)))
        w=w*w*(3.-2.*w)
        tongue_key.data[v.index].co=v.co+Vector((-.07*x*w,.013*w,-.010*w))
    # A small reveal on the front of the upper arch keeps incisor edges legible under the lip.
    # It is all zero at rest; lower teeth still follow the jaw conventionally.
    teeth.shape_key_add(name='Basis',from_mix=False)
    tooth_key=teeth.shape_key_add(name='MouthOpen',from_mix=False)
    head_group=teeth.vertex_groups['Head'].index
    anterior=min(v.co.y for v in teeth.data.vertices)
    for v in teeth.data.vertices:
        x,y,z=v.co
        wh=next((group.weight for group in v.groups if group.group==head_group),0.)
        w=wh*max(0.,min(1.,(anterior+.024-y)/.021))
        w=w*w*(3.-2.*w)
        lower=(1.-wh)*max(0.,min(1.,(anterior+.035-y)/.022))
        lower=lower*lower*(3.-2.*lower)
        tooth_key.data[v.index].co=v.co+Vector((0.,.002*lower-.0006*w,-.008*lower-.0022*w))
    return body,open_key,arm

def render(c, open_key, arm, where):
    # Test the exact approved face from the same neutral and speech poses.
    out=where;out.mkdir(parents=True,exist_ok=True)
    sc=bpy.context.scene
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.object.camera_add()
    cam=bpy.context.object;sc.camera=cam
    y=arm.data.bones['Jaw'].head_local.y
    z=arm.data.bones['Head'].head_local.z
    offset=bpy.data.objects[c.name].location.x
    sc.render.engine='BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples=16
    sc.render.resolution_x=560;sc.render.resolution_y=480
    sc.render.resolution_percentage=100
    sc.view_settings.view_transform='AgX'
    cam.data.type='ORTHO';cam.data.ortho_scale=.34
    where_target=Vector((offset,y-.045,z+.043))
    for other in NAMES:
        collection=bpy.data.collections[other]
        for o in collection.objects:
            o.hide_render=other!=c.name
    for d,frame_mask in [(0,'Neutral'),(.62,'Speech'),(1,'Peak')]:
        open_key.value=d
        for label in ('Teeth','Tongue'):
            internal=mesh_of(c,label)
            internal.data.shape_keys.key_blocks['MouthOpen'].value=d
        rotation(arm.pose.bones['Jaw'],JAW_DEGREES*d)
        for degrees in (0,32):
            a=math.radians(degrees)
            p=Vector((.85*math.sin(a),-.85*math.cos(a),.018))
            cam.location=where_target+p
            cam.rotation_euler=(-p).to_track_quat('-Z','Y').to_euler()
            sc.render.filepath=str(out/f'{c.name}_{frame_mask}_{degrees:02}.png')
            bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam,do_unlink=True)

def build(a):
    bpy.ops.wm.open_mainfile(filepath=str(a.blend.resolve()))
    bpy.context.scene.frame_set(1)
    bpy.context.preferences.filepaths.save_version=0
    a.out.mkdir(parents=True,exist_ok=True)
    u=uv_lookup(a.makehuman_data/'3dobjs/base.obj')
    d=target(a.makehuman_data/'targets/expression/units/caucasian/mouth-open.target')
    data=[]
    for k,n in enumerate(NAMES):
        c=bpy.data.collections[n]
        data.append((c,*create_face(c,u,d,k,a.strength)))
        bpy.context.view_layer.update()
    for c,body,key,arm in data:
        root=bpy.data.objects[c.name]
        pos=root.location[:];root.location.x=0.
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action='DESELECT')
        for o in c.objects:
            o.select_set(True)
        bpy.context.view_layer.objects.active=arm
        assert key.value==0.
        bpy.ops.export_scene.fbx(filepath=str((a.out/(c.name+'.fbx')).resolve()),
            use_selection=True,object_types={'EMPTY','MESH','ARMATURE'},add_leaf_bones=False,
            use_armature_deform_only=False,use_mesh_modifiers=False,mesh_smooth_type='FACE',
            bake_anim=False,path_mode='COPY',embed_textures=True,axis_forward='-Z',axis_up='Y',
            apply_scale_options='FBX_SCALE_UNITS')
        root.location=pos
    if a.preview:
        for c,_,key,arm in data:
            render(c,key,arm,a.preview)

if __name__=='__main__':
    build(args())

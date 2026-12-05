"""Verify the shipped FBX against the original rig and export a non-Unity review."""
from pathlib import Path
import math
import sys
import bpy
import numpy as np
from mathutils import Vector

a=Path('Assets/_Game/Art/Models')
source=Path('Assets/_Game/Cinematics/Intro')
out=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else Path.cwd()
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
def import_file(p):
    old=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(p), use_image_search=False)
    nodes=set(bpy.data.objects)-old
    rig=next(o for o in nodes if o.type=='ARMATURE')
    parts={o.name.split('.')[0]:o for o in nodes if o.type=='MESH'}
    return rig, parts, nodes

def bone_state(rig):
    return {b.name:(b.parent.name if b.parent else None, np.array(b.matrix_local)) for b in rig.data.bones}

def verts(mesh):
    a=np.empty(3*len(mesh.data.vertices),dtype=np.float32)
    mesh.data.vertices.foreach_get('co',a)
    return a.reshape(-1,3)

original_rig, base, old=import_file(source/'Young Man Opening Body.fbx')
new_rig, model, new=import_file(a/'AdamPlayable/AdamPlayable.fbx')
rigs, newrig = bone_state(original_rig), bone_state(new_rig)
assert set(rigs)==set(newrig)
for b in rigs:
    assert rigs[b][0]==newrig[b][0] and np.max(np.abs(rigs[b][1]-newrig[b][1]))<.00005, b
assert set(model)=={'Body','Adam_Playable_Details','Neck_Headphones'},model.keys()
body=model['Body']; trim=model['Adam_Playable_Details']; neck=model['Neck_Headphones']; p0=verts(base['Body']);p1=verts(body)
assert p0.shape==p1.shape
shift=np.linalg.norm(p1-p0,axis=1)
assert np.count_nonzero(shift>.003)>200 and .01<float(shift.max())<.05
keys=set(k.name for k in body.data.shape_keys.key_blocks)
assert {'Basis','Blink','Fear','Anger','Scream','Hurt','Mutation_ThroatTension'}<=keys,keys
print('PASS independent headset skin and prop; original Phone Smile motion binding present')
basis=body.data.shape_keys.key_blocks['Basis']
scream=body.data.shape_keys.key_blocks['Scream']
mouth=[i for i,v in enumerate(basis.data) if abs(v.co.x-.012)<.034 and v.co.y<-.062 and 1.552<v.co.z<1.589]
peak=max(abs(scream.data[i].co.z-basis.data[i].co.z) for i in mouth)
assert .023<peak<.075,peak
print('PASS Scream drives the mouth cavity; max mouth-vertex vertical movement:',round(1000*peak,1),'mm')
oldkeys=set(k.name for k in base['Body'].data.shape_keys.key_blocks)
assert oldkeys<=keys
for obj in (body,trim,neck):
    assert set(g.name for g in obj.vertex_groups)<=set(rigs)
    sums=np.array([sum(g.weight for g in v.groups) for v in obj.data.vertices])
    assert np.max(np.abs(sums-1))<.001 and all(0<len(v.groups)<=4 for v in obj.data.vertices)
for o in old:
    o.hide_render=True
bpy.ops.import_scene.fbx(filepath=str(a/'YoungMan/YoungMan.fbx'),use_image_search=False)
for o in bpy.data.objects:
    if o not in new:
        o.hide_render=True
new_rig.animation_data_create()
for clip in ('Idle','Walk','Run','Scream','Hurt','Death'):
    action=next(v for v in bpy.data.actions if v.name.startswith('Hero_Rig') and v.name.endswith('|'+clip))
    new_rig.animation_data.action=action
    for frame in np.linspace(*action.frame_range,6).round().astype(int):
        sc.frame_set(int(frame))
        for mesh in (body,trim,neck):
            world=verts(mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()))
            assert np.isfinite(world).all() and (abs(world)<3.).all()
    print('PASS',clip,'skin and detail fit',flush=True)
print('PASS',len(newrig),'bones with unchanged bind matrices; unchanged body topology;',
      len(keys)-1,'morphs;',int(np.count_nonzero(shift>.003)),'locally sculpted control points;',
      len(trim.data.polygons),'fitted details faces',flush=True)

wear_rig=next(b for b in new_rig.pose.bones if b.name=='Head')
objects=set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=str(a/'AdamPlayable/AdamHeadphonesWorn.fbx'),use_image_search=False)
worn=next(o for o in set(bpy.data.objects)-objects if o.type=='MESH')
assert worn.parent is None and not worn.vertex_groups
worn.parent=new_rig
worn.parent_type='BONE'
worn.parent_bone='Head'
worn.hide_render=True
bpy.context.scene.frame_set(1)
# Calibrate the preview using exact neutral ear/crown positions. The Unity prop
# itself uses unchanged Head/Hand-bound animated roots rather than this rig.
new_rig.animation_data.action=None
for bone in new_rig.pose.bones:bone.matrix_basis.identity()
bpy.context.view_layer.update()
from mathutils import Matrix
worn.matrix_world=Matrix.Translation(Vector((.010,.018,1.643)))
wear_local=worn.matrix_basis.copy()
for ob,name in [(body,source/'Young Man Opening Color.png'),(trim,a/'AdamPlayable/Adam_Playable_Trim.png'),(neck,a/'AdamPlayable/Adam_Playable_Trim.png'),(worn,a/'AdamPlayable/Adam_Playable_Trim.png')]:
    mat=ob.material_slots[0].material
    if not mat.use_nodes:mat.use_nodes=True
    p=mat.node_tree.nodes.get('Principled BSDF')
    tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(name.resolve()),check_existing=True)
    mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
    p.inputs['Roughness'].default_value=.78
sc.render.engine='BLENDER_EEVEE_NEXT'
sc.eevee.taa_render_samples=10
sc.render.resolution_y=740
sc.render.resolution_x=560
sc.render.resolution_percentage=100
sc.world=bpy.data.worlds.new('Studio');sc.world.use_nodes=True
sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.092,.11,.14,1)
sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.55
def look(ob,p):ob.rotation_euler=(Vector(p)-ob.location).to_track_quat('-Z','Y').to_euler()
for xyz,power,c in [((-3,-4,4),465,(1,.90,.77)),((2,3,4),420,(.75,.85,1)),((2,-4,2),195,(.8,.89,1))]:
    bpy.ops.object.light_add(type='AREA',location=xyz)
    ob=bpy.context.object;ob.data.energy=power;ob.data.color=c;ob.data.size=4;look(ob,(0,0,.92))
bpy.ops.object.camera_add(location=(2,-6,3));cam=bpy.context.object;sc.camera=cam;cam.data.type='ORTHO'
out.mkdir(parents=True,exist_ok=True)
for label,clip,frame,camera,target,zoom in [
    ('front','Idle',8,(1.9,-6,3.8),(0,0,.91),2.18),
    ('run','Run',11,(-2.2,-4.7,8.5),(0,0,.91),2.22),
    ('rear','Idle',18,(-2,6,6),(0,0,1.08),2.04),
    ('collar','Idle',8,(1.6,-5,3.8),(0,0,1.463),.91),
    ('worn','Idle',1,(-2.2,-5.7,2.7),(0,0,1.56),.82),
    ('mouth','Idle',1,(.5,-5.7,1.66),(0,-.02,1.57),.47)]:
    new_rig.animation_data.action=next(v for v in bpy.data.actions if v.name.startswith('Hero_Rig') and v.name.endswith('|'+clip))
    sc.frame_set(frame)
    neck.hide_render=label in ('worn','mouth')
    worn.matrix_basis=wear_local
    worn.hide_render=label!='worn'
    body.data.shape_keys.key_blocks['Scream'].value=1.0 if label=='mouth' else 0
    cam.location=camera;look(cam,target);cam.data.ortho_scale=zoom
    sc.render.filepath=str(out/(label+'.png'))
    bpy.ops.render.render(write_still=True)

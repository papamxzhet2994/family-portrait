"""Blender FBX round-trip, optional studio and gameplay-angle reference (not Unity).
Run: blender -b --python SourceAssets/Enemies/ChildhoodII/inspect_minors.py
FP_MINOR_SHEET or FP_MINOR_GAME_SHEET render PNG; FP_MINOR_BLEND saves the editable packed scene.
FP_MINOR_ART_ROOT can point to an older export to capture a like-for-like comparison.
"""
import os
from pathlib import Path
from math import cos, radians, sin
import bpy
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

ROOT=Path(__file__).resolve().parents[3]
ART=Path(os.environ.get('FP_MINOR_ART_ROOT', ROOT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Art'))
LAYOUT=('ButtonEye','JackSpring','TinSkate','Viewfinder','SeamDoll','PullCord')
game=bool(os.getenv('FP_MINOR_GAME_SHEET'))
file=os.getenv('FP_MINOR_GAME_SHEET') or os.getenv('FP_MINOR_SHEET')
blend=os.getenv('FP_MINOR_BLEND')
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
assets=[]
for idx,name in enumerate(LAYOUT):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(ART/(name+'.fbx')))
    added=set(bpy.data.objects)-before
    meshes=[o for o in added if o.type=='MESH']
    jack_imported = name == 'JackSpring' and 'FP_MINOR_ART_ROOT' not in os.environ
    if jack_imported:
        assert {o.name.split('.')[0] for o in meshes} == {'Body','BrokenLid','Spring','Head'}
        assert sum(len(o.data.polygons) for o in meshes) == 5103
    seam_imported = name == 'SeamDoll' and 'FP_MINOR_ART_ROOT' not in os.environ
    if seam_imported:
        assert {o.name.split('.')[0] for o in meshes} == {'BodyLeft','BodyRight'}
        for o in meshes:
            assert len(o.data.materials) == 2 and any(f.material_index==1 for f in o.data.polygons)
            assert {'Step','Curl'} <= {k.name.split('.')[-1] for k in o.data.shape_keys.key_blocks}
    tin_imported = name == 'TinSkate' and 'FP_MINOR_ART_ROOT' not in os.environ
    if tin_imported:
        assert {o.name.split('.')[0] for o in meshes} == {'Body','WheelRearL','WheelRearR','WheelFrontR'}
        assert sum(len(o.data.polygons) for o in meshes) >= 10000
    view_imported = name == 'Viewfinder' and 'FP_MINOR_ART_ROOT' not in os.environ
    if view_imported:
        assert {o.name.split('.')[0] for o in meshes} == {'Optics'}
        assert len(meshes[0].data.polygons) == 10000
        assert {'Focus','Recoil'} <= {k.name.split('.')[-1] for k in meshes[0].data.shape_keys.key_blocks}
    assert len(meshes) >= (1 if view_imported else 2 if seam_imported else 4 if (jack_imported or tin_imported) else 11) and all(o.data.uv_layers for o in meshes), name
    assert all(o.data.materials and o.data.materials[0].name.startswith(name+'_') for o in meshes), name
    for o in meshes:
        for poly in o.data.polygons:
            assert poly.area > (1e-12 if (seam_imported or tin_imported or view_imported) else 1e-9), (name,o.name,poly.index,poly.area)
    if name == 'ButtonEye' and 'FP_MINOR_ART_ROOT' not in os.environ:
        # A flat black disc is not a substitute for the four actual borings.
        import bmesh
        by_name = {o.name:o for o in meshes}
        eye = by_name['Eye']
        bm = bmesh.new()
        try:
            bm.from_mesh(eye.data)
            assert all(e.is_manifold for e in bm.edges)
            assert len(bm.verts) - len(bm.edges) + len(bm.faces) == -6
        finally:
            bm.free()
        assert 'EyeThread' in by_name and 'RaisedSeam' in by_name
        assert all(len(by_name[f'Leg{side}{i}'].data.materials) >= 2 for side in 'LR' for i in range(3))
        for side in 'LR':
            for i in range(3):
                leg=by_name[f'Leg{side}{i}']
                floor=min((leg.matrix_world @ q.co).z for q in leg.data.vertices)
                assert -.012 < floor < .010, (leg.name,floor)
        for texture in ('ButtonEye_GlazeNormal.png','ButtonEye_WeaveNormal.png'):
            assert (ART/'Textures'/texture).is_file()
            assert 'textureType: 1' in (ART/'Textures'/(texture+'.meta')).read_text()

    corners=[o.matrix_world @ Vector(v) for o in meshes for v in o.bound_box]
    bounds=[(min(v[i] for v in corners),max(v[i] for v in corners)) for i in range(3)]
    assert -.045<=bounds[2][0]<.16 and (.23 if tin_imported else .35)<bounds[2][1]<1.15, (name,bounds)
    assert bounds[0][1]-bounds[0][0] < 1.55 and bounds[1][1]-bounds[1][0] < 1.55, (name,bounds)
    print(name,len(meshes),'polygons',sum(len(o.data.polygons) for o in meshes),'bounds',bounds,flush=True)
    collection=bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    for o in added:
        for old in tuple(o.users_collection):
            old.objects.unlink(o)
        collection.objects.link(o)
        if o.parent is None:
            o.location+=Vector(((idx%3-1)*(4.1 if game else 1.66),
                (1-idx//3)*(3.45 if game else 1.66)-(.95 if game else .70),0))
    assets.append((name,meshes))

for mat in bpy.data.materials:
    key=mat.name.split('.')[0]
    p=ART/'Textures'/(key+('_Base.jpg' if key in ('JackSpring_Meshy','SeamDoll_Meshy','TinSkate_Meshy','Viewfinder_Meshy') else '.png'))
    if not p.is_file(): continue
    mat.use_nodes=True
    nd=mat.node_tree.nodes
    bs=nd.get('Principled BSDF')
    if not bs: continue
    image=next((x for x in nd if x.type=='TEX_IMAGE'),None) or nd.new('ShaderNodeTexImage')
    image.image=bpy.data.images.load(str(p),check_existing=True)
    mat.node_tree.links.new(image.outputs['Color'],bs.inputs['Base Color'])
    import re
    unity_mat=(ART/'Materials'/(key+'.mat')).read_text()
    if key in ('JackSpring_Meshy','SeamDoll_Meshy','TinSkate_Meshy','Viewfinder_Meshy'):
        links=mat.node_tree.links
        def image_node(suffix, alpha=False):
            tex=nd.new('ShaderNodeTexImage')
            tex.image=bpy.data.images.load(str(ART/'Textures'/(key+'_'+suffix+'.png')),check_existing=True)
            tex.image.colorspace_settings.name='Non-Color'
            if alpha: tex.image.alpha_mode='CHANNEL_PACKED'
            return tex
        normal=nd.new('ShaderNodeNormalMap')
        links.new(image_node('Normal').outputs['Color'],normal.inputs['Color'])
        links.new(normal.outputs['Normal'],bs.inputs['Normal'])
        packed=image_node('MetalSmooth',True)
        channels=nd.new('ShaderNodeSeparateColor')
        links.new(packed.outputs['Color'],channels.inputs[0])
        links.new(channels.outputs['Red'],bs.inputs['Metallic'])
        rough=nd.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1
        links.new(packed.outputs['Alpha'],rough.inputs[1])
        links.new(rough.outputs[0],bs.inputs['Roughness'])

    for key,socket in [('Metallic','Metallic'),('Smoothness','Roughness')]:
        found=re.search(r'- _'+key+r': ([0-9.]+)',unity_mat)
        if found: bs.inputs[socket].default_value=float(found[1]) if key=='Metallic' else 1-float(found[1])

if file or blend:
    # Same world, light positions and camera across compared loose assets.
    bpy.ops.mesh.primitive_plane_add(size=200)
    floor=bpy.data.materials.new("Charcoal grey • study floor")
    floor.diffuse_color=(.075,.064,.071,1)
    bpy.context.object.data.materials.append(floor)
    scene.world=bpy.data.worlds.new("Overcast studio")
    scene.world.use_nodes=True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value=(.24,.22,.25,1)
    for xyz,col,power,size in [((-3.9,-4.8,7.8),(1,.81,.65),1350,5),((4.8,1.3,6.1),(.67,.81,1),1180,4)]:
        bpy.ops.object.light_add(type='AREA',location=xyz)
        lamp=bpy.context.object;lamp.rotation_euler=(-lamp.location).to_track_quat('-Z','Y').to_euler()
        lamp.data.color=col;lamp.data.energy=power;lamp.data.shape='DISK';lamp.data.size=size
    # Fixed CHILDHOOD combat framing is 60° pitch. Gameplay-angle view also
    # approximates the width of a 16×12 combat room; it is not an engine screenshot.
    d=11.0
    bpy.ops.object.camera_add(location=(0,-d*cos(radians(60)),d*sin(radians(60))))
    cam=bpy.context.object
    cam.rotation_euler=(Vector((0,.03,.20))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=18.0 if game else 6.35;scene.camera=cam
    scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False
    scene.render.threads_mode='FIXED';scene.render.threads=6
    scene.render.resolution_x=1440 if game else 1280
    scene.render.resolution_y=810 if game else 780
    scene.render.resolution_percentage=100
    scene.view_settings.view_transform='AgX'
    bpy.context.view_layer.update()
    shape={}
    for name,meshes in assets:
        points=[]
        for o in meshes:
            for poly in o.data.polygons:
                points.append([tuple(world_to_camera_view(scene,cam,o.matrix_world @ o.data.vertices[i].co))[:2]
                               for i in poly.vertices])
        shape[name]=points
    if os.getenv('FP_MINOR_SILHOUETTES'):
        import json
        Path(os.environ['FP_MINOR_SILHOUETTES']).write_text(json.dumps(shape))
    if blend:
        bpy.ops.file.pack_all()
        for image in bpy.data.images:
            if image.packed_file and image.filepath:
                image.filepath = "//Textures/" + Path(image.filepath).name
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=blend,compress=True)
    if file:
        scene.render.filepath=file
        bpy.ops.render.render(write_still=True)

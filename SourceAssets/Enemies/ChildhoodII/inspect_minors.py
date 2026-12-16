"""Blender model round-trip and optional CPU presentation sheet, not a Unity capture.
Run: blender -b --python SourceAssets/Enemies/ChildhoodII/inspect_minors.py
To also render: FP_MINOR_SHEET=/tmp/childhood-ii.png blender -b --python ...
"""
import os
from pathlib import Path
import bpy
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3]
ART=ROOT/'Assets/_Game/Resources/ChildhoodIIMinors/Art'
LAYOUT = ('ButtonEye','JackSpring','TinSkate','Viewfinder','SeamDoll','PullCord')
bpy.ops.wm.read_factory_settings(use_empty=True)
for idx,name in enumerate(LAYOUT):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(ART/(name+'.fbx')))
    added=set(bpy.data.objects)-before
    meshes=[o for o in added if o.type=='MESH']
    assert len(meshes) >= 11 and all(o.data.uv_layers for o in meshes)
    assert all(o.data.materials and o.data.materials[0].name.startswith(name+'_') for o in meshes)
    corners=[o.matrix_world @ Vector(v) for o in meshes for v in o.bound_box]
    bounds=[(min(v[i] for v in corners),max(v[i] for v in corners)) for i in range(3)]
    assert -.035<=bounds[2][0]<.16 and .35<bounds[2][1]<1.05, bounds
    print(name,len(meshes),'polygons',sum(len(o.data.polygons) for o in meshes),'bounds',bounds)
    for o in added:
        if o.parent is None: o.location+=Vector(((idx%3-1)*1.32, (1-idx//3)*1.48-.65,0))
if os.getenv('FP_MINOR_SHEET'):
    scene=bpy.context.scene
    bpy.ops.mesh.primitive_plane_add(size=200)
    floor=bpy.data.materials.new("Slate"); floor.diffuse_color=(.11,.095,.105,1)
    bpy.context.object.data.materials.append(floor)
    scene.world=bpy.data.worlds.new("Slate world")
    scene.world.use_nodes=True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value=(.22,.19,.24,1)
    for xyz,col,power,size in [((-3,-4,6),(1,.78,.62),800,4),((3,1,4),(.56,.78,1),700,3)]:
        bpy.ops.object.light_add(type='AREA',location=xyz)
        lamp=bpy.context.object;lamp.rotation_euler=(-lamp.location).to_track_quat('-Z','Y').to_euler()
        lamp.data.color=col;lamp.data.energy=power;lamp.data.shape='DISK';lamp.data.size=size
    bpy.ops.object.camera_add(location=(1.1,-5.7,6.8))
    cam=bpy.context.object
    cam.rotation_euler=(Vector((0,.03,.20))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=4.65;scene.camera=cam
    scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False
    scene.render.threads_mode='FIXED';scene.render.threads=4
    scene.render.resolution_x=1100;scene.render.resolution_y=740;scene.render.resolution_percentage=100
    scene.render.filepath=os.environ['FP_MINOR_SHEET'];bpy.ops.render.render(write_still=True)

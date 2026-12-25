import bpy,sys,math
from mathutils import Vector
from pathlib import Path
src,texpath,out=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
# One actual FBX renderer, original material base map and roughness from Unity.
o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
mat=o.data.materials[0];mat.use_nodes=True
N=mat.node_tree.nodes;L=mat.node_tree.links
bs=N.get('Principled BSDF') or N.new('ShaderNodeBsdfPrincipled')
for link in list(bs.inputs['Base Color'].links): L.remove(link)
tex=N.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(texpath,check_existing=True)
L.new(tex.outputs['Color'],bs.inputs['Base Color'])
bs.inputs['Roughness'].default_value=.67 if 'BookcaseAlbedo' in texpath else .93
# same proxy floor, light and elevated camera both versions; no staged props.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));f=bpy.context.object
fm=bpy.data.materials.new('floor');fm.diffuse_color=(.17,.155,.137,1);fm.use_nodes=True
fm.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.17,.155,.137,1)
fm.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.8;f.data.materials.append(fm)
scene=bpy.context.scene
world=bpy.data.worlds.new('world');scene.world=world;world.use_nodes=True
world.node_tree.nodes['Background'].inputs[0].default_value=(.34,.38,.43,1);world.node_tree.nodes['Background'].inputs[1].default_value=.32
def area(name,loc,energy,color,size):
 data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.color=color;data.shape='DISK';data.size=size
 ob=bpy.data.objects.new(name,data);scene.collection.objects.link(ob);ob.location=loc
 ob.rotation_euler=(Vector((0,0,.9))-ob.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.5,4.9),360,(1,.86,.70),3.7)
area('cool fill',(-3,1.2,3.2),180,(.72,.81,1),2.8)
area('back',(-.4,-2.5,4.2),200,(1,.92,.78),2.2)
camera=bpy.data.objects.new('Camera',bpy.data.cameras.new('Camera'));scene.collection.objects.link(camera)
camera.location=(2.25,4.5,4.6);camera.rotation_euler=(Vector((0,0,.925))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.type='ORTHO';camera.data.ortho_scale=2.2;scene.camera=camera
scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False
scene.render.resolution_x=700;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG';scene.render.filepath=out
scene.view_settings.view_transform='AgX';scene.render.film_transparent=False
bpy.ops.render.render(write_still=True)

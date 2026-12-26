import bpy,sys,math
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
path,img,surface,dest=args
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=path)
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
m=mesh.data.materials[0];m.use_nodes=True
ns=m.node_tree.nodes;ns.clear();links=m.node_tree.links
bs=ns.new('ShaderNodeBsdfPrincipled');out=ns.new('ShaderNodeOutputMaterial');links.new(bs.outputs['BSDF'],out.inputs['Surface'])
im=ns.new('ShaderNodeTexImage');im.image=bpy.data.images.load(img);links.new(im.outputs['Color'],bs.inputs['Base Color'])
bs.inputs['Roughness'].default_value=.59
if surface!='-':
 s=ns.new('ShaderNodeTexImage');s.image=bpy.data.images.load(surface);s.image.colorspace_settings.name='Non-Color'
 rgb=ns.new('ShaderNodeSeparateColor');links.new(s.outputs['Color'],rgb.inputs['Color']);links.new(rgb.outputs['Red'],bs.inputs['Metallic'])
 inv=ns.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;links.new(s.outputs['Alpha'],inv.inputs[1]);links.new(inv.outputs[0],bs.inputs['Roughness'])
# Match separate URP transparent glass appearance approximately in this Blender proof.
g=next((x for x in mesh.data.materials if x.name.endswith('_Glass')),None)
if g:
 g.use_nodes=True;nt=g.node_tree;nt.nodes.clear()
 bs2=nt.nodes.new('ShaderNodeBsdfPrincipled');bs2.inputs['Base Color'].default_value=(.51,.71,.67,1)
 bs2.inputs['Alpha'].default_value=.12;bs2.inputs['Roughness'].default_value=.14
 gout=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(bs2.outputs['BSDF'],gout.inputs['Surface'])
# stage plane
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.00215));p=bpy.context.object
pm=bpy.data.materials.new('neutral floor');pm.diffuse_color=(.125,.114,.101,1);pm.use_nodes=True
pm.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.105,.091,.077,1)
pm.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.92;p.data.materials.append(pm)
def light(name,l,energy,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size
 o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=l;o.rotation_euler=(Vector((0,0,.25))-o.location).to_track_quat('-Z','Y').to_euler()
light('warm key',(-2,1.9,3.8),440,(1,.89,.73),3)
light('cool fill',(2.4,-1.7,2.4),310,(.71,.84,1),2.6)
light('front soft',(3,3,2.2),120,(1,.97,.9),2.2)
w=bpy.data.worlds.new('studio soft dusk');w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.26,.28,.31,1);w.node_tree.nodes['Background'].inputs[1].default_value=.18;bpy.context.scene.world=w
d=bpy.data.cameras.new('comparison camera');o=bpy.data.objects.new('comparison camera',d);bpy.context.collection.objects.link(o);o.location=(.46,.75,.66)
o.rotation_euler=(Vector((0,.01,.04))-o.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=.31;bpy.context.scene.camera=o
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False
scene.render.resolution_x=720;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX';scene.render.filepath=dest;scene.render.image_settings.file_format='PNG';bpy.ops.render.render(write_still=True)

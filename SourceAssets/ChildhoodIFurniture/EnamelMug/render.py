import bpy,sys
from mathutils import Vector
from pathlib import Path
p,tex,out,kind=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=p)
for m in bpy.data.materials:
 m.use_nodes=True;ns=m.node_tree.nodes;ns.clear();l=m.node_tree.links;bs=ns.new('ShaderNodeBsdfPrincipled');o=ns.new('ShaderNodeOutputMaterial');l.new(bs.outputs[0],o.inputs[0]);i=ns.new('ShaderNodeTexImage');i.image=bpy.data.images.load(tex);l.new(i.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.60
 if Path(tex).name=='ToyLacquer.png':
  surf=ns.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(Path(tex).with_name('ToySurface.png')));surf.image.colorspace_settings.name='Non-Color';inv=ns.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness']);sep=ns.new('ShaderNodeSeparateColor');l.new(surf.outputs['Color'],sep.inputs['Color']);l.new(sep.outputs['Red'],bs.inputs['Metallic'])
s=.205
center=(-.022,0,.05)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.00015));plane=bpy.context.object;m=bpy.data.materials.new('neutral floor');m.diffuse_color=(.105,.091,.077,1);plane.data.materials.append(m)
def light(name,pos,power,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector(center)-o.location).to_track_quat('-Z','Y').to_euler()
light('warm key',(-2,1.9,3.8),440,(1,.89,.73),3);light('cool fill',(2.4,-1.7,2.4),310,(.71,.84,1),2.6);light('front soft',(3,3,2.2),120,(1,.97,.9),2.2)
w=bpy.data.worlds.new('studio soft dusk');w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.26,.28,.31,1);w.node_tree.nodes['Background'].inputs[1].default_value=.18;bpy.context.scene.world=w
d=bpy.data.cameras.new('comparison camera');o=bpy.data.objects.new('comparison camera',d);bpy.context.collection.objects.link(o);o.location=(-.65,1.8,1.75);o.rotation_euler=(Vector(center)-o.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=s;bpy.context.scene.camera=o
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False;scene.render.resolution_x=720;scene.render.resolution_y=720;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.filepath=out;scene.render.image_settings.file_format='PNG';bpy.ops.render.render(write_still=True)

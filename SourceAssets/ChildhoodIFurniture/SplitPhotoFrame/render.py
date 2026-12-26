import bpy,sys
from mathutils import Vector
from pathlib import Path
p,wood,photo,out=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=p)
for m in bpy.data.materials:
 m.use_nodes=True;ns=m.node_tree.nodes;ns.clear();l=m.node_tree.links;bs=ns.new('ShaderNodeBsdfPrincipled');o=ns.new('ShaderNodeOutputMaterial');l.new(bs.outputs[0],o.inputs[0]);i=ns.new('ShaderNodeTexImage')
 if 'Print' in m.name:
  i.image=bpy.data.images.load(photo);mul=ns.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(.878,.769,.60,1) if m.name.startswith('Childhood') else (1,1,1,1);l.new(i.outputs['Color'],mul.inputs[1]);l.new(mul.outputs[0],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.93
 else:
  i.image=bpy.data.images.load(wood);l.new(i.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.60
  if Path(wood).name=='FrameWalnut.png':
   surf=ns.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(Path(wood).with_name('FrameSurface.png')));surf.image.colorspace_settings.name='Non-Color';sep=ns.new('ShaderNodeSeparateColor');l.new(surf.outputs['Color'],sep.inputs['Color']);l.new(sep.outputs['Red'],bs.inputs['Metallic']);inv=ns.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
center=(.01,.035,.198)
# wall aligned to actual back mounting plane, neutral warm grey
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,-.0002,.198),rotation=(1.570796327,0,0));plane=bpy.context.object;m=bpy.data.materials.new('neutral plaster wall');m.diffuse_color=(.105,.091,.077,1);plane.data.materials.append(m)
def light(name,pos,power,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector(center)-o.location).to_track_quat('-Z','Y').to_euler()
light('warm key',(-2,3,3.8),440,(1,.89,.73),3);light('cool fill',(2.4,2,2.4),310,(.71,.84,1),2.6);light('front soft',(3,3,2.2),120,(1,.97,.9),2.2)
w=bpy.data.worlds.new('studio soft dusk');w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.26,.28,.31,1);w.node_tree.nodes['Background'].inputs[1].default_value=.18;bpy.context.scene.world=w
d=bpy.data.cameras.new('comparison camera');o=bpy.data.objects.new('comparison camera',d);bpy.context.collection.objects.link(o);o.location=(-.65,2.8,1.08);o.rotation_euler=(Vector(center)-o.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=.60;bpy.context.scene.camera=o
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False;scene.render.resolution_x=720;scene.render.resolution_y=720;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.filepath=out;scene.render.image_settings.file_format='PNG';bpy.ops.render.render(write_still=True)

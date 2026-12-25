"""Matched Blender proof of old atlas model versus new frame and premultiplied glass.
The clear pane preview approximates URP transparency with a transparent shader
plus a faint glossy tinted lobe, not an opaque green surface."""
import bpy,sys
from mathutils import Vector
path,albedo,surf,dest=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=path)
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 for m in o.data.materials:
  m.use_nodes=True;nt=m.node_tree;ns=nt.nodes;ns.clear();l=nt.links;bs=ns.new('ShaderNodeBsdfPrincipled');output=ns.new('ShaderNodeOutputMaterial')
  if 'GlassCoffeeTable_Glass' in m.name:
   # URP culls the pane backface. Approximate a single visible tinted blend,
   # modest diffuse contribution, and physically plausible restrained highlight.
   bs.inputs['Base Color'].default_value=(.24,.39,.33,1);bs.inputs['Roughness'].default_value=.31;bs.inputs['Metallic'].default_value=0.;bs.inputs['IOR'].default_value=1.46;bs.inputs['Specular IOR Level'].default_value=.22
   tr=ns.new('ShaderNodeBsdfTransparent');mix=ns.new('ShaderNodeMixShader')
   geo=ns.new('ShaderNodeNewGeometry');one=ns.new('ShaderNodeMath');one.operation='SUBTRACT';one.inputs[0].default_value=1;l.new(geo.outputs['Backfacing'],one.inputs[1])
   mult=ns.new('ShaderNodeMath');mult.operation='MULTIPLY';mult.inputs[1].default_value=.10;l.new(one.outputs[0],mult.inputs[0]);l.new(mult.outputs[0],mix.inputs[0]);l.new(tr.outputs[0],mix.inputs[1]);l.new(bs.outputs[0],mix.inputs[2])
   l.new(mix.outputs[0],output.inputs[0])
   o.visible_shadow=False
  else:
   l.new(bs.outputs[0],output.inputs[0]);im=ns.new('ShaderNodeTexImage');im.image=bpy.data.images.load(albedo);l.new(im.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.6
   if surf!='-':
    s=ns.new('ShaderNodeTexImage');s.image=bpy.data.images.load(surf);s.image.colorspace_settings.name='Non-Color';sep=ns.new('ShaderNodeSeparateColor');l.new(s.outputs['Color'],sep.inputs['Color']);l.new(sep.outputs['Red'],bs.inputs['Metallic']);inv=ns.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(s.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.00015));plane=bpy.context.object;m=bpy.data.materials.new('neutral floor');m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.105,.091,.077,1);bs.inputs['Roughness'].default_value=.92;plane.data.materials.append(m)
def light(name,pos,power,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector((0,0,.25))-o.location).to_track_quat('-Z','Y').to_euler()
light('warm key',(-2,1.9,3.8),440,(1,.89,.73),3);light('cool fill',(2.4,-1.7,2.4),310,(.71,.84,1),2.6);light('front soft',(3,3,2.2),120,(1,.97,.9),2.2)
w=bpy.data.worlds.new('studio soft dusk');w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.26,.28,.31,1);w.node_tree.nodes['Background'].inputs[1].default_value=.18;bpy.context.scene.world=w
d=bpy.data.cameras.new('comparison camera');o=bpy.data.objects.new('comparison camera',d);bpy.context.collection.objects.link(o);o.location=(1.34,2.05,1.72);o.rotation_euler=(Vector((0,0,.215))-o.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=1.58;bpy.context.scene.camera=o
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False;scene.cycles.transparent_max_bounces=6;scene.render.resolution_x=720;scene.render.resolution_y=720;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.filepath=dest;scene.render.image_settings.file_format='PNG';bpy.ops.render.render(write_still=True)

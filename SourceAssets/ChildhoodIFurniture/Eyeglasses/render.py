import bpy,sys
from mathutils import Vector
from pathlib import Path
p,tex,out=sys.argv[sys.argv.index('--')+1:][:3]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=p)
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 for m in o.data.materials:
  m.use_nodes=True;nt=m.node_tree;ns=nt.nodes;ns.clear();l=nt.links;bs=ns.new('ShaderNodeBsdfPrincipled');output=ns.new('ShaderNodeOutputMaterial')
  if 'Lens' in m.name:
   # Approximate cull-back, unlit visibility of real transparent material in URP.
   bs.inputs['Base Color'].default_value=(.24,.39,.33,1);bs.inputs['Roughness'].default_value=.31;bs.inputs['Metallic'].default_value=0.;bs.inputs['IOR'].default_value=1.46;bs.inputs['Specular IOR Level'].default_value=.22
   tr=ns.new('ShaderNodeBsdfTransparent');mix=ns.new('ShaderNodeMixShader')
   geo=ns.new('ShaderNodeNewGeometry');one=ns.new('ShaderNodeMath');one.operation='SUBTRACT';one.inputs[0].default_value=1;l.new(geo.outputs['Backfacing'],one.inputs[1])
   mul=ns.new('ShaderNodeMath');mul.operation='MULTIPLY';mul.inputs[1].default_value=.05;l.new(one.outputs[0],mul.inputs[0]);l.new(mul.outputs[0],mix.inputs[0]);l.new(tr.outputs[0],mix.inputs[1]);l.new(bs.outputs[0],mix.inputs[2]);l.new(mix.outputs[0],output.inputs[0]);o.visible_shadow=False
  else:
   l.new(bs.outputs[0],output.inputs[0]);i=ns.new('ShaderNodeTexImage');i.image=bpy.data.images.load(tex);l.new(i.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.62
   if Path(tex).name=='Acetate.png':
    surf=ns.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(Path(tex).with_name('AcetateSurface.png')));surf.image.colorspace_settings.name='Non-Color';sep=ns.new('ShaderNodeSeparateColor');l.new(surf.outputs['Color'],sep.inputs['Color']);l.new(sep.outputs['Red'],bs.inputs['Metallic']);inv=ns.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
center=(0,-.005,.014)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.0065));plane=bpy.context.object;m=bpy.data.materials.new('neutral floor');m.diffuse_color=(.105,.091,.077,1);plane.data.materials.append(m)
if '--table-proof' in sys.argv:
 m.use_nodes=True;nt=m.node_tree;ns=nt.nodes;bs=ns.get('Principled BSDF');coord=ns.new('ShaderNodeTexCoord');wave=ns.new('ShaderNodeTexWave');wave.wave_type='BANDS';wave.bands_direction='Y';wave.inputs['Scale'].default_value=38;wave.inputs['Distortion'].default_value=2.2;wave.inputs['Detail Scale'].default_value=1.6;nt.links.new(coord.outputs['Object'],wave.inputs['Vector']);ramp=ns.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.25;ramp.color_ramp.elements[0].color=(.055,.035,.02,1);ramp.color_ramp.elements[1].position=.7;ramp.color_ramp.elements[1].color=(.24,.15,.085,1);nt.links.new(wave.outputs['Color'],ramp.inputs[0]);nt.links.new(ramp.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.82
def light(name,pos,power,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector(center)-o.location).to_track_quat('-Z','Y').to_euler()
light('warm key',(-2,1.9,3.8),440,(1,.89,.73),3);light('cool fill',(2.4,-1.7,2.4),310,(.71,.84,1),2.6);light('front soft',(3,3,2.2),120,(1,.97,.9),2.2)
w=bpy.data.worlds.new('studio soft dusk');w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.26,.28,.31,1);w.node_tree.nodes['Background'].inputs[1].default_value=.18;bpy.context.scene.world=w
d=bpy.data.cameras.new('comparison camera');o=bpy.data.objects.new('comparison camera',d);bpy.context.collection.objects.link(o);o.location=(.55,1.5,2.4);o.rotation_euler=(Vector(center)-o.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=.245;bpy.context.scene.camera=o
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False;scene.render.resolution_x=720;scene.render.resolution_y=720;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.filepath=out;scene.render.image_settings.file_format='PNG';bpy.ops.render.render(write_still=True)

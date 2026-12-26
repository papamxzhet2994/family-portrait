"""Matched-camera render of the real legacy/new FBX from repository root."""
import os,bpy,sys
from mathutils import Vector
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
mode=args[0] if args else 'after'
assert mode in ('before','after','before-open','after-open')
folder=os.getcwd()
output=args[1] if len(args)>1 else '/tmp/fp-album-'+mode+'.png'
if mode.startswith("before"):
 bpy.ops.import_scene.fbx(filepath=folder+("/Assets/_Game/Resources/FamilyAlbumOpen.fbx" if mode.endswith("open") else "/Assets/_Game/Art/Environment/Stage04/Personal/FamilyAlbum.fbx"))
 m=bpy.data.materials.get("Childhood Household")
 ns=m.node_tree.nodes
 bs=next(n for n in ns if n.type=='BSDF_PRINCIPLED');tex=next((n for n in ns if n.type=='TEX_IMAGE'),None) or ns.new('ShaderNodeTexImage')
 tex.image=bpy.data.images.load(folder+"/Assets/_Game/Art/Environment/Childhood/Textures/Household.png")
 m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
 for l in list(m.node_tree.links):
  if l.to_node==bs and l.to_socket.name=="Normal":m.node_tree.links.remove(l)
 bs.inputs["Roughness"].default_value=.85
else:
 asset=folder+"/Assets/_Game/Resources/ChildhoodIFurniture/FamilyAlbum"
 bpy.ops.import_scene.fbx(filepath=asset+("/Open.fbx" if mode.endswith("open") else "/Model.fbx"))
 for m in [m for m in bpy.data.materials if m.name.startswith("FP_")]:
  m.use_nodes=True;ns=m.node_tree.nodes;ns.clear()
  bs=ns.new('ShaderNodeBsdfPrincipled');out=ns.new('ShaderNodeOutputMaterial')
  tex=ns.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(asset+"/AlbumShell.png", check_existing=True)
  norm=ns.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(asset+"/AlbumNormal.png",check_existing=True);norm.image.colorspace_settings.name='Non-Color'
  nm=ns.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
  for x,y in [(tex.outputs['Color'],bs.inputs['Base Color']),(norm.outputs['Color'],nm.inputs['Color']),(nm.outputs['Normal'],bs.inputs['Normal']),(bs.outputs['BSDF'],out.inputs['Surface'])]:m.node_tree.links.new(x,y)
  metallic=.14 if m.name.endswith('Hardware') else 0
  bs.inputs['Metallic'].default_value=metallic;bs.inputs['Roughness'].default_value=.61 if metallic else .77
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.001));o=bpy.context.object;m=bpy.data.materials.new('Floor');m.diffuse_color=(.12,.105,.086,1);o.data.materials.append(m)
def light(name,l,energy,size,color):
 bpy.ops.object.light_add(type='AREA',location=l);o=bpy.context.object;o.name=name;o.rotation_euler=(Vector((0,0,.4))-o.location).to_track_quat('-Z','Y').to_euler();o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.data.color=color
light('Key',(-2,3,4),240,2.4,(1,.86,.72));light('Fill',(2,1,3),100,1.9,(.67,.79,1));light('Rim',(0,-3,3),200,2.0,(1,.90,.80))
bpy.ops.object.camera_add(location=(-2.2,3.8,3.8));o=bpy.context.object;o.rotation_euler=(Vector((0,0,.03))-o.location).to_track_quat('-Z','Y').to_euler();o.data.type='ORTHO';o.data.ortho_scale=.66 if mode.endswith('open') else .47;bpy.context.scene.camera=o
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False;scene.render.resolution_x=660;scene.render.resolution_y=720;scene.render.resolution_percentage=100;scene.world.color=(.20,.20,.20);scene.view_settings.view_transform='AgX';scene.render.filepath=output;bpy.ops.render.render(write_still=True)

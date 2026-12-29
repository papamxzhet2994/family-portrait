import bpy,sys,math,json
from mathutils import Vector
from pathlib import Path
src,out=map(Path,sys.argv[sys.argv.index('--')+1:][:2])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(src))
objs=[o for o in bpy.context.scene.objects if o.type=='MESH']
for o in objs:
 p=[o.matrix_world @ v.co for v in o.data.vertices]
 print('MESH', o.name,'pivot',tuple(o.matrix_world.translation),'bounds',[[min(v[i] for v in p) for i in range(3)],[max(v[i] for v in p) for i in range(3)]],'verts',len(p),'materials',[m.name for m in o.data.materials],flush=True)
 o.data.calc_loop_triangles();print('TRIS',len(o.data.loop_triangles))
 adj=[[] for v in p]
 for e in o.data.edges:
  a,b=e.vertices;adj[a].append(b);adj[b].append(a)
 remain=set(range(len(p)));groups=[]
 while remain:
  g=[remain.pop()]
  for i in g:
   for j in adj[i]:
    if j in remain: remain.remove(j);g.append(j)
  q=[p[i] for i in g]
  bounds=[[round(min(v[i] for v in q),6) for i in range(3)],[round(max(v[i] for v in q),6) for i in range(3)]]
  groups.append((len(g),bounds))
 print('DISCONNECTED COMPONENTS',len(groups),'largest',sorted(groups,reverse=True)[:12],flush=True)
 for mat in o.data.materials:
  if mat: mat.diffuse_color=(.42,.49,.48,1)
scene=bpy.context.scene
scene.render.engine='BLENDER_WORKBENCH'
scene.display.shading.light='STUDIO'
scene.display.shading.studiolight_rotate_z=math.radians(26)
scene.display.shading.show_cavity=True
scene.display.shading.cavity_type='BOTH'
scene.display.shading.show_shadows=True
scene.display.shading.color_type='MATERIAL'
scene.display.shading.background_type='WORLD'
scene.world=bpy.data.worlds.new("Legacy inspection studio")
scene.world.color=(.055,.055,.055)
bpy.ops.object.camera_add(location=(.65,-.78,.57))
cam=bpy.context.object
cam.rotation_euler=(Vector((0,0,.115))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=.68;scene.camera=cam
scene.render.resolution_x=720;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG';scene.render.filepath=str(out/'legacy.png')
bpy.ops.render.render(write_still=True)
import bpy,sys,math,json
from pathlib import Path
from mathutils import Vector
v=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.open_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V5b.blend'))
rig=bpy.data.objects['Sonya_Rig'];shoe=bpy.data.objects['Ivory sneakers'];scene=bpy.context.scene
# Use saved pose actions; floor alignment derives from actual evaluated soles.
def select(action):
 rig.location=(0,0,0);rig.animation_data.action=bpy.data.actions[action];scene.frame_set(1);bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();ev=shoe.evaluated_get(deps);mn=min((ev.matrix_world@co.co).z for co in ev.data.vertices);rig.location.z-=mn;bpy.context.view_layer.update()
select('Sonya_RelaxedNeutral')
scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=9;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=1;scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast';scene.world=bpy.data.worlds.new('Studio');scene.world.color=(.10,.10,.10)
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,pos,target,power,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=pos;aim(o,target)
area('Soft daylight',(-3,-4,3.8),(0,0,1.15),230,(1,.89,.77),2.6);area('Cool bounce',(3,-2.5,2.4),(0,0,1.15),160,(.72,.84,1),2.5);area('Hair separation',(0,2,3),(0,0,1.3),240,(1,.83,.62),2)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.005));floor=bpy.context.object;floor.name='Neutral studio';m=bpy.data.materials.new('Neutral matte floor');m.diffuse_color=(.075,.085,.097,1);floor.data.materials.append(m)
d=bpy.data.cameras.new('Studio camera');cam=bpy.data.objects.new('Studio camera',d);scene.collection.objects.link(cam);scene.camera=cam;d.type='PERSP'
def shot(name,position,target,lens,res):
 d.lens=lens;cam.location=position;aim(cam,target);scene.render.resolution_x=res[0];scene.render.resolution_y=res[1];scene.render.filepath=str(v/'Previews'/name);bpy.ops.render.render(write_still=True)


shot('Sonya_V5b_Front.png',(0,-4.25,1.38),(0,0,.83),64,(620,810))
select('Sonya_RelaxedHandsOpen');shot('Sonya_V5b_ThreeQuarter.png',(2.55,-3.45,1.45),(0,0,.84),64,(620,810))
print('COMPLETE')

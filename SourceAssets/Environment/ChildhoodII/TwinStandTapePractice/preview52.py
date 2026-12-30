import bpy,math,sys,os
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1]
left=bpy.data.objects['TwinStandLeft'];right=bpy.data.objects['TwinStandRight'];tape=bpy.data.objects['TapePractice']
# Local studio assembly; floor tape displayed between the separate paired scenic items, not actual room placement.
left.location=(-.82,-.10,0);right.location=(.82,-.10,0);tape.location=(0,.70,0)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.65))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),500,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=3.80
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1200;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('TwinStandTapePractice_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,.08,.60));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)

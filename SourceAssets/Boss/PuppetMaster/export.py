"""Neutral FBX and editable Blender view. Only --deliver updates the project."""
def place(data,pos,focus):
    o=bpy.data.objects.new(data.name,data)
    scene.collection.objects.link(o)
    o.location=pos;o.rotation_euler=(V(focus)-o.location).to_track_quat('-Z','Y').to_euler()
    return o
def light(pos,rgb,power,size,aim=(0,0,1.8)):
    l=bpy.data.lights.new('Softbox','AREA')
    l.energy=power;l.color=rgb;l.shape='DISK';l.size=size
    return place(l,pos,aim)
def view():
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                space=area.spaces.active
                space.overlay.show_overlays=False
                space.shading.color_type='TEXTURE'
                space.region_3d.view_perspective='CAMERA'
                space.region_3d.view_camera_zoom=9
                space.region_3d.view_location=(0,0,1.64)
                space.region_3d.view_distance=5.1
key=light((-2.2,-3.3,4.2),(1,.72,.47),244,2.1,(0,-.4,2.04))
rim=light((2.1,1.27,3.8),(.46,.79,1),334,1.8)
fill=light((1.1,-3.1,1.4),(.77,.85,1),52,2.9)
bounce=light((-.83,.77,4.7),(1,.53,.27),88,1.7)
cam=bpy.data.cameras.new('Portrait');cam.lens=64
scene.camera=place(cam,(.83,-7.12,1.97),(0,-.14,1.665))
scene.world=bpy.data.worlds.new('Theatre')
scene.world.color=(.019,.032,.043)
scene.view_settings.look='AgX - Medium High Contrast'
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.use_denoising=True
scene.render.resolution_x=800;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(cache/'Draft.png')
view()
include('suspension.py')
if publish:
    import shutil
    for tag in ('Color','Surface','Normal'):
        f='Clockmaker'+tag+'.png'
        shutil.copyfile(cache/f,dst/f)
    scene.render.filepath='//Neutral.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(src/'Clockmaker.blend'),compress=True)
    include('fbx.py')
def pose(name,x,y,z): objects[name].rotation_euler=tuple(math.radians(v) for v in (x,y,z))
pose('Chest',4,-4,4);pose('Mask',-8,20,-3);pose('Jaw',12,0,0)
pose('ArmR',-36,-16,8);pose('ElbowR',-30,18,-7);pose('PalmR',58,8,-17)
pose('Knuckle0',-1,0,-3);pose('Knuckle1',-3,1,1);pose('Knuckle2',-6,-1,4)
pose('ArmL',3,6,-4);pose('ElbowL',-13,1,-2);pose('PalmL',-1,10,-12)
pose('Yoke',2,9,-7);pose('WingL',0,-2,-1);pose('WingR',0,-4,5)
pose('HipR',9,-4,8);pose('HipL',-13,5,-11)
pose('BootR',-12,1,7);pose('BootL',6,-3,-9)
pose('KneeL',8,0,0)
scene.view_layers[0].update()
if '--head' in sys.argv:
    scene.camera.location=(.55,-2.61,2.39)
    scene.camera.rotation_euler=(V((-.035,-.22,2.352))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.resolution_y=800
    scene.render.filepath=str(cache/'Head.png')
elif '--studio' in sys.argv or publish:
    include('studio.py')
if publish:
    scene.render.filepath='//Portrait.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(src/'Theatre.blend'),compress=True)
if '--skip-render' not in sys.argv:bpy.ops.render.render(write_still=True)

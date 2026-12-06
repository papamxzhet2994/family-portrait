"""Editable source layout. Not used by the game exporter."""
import math
import bpy
from mathutils import Vector

def setup(body,rig,neck,worn,author):
    sc=bpy.context.scene
    sc.name="Adam · model and review"
    def collection(name):
        c=bpy.data.collections.new(name)
        sc.collection.children.link(c)
        return c
    def move(o,c):
        if o.name not in c.objects:
            c.objects.link(o)
        for old in list(o.users_collection):
            if old!=c:old.objects.unlink(o)
    hero=collection("01 · Character")
    for o in (rig,body,neck): move(o,hero)
    props=collection("02 · Headset for head / hand")
    move(worn,props)
    worn.hide_render=True
    worn.hide_set(True)
    cameras=collection("03 · Blender review")
    def camera(name,pos,at,scale):
        d=bpy.data.cameras.new(name)
        ob=bpy.data.objects.new(name,d);cameras.objects.link(ob)
        ob.location=pos; ob.rotation_euler=(Vector(at)-ob.location).to_track_quat('-Z','Y').to_euler()
        d.type='ORTHO';d.ortho_scale=scale
        return ob
    full=camera("01 · Full figure",(2.83,-5.7,2.24),(0,0,.91),1.99)
    camera("02 · Face and folds",(-.9,-3.15,1.96),(0,0,1.555),.62)
    camera("03 · Game angle",(2.4,-3.8,5.1),(0,0,.91),2.02)
    sc.camera=full
    def light(name,pos,target,power,size,col):
        d=bpy.data.lights.new(name,'AREA');o=bpy.data.objects.new(name,d);cameras.objects.link(o)
        o.location=pos;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
        d.energy=power;d.shape='DISK';d.size=size;d.color=col
    light("Key",(-2.2,-3.5,4.1),(0,0,1.30),232,3,(1.,.88,.75))
    light("Fill",(3.15,-1.7,2.6),(0,0,1.28),125,3.8,(.68,.78,1.))
    light("Rim",(1.7,2.8,3.5),(0,0,1.25),302,2.35,(1.,.73,.54))
    w=bpy.data.worlds.new("Neutral review studio")
    w.use_nodes=True
    w.node_tree.nodes["Background"].inputs[0].default_value=(.102,.113,.126,1.)
    w.node_tree.nodes["Background"].inputs[1].default_value=.58
    sc.world=w
    sc.render.engine='CYCLES'
    sc.cycles.samples=48
    sc.cycles.use_denoising=False
    sc.render.resolution_x=1024
    sc.render.resolution_y=1180
    sc.render.resolution_percentage=100
    sc.frame_start=1; sc.frame_end=60
    sc.frame_set(1)
    for name in ("EDIT · Hair","EDIT · Clothing","EDIT · Skin / hands","EDIT · Teeth and eyes"):
        inds=author.get(name,set())
        if not inds:continue
        vg=body.vertex_groups.new(name=name)
        vg.add(sorted(inds),1.,'REPLACE')
    # Source-only landmark sets have no matching bone. Keep them out of the game export.
    text=bpy.data.texts.new("START HERE · Adam")
    text.write("Adam / FAMILY PORTRAIT\n\nBody has authoring vertex groups EDIT · Hair, Clothing, Skin and Teeth. "
               "Select the corresponding group in Edit Mode. The material already contains the packed UV atlas.\n\n"
               "Separate meshes for headphones on the neck and on the head/hand. "
               "The head/hand prop is hidden at the origin until placed on a mount.\n\n"
               "Face: Object Data Properties → Shape Keys. Mutation_* shapes layer over expressions. "
               "Review cameras: full figure, face, game angle. Existing motion clips are kept as Actions.\n")
    for o in bpy.context.selected_objects:o.select_set(False)
    body.select_set(True);bpy.context.view_layer.objects.active=body
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type!='VIEW_3D':continue
            space=area.spaces.active
            space.clip_start=.02
            rv=space.region_3d
            rv.view_location=(0,0,.91)
            rv.view_rotation=full.rotation_euler.to_quaternion()
            rv.view_perspective='ORTHO'
            rv.view_distance=2.7
            space.overlay.show_overlays=False
            space.shading.type='MATERIAL'

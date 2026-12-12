"""Blender 5.2, from repository root. Both children use FamilyV42's UVs and expression topology."""
from pathlib import Path
import math
import bpy
from mathutils import Vector

source = Path(__file__).parent
assets = source.parents[2] / "Assets/_Game/Resources"
out = assets / "FamilyAlbumCut/ChildActors"
ramp = lambda x: max(0, min(1, x))
def ease(t):
    x = ramp(t)
    return x*x*(3-2*x)

for girl, title in enumerate(("Schoolboy", "BigSister")):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.import_scene.fbx(filepath=str(assets/"FamilyV42/Sonya.fbx"),use_anim=False)
    rig = next(o for o in bpy.context.scene.objects if o.type=="ARMATURE")
    rig.name = title+"_Rig"
    # Proportion field evaluated identically on every expression, rest joint and seam.
    leg, body = (.783,.835) if girl else (.665,.750)
    def fit(p, hair=False):
        x,y,z = p
        w = ease((z-1.355)/.085) * (1-ease((abs(x)-.10)/.05))
        z0 = leg*.845 + body*(z-.845) if z>.845 else z*leg
        # Smooth shoulders, padded sweater, soften the jaw angle, round cheeks, shorter nose.
        chest = ease((z-.83)/.18)*(1-ease((z-1.27)/.102))*(1-ease((abs(x)-.115)/.083))
        y += chest*(.030 if girl else .035)*ease((-y-.052)/.10)
        head_x = x*(.97 if girl else 1.02)
        head_y = y*.94
        head_z = leg*.845+body*.55+(z-1.395)*(.90 if girl else .84)
        if w>0:
            cheeks=math.exp(-((abs(x)-.049)/.026)**2-((z-1.498)/.036)**2)
            head_x *= 1+.092*cheeks
            head_y -= .008*cheeks*ease((-y-.04)/.065)
            head_y += (.008 if girl else .011)*math.exp(-(x/.021)**2-((z-1.508)/.019)**2)*ease((-y-.115)/.025)
            head_z += (.013 if girl else .017)*ease((1.525-z)/.105)
            head_z += .016*ease((z-1.555)/.092)
            if hair:
                # Sweep the parting clear of the eyelids. Keep a longer bob on Sonya.
                bang=ease((-y-.044)/.066)*(1-ease((abs(x)-.067)/.029))
                zline=1.583+(.008 if girl else .018)+.009*math.sin(70*x)
                head_z+=bang*max(0,zline-z)*.88
                front=ease((-y-.057)/.055)
                fringe=ease((1.626-z)/.094)
                head_z += front*fringe*(.007+.005*math.sin(48*x))
                if not girl:
                    head_z += (1-front)*fringe*.059
                    head_x *= .945
                    head_y += .010*ease((y+.05)/.10)
                else:
                    head_z -= (1-front)*fringe*.072
        waist = (1-ease((z-.77)/.15))*ease((z-.46)/.28)* (1-ease((abs(x)-.17)/.09))
        sx = body - .086*waist
        return Vector((x*sx*(1-w)+head_x*w, y*body*(1-w)+head_y*w,z0*(1-w)+head_z*w))
    for obj in bpy.context.scene.objects:
        if obj.type!="MESH": continue
        world=obj.matrix_world.copy()
        local=world.inverted()
        data=obj.data
        keys=list(data.shape_keys.key_blocks) if data.shape_keys else []
        for verts in [k.data for k in keys] or [data.vertices]:
            for v in verts: v.co=local@fit(world@v.co,"hair" in obj.name)
        if keys:
            for v,k in zip(data.vertices,keys[0].data):v.co=k.co
        if data.has_custom_normals:
            bpy.context.view_layer.objects.active=obj
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
        data.update()
    bpy.context.view_layer.objects.active=rig
    bpy.ops.object.mode_set(mode='EDIT')
    world=rig.matrix_world.copy()
    local=world.inverted()
    bones=rig.data.edit_bones
    ends={b.name:(local@fit(world@b.head),local@fit(world@b.tail)) for b in bones}
    for b in bones: b.head,b.tail=ends[b.name]
    bpy.ops.object.mode_set(mode='OBJECT')
    # Ribbed contrast edging on the neckline, stitched hair slides for the older child.
    def trim(name,points,radius,joint):
        c=bpy.data.curves.new(name,"CURVE")
        c.dimensions='3D'
        c.bevel_depth=radius
        c.bevel_resolution=2
        spline=c.splines.new('POLY')
        spline.points.add(len(points)-1)
        for v,p in zip(spline.points,points):v.co=(*fit(Vector(p)),1)
        o=bpy.data.objects.new(name,c)
        bpy.context.scene.collection.objects.link(o)
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active=o
        bpy.ops.object.convert(target='MESH')
        o=bpy.context.object
        g=o.vertex_groups.new(name=joint)
        g.add(range(len(o.data.vertices)),1,'REPLACE')
        o.parent=rig
        o.modifiers.new('Skin','ARMATURE').object=rig
    if girl:
        for i in range(2):
            trim("Enamel clip",[(.056,-.133,1.595-i*.009),(.079,-.111,1.60-i*.009),(.09,-.08,1.602-i*.009)],.003,"Head")
    if not girl:
        # Individual forelocks with tapered ends and different parting angles.
        for i in range(-6,7):
            x=i*.011
            z=1.585+.011*math.cos(i*1.72)
            path=[(x*.62,-.057,1.656),(x*.84,-.114,1.636-.003*abs(i)),
                  (x,-.145+.00055*i*i,1.609-.003*abs(i)),(x+.016,-.143+.00047*i*i,z)]
            trim("Chestnut lock",path,.009 if i%2 else .011,"Head")
    for j in range(2):
        pts=[(.088*math.sin(t),-.009-.076*math.cos(t),1.376-.023*math.cos(t)-.006*j) for t in (i*math.pi/20 for i in range(41))]
        trim("Neck rib",pts,.003,"Neck")
    bpy.ops.object.select_all(action='SELECT')
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(out/(title+'.fbx')),object_types={'ARMATURE','MESH'},
        add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False, axis_forward='-Z',axis_up='Y',path_mode='STRIP')
    for img in bpy.data.images:
        if img.source!='FILE': continue
        candidate=assets/"FamilyV42/Textures"/Path(img.filepath).name
        if candidate.exists(): img.filepath=str(candidate)
    bpy.ops.wm.save_as_mainfile(filepath=str(source/(title+'.blend')),compress=True)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_as_mainfile(filepath=str(source/(title+'.blend')),compress=True)

"""FAMILY PORTRAIT / School I. Bake the Blender duty pupil to one URP surface.
Run in the review scene with no active action. Original rig and animation data
stay on the approved character. Only the temporary export mesh is simplified.
"""
from pathlib import Path
from math import sin, cos, sqrt
from mathutils import Matrix
from mathutils.bvhtree import BVHTree
from mathutils.noise import noise
import bpy


def bake(mesh, materials):
    # Combine the hand-painted complexion, cloth fibres and soft occlusion into
    # the vertex stream. Alpha carries the finish from wool to glass.
    points = [v.co.copy() for v in mesh.vertices]
    bvh = BVHTree.FromPolygons(points, [tuple(p.vertices) for p in mesh.polygons])
    slots = [0] * len(points)
    for face in mesh.polygons:
        for i in face.vertices:
            slots[i] = face.material_index
    skin = mesh.color_attributes["Complexion"]
    values = []
    for i, v in enumerate(mesh.vertices):
        index = slots[i]
        p, normal = points[i], v.normal
        axis = normal.orthogonal().normalized()
        up = normal.cross(axis)
        start = p + normal * .0014
        occlusion = 0.
        for j in range(10):
            a = 2.399963 * j + .754 * i
            f = (j + .5) / 10
            ray = normal * sqrt(1 - f) + (axis * cos(a) + up * sin(a)) * sqrt(f)
            dist = bvh.ray_cast(start, ray, .145)[3]
            if dist is not None:
                occlusion += .1 * (1 - dist / .145)
        mottling = noise(p * 8) * .22 + noise(p * 49) * .14
        strength = (1 - occlusion * .73) * (1.04 + mottling)
        if index == 5 and p.z < .25:
            strength += .13
        rgb = materials[index].diffuse_color
        tint = skin.data[i].color
        gloss = {5:.31, 7:.28, 8:.17, 9:.53, 10:.40, 12:.78, 13:.55, 15:.36}.get(index,.12)
        values.append((*[min(1.,max(.002,rgb[k]*tint[k]*strength)) for k in range(3)],gloss))
    mesh.color_attributes.remove(skin)
    attr = mesh.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
    attr.data.foreach_set('color', [c for value in values for c in value])
    mesh.color_attributes.active_color = attr
    mesh.materials.clear()
    mesh.update()


def export(scene, path):
    artist = scene.objects['SchoolWhisper']
    rig = artist.parent
    assert rig.data.pose_position=='POSE' and not (rig.animation_data and rig.animation_data.action)
    assert all(b.matrix_basis == Matrix.Identity(4) for b in rig.pose.bones)
    previous = list(bpy.context.selected_objects)
    active = bpy.context.view_layer.objects.active
    game = artist.copy()
    game.data = artist.data.copy()
    game.name = 'DutyPupilSkin'
    game.data.name = 'DutyPupilSkin'
    scene.collection.objects.link(game)
    try:
        for ob in previous: ob.select_set(False)
        game.select_set(True)
        bpy.context.view_layer.objects.active=game
        game.modifiers.clear()
        simplified=game.modifiers.new('Silhouette and creases','DECIMATE')
        simplified.ratio=.184
        simplified.use_collapse_triangulate=True
        bpy.ops.object.modifier_apply(modifier=simplified.name)
        mesh=game.data
        mesh.calc_loop_triangles()
        bake(mesh,list(artist.data.materials))
        game.modifiers.new('Puppet','ARMATURE').object=rig
        rig.select_set(True)
        bpy.context.view_layer.objects.active=rig
        bpy.context.view_layer.update()
        assert all(v.groups for v in mesh.vertices)
        ok=bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,
            object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',
            apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
            add_leaf_bones=False,use_armature_deform_only=False,
            use_mesh_modifiers=False,mesh_smooth_type='OFF',colors_type='LINEAR',
            use_triangles=True,bake_anim=False)
        return {'result':list(ok),'vertices':len(mesh.vertices),'triangles':len(mesh.loop_triangles)}
    finally:
        data=game.data
        bpy.data.objects.remove(game,do_unlink=True)
        if data.users==0:bpy.data.meshes.remove(data)
        rig.select_set(False)
        for obj in previous:obj.select_set(True)
        bpy.context.view_layer.objects.active=active

if __name__ == '__main__':
    dest=Path(__file__).resolve().parents[2]/'Assets/_Game/Floors/SchoolI/Art/DutyPupil.fbx'
    print(export(bpy.context.scene,dest))

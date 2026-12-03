"""Generate the Family Portrait editable character, paint, and Unity FBX from Blender."""
import argparse
from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))

from hero_face import hair, make_face
from hero_materials import build_materials
from hero_mesh import arms, denim, headphones, jersey, shoes
from hero_motion import make_actions, make_rig


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2],
                        help="Project root receiving the source blend and Unity assets")
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    root = options.root.resolve()
    source = root / "SourceAssets" / "Character"
    art = root / "Assets" / "_Game" / "Art"
    models = art / "Models" / "Hero"
    textures = art / "Textures" / "Hero"
    for folder in (source, models, textures):
        folder.mkdir(parents=True, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 30
    bpy.context.scene.frame_end = 60
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.preferences.filepaths.save_version = 0

    materials = build_materials(textures)

    def palette(*ids):
        return [materials[label] for label in ids]

    rig = make_rig()
    objects = [
        jersey(palette("Jersey", "Seams"), rig),
        denim(palette("Denim", "Cuff"), rig),
        shoes(palette("Canvas", "Sole"), rig),
        arms(palette("Hands"), rig),
        make_face(palette("Skin", "Lips", "Mouth", "Lid", "Sclera", "Iris", "Pupil", "Brow", "Teeth"), rig),
        hair(palette("Hair", "Fringe"), rig),
        headphones(palette("Headphones", "Tape"), rig),
    ]

    make_actions(rig)
    bpy.ops.object.select_all(action="DESELECT")
    for item in [rig, *objects]:
        item.select_set(True)
    bpy.context.view_layer.objects.active = rig

    print("FP HERO", "bones", len(rig.data.bones), "paint", len(list(textures.glob("*.png"))))
    total = 0
    for obj in objects:
        obj.data.calc_loop_triangles()
        count = len(obj.data.loop_triangles)
        print(f"FP HERO {obj.name} {count} triangles")
        total += count
    if not 3000 <= total <= 12000:
        raise ValueError(f"Unexpected triangle budget {total}")
    print(f"FP HERO TOTAL {total} triangles")

    bpy.ops.export_scene.fbx(filepath=str(models / "Hero.fbx"), use_selection=True,
                             object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False, use_armature_deform_only=False,
                             use_mesh_modifiers=False, mesh_smooth_type="OFF",
                             bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                             bake_anim_use_all_actions=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.25)

    for key in objects[4].data.shape_keys.key_blocks[1:]:
        key.value = 0.0

    setup_viewport()
    for item in objects:
        item.select_set(False)
    rig.select_set(False)
    bpy.context.view_layer.objects.active = objects[4]
    bpy.ops.wm.save_as_mainfile(filepath=str(source / "Hero.blend"))


def setup_viewport():
    scene = bpy.context.scene
    bpy.ops.object.camera_add(location=(2.6, -5.2, 2.26))
    camera = bpy.context.object
    camera.name = "Preview Three Quarter"
    camera.rotation_euler = (Vector((.02, -.03, 1.02)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 2.12
    scene.camera = camera
    for name, location, energy, size, color in [
        ("Warm Key", (2.9, -4.5, 3.7), 420, 3.0, (1.0, .83, .67)),
        ("Cold Rim", (-2.0, 1.0, 2.9), 360, 2.4, (.63, .82, 1.0)),
        ("Window Fill", (-2.2, -2.6, 1.37), 75, 2.8, (.78, .87, .91)),
    ]:
        bpy.ops.object.light_add(type="AREA", location=location)
        light = bpy.context.object
        light.name = name
        light.data.energy = energy
        light.data.shape = "DISK"
        light.data.size = size
        light.data.color = color
        light.rotation_euler = (Vector((0, 0, 1.04)) - light.location).to_track_quat("-Z", "Y").to_euler()
        light.hide_set(True)
    camera.hide_set(True)
    bpy.ops.object.select_all(action="DESELECT")
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                view = area.spaces.active
                view.region_3d.view_distance = 2.85
                view.region_3d.view_location = (0, 0, .95)
                view.region_3d.view_rotation = camera.rotation_euler.to_quaternion()
                view.shading.color_type = "MATERIAL"


if __name__ == "__main__":
    main()

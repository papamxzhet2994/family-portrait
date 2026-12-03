"""Turn the supplied Young Man glTF into a skinned Unity character and an editable Blender source."""
import argparse
from pathlib import Path
import sys
import time

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
from young_man_mesh import ATLAS_STRIP, PALETTE_STRIP, simplify_scan, split_parts
from young_man_rig import animate, make_fitted_rig, morphs, skin


def image_from_pixels(name, pixels, path, color_space):
    image = bpy.data.images.new(name, width=pixels.shape[1], height=pixels.shape[0])
    image.colorspace_settings.name = color_space
    image.pixels.foreach_set(np.ascontiguousarray(pixels, dtype=np.float32).ravel())
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    image.pack()
    return image


def resample(image, width, height):
    image.scale(width, height)
    pixels = np.empty((height, width, 4), dtype=np.float32)
    image.pixels.foreach_get(pixels.ravel())
    return pixels


def make_paint(input_color, input_masks):
    size = 2048
    strip = int(size * PALETTE_STRIP)
    atlas_start = int(size * ATLAS_STRIP)
    rgb = np.ones((size, size, 4), dtype=np.float32)
    rgb[atlas_start:] = resample(input_color, size, size - atlas_start)
    rgb[strip:atlas_start, :, :3] = (.280, .258, .230)
    colors = [(0.064, .034, .032), (.205, .192, .173), (.659, .555, .478), (.798, .749, .605)]
    noise = np.random.default_rng(591037).normal(0, .009, (strip, size // 4, 1)).astype(np.float32)
    for i, patch in enumerate(colors):
        rgb[:strip, i * size // 4:(i + 1) * size // 4, :3] = np.clip(np.asarray(patch) + noise, 0, 1)
    rgb[strip // 2:strip, :size // 4, :3] = np.asarray([.393, .279, .238]) + noise[strip // 2:]
    distance = np.linspace(0, 1, strip)[:, None, None]
    transition = np.clip((distance - .671) / .063, 0, 1)
    transition = transition * transition * (3 - 2 * transition)
    rng = np.random.default_rng(591038)
    width = size // 2
    fibers = rng.normal(0, .011, (strip, width, 1))
    mottles = np.zeros((strip, width, 1))
    for radius, strength in ((7, .019), (18, .023), (45, .012)):
        x = np.arange(width)[None, :]
        y = np.arange(strip)[:, None]
        coarse = rng.normal(0, strength, (strip // radius + 2, width // radius + 2))
        fx, fy = (x % radius) / radius, (y % radius) / radius
        i, j = x // radius, y // radius
        mottles[:, :, 0] += ((1 - fy) * ((1 - fx) * coarse[j, i] + fx * coarse[j, i + 1])
                             + fy * ((1 - fx) * coarse[j + 1, i] + fx * coarse[j + 1, i + 1]))
    seam = np.exp(-((distance - .665) / .031) ** 2)
    hem = np.exp(-((distance - .610) / .018) ** 2)
    fabric = np.asarray([.280, .258, .230]) + fibers + mottles - seam * .045 + hem * .011
    complexion = np.asarray([.645, .540, .462]) + fibers * .30 + mottles * .66 - seam * .030
    rgb[:strip, size // 4:3 * size // 4, :3] = np.clip(fabric * (1 - transition) + complexion * transition, 0, 1)
    rgb[:, :, 3] = 1
    size = 1024
    strip = int(size * ATLAS_STRIP)
    source = resample(input_masks, size, size - strip)
    masks = np.zeros((size, size, 4), dtype=np.float32)
    masks[strip:, :, 0] = source[:, :, 2]
    masks[strip:, :, 3] = 1 - source[:, :, 1]
    masks[:strip, :, 3] = .17
    return rgb, masks


def make_surface(base, metallic):
    material = bpy.data.materials.new("YoungMan_Surface")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = base
    albedo.location = (-580, 280)
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = metallic
    texture.location = (-690, -75)
    channels = nodes.new("ShaderNodeSeparateColor")
    channels.location = (-400, -85)
    links.new(texture.outputs["Color"], channels.inputs["Color"])
    links.new(channels.outputs["Red"], bsdf.inputs["Metallic"])
    roughness = nodes.new("ShaderNodeMath")
    roughness.operation = "SUBTRACT"
    roughness.inputs[0].default_value = 1
    roughness.location = (-360, -280)
    links.new(texture.outputs["Alpha"], roughness.inputs[1])
    links.new(roughness.outputs[0], bsdf.inputs["Roughness"])
    return material


def preview_studio():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 20
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 760
    scene.render.resolution_y = 760
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "JPEG"
    scene.world = bpy.data.worlds.new("Young Man studio")
    scene.world.color = (.18, .18, .18)
    look = Vector((0, 0, .94))
    bpy.ops.object.camera_add(location=(1.03, -4.65, 1.16))
    camera = bpy.context.object
    camera.name = "Young Man authoring camera"
    camera.rotation_euler = (look - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 2.03
    scene.camera = camera
    for name, pos, energy, color in [
        ("Window key", (2.31, -3.49, 3.78), 410, (1.0, .91, .81)),
        ("Cold fill", (-2.43, -2.91, 1.59), 225, (.84, .93, 1.0)),
        ("Back room rim", (1.58, 2.65, 3.87), 265, (.90, .95, 1.0)),
    ]:
        bpy.ops.object.light_add(type="AREA", location=pos)
        light = bpy.context.object
        light.name = name
        light.data.energy = energy
        light.data.color = color
        light.data.shape = "DISK"
        light.data.size = 3.3
        light.rotation_euler = (look - light.location).to_track_quat("-Z", "Y").to_euler()
        light.hide_set(True)
    camera.hide_set(True)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                view = area.spaces.active.region_3d
                view.view_location = (0, 0, .93)
                view.view_rotation = camera.rotation_euler.to_quaternion()
                view.view_distance = 2.87
    return camera


def render_checks(folder, camera, rig, actions, body, headphones):
    scene = bpy.context.scene
    original_location = camera.location.copy()
    original_rotation = camera.rotation_euler.copy()

    def frame(name, location, look, scale):
        camera.location = location
        camera.rotation_euler = (Vector(look) - camera.location).to_track_quat("-Z", "Y").to_euler()
        camera.data.ortho_scale = scale
        scene.render.filepath = str(folder / (name + ".jpg"))
        bpy.ops.render.render(write_still=True)

    frame("optimized-front", original_location, (0, 0, .94), 2.03)
    headphones.hide_render = True
    frame("headset-off", (.06, -4.2, 1.52), (.005, 0, 1.48), .49)
    headphones.hide_render = False
    shape = body.data.shape_keys.key_blocks["Scream"]
    shape.value = 1.0
    frame("scream-face", (.11, -4.2, 1.61), (.006, 0, 1.59), .40)
    shape.value = 0.0
    rig.animation_data.action = actions["Run"]
    scene.frame_set(9)
    frame("run-pose", (2.5, -4.1, 1.70), (0, 0, .90), 2.05)
    rig.animation_data.action = actions["Idle"]
    scene.frame_set(1)
    camera.location = original_location
    camera.rotation_euler = original_rotation
    camera.data.ortho_scale = 2.03


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", required=True, type=Path)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--renders", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    started = time.monotonic()
    root = args.root.resolve()
    source = root / "SourceAssets" / "Character"
    art = root / "Assets" / "_Game" / "Art"
    model = art / "Models" / "YoungMan"
    textures = art / "Textures" / "YoungMan"
    for folder in (source, model, textures):
        folder.mkdir(parents=True, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 30
    bpy.context.scene.frame_end = 60
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.preferences.filepaths.save_version = 0
    status = bpy.ops.import_scene.gltf(filepath=str(args.source), merge_vertices=False)
    if "FINISHED" not in status:
        raise RuntimeError(f"Cannot import {args.source}")
    imported = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    if len(imported) != 1:
        raise RuntimeError("The pipeline expects the supplied single-mesh scan.")

    reduced, positions, indices, uv = simplify_scan(imported[0])
    input_albedo = bpy.data.images.get("albedo")
    input_masks = bpy.data.images.get("metallic_roughness")
    if input_albedo is None or input_masks is None:
        raise RuntimeError("Expected embedded glTF albedo and metallic/roughness.")
    color_pixels, mask_pixels = make_paint(input_albedo, input_masks)
    (body, tags), headset = split_parts(positions, indices, uv, color_pixels)
    base = image_from_pixels("Young Man Base Color", color_pixels, textures / "BaseColor.png", "sRGB")
    metallic = image_from_pixels("Young Man Metallic Smoothness", mask_pixels,
                                 textures / "MetallicSmoothness.png", "Non-Color")
    material = make_surface(base, metallic)
    body.data.materials.append(material)
    headset.data.materials.append(material)
    raw = reduced.data
    bpy.data.objects.remove(reduced, do_unlink=True)
    bpy.data.meshes.remove(raw)
    for empty in [obj for obj in bpy.context.scene.objects if obj.type == "EMPTY" and not obj.children]:
        bpy.data.objects.remove(empty, do_unlink=True)
    rig = make_fitted_rig()
    skin(body, rig)
    skin(headset, rig, True)
    morphs(body, tags)

    for face in body.data.polygons:
        if all(tags.get(vertex, ("",))[0] == "tooth" for vertex in face.vertices):
            face.use_smooth = False

    actions = animate(rig)

    count = 0
    for part in (body, headset):
        part.data.calc_loop_triangles()
        triangles = part.data.loop_triangles
        if any(triangle.area < 1e-10 for triangle in triangles):
            raise RuntimeError(f"{part.name} has degenerate triangles after simplification.")
        count += len(triangles)
        print(f"FP YOUNG part {part.name}: {len(triangles)} triangles", flush=True)
    if count > 15_000:
        raise RuntimeError(f"Optimized production budget exceeded: {count}")

    bpy.ops.object.select_all(action="DESELECT")
    for item in (rig, body, headset):
        item.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=str(model / "YoungMan.fbx"), use_selection=True,
                             object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False,
                             use_armature_deform_only=False, use_mesh_modifiers=False, mesh_smooth_type="OFF",
                             bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                             bake_anim_use_all_actions=True, bake_anim_step=1.0, bake_anim_simplify_factor=.20)
    for key in body.data.shape_keys.key_blocks[1:]:
        key.value = 0.0

    camera = preview_studio()
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    for image in list(bpy.data.images):
        if image.users == 0:
            bpy.data.images.remove(image)
    bpy.ops.wm.save_as_mainfile(filepath=str(source / "YoungManHeadphones.blend"))
    if args.renders:
        args.renders.mkdir(parents=True, exist_ok=True)
        render_checks(args.renders, camera, rig, actions, body, headset)
    print(f"FP YOUNG finished {count} triangles, {time.monotonic()-started:.1f}s", flush=True)


if __name__ == "__main__":
    main()

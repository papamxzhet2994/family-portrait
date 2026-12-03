"""Export an editable high-detail Young Man body for the opening close-ups."""

import argparse
from pathlib import Path
import sys
from tempfile import TemporaryDirectory

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
import build_young_man
import young_man_mesh
from young_man_rig import make_fitted_rig, morphs, skin


def clean_body(positions, indices, uv, color):
    uses = young_man_mesh.edge_uses(indices)
    headset, mouth = young_man_mesh.face_regions(positions, indices, uses)
    expanded = young_man_mesh.expand_cloth_repair(headset, positions, indices, uses)
    repaired, patched, removed = young_man_mesh.restore_collar(positions, indices, expanded, uses)
    keep = ~(removed | mouth)
    remaining = indices[keep]
    for _ in range(4):
        triangles = repaired[remaining]
        area = np.linalg.norm(np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0]), axis=1)
        small = remaining[area < 2e-8]
        if not len(small):
            break
        safety = np.unique(small)
        repaired[safety] = .94 * repaired[safety] + .06 * positions[safety]
    body = young_man_mesh.Part(repaired, indices, uv, keep)
    young_man_mesh.bake_collar(body, repaired, indices, keep, patched, uv, color)
    for boundary in young_man_mesh.cut_loops(uses, keep, mouth):
        body.cavity(boundary)
    if not body.mouth_boundaries:
        raise RuntimeError("The opening mesh lacks a closed mouth cavity.")
    return body.build("Body"), body.tags


def repair_tiny_faces(mesh):
    axes = tuple(Vector(axis) for axis in ((1, 0, 0), (0, 1, 0), (0, 0, 1)))
    mesh.calc_loop_triangles()
    for triangle in mesh.loop_triangles:
        if triangle.area >= 1e-10:
            continue
        corners = [mesh.vertices[index] for index in triangle.vertices]
        a, b, opposite = max(
            (corners[i:] + corners[:i] for i in range(3)),
            key=lambda triplet: (triplet[1].co - triplet[0].co).length_squared,
        )
        edge = (b.co - a.co).normalized()
        cross = edge.cross(min(axes, key=lambda axis: abs(axis.dot(edge))))
        opposite.co += .00015 * cross.normalized()
    mesh.update()


def build(source, root):
    assets = root / "Assets" / "_Game" / "Cinematics" / "Intro"
    originals = root / "SourceAssets" / "Character"
    assets.mkdir(parents=True, exist_ok=True)
    originals.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.ops.import_scene.gltf(filepath=str(source), merge_vertices=False)
    scan, = (obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    young_man_mesh.TRIANGLE_TARGET = 36_000
    # Keep enough padded tiles for the closer, more finely tessellated collar repair.
    young_man_mesh.ATLAS_STRIP = build_young_man.ATLAS_STRIP = .375
    reduced, positions, indices, uv = young_man_mesh.simplify_scan(scan)
    color, mask = build_young_man.make_paint(bpy.data.images["albedo"], bpy.data.images["metallic_roughness"])
    body, tags = clean_body(positions, indices, uv, color)
    repair_tiny_faces(body.data)
    base = build_young_man.image_from_pixels("Young Man Opening Color", color, assets / "Young Man Opening Color.png", "sRGB")
    with TemporaryDirectory() as scratch:
        metallic = build_young_man.image_from_pixels(
            "Young Man Opening Roughness", mask, Path(scratch) / "Opening Roughness.png", "Non-Color")
    material = build_young_man.make_surface(base, metallic)
    body.data.materials.append(material)
    rig = make_fitted_rig()
    skin(body, rig)
    morphs(body, tags)
    for key in body.data.shape_keys.key_blocks[1:]:
        key.value = 0.0

    for face in body.data.polygons:
        if all(tags.get(vertex, ("",))[0] == "tooth" for vertex in face.vertices):
            face.use_smooth = False

    mesh = reduced.data
    bpy.data.objects.remove(reduced, do_unlink=True)
    bpy.data.meshes.remove(mesh)
    for obj in list(bpy.context.scene.objects):
        if obj.type == "EMPTY" and not obj.children:
            bpy.data.objects.remove(obj, do_unlink=True)

    body.data.calc_loop_triangles()
    small = [triangle for triangle in body.data.loop_triangles if triangle.area < 1e-10]
    if small:
        raise RuntimeError(f"The opening mesh contains {len(small)} degenerate triangles.")
    if not 30_000 <= len(body.data.loop_triangles) <= 40_000:
        raise RuntimeError("The opening mesh falls outside the cinematic body budget.")

    bpy.ops.object.select_all(action="DESELECT")
    for selected in (rig, body):
        selected.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(assets / "Young Man Opening Body.fbx"), use_selection=True,
        object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False,
        use_armature_deform_only=False, use_mesh_modifiers=False, mesh_smooth_type="OFF",
        bake_anim=False,
    )
    for image in list(bpy.data.images):
        if image.users == 0:
            bpy.data.images.remove(image)
    bpy.context.view_layer.objects.active = body
    bpy.ops.wm.save_as_mainfile(filepath=str(originals / "YoungManOpening.blend"))
    print(f"FP INTRO HERO {len(body.data.loop_triangles)} triangles, five expression keys")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", required=True, type=Path)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    build(args.source, args.root)

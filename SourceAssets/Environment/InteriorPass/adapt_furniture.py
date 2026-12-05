"""Adapt selected CC0 Kenney furniture to the Childhood atlas and metre scale."""
from csv import writer
from pathlib import Path
import sys

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
from build_childhood import Mesh


# Source stem, game name, real-world height in metres, purpose.
MODELS = (
    ("bathroomSink", "KenneyWashbasin", .86, "Furniture"),
    ("bathtub", "KenneyBathtub", .54, "Obstacle"),
    ("cardboardBoxOpen", "KenneyOpenBox", .43, "Decorative"),
    ("cardboardBoxClosed", "KenneyClosedBox", .38, "Decorative"),
    ("benchCushionLow", "KenneyLowBench", .47, "Furniture"),
    ("bookcaseOpenLow", "KenneyLowBookcase", .89, "Furniture"),
    ("bedBunk", "KenneyBunkBed", 1.64, "Furniture"),
    ("kitchenFridge", "KenneyFridge", 1.72, "Furniture"),
    ("kitchenCabinetDrawer", "KenneyKitchenDrawers", .88, "Furniture"),
    ("kitchenSink", "KenneyKitchenSink", .94, "Furniture"),
    ("washer", "KenneyWasher", .87, "Furniture"),
    ("trashcan", "KenneyWasteBasket", .49, "Decorative"),
    ("pottedPlant", "KenneyFicus", 1.08, "Decorative"),
    ("bear", "KenneyTeddy", .34, "Decorative"),
    ("books", "KenneySchoolbooks", .22, "Narrative"),
    ("tableCloth", "KenneyTableclothTable", .75, "Furniture"),
    ("kitchenStove", "KenneyStove", .89, "Furniture"),
)

BASE_TILES = {
    "_defaultMat": "Cardboard", "carpet": "Rug", "carpetDarker": "Bedspread",
    "carpetWhite": "Pillow", "fur": "BrownCloth", "glass": "Glass",
    "metal": "Bakelite", "metalDark": "Grate", "metalLight": "Ivory",
    "metalMedium": "Rust", "plant": "Sage", "wood": "Oak", "woodDark": "DarkOak",
}
OVERRIDES = {
    "bathroomSink": {"wood": "Pine", "metalLight": "Pillow"},
    "bedBunk": {"carpet": "Bedspread", "carpetDarker": "Lining"},
    "kitchenFridge": {"metalLight": "Ivory", "metal": "Sage"},
    "kitchenCabinetDrawer": {"wood": "Pine", "woodDark": "Edge"},
    "cardboardBoxOpen": {"wood": "Cardboard", "woodDark": "Paper"},
    "cardboardBoxClosed": {"wood": "Cardboard", "woodDark": "Tape"},
    "trashcan": {"metal": "Sage"},
    "pottedPlant": {"wood": "Rust", "plant": "GreenToy"},
    "tableCloth": {"carpet": "Curtain", "carpetDarker": "Maroon"},
}


def read_model(path, model_height):
    points, faces = [], []
    material = "_defaultMat"
    for line in path.read_text().splitlines():
        fields = line.split()
        if not fields:
            continue
        if fields[0] == "v":
            points.append(tuple(float(value) for value in fields[1:4]))
        elif fields[0] == "usemtl":
            material = fields[1]
        elif fields[0] == "f":
            faces.append((material, [int(index.split("/", 1)[0]) - 1 for index in fields[1:]]))

    axes = list(zip(*points))
    minimum = [min(values) for values in axes]
    maximum = [max(values) for values in axes]
    size = [high - low for low, high in zip(minimum, maximum)]
    scale = model_height / size[1]
    center = ((maximum[0] + minimum[0]) * .5, minimum[1], (maximum[2] + minimum[2]) * .5)
    centered = [Vector(tuple((value - anchor) * scale for value, anchor in zip(point, center))) for point in points]
    return centered, faces, [value * scale for value in size]


def surface_coordinates(corners, origin):
    normal = (corners[1] - corners[0]).cross(corners[2] - corners[0])
    perpendicular = max(range(3), key=lambda axis: abs(normal[axis]))
    a, b = [axis for axis in (0, 2, 1) if axis != perpendicular]
    scale = max(1.0, max(abs(value) for point in corners for value in point) * 2.08)
    return tuple((.50 + (point[a] - origin[a]) / scale, .50 + (point[b] - origin[b]) / scale)
                 for point in corners)


def build():
    root = HERE.parents[2]
    art = root / "Assets/_Game/Art/Environment"
    output = art / "Stage04/Kenney"
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.preferences.filepaths.save_version = 0

    material = bpy.data.materials.new("Childhood Household")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(str(art / "Childhood/Textures/Household.png"))
    texture.image.pack()
    texture.interpolation = "Closest"
    material.node_tree.links.new(texture.outputs["Color"], nodes.get("Principled BSDF").inputs["Base Color"])

    with (output.parent / "CatalogKenney.csv").open("w", newline="", encoding="utf-8") as file:
        csv = writer(file)
        csv.writerow(("category", "model", "purpose", "width_m", "height_m", "depth_m", "faces"))
        for index, (source, name, height, purpose) in enumerate(MODELS):
            points, faces, size = read_model(HERE / f"Kenney/{source}.obj", height)
            tiles = BASE_TILES | OVERRIDES.get(source, {})
            mesh = Mesh()
            origin = Vector((0, height * .5, 0))
            for material_name, face in faces:
                corners = [points[point] for point in face]
                mesh.face(corners, tiles[material_name], surface_coordinates(corners, origin))
            obj = mesh.finish(name, {"Household": material})
            bpy.context.scene.collection.objects.link(obj)
            bpy.context.view_layer.objects.active = obj
            obj.select_set(True)
            bpy.ops.export_scene.fbx(filepath=str(output / (name + ".fbx")), use_selection=True,
                                     object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                                     apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                                     bake_anim=False, mesh_smooth_type="OFF")
            obj.select_set(False)
            obj.location = (index % 5 * 2.5, index // 5 * 2.5, 0)
            csv.writerow(("Kenney", name, purpose, *(round(value, 3) for value in size), len(faces)))

    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "AdaptedFurniture.blend"))
    print(f"FP imported {len(MODELS)} models from Kenney Furniture Pack 1.0.", flush=True)


if __name__ == "__main__":
    build()

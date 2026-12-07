"""Export the open state of the existing TallWardrobe using the shared household atlas.

blender --background --python-exit-code 1 --python SourceAssets/Environment/Stage04/build_open_wardrobe.py
"""
from math import cos, radians, sin
from pathlib import Path
import sys

import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from build_interior import Prop

ROOT = HERE.parents[2]
NAME = "TallWardrobeOpen"


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    household = bpy.data.materials.new("Childhood Household")
    household.use_nodes = True
    atlas = ROOT / "Assets/_Game/Art/Environment/Childhood/Textures/Household.png"
    if atlas.is_file():
        texture = household.node_tree.nodes.new("ShaderNodeTexImage")
        texture.image = bpy.data.images.load(str(atlas))
        texture.interpolation = "Closest"
        household.node_tree.links.new(texture.outputs["Color"],
                                      household.node_tree.nodes["Principled BSDF"].inputs["Base Color"])

    model = Prop()
    model.box((0, 1.03, .269), (1.45, 2.06, .053), "DarkOak")
    for x in (-.699, .699):
        model.box((x, 1.03, -.025), (.052, 2.06, .54), "DarkOak")
    model.box((0, .09, -.016), (1.40, .18, .56), "DarkOak")
    model.box((0, 2.075, 0), (1.50, .070, .64), "Edge")
    model.box((0, 1.942, -.273), (1.39, .105, .069), "Oak")
    model.box((0, 1.026, -.009), (1.39, .043, .51), "Oak")
    model.box((0, .505, .005), (1.39, .039, .49), "Pine")
    model.box((.347, 1.09, -.309), (.675, 1.78, .063), "Oak")
    model.box((.347, 1.10, -.341), (.53, 1.59, .018), "Pine")
    model.handle((.074, 1.10, -.359), .077)

    # Reuse the closed door's panel and knob proportions, rotating around the left hinge.
    start = len(model.points)
    model.box((-.347, 1.09, -.309), (.675, 1.78, .063), "Oak")
    model.box((-.347, 1.10, -.341), (.53, 1.59, .018), "Pine")
    model.handle((-.074, 1.10, -.359), .077)
    x0, z0 = -.685, -.315
    angle = radians(64)
    for i in range(start, len(model.points)):
        bx, by, height = model.points[i]
        x, z = -bx - x0, -by - z0
        model.points[i] = (-(x0 + x * cos(angle) + z * sin(angle)),
                           -(z0 - x * sin(angle) + z * cos(angle)), height)

    # The tin left behind after taking the bandage: shallow body, raised lid and latch.
    model.box((-.34, 1.065, -.064), (.31, .038, .175), "Sage", .009)
    model.box((-.34, 1.104, .015), (.31, .082, .023), "Sage", .007)
    for x in (-.487, -.193):
        model.box((x, 1.10, -.064), (.018, .055, .174), "Sage", .005)
    model.box((-.34, 1.10, -.15), (.31, .055, .017), "Sage", .005)
    model.box((-.34, 1.10, -.162), (.041, .023, .017), "Brass", .004)
    model.box((-.43, .552, .075), (.35, .052, .24), "BrownCloth")
    model.box((-.36, .588, .066), (.38, .029, .23), "Lining")

    cabinet = model.finish(NAME, {"Household": household})
    bpy.context.scene.collection.objects.link(cabinet)
    bpy.context.view_layer.objects.active = cabinet
    cabinet.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ROOT / "Assets/_Game/Resources" / (NAME + ".fbx")),
                             use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             bake_anim=False, mesh_smooth_type="OFF")


if __name__ == "__main__":
    build()

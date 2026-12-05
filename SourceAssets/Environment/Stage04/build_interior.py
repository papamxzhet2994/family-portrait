"""Build the Stage 04 interior library with Blender 5.2.

blender --background --python SourceAssets/Environment/Stage04/build_interior.py
"""
from csv import writer
from math import cos, pi, sin
from pathlib import Path
import sys

import bpy

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
import build_childhood
from build_childhood import Mesh

build_childhood.SPECIAL += ("Stage04FamilyPrint",)


class Prop(Mesh):
    def rod(self, a, b, radius, tile, end=None, sides=8):
        self.tube(a, b, radius, tile, end, sides)

    def lathe(self, x, z, rings, tile, sides=12):
        """Rings are ordered from bottom to top. Each gives (height, radius)."""
        loops = [[(x + cos(i * 2 * pi / sides) * radius, y,
                   z + sin(i * 2 * pi / sides) * radius) for i in range(sides)]
                 for y, radius in rings]
        for lower, upper in zip(loops, loops[1:]):
            for i in range(sides):
                j = (i + 1) % sides
                self.face([lower[i], upper[i], upper[j], lower[j]], tile)
        for end, points in enumerate((loops[0], loops[-1][::-1])):
            radius = rings[-1 if end else 0][1]
            self.face(points, tile, tuple((.5 + .49 * (a - x) / radius, .5 + .49 * (c - z) / radius)
                                         for a, _, c in points))

    def ellipsoid(self, at, size, tile, sides=10, bands=6):
        x, y, z = at
        w, h, d = (item * .5 for item in size)
        loops = [[(x + w * sin(k * pi / bands) * cos(i * 2 * pi / sides),
                   y - h * cos(k * pi / bands),
                   z + d * sin(k * pi / bands) * sin(i * 2 * pi / sides))
                  for i in range(sides)] for k in range(1, bands)]
        for lower, upper in zip(loops, loops[1:]):
            for i in range(sides):
                j = (i + 1) % sides
                self.face([lower[i], upper[i], upper[j], lower[j]], tile)
        for i in range(sides):
            j = (i + 1) % sides
            self.face([(x, y - h, z), loops[0][i], loops[0][j]], tile)
            self.face([(x, y + h, z), loops[-1][j], loops[-1][i]], tile)

    def loop(self, center, radii, wire, tile, plane="xy", angle=(0, 2 * pi), segments=12):
        x, y, z = center
        a, b = radii
        points = []
        for i in range(segments + 1):
            t = angle[0] + (angle[1] - angle[0]) * i / segments
            u, v = a * cos(t), b * sin(t)
            points.append((x + u, y + v, z) if plane == "xy" else
                          (x + u, y, z + v) if plane == "xz" else (x, y + u, z + v))
        self.cable(points, wire, tile)

    def slab(self, points, z, depth, tile):
        """Extrude a clockwise silhouette in XY."""
        front = [(x, y, z - depth * .5) for x, y in points]
        back = [(x, y, z + depth * .5) for x, y in points]
        xs, ys = zip(*points)
        uv = tuple(((x - min(xs)) / (max(xs) - min(xs)), (y - min(ys)) / (max(ys) - min(ys)))
                   for x, y in points)
        self.face(front, tile, uv)
        self.face(back[::-1], tile, uv[::-1])
        for i in range(len(points)):
            j = (i + 1) % len(points)
            self.face([front[j], front[i], back[i], back[j]], tile)

    def pegs(self, width, depth, height, tile="DarkOak", radius=.042, top=None):
        for x in (-width * .5, width * .5):
            for z in (-depth * .5, depth * .5):
                self.rod((x, 0, z), (x, height, z), radius, tile, top, 6)

    def handle(self, at, width, tile="Brass"):
        x, y, z = at
        self.cable([(x - width / 2, y, z), (x - width / 2, y, z - .022),
                    (x + width / 2, y, z - .022), (x + width / 2, y, z)], .009, tile)

    def rug(self, size, tile, edge, fringe=False):
        w, d = size
        self.box((0, .009, 0), (w, .018, d), edge, .004)
        self.box((0, .020, 0), (w * .9, .009, d * .87), tile, .001)
        if fringe:
            for i in range(19):
                x = (i - 9) * w / 20
                for direction in (-1, 1):
                    self.rod((x, .007, direction * d * .49), (x + .008, .006, direction * d * .54),
                             .008, edge, .003, 5)


def build():
    from furniture import furnishings, apparatus
    from belongings import toys, personal, household, architecture, surfaces, distortions

    root = HERE.parents[2]
    output = root / "Assets/_Game/Art/Environment/Stage04"
    output.mkdir(parents=True, exist_ok=True)
    atlas = output.parent / "Childhood/Textures/Household.png"
    categories = {
        "Furniture": furnishings(Prop), "Electronics": apparatus(Prop),
        "Toys": toys(Prop), "Personal": personal(Prop), "Household": household(Prop),
        "Architecture": architecture(Prop), "Decoration": surfaces(Prop),
        "Distortion": distortions(Prop),
    }
    names = set()
    rows = []
    for category, models in categories.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = "METRIC"
        bpy.context.preferences.filepaths.save_version = 0

        materials = {}
        art = output.parents[1]
        for key, path in (("Household", atlas),
                          ("Stage04FamilyPrint", art / "Textures/V4 Family Print.jpg"),
                          ("Television", atlas.parent / "Television.png")):
            mat = bpy.data.materials.new(f"Childhood {key}")
            mat.use_nodes = True
            material = mat.node_tree.nodes.get("Principled BSDF")
            material.inputs["Roughness"].default_value = .83
            texture = mat.node_tree.nodes.new("ShaderNodeTexImage")
            texture.image = bpy.data.images.load(str(path))
            texture.image.pack()
            texture.interpolation = "Closest"
            mat.node_tree.links.new(texture.outputs["Color"], material.inputs["Base Color"])
            materials[key] = mat

        collection = bpy.data.collections.new(category)
        bpy.context.scene.collection.children.link(collection)
        folder = output / category
        folder.mkdir(exist_ok=True)
        for index, (name, purpose, mesh) in enumerate(models):
            if name in names:
                raise ValueError(f"Duplicate model name: {name}")
            names.add(name)
            obj = mesh.finish(name, materials)
            collection.objects.link(obj)
            dimensions = [round(max(values) - min(values), 3) for values in zip(*mesh.points)]
            rows.append((category, name, purpose, dimensions[0], dimensions[2], dimensions[1], len(mesh.faces)))
            bpy.context.view_layer.objects.active = obj
            obj.select_set(True)
            bpy.ops.export_scene.fbx(filepath=str(folder / f"{name}.fbx"), use_selection=True,
                                     object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                                     apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                                     bake_anim=False, mesh_smooth_type="OFF")
            obj.select_set(False)
            obj.location = (index % 5 * 2.8, index // 5 * 2.8, 0)
        bpy.ops.wm.save_as_mainfile(filepath=str(HERE / f"{category}.blend"))
        print(f"FP STAGE04 {category}: {len(models)}", flush=True)

    with (output / "Catalog.csv").open("w", newline="", encoding="utf-8") as file:
        csv = writer(file)
        csv.writerow(("category", "model", "purpose", "width_m", "height_m", "depth_m", "faces"))
        csv.writerows(rows)
    print(f"FP STAGE04 exported {len(rows)} models", flush=True)


if __name__ == "__main__":
    build()

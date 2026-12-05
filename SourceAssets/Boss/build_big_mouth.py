"""Rebuild the original Big Mouth studio asset with Blender 5.2.

blender -b --python SourceAssets/Boss/build_big_mouth.py
Add -- --preview C:/path/preview.png to render the opening pose.
"""

import hashlib
import math
import re
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector


SOURCE = Path(__file__).resolve().parent
REPO = SOURCE.parents[1]
ART = REPO / "Assets/_Game/Art/Boss"
FPS = 24
MATERIAL = "BigMouth_FadedSkin"
COLORS = {
    "Skin": (163, 159, 136), "Dusk": (99, 99, 96), "Cheek": (144, 106, 109),
    "Bruise": (76, 52, 67), "Lip": (101, 48, 61), "Cavity": (26, 13, 27),
    "Gum": (134, 65, 75), "Enamel": (209, 195, 147), "Eye": (216, 205, 158),
    "Iris": (166, 114, 55), "Pupil": (39, 27, 24), "Canvas": (66, 107, 104),
    "Suture": (188, 145, 89), "Wound": (131, 46, 73), "Glint": (235, 226, 189),
    "Hair": (49, 48, 58),
}
KEYS = list(COLORS)
DURATIONS = {
    "Intro": 72, "Idle": 48, "Move": 22, "TelegraphBite": 22,
    "TelegraphScream": 28, "TelegraphSpit": 23, "TelegraphLaugh": 28,
    "TelegraphSlam": 30, "Bite": 14, "Scream": 15, "ProjectileAttack": 15,
    "Laugh": 20, "Slam": 18, "Recovery": 21, "PhaseTransition": 28,
    "Hurt": 7, "Death": 53,
}


def atlas():
    """Make a compact sRGB palette atlas with painted dents and paper grain."""
    rng = np.random.default_rng(1168)
    size = 256
    data = np.ones((size, size, 4), dtype=np.float32)
    y, x = np.indices((64, 64))
    for index, (key, rgb) in enumerate(COLORS.items()):
        thread = .015 * np.sin(y * .93 + .25 * np.sin(x * 1.7))
        pitting = rng.normal(0, .034, (64, 64))
        stain = np.zeros_like(pitting)
        for _ in range(8):
            cx, cy = rng.uniform(0, 64, 2)
            sx, sy = rng.uniform(2, 15, 2)
            stain += rng.uniform(-.13, .08) * np.exp(
                -.5 * (((x - cx) / sx)**2 + ((y - cy) / sy)**2))
        if key in {"Skin", "Dusk", "Bruise", "Cheek", "Wound"}:
            pitting += .07 * (rng.random((64, 64)) > .89) - .10 * (rng.random((64, 64)) < .08)
            stain -= .045 * (np.sin(x * .46 + y * .21 + .9 * np.sin(y * .27)) > .7)
        if key == "Enamel":
            stain -= .24 * np.exp(-y / 13)
            pitting += .038 * np.sin(x * .2 + .12 * np.cos(y * .22))
        if key in {"Canvas", "Hair"}:
            thread *= 2.9
            thread += .095 * np.sin(x * .70 + .05 * y) + .032 * np.sin(x * 2.1)
        base = np.array(rgb) / 255
        shade = 1 + thread + pitting + stain
        pixels = np.clip(base[None, None, :] * shade[:, :, None], 0, 1)
        row, column = divmod(index, 4)
        data[row * 64:(row + 1) * 64, column * 64:(column + 1) * 64, :3] = pixels
    image = bpy.data.images.new("Big Mouth · Painted atlas", width=size, height=size)
    image.colorspace_settings.name = "sRGB"
    image.pixels.foreach_set(data.ravel())
    image.filepath_raw = str(ART / "BigMouth_Atlas.png")
    image.file_format = "PNG"
    image.save()
    image.pack()
    result = bpy.data.materials.new(MATERIAL)
    result.use_nodes = True
    bsdf = result.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = .82
    bsdf.inputs["Specular IOR Level"].default_value = .24
    tex = result.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = image
    tex.interpolation = "Closest"
    tex.location.x = -320
    result.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return result


class Sculpture:
    def __init__(self):
        self.points = []
        self.weights = []
        self.faces = []
        self.tiles = []

    def loft(self, contours, bands, weights, close=True):
        start = len(self.points)
        count = len(contours[0])
        for row, contour in enumerate(contours):
            for column, point in enumerate(contour):
                self.points.append(point)
                self.weights.append(weights(row, column, point) if callable(weights) else weights)
        for row in range(len(contours) - 1):
            for column in range(count):
                a = start + row * count + column
                b = start + row * count + (column + 1) % count
                self.faces.append((a, b, b + count, a + count))
                self.tiles.append(bands(row, column) if callable(bands) else bands)
        if close:
            self.faces.extend((tuple(reversed(range(start, start + count))),
                               tuple(range(start + (len(contours) - 1) * count,
                                           start + len(contours) * count))))
            self.tiles.extend((bands(0, 0), bands(len(contours) - 2, 0))
                              if callable(bands) else (bands, bands))

    def tube(self, centers, radii, tile, weight, sides=6):
        points = list(map(Vector, centers))
        contours = []
        for i, point in enumerate(points):
            tangent = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
            axis = Vector((0, 1, 0)) if abs(tangent.y) < .85 else Vector((0, 0, 1))
            u = tangent.cross(axis).normalized()
            v = tangent.cross(u)
            radius = radii[i]
            sx, sy = radius if isinstance(radius, tuple) else (radius, radius)
            contours.append([point + sx * math.cos(angle) * u + sy * math.sin(angle) * v
                             for angle in angles(sides)])
        self.loft(contours, tile, weight)

    def plate(self, x, y, z, width, height, depth, tile, weight, sides=10, tilt=0):
        contours = []
        for scale, offset in ((.42, -depth), (.82, -.74 * depth), (1, -.14 * depth), (.66, depth)):
            ring = []
            for i, angle in enumerate(angles(sides)):
                dx = width * math.cos(angle) * scale
                dz = height * math.sin(angle) * scale
                ring.append((x + dx, y + offset + .023 * math.sin(i * 2.4), z + dz + tilt * dx))
            contours.append(ring)
        self.loft(contours, tile, weight)

    def skin(self, name, armature, material):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.points, [], self.faces)
        mesh.validate(verbose=True)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        obj.data.materials.append(material)
        for bone in armature.data.bones:
            obj.vertex_groups.new(name=bone.name)
        for i, skin in enumerate(self.weights):
            weights = {skin: 1.} if isinstance(skin, str) else skin
            for bone, weight in weights.items():
                if weight > .001:
                    obj.vertex_groups[bone].add([i], weight, "REPLACE")
        # A controlled UV projection per polygon makes the dither scale consistent.
        uv = mesh.uv_layers.new(name="Paint")
        for poly, tile in zip(mesh.polygons, self.tiles):
            index = KEYS.index(tile)
            row, column = divmod(index, 4)
            coords = [Vector(mesh.vertices[i].co) for i in poly.vertices]
            ranges = [max(p[i] for p in coords) - min(p[i] for p in coords) for i in range(3)]
            axes = sorted(range(3), key=lambda i: ranges[i], reverse=True)
            axis, other = axes[:2]
            for loop, point in zip(poly.loop_indices, coords):
                u = .50 + .39 * math.sin(point[axis] * 1.25 + .16 * (poly.index % 7))
                v = .50 + .39 * math.sin(point[other] * 1.45 + .22 * (poly.index % 11))
                uv.data[loop].uv = ((column + u) / 4, (row + v) / 4)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        obj.parent = armature
        obj.modifiers.new("Painted puppet", "ARMATURE").object = armature
        return obj


def angles(count):
    return [2 * math.pi * index / count for index in range(count)]


def mouth_point(angle):
    side, arc = math.cos(angle), math.sin(angle)
    x = -.10 + 1.36 * side + .11 * arc
    split = max(0., arc) * (.10 * math.sin(angle * 3.8) - .12 * math.exp(-((side + .22) / .16)**2))
    z = 1.68 + (.39 if arc >= 0 else .27) * arc + .24 * side + .21 * max(0., side)**4 + split
    y = -1.02 - .37 * (1 - abs(side)**1.78) - .065 * side + .036 * math.sin(angle * 5)
    return (x, y, z)


def jaw_fall(column, row):
    arc = math.sin(angles(24)[column])
    factor = min(1., max(0., (-arc + .055) * 1.8))
    return factor * (1., 1., .90, .75, .48, .26, .12, 0., 0.)[row]


def sculpt_head(body):
    contours = [[] for _ in range(9)]
    # Hand-shaped temples, cheek and oblique crown. Each value offsets a contour station.
    contour_breaks = (
        (-.04, -.11, .26), (-.12, -.13, .14), (-.06, -.22, .08), (-.17, -.22, -.08),
        (-.11, -.15, -.17), (-.23, .02, .10), (-.32, .14, -.13), (-.12, .15, -.08),
        (-.23, -.05, .13), (-.33, -.18, .19), (-.23, -.27, .16), (-.13, -.26, -.05),
        (-.06, -.14, -.25), (-.04, -.11, -.15), (-.02, .01, -.08), (.06, -.02, -.09),
        (.13, -.03, -.17), (.19, -.04, -.12), (.21, -.15, .12), (.17, -.18, .19),
        (.12, -.10, .09), (.13, -.08, -.06), (.02, -.09, -.12), (-.06, -.11, .00),
    )
    for i, angle in enumerate(angles(24)):
        side, arc = math.cos(angle), math.sin(angle)
        x, y, z = mouth_point(angle)
        dx, dy, dz = contour_breaks[i]
        projected = (1.69 * side - .08 * arc + dx,
                     -.39 + .12 * arc - .07 * side + dy,
                     1.89 + (1.42 if arc >= 0 else .94) * arc + .12 * side + dz)
        outer_x, outer_y, outer_z = projected
        contours[0].append((x * .81, -.34 + .03 * side, 1.70 + .52 * (z - 1.70)))
        contours[1].append((x, y + .048, z))
        contours[2].append((x + .080 * side, y - .018, z + .076 * arc))
        contours[3].append((.57 * x + .43 * outer_x, y + .015 + .10 * math.sin(angle * 3.5),
                            .52 * z + .48 * outer_z))
        contours[4].append((outer_x, outer_y, outer_z))
        contours[5].append((outer_x * 1.02 + .09, .19 + .09 * arc + dy * .36, .12 + .93 * outer_z))
        contours[6].append((outer_x * .81 + .09 + .12 * side**2, .70 + dy * .38, .45 + .78 * outer_z))
        contours[7].append((outer_x * .45 + .12, 1.00 + dy * .50, 1.04 + .54 * outer_z))
        contours[8].append((outer_x * .14 + .19, 1.11 + dy * .65, 2.10 + .20 * (outer_z - 1.79)))

    def bands(row, i):
        if row == 0:
            return "Cavity"
        if row == 1:
            return "Lip" if i % 5 else "Gum"
        if row == 2:
            return "Bruise" if i in (0, 1, 10, 11, 12, 13, 23) else "Cheek"
        if row == 3:
            return "Cheek" if i in (0, 1, 9, 10, 11, 12, 13, 15, 23) else "Skin"
        if row == 4:
            if i in (5, 6, 8, 9, 10):
                return "Hair"
            return "Dusk" if i in (0, 7, 11, 12, 13, 14, 21, 22, 23) else "Skin"
        if row == 5:
            return "Hair" if 3 <= i <= 10 or 14 <= i <= 17 else "Dusk"
        if row == 6:
            return "Hair" if 2 <= i <= 12 or 16 <= i <= 18 else "Dusk"
        return "Hair" if i < 13 else "Dusk"

    def weights(row, column, _):
        jaw = jaw_fall(column, row)
        return {"Head": 1. - jaw, "Jaw": jaw}

    body.loft(contours, bands, weights)
    scalp(body, contours)
    sculpt_mouth(body)
    # Broad sunken bridge with one torn-off nostril and a high cheek.
    body.tube([(-.18, -.98, 2.83), (-.16, -1.14, 2.60),
               (-.012, -1.43, 2.40), (.045, -1.45, 2.30), (.14, -1.29, 2.26)],
              [( .11, .13), (.14, .20), (.22, .22), (.18, .16), (.07, .08)],
              lambda row, _: "Skin" if row == 0 else "Cheek", "Head", 7)
    body.plate(-.079, -1.474, 2.298, .079, .032, .027, "Cavity", "Head", 6, -.35)
    body.plate(.136, -1.420, 2.280, .052, .037, .025, "Bruise", "Head", 6, .85)
    for side, x, y, z, w, h in (
        ("L", -.75, -1.170, 2.55, .37, .231), ("R", .62, -1.145, 2.69, .292, .142)
    ):
        eye = "Eye_" + side
        tilt = -.38 if side == "L" else .25
        iris = "Iris" if side == "L" else "Dusk"
        body.plate(x, y, z, w, h * 1.30, .11, "Bruise", "Head", 9, tilt)
        body.plate(x - .012, y - .132, z -.004, w * .78, h * .81, .057, "Eye", eye, 9, tilt)
        body.plate(x + .037, y - .171, z + .023, h * .61, h * .67, .044, iris, eye, 8, tilt)
        body.plate(x + .069, y - .209, z + .035, h * .26, h * .40, .028, "Pupil", eye, 7)
        body.plate(x + .041, y - .235, z + h * .29, .039, .030, .012, "Glint", eye, 5)
        brow = ((x - w, y + .032, z + 1.10 * h), (x - .59 * w, y - .13, z + 1.40 * h),
                (x + .19 * w, y - .13, z + 1.05 * h), (x + w, y + .071, z + .54 * h))
        body.tube(brow, [.033, .071, .070, .024], "Hair", "Head", 5)
        body.tube([(x - w, y + .10, z - h * .34), (x - .25 * w, y - .13, z - h * 1.02),
                   (x + .43 * w, y - .048, z - h * .91), (x + w, y + .05, z - h * .20)],
                  [.022, .060, .054, .023], "Cheek", "Head", 5)
    body.tube([(-1.47, -.46, 2.50), (-1.71, -.40, 2.65), (-1.84, -.32, 2.44),
               (-1.83, -.46, 2.07), (-1.61, -.52, 1.94)],
              [.08, .123, .135, .145, .045], "Cheek", "Head", 7)
    body.plate(-1.775, -.507, 2.38, .073, .246, .041, "Bruise", "Head", 7, .31)
    body.tube([(1.51, -.51, 2.51), (1.74, -.51, 2.44), (1.74, -.63, 2.19),
               (1.63, -.68, 2.14)], [.072, .132, .14, .04], "Cheek", "Head", 7)
    body.plate(1.702, -.653, 2.364, .092, .139, .032, "Bruise", "Head", 7, -.1)
    cheek_folds(body)


def scalp(body, contours):
    """Combed-over folds and a split at the back, visible in the gameplay camera."""
    for column in range(4, 10):
        fore = Vector(contours[4][column])
        crown = Vector(contours[5][column])
        rear = Vector(contours[6][column])
        sweep = Vector((.21 + (column % 3) * .056, 0, 0))
        loose = fore + Vector((-.25 + column * .02, -.38, -.12 + .037 * (column % 3)))
        body.tube([rear + Vector((.10, .010, .025)), crown + Vector((.084, 0, .025)),
                   fore + sweep + Vector((0, -.033, .041)), loose],
                  [(.106, .048), (.176, .060), (.160, .045), (.022, .014)],
                  lambda band, side: "Dusk" if side in (1, 2) and band != 0 else "Hair",
                  "Head", 6)
    rear_seam = [Vector(point) for point in (contours[6][8], contours[7][9], contours[7][10],
                                             contours[7][12], contours[7][14], contours[6][15])]
    rear_seam = [point + Vector((-.045, .045, .014)) for point in rear_seam]
    body.tube(rear_seam, [.019, .040, .052, .044, .032, .012], "Bruise", "Head", 5)
    for start, end in zip(rear_seam, rear_seam[1:]):
        point = start.lerp(end, .48)
        body.tube([point + Vector((-.093, .004, .035)), point + Vector((0, .061, 0)),
                   point + Vector((.09, -.005, -.039))], [.025, .030, .018], "Suture", "Head", 4)


def sculpt_mouth(body):
    body.plate(-.07, -.90, 1.36, .86, .161, .31, "Cavity", "Jaw", 12, .17)
    body.tube([(-.72, -.605, 1.81), (-.36, -.57, 1.88), (.075, -.57, 1.90), (.41, -.58, 1.80),
               (.69, -.62, 1.66)],
              [(.036, .029), (.077, .058), (.09, .088), (.071, .052), (.033, .028)],
              "Bruise", "Head", 7)
    body.tube([(.073, -.618, 1.902), (.12, -.62, 1.79), (.085, -.652, 1.67)],
              [.067, .055, .029], "Lip", "Head", 7)
    body.tube([(.08, -.73, 1.413), (-.21, -1.02, 1.41), (-.30, -1.24, 1.37),
               (-.13, -1.336, 1.35)],
              [(.12, .10), (.30, .096), (.25, .085), (.059, .039)],
              lambda i, _: "Lip" if i == 0 else "Gum", "Jaw", 8)
    body.tube([(-.33, -1.17, 1.439), (-.334, -1.238, 1.436), (-.268, -1.322, 1.398)],
              [.024, .026, .008], "Bruise", "Jaw", 5)
    upper = [(3.01, .13, .14), (2.79, .19, .22), (2.56, .27, .32), (2.31, .19, .125),
             (1.91, .30, .32), (1.70, .31, .36), (1.36, .242, .24),
             (1.12, .23, .295), (.83, .195, .116), (.57, .22, .21), (.32, .156, .11)]
    lower = [(3.30, .12, .077), (3.63, .22, .14), (3.91, .16, .08), (4.38, .254, .205),
             (4.63, .196, .16), (4.96, .13, .074), (5.17, .24, .141), (5.74, .19, .14),
             (6.02, .13, .08)]
    for bone, points, sign in (("Head", upper, 1), ("Jaw", lower, -1)):
        for i, (angle, width, crown) in enumerate(points):
            x, y, z = mouth_point(angle)
            twist = .064 * math.cos(i * 3.4) + .022 * math.sin(i * 1.13)
            tooth(body, x, y - .018 - .037 * (i % 3), z + .025 * sign, width,
                  crown * sign, twist, bone, chip=i in (2, 5, 7))
    for sequence, bone, rad in (([3.04, 2.67, 2.33, 2.02, 1.66, 1.17, .75, .39, .03],
                                 "Head", .058),
                                ([3.32, 3.62, 4.01, 4.37, 4.72, 5.09, 5.48, 5.83, 6.12],
                                 "Jaw", .079)):
        points = [Vector(mouth_point(value)) + Vector((0, -.026, .025 * (1 if bone == "Head" else -1)))
                  for value in sequence]
        radii = [rad * (.56 + .48 * math.cos(i * .49)**2) for i in range(len(points))]
        body.tube(points, radii, "Lip", bone, 6)


def tooth(body, x, y, z, width, crown, tilt, bone, chip=False):
    contours = []
    outline = [(-.55, -.22), (-.40, -.51), (.37, -.50), (.53, -.22),
               (.50, .26), (.22, .48), (-.32, .40), (-.51, .20)]
    for level, scale in ((-.23, 1.), (.20, 1.04), (.83, .91), (1., .67)):
        contours.append([(x + width * scale * u + tilt * level,
                          y + width * v * scale + .045 * level,
                          z - crown * level + tilt * u
                          + (crown * min(1., level**2) * max(0., u) if chip else .0))
                         for u, v in outline])
    body.loft(contours, lambda row, _: "Gum" if row == 0 else "Enamel", bone)


def cheek_folds(body):
    body.tube([(-1.61, -.69, 2.36), (-1.52, -.95, 2.18), (-1.40, -1.13, 1.956),
               (-1.24, -1.17, 1.68), (-1.11, -1.18, 1.55)],
              [.063, .160, .133, .116, .035], "Cheek", "Head", 7)
    body.tube([(1.15, -.96, 2.50), (1.36, -.92, 2.44), (1.44, -.87, 2.31),
               (1.53, -.75, 2.14), (1.58, -.61, 2.02)], [.024, .113, .16, .091, .022],
              lambda row, _: "Cheek" if row <= 1 else "Bruise", "Head", 8)
    # Broad creases follow the strained corner instead of crossing the face.
    for i in range(3):
        body.tube([(-1.55, -.82 + .053 * i, 2.48 - .092 * i),
                   (-1.32 + .039 * i, -1.06, 2.37 - .105 * i),
                   (-1.16 + .031 * i, -1.20 + .036 * i, 2.24 - .13 * i)],
                  [.019, .036, .011], "Bruise", "Head", 5)
    seam = [(.70, -.96, 3.07), (.40, -.96, 2.97), (.25, -1.02, 2.98),
            (.06, -1.055, 2.919), (-.11, -1.081, 2.85)]
    body.tube(seam, [.010, .023, .030, .024, .009], "Bruise", "Head", 5)
    for i, (x, y, z) in enumerate(seam[1:-1]):
        step = .032 if i % 2 else .067
        body.tube([(x - step, y + .019, z + .052), (x, y - .038, z),
                   (x + step, y + .013, z - .049)], [.018, .025, .016], "Suture", "Head", 4)


def sculpt_body(body):
    body.tube([(.17, .51, .20), (-.05, .61, .44), (.13, .59, .70), (.03, .39, 1.16)],
              [(.35, .49), (.47, .64), (.59, .60), (.31, .47)],
              lambda row, edge: "Dusk" if row == 0 and edge % 3 == 0 else "Canvas", "Trunk", 10)
    body.plate(-.21, -.13, .62, .32, .21, .096, "Dusk", "Trunk", 7, .31)
    body.tube([(-.44, -.16, .73), (-.30, -.25, .48), (.034, -.275, .57), (.18, -.14, .75)],
              [.034, .038, .044, .017], "Suture", "Trunk", 5)
    body.tube([(-.43, .48, .64), (-.41, .83, .67), (-.10, 1.075, .52), (.16, 1.11, .26)],
              [(.068, .038), (.086, .044), (.085, .045), (.041, .023)], "Suture", "Trunk", 5)
    body.tube([(.48, .41, .93), (.51, .819, .76), (.34, 1.081, .53), (.42, 1.079, .32)],
              [(.089, .04), (.121, .057), (.147, .062), (.07, .018)], "Dusk", "Trunk", 6)
    for label, sign in (("L", -1), ("R", 1)):
        x = sign * (.61 if sign < 0 else .69)
        elbow = (x * (1.51 if sign < 0 else 1.36), .04 + .14 * sign, .79 + .1 * sign)
        wrist = (x * (1.84 if sign < 0 else 1.62), -.31, .35 + .09 * sign)
        bone = "Arm_" + label
        body.tube([(x, .23, 1.17), elbow, (wrist[0], -.17, wrist[2] + .10), wrist],
                  [(.27, .25), (.28, .22), (.16, .14), (.110, .112)],
                  lambda row, _: "Canvas" if row == 0 or sign < 0 and row == 1 else "Cheek", bone, 8)
        body.tube([(elbow[0] + .08 * sign, elbow[1], elbow[2] + .11),
                   (elbow[0] + .18 * sign, elbow[1] - .02, elbow[2] - .015),
                   (elbow[0] + .13 * sign, elbow[1] - .17, elbow[2] - .14)],
                  [.019, .070, .033], "Dusk" if sign < 0 else "Bruise", bone)
        for i in range(3):
            t = (i - 1) * .117
            body.tube([(wrist[0] + t, wrist[1], wrist[2] + .05),
                       (wrist[0] + t * 1.35, -.53 + .06 * i, wrist[2] - .105 - .04 * i),
                       (wrist[0] + t * 1.6, -.65 + .041 * i, wrist[2] - .18 + .018 * i)],
                      [.070, .059, .028], lambda row, _: "Skin" if row else "Cheek", bone, 5)
        toe_x = x * (.74 if sign < 0 else .85)
        foot = "Foot_" + label
        body.tube([(x * .54, .42, .53), (toe_x, .47, .28),
                   (toe_x + sign * .07, .23, .13), (toe_x + sign * .08, .02, .10)],
                  [(.20, .19), (.18, .16), (.22, .106), (.14, .08)],
                  lambda row, _: "Dusk" if row == 0 else "Skin", foot, 8)
        if sign < 0:
            body.tube([(toe_x + .045, .18, .12), (toe_x - .09, .01, .10),
                       (toe_x - .15, -.17, .09), (toe_x - .24, -.25, .077)],
                      [(.17, .089), (.21, .091), (.20, .075), (.110, .047)],
                      lambda row, edge: "Dusk" if row == 2 or edge == 1 else "Canvas", foot, 7)
            body.tube([(toe_x - .25, -.115, .118), (toe_x - .19, -.19, .145),
                       (toe_x - .06, -.15, .15), (toe_x + .01, -.097, .099)],
                      [.017, .021, .016, .009], "Suture", foot, 5)
            continue
        for i in range(3):
            t = (i - 1) * .11
            body.tube([(toe_x + t, .10, .145), (toe_x + t, -.075, .077),
                       (toe_x + t * 1.2, -.12 + .035 * i, .06)],
                      [.070, .067, .039], "Cheek", foot, 5)


def shape_wounds():
    result = Sculpture()
    for x, y, z, width in ((.90, -1.18, 2.68, .21), (-1.24, -1.16, 2.37, .27),
                           (1.28, -1.05, 2.35, .19)):
        result.tube([(x - width, y + .03, z + .11), (x, y - .13, z),
                     (x + .11, y - .12, z - width), (x + .13, y, z - width - .13)],
                    [.010, .066, .056, .005], "Wound", "Head", 5)
        result.tube([(x + .015, y - .143, z), (x + .175, y - .095, z - .073),
                     (x + .26, y - .02, z - .15)], [.035, .029, .005], "Bruise", "Head", 5)
    result.tube([(.30, .24, 3.285), (.41, .43, 3.14), (.37, .70, 2.94), (.64, .89, 2.75)],
                [.010, .055, .074, .018], "Wound", "Head", 5)
    return result


def rig():
    armature = bpy.data.armatures.new("Puppet")
    obj = bpy.data.objects.new("Puppet", armature)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = [
        ("Root", (0, .17, .10), None), ("Trunk", (0, .32, .49), "Root"),
        ("Head", (0, .14, .94), "Trunk"), ("Jaw", (0, -.08, 1.59), "Head"),
        ("Eye_L", (-.75, -1.17, 2.55), "Head"), ("Eye_R", (.62, -1.145, 2.69), "Head"),
        ("MouthSocket", (0, -1.48, 1.74), "Head"),
        ("Arm_L", (-.61, .22, 1.14), "Trunk"), ("Arm_R", (.69, .22, 1.14), "Trunk"),
        ("Foot_L", (-.38, .43, .48), "Root"), ("Foot_R", (.44, .44, .48), "Root"),
    ]
    for name, position, parent in bones:
        bone = armature.edit_bones.new(name)
        bone.head = position
        # Along +Y so the anatomical jaw hinge uses Blender local X.
        bone.tail = Vector(position) + Vector((0, .20, 0))
        if parent:
            bone.parent = armature.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.animation_data_create()
    return obj


def rotation(pitch=0., yaw=0., roll=0.):
    return (pitch, roll, yaw)


def pose(jaw=0., nod=0., tilt=0., turn=0., h=0., lean=0., push=0.,
         arm_l=0., arm_r=0., left=0., right=0., eye=0., eye_open=1., breath=1.,
         fall=0., shift=0.):
    return {
        "Root": (rotation(lean, 0, fall), (shift, push, h), (1., 1., 1.)),
        "Trunk": (rotation(-lean / 4), (0, 0, 0), (1., 1., breath)),
        "Head": (rotation(nod, turn, tilt), (0, 0, 0), (1., 1., 1.)),
        "Jaw": (rotation(jaw), (0, 0, 0), (1., 1., 1.)),
        "Arm_L": (rotation(arm_l, 0, -arm_l / 5), (0, 0, 0), (1., 1., 1.)),
        "Arm_R": (rotation(arm_r, 0, arm_r / 5), (0, 0, 0), (1., 1., 1.)),
        "Foot_L": (rotation(left), (0, 0, max(0., left) * .002), (1., 1., 1.)),
        "Foot_R": (rotation(right), (0, 0, max(0., right) * .002), (1., 1., 1.)),
        "Eye_L": (rotation(1, eye), (eye * .0014, 0, 0), (1., 1., eye_open)),
        "Eye_R": (rotation(-1, eye * .7), (eye * .001, 0, 0), (1., 1., eye_open)),
    }


def animate(obj, body):
    quiet = pose(jaw=6, nod=2, tilt=-4, eye=-6, breath=.97)
    heavy = pose(jaw=10, nod=-1, tilt=-2, eye=7, breath=1.06, h=.036, arm_l=5)
    curled = pose(jaw=0, nod=24, tilt=-13, lean=17, h=-.19, eye_open=.24, arm_l=22, arm_r=13)
    laugh_wind = pose(jaw=42, nod=-24, tilt=12, h=.085, arm_l=-26, arm_r=-19, eye_open=.38)
    shout_wind = pose(jaw=31, nod=-17, tilt=-2, lean=-10, push=.1, arm_l=-22, arm_r=-10, breath=1.10)
    bite_wind = pose(jaw=48, nod=-10, tilt=-13, lean=-11, push=.15, h=-.12, arm_l=-9, arm_r=-39)
    spit_wind = pose(jaw=5, nod=12, tilt=5, lean=-5, push=.11, eye_open=.56, breath=1.10)
    slam_wind = pose(jaw=29, nod=-23, lean=-20, h=.22, arm_l=-38, arm_r=-41, breath=1.08)
    slam_hit = pose(jaw=33, nod=34, lean=11, h=-.24, push=-.14, arm_l=32, arm_r=38, eye_open=.4)
    hurt = pose(jaw=24, nod=-13, tilt=17, turn=8, h=-.06, eye=-13, eye_open=.42, arm_l=-12)
    stagger = pose(jaw=52, nod=-8, tilt=13, turn=-12, lean=-5, h=-.085, eye_open=.5, arm_r=34)
    dead = pose(jaw=13, nod=7, tilt=-9, turn=12, lean=68, h=-.49, push=-.09, fall=-9, shift=-.11,
                arm_l=-46, arm_r=26, left=24, right=-16, eye_open=.11, breath=.91)

    takes = {
        "Intro": [(0, curled), (13, curled), (29, heavy), (39, laugh_wind), (45, pose(jaw=22, nod=-16, tilt=9)),
                  (52, laugh_wind), (60, pose(jaw=34, nod=-3, tilt=7, eye=-13)), (72, quiet)],
        "Idle": [(0, quiet), (12, heavy), (23, quiet),
                 (29, pose(jaw=8, nod=1, tilt=-3, eye=10, eye_open=.25)),
                 (35, pose(jaw=11, nod=-2, tilt=-4, eye=12)), (48, quiet)],
        "Move": [(0, pose(jaw=11, nod=9, tilt=-7, turn=-8, lean=4, fall=-4, shift=-.088,
                         arm_l=26, arm_r=-35, left=31, right=-21, eye=10)),
                 (4, pose(jaw=18, nod=3, tilt=-12, lean=-4, fall=-3, shift=-.055,
                          arm_l=1, arm_r=-6, left=4, right=-8, eye=17, h=.06)),
                 (8, pose(jaw=22, nod=-6, tilt=3, turn=8, lean=4, shift=.05,
                          arm_l=-25, arm_r=18, left=-19, right=18, eye=-6, h=.045)),
                 (12, pose(jaw=15, nod=8, tilt=11, turn=9, lean=7, fall=5, shift=.092,
                           arm_l=-27, arm_r=32, left=-15, right=29, eye=-19)),
                 (16, pose(jaw=10, nod=6, tilt=15, turn=6, lean=-2, shift=.05,
                           arm_l=-3, arm_r=9, left=-5, right=6, eye=-6, h=.045)),
                 (19, pose(jaw=22, nod=-3, tilt=-1, turn=-7, lean=-4, fall=-2, shift=-.045,
                           arm_l=20, arm_r=-21, left=13, right=-18, eye=5, h=.08)),
                 (22, pose(jaw=11, nod=9, tilt=-7, turn=-8, lean=4, fall=-4, shift=-.088,
                           arm_l=26, arm_r=-35, left=31, right=-21, eye=10))],
        "TelegraphBite": [(0, quiet), (7, pose(jaw=22, nod=12, arm_r=-12)), (19, bite_wind), (22, bite_wind)],
        "TelegraphScream": [(0, quiet), (9, pose(jaw=7, nod=3, lean=-4, eye=12)),
                            (23, shout_wind), (28, shout_wind)],
        "TelegraphSpit": [(0, quiet), (9, pose(jaw=16, nod=-11, tilt=11)),
                          (20, spit_wind), (23, spit_wind)],
        "TelegraphLaugh": [(0, quiet), (6, pose(jaw=5, nod=2, tilt=-8, turn=10, eye_open=.6)),
                           (18, laugh_wind), (24, pose(jaw=33, nod=-17, tilt=13, eye_open=.36)),
                           (28, laugh_wind)],
        "TelegraphSlam": [(0, quiet), (8, curled), (24, slam_wind), (30, slam_wind)],
        "Bite": [(0, bite_wind), (3, pose(jaw=55, nod=-4, push=-.09)),
                 (6, pose(jaw=-4, nod=8, tilt=5, lean=10, arm_l=24, arm_r=11)),
                 (14, pose(jaw=1, nod=11, tilt=4, h=-.08, arm_l=14, arm_r=8))],
        "Scream": [(0, shout_wind), (3, pose(jaw=52, nod=4, lean=7, arm_l=23, arm_r=26, breath=1.10)),
                   (7, pose(jaw=47, nod=1, tilt=-5, lean=3, arm_l=9, arm_r=19)),
                   (10, pose(jaw=52, tilt=6, lean=6, eye_open=.35)),
                   (15, pose(jaw=29, nod=13, tilt=3, h=-.055))],
        "ProjectileAttack": [(0, spit_wind), (3, pose(jaw=37, nod=5, lean=9, arm_l=19, arm_r=22)),
                             (7, pose(jaw=19, nod=-3, tilt=-4, h=-.025)),
                             (10, pose(jaw=27, nod=3, tilt=7)), (15, quiet)],
        "Laugh": [(0, laugh_wind), (3, pose(jaw=49, nod=-4, tilt=-9, lean=4, eye_open=.51)),
                  (6, pose(jaw=21, nod=-13, tilt=7)), (9, pose(jaw=44, nod=1, tilt=9, eye_open=.34)),
                  (13, pose(jaw=50, nod=-7, tilt=-8, eye_open=.31)),
                  (16, pose(jaw=23, nod=-9, tilt=3)), (20, quiet)],
        "Slam": [(0, slam_wind), (3, pose(jaw=40, nod=11, lean=4, h=.16, arm_l=28, arm_r=31)),
                 (5, slam_hit), (10, pose(jaw=25, nod=21, tilt=8, h=-.19, arm_l=27, arm_r=40)),
                 (18, pose(jaw=15, nod=17, lean=9, h=-.14, arm_l=16, arm_r=38))],
        "Recovery": [(0, pose(jaw=16, nod=10, tilt=3, h=-.085, arm_l=12, arm_r=11)),
                     (7, pose(jaw=7, nod=13, tilt=7, h=-.085, eye_open=.54)),
                     (15, pose(jaw=13, nod=6, tilt=-5, eye=8)), (21, quiet)],
        "PhaseTransition": [(0, quiet), (4, hurt), (9, curled), (13, stagger),
                            (17, pose(jaw=25, nod=-11, tilt=-16, turn=5, eye_open=.31, arm_l=12)),
                            (21, pose(jaw=52, nod=-10, tilt=13, arm_l=-29, arm_r=33)),
                            (28, pose(jaw=17, nod=5, tilt=7, eye=-9))],
        "Hurt": [(0, quiet), (2, hurt), (5, pose(jaw=14, nod=3, tilt=-7, eye_open=.65)), (7, quiet)],
        "Death": [(0, quiet), (7, stagger), (12, pose(jaw=43, nod=2, tilt=4, eye_open=.6)),
                  (16, pose(jaw=48, nod=-6, tilt=2)), (21, pose(jaw=42, nod=1, tilt=-7, eye_open=.37)),
                  (30, pose(jaw=35, nod=8, tilt=-10, lean=29, fall=-5, h=-.19,
                            arm_l=-18, arm_r=18, eye_open=.25)),
                  (42, dead), (47, pose(jaw=9, nod=8, tilt=-9, turn=12, h=-.48, lean=67, fall=-9,
                                        push=-.09, shift=-.11, arm_l=-45, arm_r=28, left=24,
                                        right=-16, eye_open=.13)), (53, dead)],
    }
    for name, frames in takes.items():
        assert frames[-1][0] == DURATIONS[name]
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        obj.animation_data.action = action
        for frame, values in frames:
            for bone, (turn, position, scale) in values.items():
                target = obj.pose.bones[bone]
                target.rotation_mode = "XYZ"
                target.rotation_euler = tuple(map(math.radians, turn))
                target.location = position
                target.scale = scale
                for channel in ("rotation_euler", "location", "scale"):
                    target.keyframe_insert(channel, frame=frame + 1, group=bone)
        floor_contact(obj, body, DURATIONS[name] + 1)
    obj.animation_data.action = bpy.data.actions["Idle"]
    bpy.context.scene.frame_set(1)


def floor_contact(obj, body, length):
    """Keep skinned feet and the toppled face above the floor during animation."""
    scene = bpy.context.scene
    track = obj.pose.bones["Root"]
    depsgraph = bpy.context.evaluated_depsgraph_get()
    samples = []
    for frame in range(1, length + 1):
        scene.frame_set(frame)
        evaluated = body.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        lowest = min((evaluated.matrix_world @ vertex.co).z for vertex in mesh.vertices)
        evaluated.to_mesh_clear()
        samples.append((frame, track.location.z + max(0., .012 - lowest)))
    for frame, elevation in samples:
        scene.frame_set(frame)
        track.location.z = elevation
        track.keyframe_insert("location", index=2, frame=frame, group="Root")


def guid(path):
    meta = Path(str(path) + ".meta")
    existing = re.search(r"^guid: (\w+)$", meta.read_text(), re.M) if meta.exists() else None
    if existing:
        return existing[1]
    return hashlib.md5(path.relative_to(REPO).as_posix().encode()).hexdigest()


def metadata(path, body):
    meta = Path(str(path) + ".meta")
    meta.write_text(f"fileFormatVersion: 2\nguid: {guid(path)}\n{body}")


def export_metadata(model):
    template = (REPO / "Assets/_Game/Art/Stage02/Whisper.fbx.meta").read_text()
    template = template[template.index("ModelImporter:"):]
    material = ART / (MATERIAL + ".mat")
    image = ART / "BigMouth_Atlas.png"
    previous_mat = (REPO / "Assets/_Game/Art/Stage02/Materials/Whisper_Ash.mat").read_text()
    previous_mat = previous_mat.replace("Whisper_Ash", MATERIAL)
    previous_mat = re.sub(r"- (_BaseColor|_Color): .*", r"- \1: {r: 1, g: 1, b: 1, a: 1}", previous_mat)
    previous_mat = re.sub(r"(- _(?:BaseMap|MainTex):\n        m_Texture:) \{[^}\n]+\}",
                          rf"\1 {{fileID: 2800000, guid: {guid(image)}, type: 3}}", previous_mat)
    material.write_text(previous_mat)
    metadata(material, "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n")
    metadata(image, "TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 1\n    sRGBTexture: 1\n"
             "  textureSettings:\n    serializedVersion: 2\n    filterMode: 0\n    aniso: 1\n"
             "    wrapU: 1\n    wrapV: 1\n    wrapW: 1\n  textureType: 0\n  maxTextureSize: 256\n"
             "  textureShape: 1\n  textureCompression: 0\n  alphaUsage: 0\n")
    material_link = f"""  externalObjects:
  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {MATERIAL}
    second: {{fileID: 2100000, guid: {guid(material)}, type: 2}}
"""
    template = re.sub(r"  externalObjects:\n.*?(?=  materials:)", material_link, template, flags=re.S)
    clips = []
    example = re.search(r"    - serializedVersion: 16\n.*?(?=    - serializedVersion: 16)", template, re.S)[0]
    for name, duration in DURATIONS.items():
        clip = example.replace("Idle", name)
        clip = re.sub(r"internalID: \d+", f"internalID: {int(hashlib.md5(name.encode()).hexdigest()[:14], 16)}", clip)
        clip = clip.replace("lastFrame: 24", f"lastFrame: {duration}")
        if name not in ("Idle", "Move"):
            clip = clip.replace("wrapMode: 2", "wrapMode: 1").replace("loop: 1", "loop: 0").replace("loopTime: 1", "loopTime: 0")
        clips.append(clip)
    template = re.sub(r"    clipAnimations:\n.*?(?=    isReadable:)", "    clipAnimations:\n" + "".join(clips),
                      template, flags=re.S)
    template = template.replace("  animationType: 1", "  animationType: 2").replace("  avatarSetup: 0", "  avatarSetup: 1")
    metadata(model, template)
    metadata(ART, "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n")


def preview(output, obj, wounds):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 920
    scene.render.resolution_y = 760
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new("Dusty skylight")
    scene.world.color = (.19, .16, .14)
    obj.animation_data.action = bpy.data.actions["TelegraphScream"]
    scene.frame_set(24)
    wounds.hide_render = True

    def aim(obj, point):
        obj.rotation_euler = (Vector(point) - obj.location).to_track_quat("-Z", "Y").to_euler()

    for position, color, power, size in (
        ((-4.1, -4.5, 6.3), (1, .77, .57), 970, 4.2),
        ((3.9, -5, 4.2), (.72, .83, 1), 580, 3.2),
        ((.1, 3.5, 4.9), (1, .52, .33), 1050, 3.5),
    ):
        bpy.ops.object.light_add(type="AREA", location=position)
        light = bpy.context.object
        light.data.energy = power
        light.data.color = color
        light.data.shape = "DISK"
        light.data.size = size
        aim(light, (0, 0, 1.75))
    bpy.ops.object.camera_add(location=(2.1, -8.7, 7.6))
    cam = bpy.context.object
    aim(cam, (0, .10, 1.81))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 5.85
    scene.camera = cam
    soil = bpy.data.materials.new("Preview upholstery")
    soil.diffuse_color = (.058, .047, .039, 1)
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -.016))
    bpy.context.object.data.materials.append(soil)
    scene.render.filepath = str(output)
    bpy.ops.render.render(write_still=True)


def source_view(obj, wounds):
    """Open the editable source already framed on the model."""
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    obj.show_in_front = True
    wounds.hide_set(True)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != "VIEW_3D":
                continue
            view = area.spaces.active
            view.shading.color_type = "TEXTURE"
            view.region_3d.view_distance = 6.8
            view.region_3d.view_location = (0, 0, 1.65)
            view.region_3d.view_rotation = Vector((-2.1, 8.7, -4.7)).to_track_quat("-Z", "Y")
            view.region_3d.view_perspective = "ORTHO"


def main():
    ART.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.render.fps = FPS
    scene.frame_end = 73
    material = atlas()
    obj = rig()
    shape = Sculpture()
    sculpt_head(shape)
    sculpt_body(shape)
    body = shape.skin("Body", obj, material)
    wounds = shape_wounds().skin("PhaseWounds", obj, material)
    animate(obj, body)
    for mesh in (body, wounds):
        mesh.data.calc_loop_triangles()
        print(mesh.name, len(mesh.data.vertices), "vertices", len(mesh.data.loop_triangles), "triangles", flush=True)
        assert all(triangle.area > 1e-8 for triangle in mesh.data.loop_triangles), mesh.name
    bpy.ops.object.select_all(action="DESELECT")
    for selected in (obj, body, wounds):
        selected.select_set(True)
    bpy.context.view_layer.objects.active = obj
    model = ART / "BigMouth.fbx"
    bpy.ops.export_scene.fbx(filepath=str(model), use_selection=True,
                            object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
                            apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                            add_leaf_bones=False, use_armature_deform_only=False,
                            use_mesh_modifiers=False, use_triangles=True, mesh_smooth_type="OFF", bake_anim=True,
                            bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                            bake_anim_use_all_actions=True, bake_anim_step=1., bake_anim_simplify_factor=.10)
    export_metadata(model)
    source_view(obj, wounds)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "BigMouth.blend"))
    if "--preview" in sys.argv:
        preview(Path(sys.argv[sys.argv.index("--preview") + 1]).resolve(), obj, wounds)


if __name__ == "__main__":
    main()

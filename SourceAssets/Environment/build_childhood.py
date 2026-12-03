"""Export the authored CHILDHOOD kit and an editable Blender library."""
from math import cos, pi, sin
from pathlib import Path
from random import Random
from dataclasses import dataclass, field
import argparse
import sys

import bpy
from mathutils import Vector


ATLAS = """
Pine Oak Edge Wainscot Plaster Concrete Rust Black
Sage Bedspread Pillow Curtain Rug BrownCloth Glass Paper
Cardboard Tape Ivory Bakelite Speaker Maroon BlueToy Brass
FamilyA FamilyB DrawingA DrawingB Poster Book Clock Damp
Mattress YellowToy GreenToy Grate DarkOak Lamp ScreenRim Lining
""".split()
SPECIAL = ("Floorboards", "Wallpaper", "Television")
UNIT_SQUARE = ((0, 0), (1, 0), (1, 1), (0, 1))


@dataclass
class Mesh:
    points: list = field(default_factory=list)
    faces: list = field(default_factory=list)
    tiles: list = field(default_factory=list)
    coords: list = field(default_factory=list)

    def face(self, corners, tile, uv=UNIT_SQUARE):
        start = len(self.points)
        # FBX import mirrors Blender X when converting to Unity's handedness.
        self.points.extend((-x, -z, y) for x, y, z in corners)
        self.faces.append(tuple(reversed(range(start, start + len(corners)))))
        self.tiles.append(tile)
        self.coords.append(uv[:len(corners)][::-1])

    def box(self, at, size, tile, bevel=.018, top=None):
        x, y, z = at
        w, h, d = (extent * .5 for extent in size)
        b = min(bevel, w * .40, h * .40, d * .40)

        def ring(height, radius, inset):
            ax, az = w - inset, d - inset
            coords = [(-ax + radius, -az), (ax - radius, -az), (ax, -az + radius),
                      (ax, az - radius), (ax - radius, az), (-ax + radius, az),
                      (-ax, az - radius), (-ax, -az + radius)] if b else [(-ax, -az), (ax, -az), (ax, az), (-ax, az)]
            return [(x + a, height, z + c) for a, c in coords]

        rings = [ring(y - h, b * .45, b * .60), ring(y + h, b * .45, b * .60)]
        if b:
            rings[1:1] = [ring(y - h + b, b, 0), ring(y + h - b, b, 0)]
        for bottom, upper in zip(rings, rings[1:]):
            for i, a in enumerate(bottom):
                j = (i + 1) % len(bottom)
                self.face([a, upper[i], upper[j], bottom[j]], tile, ((0, 0), (0, 1), (1, 1), (1, 0)))

        for side, points in enumerate((rings[0], list(reversed(rings[-1])))):
            self.face(points, top if side and top else tile, tuple(((a - x + w) / (2 * w), (c - z + d) / (2 * d)) for a, _, c in points))

    def tube(self, a, b, radius, tile, end=None, sides=8):
        a, b = Vector(a), Vector(b)
        axis = (b - a).normalized()
        u = axis.cross(Vector((0, 1, 0)))
        if u.length < .1:
            u = axis.cross(Vector((0, 0, 1)))
        u.normalize()
        v = axis.cross(u)
        circle = [u * cos(i * 2 * pi / sides) + v * sin(i * 2 * pi / sides) for i in range(sides)]
        end = end if end is not None else radius
        low, high = [a + p * radius for p in circle], [b + p * end for p in circle]
        for i in range(sides):
            j = (i + 1) % sides
            self.face([low[i], low[j], high[j], high[i]], tile)
        disk = tuple((.50 + .46 * cos(i * 2 * pi / sides), .50 + .46 * sin(i * 2 * pi / sides)) for i in range(sides))
        self.face(low[::-1], tile, disk[::-1])
        self.face(high, tile, disk)

    def cable(self, points, radius=.018, tile="Black"):
        for a, b in zip(points, points[1:]):
            self.tube(a, b, radius, tile, sides=5)

    def panel(self, at, size, tile, slant=0, uv_repeat=(1, 1)):
        x, y, z = at
        w, h = (extent / 2 for extent in size)
        a, b = uv_repeat
        self.face([(x-w-slant, y-h, z), (x-w+slant, y+h, z),
                   (x+w+slant, y+h, z), (x+w-slant, y-h, z)], tile, ((0, 0), (0, b), (a, b), (a, 0)))

    def cloth(self, at, w, d, tile, fn, steps=(7, 8), vertical=False):
        x, y, z = at
        nx, nz = steps
        for i in range(nx):
            for j in range(nz):
                uvs = ((i / nx, j / nz), ((i + 1) / nx, j / nz), ((i + 1) / nx, (j + 1) / nz), (i / nx, (j + 1) / nz))
                corners = [(x + (u - .5) * w, y + v*d, z + fn(u, v)) if vertical
                           else (x + (u - .5)*w, y + fn(u, v), z + (v - .5)*d) for u, v in uvs]
                self.face(corners[::-1], tile, uvs[::-1])

    def finish(self, name, materials):
        data = bpy.data.meshes.new(name)
        data.from_pydata(self.points, [], self.faces)
        uv_layer = data.uv_layers.new(name="UV0").data
        slots = list(dict.fromkeys(tile if tile in SPECIAL else "Household" for tile in self.tiles))
        for slot in slots:
            data.materials.append(materials[slot])
        for polygon, tile, coords in zip(data.polygons, self.tiles, self.coords, strict=True):
            slot = tile if tile in SPECIAL else "Household"
            polygon.material_index = slots.index(slot)
            for index, (u, v) in zip(polygon.loop_indices, coords, strict=True):
                if tile in ATLAS:
                    i = ATLAS.index(tile)
                    u = (i % 8 * 128 + 9 + 109 * u) / 1024
                    v = (i // 8 * 128 + 9 + 109 * v) / 1024
                uv_layer[index].uv = (u, v)
        data.update()
        return bpy.data.objects.new(name, data)


def architectural_kit():
    models = {}
    def mesh(name):
        models[name] = Mesh()
        return models[name]
    mesh("FloorTile").box((0, -.09, 0), (2, .18, 2), "Concrete", 0, "Floorboards")
    mesh("FloorLanding").box((0, -.09, .47), (1.84, .18, 1.10), "Concrete", 0, "Floorboards")
    m = mesh("WallStraight")
    m.box((0, 1.715, 0), (2, 2.57, .22), "Plaster", 0)
    m.panel((0, 1.923, -.111), (2, 2.154), "Wallpaper", uv_repeat=(1, 1.0))
    m.box((0, .63, -.041), (2, .40, .158), "Wainscot", 0)
    m.box((0, .846, -.118), (2, .063, .056), "Edge", 0)
    m.box((0, 2.991, -.01), (2, .04, .257), "Edge", 0)
    m = mesh("WallPlinth")
    m.box((0, .215, 0), (2, .43, .22), "Wainscot", 0)
    m.box((0, .409, 0), (2, .044, .24), "Edge", 0)
    m = mesh("WallCorner")
    m.box((0, 1.500, 0), (.24, 3.0, .24), "Wainscot", 0)
    m.box((0, 2.918, 0), (.28, .17, .28), "DarkOak", .006)
    mesh("CornerPlinth").box((0, .215, 0), (.24, .43, .24), "Edge", 0)
    m = mesh("WallWithDoor")
    for x in (-.913, .913):
        m.box((x, 1.715, 0), (.174, 2.57, .22), "Plaster", 0)
    m.box((0, 2.783, 0), (1.652, .435, .22), "Plaster", 0)
    m.panel((0, 2.78, -.111), (2, .44), "Wallpaper")
    m.box((0, 2.991, -.015), (2, .04, .24), "Edge", 0)
    m = mesh("DoorPlinth")
    for x in (-.913, .913):
        m.box((x, .215, 0), (.174, .43, .22), "Wainscot", 0)
    m = mesh("DoorFrame")
    for x in (-.842, .842):
        m.box((x, 1.285, 0), (.10, 2.57, .32), "DarkOak", .012)
        m.box((x, 1.274, -.170), (.081, 2.55, .035), "Edge", .006)
    m.box((0, 2.551, -.005), (1.78, .115, .34), "DarkOak", .012)
    m.box((0, 2.608, -.175), (1.88, .036, .09), "Pine", .005)
    m = mesh("DoorFrameCut")
    for x in (-.842, .842):
        m.box((x, .23, 0), (.12, .46, .32), "DarkOak", .010)
        m.box((x, .465, 0), (.16, .038, .36), "Edge", .006)
    m = mesh("Door")
    m.box((.793, 1.268, 0), (1.578, 2.506, .083), "Pine", .014)
    for y, h in ((.52, .69), (1.52, 1.04)):
        m.box((.794, y, -.044), (1.33, h, .018), "DarkOak", .006)
        m.box((.794, y, -.059), (1.25, h - .075, .032), "Oak", .012)
    for y in (.22, 2.25):
        m.tube((0, y, -.038), (0, y + .14, -.038), .018, "Rust")
    m.box((1.41, 1.055, -.058), (.10, .225, .035), "Rust")
    m.tube((1.416, 1.12, -.068), (1.416, 1.12, -.15), .032, "Brass")
    m.tube((1.416, 1.12, -.15), (1.279, 1.12, -.15), .025, "Brass", .018)
    m = mesh("DoorCut")
    m.box((.794, .241, 0), (1.578, .452, .085), "Pine", .015)
    m.box((.794, .222, -.051), (1.40, .223, .031), "DarkOak", .012)
    m.box((1.429, .384, -.026), (.14, .045, .12), "Brass")
    m = mesh("DoorLock")
    m.box((0, .01, 0), (.215, .265, .056), "Rust", .020)
    m.box((0, .01, -.037), (.178, .215, .024), "Maroon", .008)
    m.cable([(-.071, .12, 0), (-.069, .215, 0), (-.031, .253, 0), (.037, .247, 0), (.073, .208, 0), (.073, .117, 0)], .016, "Brass")
    m.box((0, -.021, -.054), (.027, .059, .01), "Black", .003)
    mesh("Baseboard").box((0, .079, -.124), (2, .158, .068), "DarkOak", .012)
    m = mesh("LandingGuard")
    for x in (-.85, .85):
        m.box((x, .22, .47), (.15, .44, 1.06), "Concrete", .013)
    m.box((0, .203, .99), (1.79, .406, .08), "Grate", .009)
    m.tube((-.92, .425, .99), (.92, .425, .99), .032, "Rust")
    mesh("DoorSill").box((0, .013, 0), (1.63, .026, .43), "Edge", .006)
    m = mesh("CeilingDecoration")
    m.tube((0, 0, 0), (0, -.54, 0), .024, "Black")
    m.tube((0, -.45, 0), (0, -.72, 0), .095, "Rust", .32, 12)
    m.tube((0, -.714, 0), (0, -.76, 0), .302, "Lamp", .279, 12)
    return models


def furniture():
    models = {}
    def mesh(name):
        models[name] = Mesh()
        return models[name]

    m = mesh("Bed")
    for x in (-.83, .83):
        for z, h in ((-1.42, .69), (1.43, 1.16)):
            m.tube((x, 0, z), (x, h, z), .055, "Rust")
            m.tube((x, h, z), (x, h + .05, z), .071, "DarkOak", .039)
        m.box((x, .36, 0), (.12, .23, 2.95), "DarkOak", .024)
    for z, y in ((-1.42, .55), (1.43, 1.01)):
        m.tube((-.84, y, z), (.84, y, z), .037, "Rust")
        for x in (-.66, -.43, -.22, 0, .22, .43, .66):
            m.tube((x, .34, z), (x + .02, y, z), .016, "Rust")
    m.box((0, .432, .005), (1.62, .154, 2.78), "Mattress", .043)
    m.box((0, .531, 1.082), (1.62, .119, .642), "Mattress", .043)
    m.cloth((0, .592, -.26), 1.678, 2.21, "Bedspread",
            lambda u, v: .028 * sin(13*u+8*v) * sin(v*pi) - .058 * sin(u*pi)**2 * sin(v*pi)**2,
            (7, 11))
    for sign in (-1, 1):
        x = sign * .839
        for i in range(11):
            u, v = i / 11, (i + 1) / 11
            a, b = -.26 + (u - .5) * 2.21, -.26 + (v - .5) * 2.21
            points = [(x, .592, a), (x, .592, b),
                      (x + .026*sign, .407 + .037*sin(v*30.), b),
                      (x + .026*sign, .407 + .037*sin(u*30.), a)]
            uv = ((u, 1.), (v, 1.), (v, .2), (u, .2))
            m.face(points if sign > 0 else points[::-1], "Bedspread", uv if sign > 0 else uv[::-1])
    m.box((.08, .657, 1.025), (1.15, .175, .58), "Pillow", .071)

    m = mesh("Wardrobe")
    m.box((0, 1.35, 0), (1.73, 2.60, .85), "DarkOak", .042)
    m.box((0, .118, 0), (1.89, .125, .98), "Oak", .035)
    m.box((0, 2.66, .006), (1.93, .12, 1.00), "Pine", .034)
    for x in (-.425, .425):
        m.box((x, 1.40, -.454), (.799, 2.38, .092), "Pine", .028)
        for y, h in ((.73, .86), (1.96, .96)):
            m.box((x, y, -.505), (.64, h, .035), "DarkOak", .009)
            m.box((x, y, -.526), (.563, h - .080, .037), "Oak", .012)
        s = 1 if x > 0 else -1
        m.tube((s * .157, 1.270, -.539), (s * .157, 1.270, -.612), .026, "Brass", .047)
        m.box((s * .76, .64, -.505), (.044, .22, .055), "Rust", .004)
    m.box((0, 1.38, -.513), (.037, 2.36, .035), "Black", 0)

    m = mesh("Desk")
    m.box((0, 1.03, .0), (1.99, .103, 1.08), "Pine", .041)
    m.box((0, .904, -.01), (1.87, .16, .91), "Oak", .018)
    for x in (-.86, .86):
        for z in (-.382, .382):
            m.tube((x * 1.045, .018, z * 1.09), (x, .925, z), .035, "DarkOak", .072, 4)
    m.box((.54, .684, -.07), (.685, .43, .79), "Oak", .015)
    for y in (.58, .77, .92):
        m.box((.542, y, -.485), (.62, .153, .058), "Pine", .014)
        m.tube((.456, y, -.534), (.622, y, -.534), .016, "Brass", sides=7)
    m.tube((-.86, .27, .39), (.86, .27, .39), .037, "DarkOak", sides=4)
    m = mesh("Chair")
    m.box((0, .623, -.03), (.64, .103, .62), "Oak", .034)
    for x in (-.26, .26):
        for z, h in ((-.259, .62), (.25, 1.45)):
            m.tube((x * 1.13, .025, z * 1.13), (x, h, z), .023, "DarkOak", .037, 4)
    m.box((0, 1.348, .257), (.585, .161, .07), "Pine", .024)
    m.box((0, 1.122, .252), (.512, .085, .062), "Oak", .017)
    m.box((.055, .695, -.065), (.49, .056, .482), "Sage", .023)
    for x in (-.255, .255):
        m.tube((x, .26, -.270), (x, .26, .280), .018, "Oak", sides=4)

    m = mesh("Nightstand")
    m.box((0, .50, 0), (.79, .861, .67), "Oak", .037)
    m.box((0, .948, .0), (.89, .075, .76), "Pine", .026)
    for x in (-.295, .295):
        for z in (-.255, .255):
            m.box((x, .071, z), (.092, .142, .097), "DarkOak", .010)
    m.box((0, .492, -.342), (.62, .63, .037), "DarkOak", .013)
    for y, z in ((.36, -.371), (.58, -.473), (.797, -.368)):
        m.box((0, y, z), (.644, .184, .083), "Pine", .016)
        m.tube((-.115, y, z - .061), (.122, y, z - .061), .021, "Brass")
    m = mesh("Lamp")
    m.tube((0, .001, 0), (0, .065, 0), .228, "Brass", .19, 12)
    m.cable([(0, .04, 0), (.05, .29, .021), (.097, .52, .016), (.025, .67, -.074)], .026, "Rust")
    m.tube((.018, .735, -.074), (.018, .515, -.074), .097, "Maroon", .241, 12)
    m.tube((.018, .519, -.074), (.018, .490, -.074), .241, "Lamp", .226, 12)

    m = mesh("Television")
    m.box((0, .555, .055), (1.30, .977, .91), "Bakelite", .076)
    m.box((0, .564, -.414), (1.24, .873, .188), "DarkOak", .059)
    m.box((-.123, .563, -.523), (.94, .706, .097), "ScreenRim", .044)
    m.box((.465, .606, -.521), (.171, .534, .048), "Speaker", .014)
    for y in (.329, .477):
        m.tube((.465, y, -.543), (.465, y, -.582), .045, "Ivory", .037)
    for x in (-.46, .46):
        m.box((x, .042, 0), (.21, .13, .58), "Black", .012)
    m.tube((-.14, .994, .22), (-.52, 1.41, .26), .016, "Rust", .011, 6)
    m.tube((-.12, .994, .22), (.242, 1.58, .30), .014, "Rust", .008, 6)
    m = mesh("TelevisionScreen")
    for i in range(8):
        for j in range(6):
            uv = ((i / 8, j / 6), (i / 8, (j + 1) / 6), ((i + 1) / 8, (j + 1) / 6), ((i + 1) / 8, j / 6))
            verts = [(-.126 + (u-.5)*.84, .562+(v-.5)*.627, -.572 - .052*sin(u*pi)*sin(v*pi)) for u, v in uv]
            m.face(verts, "Television", uv)

    m = mesh("TVStand")
    m.box((0, .637, 0), (1.65, .095, 1.00), "Pine", .033)
    m.box((0, .270, 0), (1.42, .08, .84), "Oak", .016)
    for x in (-.69, .69):
        for z in (-.37, .37):
            m.box((x, .332, z), (.103, .66, .103), "DarkOak", .011)
    m.box((-.37, .446, .08), (.62, .26, .69), "Wainscot", .018)
    m.box((-.37, .444, -.284), (.53, .151, .061), "Grate", .010)
    return models


def decorative_kit():
    models = {}
    rng = Random(737982)
    def mesh(name):
        models[name] = Mesh()
        return models[name]

    m = mesh("CardboardBoxes")
    m.box((-.24, .302, .11), (.82, .60, .65), "Cardboard", .021)
    m.box((.29, .193, -.223), (.57, .37, .56), "Cardboard", .025)
    m.box((-.24, .608, .11), (.77, .019, .19), "Tape", 0)
    m.box((.291, .386, -.224), (.126, .022, .51), "Tape", 0)
    m.panel((-.38, .357, -.216), (.23, .153), "Paper", .014)

    m = mesh("ToyTruck")
    m.box((0, .159, .025), (.55, .158, .280), "GreenToy", .036)
    m.box((-.105, .276, .028), (.242, .192, .262), "Maroon", .025)
    m.box((-.08, .307, -.112), (.166, .078, .024), "Glass", .010)
    m.box((.143, .249, .033), (.341, .028, .265), "YellowToy", .007)
    for x in (-.188, .194):
        m.tube((x, .082, -.192), (x, .082, .204), .07, "Rust", sides=7)
        for z in (-.194, .205):
            m.tube((x, .082, z - .022), (x, .082, z + .022), .084, "Black", sides=8)
    m = mesh("ToyRabbit")
    m.tube((0, .156, 0), (-.035, .427, .02), .174, "BrownCloth", .104, 8)
    m.tube((-.033, .381, .006), (-.040, .616, -.018), .133, "BrownCloth", .109, 8)
    for x, y in ((-.117, .865), (.115, .776)):
        m.tube((x * .62 - .024, .572, .0), (x, y, .039), .046, "BrownCloth", .026, 6)
        m.tube((x * .7 - .023, .588, -.037), (x, y - .06, -.005), .019, "Pillow", .014, 6)
        m.tube((x, .314, .005), (x * 1.65, .19, -.049), .06, "BrownCloth", .035, 7)
        m.tube((x * .67, .111, .012), (x * 1.23, .075, -.151), .069, "BrownCloth", .056, 7)
        m.tube((x * .49 - .030, .504, -.123), (x * .49 - .030, .504, -.150), .018, "Black", sides=6)
    m.tube((-.035, .447, -.115), (-.035, .447, -.162), .029, "Maroon", .020, 6)

    m = mesh("Books")
    for x, z, y, w, d, style in ((0, 0, .054, .41, .32, "Maroon"), (.025, -.016, .138, .36, .31, "Sage"),
                                 (-.043, .014, .215, .34, .27, "Book")):
        m.box((x, y, z), (w, .072, d), "Paper", .011)
        for sy in (-.038, .038):
            m.box((x, y + sy, z), (w + .026, .015, d + .025), style, .004, style)
        m.box((x, y, z + d/2), (w + .012, .090, .026), style, .003)

    for name, tile, w, h in (("PictureFamily", "FamilyA", .49, .43), ("PictureHall", "FamilyB", .64, .455),
                              ("Poster", "Poster", .73, .87), ("DrawingHouse", "DrawingB", .45, .428),
                              ("DrawingPeople", "DrawingA", .52, .458), ("WallClock", "Clock", .43, .43)):
        m = mesh(name)
        if name.startswith("Picture"):
            m.box((0, 0, 0), (w + .07, h + .068, .059), "DarkOak", .014)
            m.box((0, 0, -.035), (w + .008, h + .011, .026), "Edge", .008)
        elif name == "WallClock":
            m.tube((0, 0, .02), (0, 0, -.054), .245, "DarkOak", .239, 16)
        m.panel((0, 0, -.055), (w, h), tile, .009 if name.startswith("Drawing") else 0)
        if name.startswith("Drawing") or name == "Poster":
            for x in (-w * .42, w * .41):
                m.panel((x, h * .44, -.057), (.047, .084), "Tape", .008)

    m = mesh("Window")
    m.box((0, 0, 0), (2.54, 1.50, .164), "DarkOak", .035)
    for x in (-.615, .615):
        for y in (-.347, .347):
            m.box((x, y, -.084), (1.141, .623, .019), "Glass", .006)
    for y in (-.707, 0, .704):
        m.box((0, y, -.135), (2.46, .084, .096), "Sage", .010)
    for x in (-1.20, 0, 1.20):
        m.box((x, 0, -.135), (.078, 1.51, .096), "Sage", .010)
    m.box((0, -.799, -.178), (2.718, .105, .376), "Edge", .022)
    m.tube((-1.44, .848, -.24), (1.46, .848, -.24), .028, "Rust")
    m = mesh("Curtain")
    m.cloth((0, -1.88, 0), .81, 1.88, "Curtain",
            lambda u, v: .067*sin(24*u + .73*v) + .040*sin(v*4+u*2), (12, 8), True)
    for x in (-.35, -.18, -.014, .16, .34):
        m.tube((x, -.092, -.011), (x, .009, .004), .018, "Rust", sides=6)

    m = mesh("Radiator")
    for i in range(10):
        x = -.69 + i * .153
        m.box((x, .491, 0), (.124, .70, .225), "Sage", .030)
        m.box((x, .49, -.127), (.062, .591, .026), "Edge", .007)
    for y in (.197, .784):
        m.tube((-.841, y, .0), (.836, y, 0), .050, "Rust", sides=8)
    m.cable([(-.846, .195, .01), (-1.011, .191, .01), (-1.043, .130, .01), (-1.043, 0, .01)], .034, "Rust")
    m = mesh("Outlet")
    m.box((0, 0, 0), (.205, .147, .039), "Ivory", .020)
    for x in (-.053, .053):
        m.tube((x, 0, -.015), (x, 0, -.035), .036, "Rust", sides=10)
        for offset in (-.012, .012):
            m.box((x + offset, 0, -.039), (.012, .026, .007), "Black", .002)

    m = mesh("PlasterPeel")
    outlines = [
        ("Damp", ((-.45, .34), (-.34, .16), (-.35, -.02), (-.28, -.092), (-.29, -.37),
                  (-.12, -.46), (-.02, -.38), (.04, -.043), (.16, -.09), (.29, .039), (.33, .29), (.51, .42))),
        ("Plaster", ((-.29, .29), (-.25, .055), (-.15, -.071), (-.115, -.29), (-.055, -.261),
                     (-.041, -.019), (.092, .074), (.14, .233), (.278, .348), (.22, .42))),
        ("Edge", ((-.143, -.072), (-.11, -.343), (-.051, -.325), (-.056, -.285), (-.089, -.291), (-.12, -.087))),
    ]
    for i, (tile, outline) in enumerate(outlines):
        points = [(x, y, -.006 * i - .001) for x, y in outline[::-1]]
        uv = tuple((.51 + x*.90, .50 + y * .94) for x, y in outline[::-1])
        m.face(points, tile, uv)

    m = mesh("LooseWire")
    m.cable([(0, .018, 0), (.19, .021, -.123), (.49, .018, -.16), (.68, .017, -.128),
             (.94, .020, -.28), (1.28, .019, -.26), (1.47, .023, -.16), (1.57, .022, -.40),
             (1.74, .020, -.446), (1.87, .019, -.404)], .0135)
    m.box((1.91, .023, -.39), (.119, .038, .072), "Bakelite", .011)
    m = mesh("WireDrop")
    m.cable([(0, .64, 0), (.043, .49, -.012), (.02, .27, -.010), (.075, .03, -.026), (.14, .018, -.17)], .012)
    m = mesh("DeskItems")
    m.box((-.047, .017, .015), (.381, .025, .258), "Paper", .006, "DrawingA")
    m.box((.018, .039, -.061), (.285, .012, .177), "Lining", .005, "DrawingB")
    m.tube((.25, .01, .00), (.25, .179, .00), .078, "Maroon", .093, 10)
    m.tube((.25, .178, .00), (.25, .181, .00), .082, "Black", sides=10)
    m.cable([(.333, .116, 0), (.383, .117, 0), (.391, .073, 0), (.360, .050, 0), (.327, .051, 0)], .014, "Maroon")
    m.tube((.31, .092, .019), (.335, .273, .062), .012, "YellowToy", sides=5)
    m.tube((.217, .097, .034), (.202, .248, .061), .01, "GreenToy", sides=5)

    m = mesh("Rug")
    m.cloth((0, .024, 0), 7.68, 3.80, "Rug",
            lambda u, v: .010 * sin(12*u+2*v) * cos(13*v) + .132 * max(0, (u-.88)/.12)**2 * max(0, (v-.75)/.25)**2,
            (18, 10))
    for z in (-1.90, 1.90):
        for i in range(50):
            x = -3.76 + i * .151 + rng.uniform(-.027, .027)
            m.tube((x, .025, z), (x+rng.uniform(-.034, .034), .012, z * rng.uniform(1.02, 1.087)),
                   rng.uniform(.009, .017), "BrownCloth", sides=4)

    m = mesh("StorageTrunk")
    m.box((0, .269, 0), (1.15, .504, .751), "Wainscot", .036)
    m.box((0, .555, 0), (1.17, .112, .765), "DarkOak", .031)
    for x in (-.438, .437):
        m.box((x, .306, -.377), (.125, .47, .034), "Rust", .014)
        m.box((x, .559, 0), (.125, .118, .779), "Rust", .010)
    m.box((0, .503, -.40), (.154, .161, .041), "Brass", .011)
    return models


def build(root):
    output = root / "Assets/_Game/Art/Environment/Childhood"
    textures = output / "Textures"
    models = output / "Models"
    source = root / "SourceAssets/Environment"
    for folder in (models, source):
        folder.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.preferences.filepaths.save_version = 0
    materials = {}
    for surface in ("Household", *SPECIAL):
        material = bpy.data.materials.new(f"Childhood {surface}")
        material.use_nodes = True
        nodes = material.node_tree.nodes
        sampler = nodes.new("ShaderNodeTexImage")
        sampler.image = bpy.data.images.load(str(textures / f"{surface}.png"))
        sampler.image.pack()
        sampler.interpolation = "Closest"
        bsdf = nodes.get("Principled BSDF")
        bsdf.inputs["Roughness"].default_value = .90
        material.node_tree.links.new(sampler.outputs["Color"], bsdf.inputs["Base Color"])
        materials[surface] = material

    for col, (name, kit) in enumerate((("Architecture modules", architectural_kit()), ("Furniture", furniture()), ("Decorations", decorative_kit()))):
        collection = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(collection)
        for index, (item, mesh) in enumerate(kit.items()):
            ob = mesh.finish(item, materials)
            collection.objects.link(ob)
            bpy.context.view_layer.objects.active = ob
            ob.select_set(True)
            bpy.ops.export_scene.fbx(filepath=str(models / f"{item}.fbx"), use_selection=True,
                                     object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                                     apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                                     bake_anim=False, mesh_smooth_type="OFF")
            ob.select_set(False)
            ob.location = (index % 5 * 4.5, (index // 5 + col * 4) * 4.3, 0)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                region = area.spaces.active.region_3d
                region.view_location = (8, 24, .45)
                region.view_distance = 43
                area.spaces.active.shading.color_type = "MATERIAL"
    bpy.ops.wm.save_as_mainfile(filepath=str(source / "ChildhoodKit.blend"))
    print(f"FP CHILDHOOD exported {len(list(models.glob('*.fbx')))} meshes", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    build(args.root.resolve())


if __name__ == "__main__":
    main()

"""Topology and cloth cuts for the Family Portrait hero. Blender uses front = -Y."""
from math import cos, pi, sin, tau

import bpy
import bmesh
from mathutils import Vector


class Surface:
    def __init__(self):
        self.vertices = []
        self.faces = []
        self.weights = []
        self.tags = []
        self.face_uvs = []
        self.slots = []

    def vertex(self, point, weight, tag=None):
        self.vertices.append(Vector(point))
        self.weights.append({weight: 1.0} if isinstance(weight, str) else weight)
        self.tags.append(tag)
        return len(self.vertices) - 1

    def face(self, indices, uv, slot=0):
        self.faces.append(tuple(indices))
        self.face_uvs.append(tuple(uv))
        self.slots.append(slot)

    def join(self, start, end, va, vb, slot=0):
        count = len(start)
        for col in range(count):
            nxt = (col + 1) % count
            ua, ub = col / count, (col + 1) / count
            self.face((start[col], start[nxt], end[nxt], end[col]),
                      ((ua, va), (ub, va), (ub, vb), (ua, vb)), slot)

    def cap(self, ring, at, weight, slot=0, tag=None):
        index = self.vertex(at, weight, tag)
        for i, current in enumerate(ring):
            a, b = i * tau / len(ring), (i + 1) * tau / len(ring)
            self.face((index, current, ring[(i + 1) % len(ring)]),
                      ((0.5, 0.5), (0.5 + cos(a) * .46, .5 + sin(a) * .46),
                       (0.5 + cos(b) * .46, .5 + sin(b) * .46)), slot)

    def loft(self, specs, width, slot=0, caps=True, phase=0, roughness=0, first_slot=None):
        rings = []
        for r, (center, radii, weight) in enumerate(specs):
            x, y, z = center
            rx, ry = radii
            ring = []
            for j in range(width):
                a = phase + j * tau / width
                fold = 1 + roughness * (.58 * sin(j * 2.73 + r * .9) + .42 * cos(j * 4.12))
                ring.append(self.vertex((x + sin(a) * rx * fold,
                                         y - cos(a) * ry * fold,
                                         z + roughness * .11 * sin(3 * a + r)), weight))
            rings.append(ring)
            if r:
                band = first_slot if r == 1 and first_slot is not None else slot
                self.join(rings[r - 1], ring, (r - 1) / (len(specs) - 1), r / (len(specs) - 1), band)

        if caps:
            self.cap(rings[0], specs[0][0], specs[0][2], first_slot if first_slot is not None else slot)
            self.cap(rings[-1], specs[-1][0], specs[-1][2], slot)
        return rings

    def tube(self, centers, radii, weights, sides, slot, cap=True, flatten=1):
        rings = []
        for row, center in enumerate(centers):
            center = Vector(center)
            direction = Vector(centers[min(row + 1, len(centers) - 1)]) - Vector(centers[max(0, row - 1)])
            direction.normalize()
            axis = direction.cross(Vector((0, 1, 0)))
            if axis.length_squared < 1e-8:
                axis = direction.cross(Vector((0, 0, 1)))
            axis.normalize()
            other = direction.cross(axis).normalized() * flatten
            ring = [self.vertex(center + radii[row] * (cos(j * tau / sides) * axis + sin(j * tau / sides) * other),
                                weights[row]) for j in range(sides)]
            rings.append(ring)
            if row:
                self.join(rings[row - 1], ring, (row - 1) / (len(centers) - 1), row / (len(centers) - 1), slot)
        if cap:
            self.cap(rings[0], centers[0], weights[0], slot)
            self.cap(rings[-1], centers[-1], weights[-1], slot)
        return rings

    def create(self, name, materials, rig=None, smooth=True):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.validate(verbose=True)
        for material in materials:
            mesh.materials.append(material)
        uv = mesh.uv_layers.new(name="UV0")
        for polygon, coords, slot in zip(mesh.polygons, self.face_uvs, self.slots):
            polygon.material_index = slot
            polygon.use_smooth = smooth and not (name == "Hair" and slot == 1)
            for loop, co in zip(polygon.loop_indices, coords):
                uv.data[loop].uv = co

        work = bmesh.new()
        work.from_mesh(mesh)
        unused = [vert for vert in work.verts if not vert.link_faces]
        if unused:
            raise ValueError(f"{name} has {len(unused)} unreferenced vertices")
        # Open ribbons across the eyes have authored front-facing winding.
        solid_faces = [face for face in work.faces if name != "Face" or not 3 <= face.material_index <= 7]
        bmesh.ops.recalc_face_normals(work, faces=solid_faces)
        work.to_mesh(mesh)
        work.free()
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        if rig:
            obj.parent = rig
            armature = obj.modifiers.new("Deform", "ARMATURE")
            armature.object = rig
            armature.use_deform_preserve_volume = False
            groups = {}
            for i, influences in enumerate(self.weights):
                for bone, amount in influences.items():
                    if bone not in groups:
                        groups[bone] = obj.vertex_groups.new(name=bone)
                    groups[bone].add([i], amount, "REPLACE")

        return obj


def jersey(materials, rig):
    s = Surface()
    s.loft([
        ((0, .012, .882), (.190, .126), "Pelvis"),
        ((.006, .018, .915), (.206, .133), {"Pelvis": .78, "Spine": .22}),
        ((.008, .015, .995), (.186, .126), {"Pelvis": .32, "Spine": .68}),
        ((.005, -.001, 1.082), (.197, .129), {"Spine": .70, "Chest": .30}),
        ((.003, -.020, 1.166), (.217, .132), {"Spine": .24, "Chest": .76}),
        ((0, -.031, 1.232), (.239, .123), "Chest"),
        ((0, -.027, 1.282), (.217, .103), "Chest"),
        ((.014, -.044, 1.318), (.101, .081), "Chest"),
        ((.014, -.048, 1.324), (.080, .065), "Chest"),
    ], 36, phase=pi, roughness=.064, first_slot=1)

    for sign, side in ((-1, "R"), (1, "L")):
        upper = f"UpperArm_{side}"
        s.tube([
            (sign * .165, -.018, 1.256),
            (sign * .224, -.022, 1.224),
            (sign * .267, -.032, 1.171),
            (sign * .298, -.039, 1.112),
            (sign * .306, -.04, 1.10),
        ], [.091, .102, .103, .096, .091],
            ["Chest", {"Chest": .62, upper: .38}, {upper: .87, "Chest": .13}, upper, upper],
            16, 1, cap=True, flatten=.85)

    return s.create("Jersey", materials, rig)


def denim(materials, rig):
    s = Surface()
    span = 32
    waist = s.loft([
        ((0, .024, .830), (.171, .115), {"Pelvis": .86, "Spine": .14}),
        ((0, .029, .881), (.179, .119), "Pelvis"),
        ((0, .028, .929), (.166, .116), "Pelvis")
    ], span, caps=False, roughness=.022)
    s.cap(waist[-1], (0, .021, .929), "Pelvis")
    pelvis = waist[0]
    inseam = [s.vertex((0, -.08 + .036 * j, .793 - .032 * sin(j * tau / 8)), "Pelvis")
              for j in range(1, 5)]
    # Each leg shares an arched crotch seam with the other leg.
    starts = [pelvis[:span // 2 + 1] + inseam[::-1], pelvis[span // 2:] + [pelvis[0]] + inseam]
    for side, sign, upper in (("L", 1, starts[0]), ("R", -1, starts[1])):
        leg, shin, foot = f"Thigh_{side}", f"Shin_{side}", f"Foot_{side}"
        centers = [(sign * .108, .023, .736, .106, .119),
                   (sign * .115, -.003, .616, .091, .105),
                   (sign * .120, -.039, .511, .081, .087),
                   (sign * .121, -.032, .457, .080, .083),
                   (sign * .128, -.008, .351, .077, .081),
                   (sign * .133, .010, .225, .071, .077),
                   (sign * .134, .011, .16, .076, .075),
                   (sign * .135, .013, .134, .072, .070)]
        weights = [{"Pelvis": .32, leg: .68}, leg, {leg: .61, shin: .39},
                   {leg: .17, shin: .83}, shin, shin, {shin: .90, foot: .10}, {shin: .78, foot: .22}]
        base_angle = 0 if sign > 0 else tau * .5
        for row, ((x, y, z, rx, ry), weight) in enumerate(zip(centers, weights)):
            ring = []
            for j in range(len(upper)):
                angle = base_angle + j * tau / len(upper)
                bend = .006 * sin(j * 2.54) + .008 * cos(j * 1.37 + row * .69)
                ring.append(s.vertex((x + sin(angle) * (rx + bend),
                                      y - cos(angle) * (ry + bend),
                                      z + .009 * sin(2 * angle + row)), weight))
            s.join(upper, ring, 1 - row / len(centers), 1 - (row + 1) / len(centers),
                   1 if row == len(centers) - 1 else 0)
            upper = ring
        s.cap(upper, centers[-1][:3], weights[-1], 1)
    return s.create("Denim", materials, rig)


def arms(materials, rig):
    s = Surface()
    s.loft([((.014, -.051, 1.281), (.068, .059), "Chest"),
            ((.017, -.058, 1.331), (.058, .053), "Neck"),
            ((.019, -.070, 1.404), (.067, .055), {"Neck": .5, "Head": .5})], 20)
    for sign, side in ((-1, "R"), (1, "L")):
        upper, fore, hand = [f"{part}_{side}" for part in ("UpperArm", "Forearm", "Hand")]
        s.tube([(sign * .291, -.037, 1.137), (sign * .322, -.032, 1.056),
                (sign * .339, -.041, .995), (sign * .343, -.064, .911),
                (sign * .348, -.089, .837), (sign * .353, -.095, .815)],
               [.064, .058, .055, .052, .037, .033],
               [upper, {upper: .70, fore: .30}, {upper: .26, fore: .74}, fore, {fore: .76, hand: .24}, hand],
               16, 0, flatten=.83)
        s.tube([(sign * .351, -.093, .838), (sign * .356, -.108, .795),
                (sign * .357, -.123, .759), (sign * .363, -.119, .730)],
               [.032, .044, .044, .034], [hand] * 4, 14, 0, flatten=.66)
        for finger in range(4):
            offset = (finger - 1.5) * .0175
            z = .751 - .009 * abs(finger - 1)
            x = sign * (.357 + offset)
            s.tube([(x, -.127, z), (x + .004 * sign, -.127, z - .028),
                    (x + .003 * sign, -.140, z - .048), (x, -.151, z - .047)],
                   [.013, .010, .009, .007], [hand] * 4, 7, 0)
        s.tube([(sign * .327, -.128, .795), (sign * .315, -.152, .767),
                (sign * .319, -.168, .745)], [.020, .014, .011], [hand] * 3, 10, 0)
    return s.create("Hands_and_Neck", materials, rig)


def shoes(materials, rig):
    s = Surface()
    for sign, side in ((-1, "R"), (1, "L")):
        x = sign * .135
        bone = f"Foot_{side}"
        specs = [
            ((x + sign * .008, -.067, .022), (.079, .148), bone),
            ((x + sign * .008, -.070, .047), (.084, .154), bone),
            ((x + sign * .008, -.072, .069), (.084, .152), bone),
            ((x + sign * .007, -.070, .081), (.080, .144), bone),
            ((x + sign * .005, -.048, .109), (.068, .117), bone),
            ((x, -.007, .136), (.067, .097), bone),
            ((x, .010, .169), (.058, .069), bone),
        ]
        rows = [s.loft(specs[:3], 24, slot=1, caps=False, roughness=.045)]
        s.cap(rows[0][0], specs[0][0], bone, 1)
        top = s.loft(specs[3:], 24, caps=False, roughness=.035)
        s.join(rows[0][-1], top[0], .22, .26, 1)
        s.cap(top[-1], specs[-1][0], bone)
        for i in range(4):
            y = -.110 + i * .021
            z = .136 + i * .009
            s.tube([(x - .038, y, z), (x, y + .004, z + .006), (x + .039, y + .008, z)],
                   [.0047, .0043, .0046], [bone] * 3, 5, 1)
    return s.create("Sneakers", materials, rig)


def headphones(materials, rig):
    s = Surface()
    bone = "Chest"
    band = [(.151 * sin(a * tau / 12), -.018 + .095 * cos(a * tau / 12),
             1.282 - .018 * abs(sin(a * tau / 12))) for a in range(-4, 5)]
    s.tube(band, [.010] * len(band), [bone] * len(band), 10, 0)
    for sign in (-1, 1):
        centers = [(sign * .137, -.078, 1.238), (sign * .147, -.096, 1.227),
                   (sign * .150, -.114, 1.216)]
        s.tube(centers, [.044, .046, .044], [bone] * 3, 16, 0, flatten=.81)
        s.tube([centers[-1], (sign * .150, -.128, 1.211)], [.041, .036], [bone] * 2,
               16, 1 if sign < 0 else 0, flatten=.83)
    s.tube([(-.145, -.10, 1.204), (-.151, -.128, 1.152), (-.146, -.139, 1.079),
            (-.106, -.140, 1.009), (-.084, -.134, .927), (-.140, -.103, .884)],
           [.0041] * 6, [bone, bone, bone, "Spine", "Spine", "Pelvis"], 7, 0)
    return s.create("Neck_Headphones", materials, rig)

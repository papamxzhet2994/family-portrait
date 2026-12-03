"""Sculpted head, physically recessed mouth, eyelids and authored facial shapes."""
from math import asin, atan2, cos, exp, pi, sin, sqrt, tau

import bpy
from mathutils import Vector

from hero_mesh import Surface


SECTIONS = [
    (1.322, .056, .073, -.024), (1.342, .101, .110, -.029),
    (1.369, .132, .134, -.031), (1.400, .158, .147, -.033),
    (1.427, .178, .158, -.034), (1.447, .188, .165, -.034),
    (1.470, .192, .173, -.035), (1.494, .196, .178, -.035),
    (1.515, .201, .180, -.032), (1.531, .202, .179, -.030), (1.546, .205, .176, -.029),
    (1.568, .207, .173, -.028), (1.591, .211, .173, -.028),
    (1.616, .211, .177, -.027), (1.643, .208, .179, -.025),
    (1.670, .201, .178, -.020), (1.695, .190, .169, -.012),
    (1.720, .172, .156, -.007), (1.747, .144, .133, -.006),
    (1.769, .108, .101, -.003), (1.785, .063, .056, -.001),
]
HEAD_X = .015


def bell(value, center, width):
    return exp(-((value - center) / width) ** 2)


def profile(z):
    for (lo, *a), (hi, *b) in zip(SECTIONS, SECTIONS[1:]):
        if lo <= z <= hi:
            t = (z - lo) / (hi - lo)
            return tuple(x + (y - x) * t for x, y in zip(a, b))
    return SECTIONS[0 if z < SECTIONS[0][0] else -1][1:]


def face_y(x, z):
    width, depth, center = profile(z)
    p = max(-1, min(1, (x - HEAD_X) / width))
    front = sqrt(1 - p * p)
    nose_x = HEAD_X - .009 - (z - 1.53) * .14
    bridge = bell(x, nose_x, .025) * bell(z, 1.544, .050) * .049
    tip = bell(x, nose_x - .004, .031) * bell(z, 1.520, .018) * .057
    wings = bell(abs(x - nose_x), .029, .015) * bell(z, 1.514, .014) * .016
    muzzle = bell(x, HEAD_X, .076) * bell(z, 1.474, .042) * .010
    orbit = bell(abs(x - HEAD_X), .092, .050) * bell(z, 1.589, .024) * .017
    return center - front * depth - bridge - tip - wings - muzzle + orbit


def skin_uv(theta, z):
    return (theta / tau + .5, (z - 1.315) / .488)


def make_face(materials, rig):
    surface = Surface()
    columns = 48
    low, high, left, right = 5, 7, 20, 28
    rows = []
    for row, (z, width, depth, center) in enumerate(SECTIONS):
        rings = []
        for j in range(columns):
            theta = (j / columns - .5) * tau
            x = HEAD_X + sin(theta) * width
            y = face_y(x, z) if abs(theta) < pi / 2 else center - cos(theta) * depth
            zt = z + .0045 * sin(theta) * bell(z, 1.47, .096)
            inside = low < row < high and left < j < right
            rings.append(-1 if inside else surface.vertex((x, y, zt), "Head", ("skin",)))
        rows.append(rings)
        if row == 0:
            continue
        for j in range(columns):
            if low < row <= high and left <= j < right:
                continue
            j1 = (j + 1) % columns
            u0, u1 = j / columns, (j + 1) / columns
            v0, v1 = skin_uv(0, SECTIONS[row - 1][0])[1], skin_uv(0, z)[1]
            surface.face((rows[row - 1][j], rows[row - 1][j1], rings[j1], rings[j]),
                         ((u0, v0), (u1, v0), (u1, v1), (u0, v1)))
    surface.cap(rows[0], (HEAD_X, -.020, 1.320), "Head")
    surface.cap(rows[-1], (HEAD_X, 0, 1.798), "Head")

    boundary = (rows[low][left:right + 1] + [rows[lo][right] for lo in range(low + 1, high)] +
                list(reversed(rows[high][left:right + 1])) + [rows[lo][left] for lo in range(high - 1, low, -1)])
    lip(surf=surface, boundary=boundary)
    for sign, side in ((-1, "R"), (1, "L")):
        eye(surface, sign, side)
        ear(surface, sign)
    teeth(surface)
    obj = surface.create("Face", materials, rig)
    obj.shape_key_add(name="Basis", from_mix=False)
    for expression in ("Blink", "Fear", "Anger", "Scream", "Hurt"):
        key = obj.shape_key_add(name=expression, from_mix=False)
        for i, point in enumerate(surface.vertices):
            key.data[i].co = expression_point(point, surface.tags[i], expression)
    return obj


def lip(surf, boundary):
    core_x = HEAD_X - .007
    middle_z = 1.469
    edge = []
    inner = []
    hollow = []
    for idx in boundary:
        source = surf.vertices[idx]
        px = max(-1, min(1, (source.x - core_x) / .108))
        py = (source.z - middle_z) / .026
        angle = atan2(py, px)
        t = sin(angle)
        lower = max(0, min(1, (1 - 1.55 * t) * .5))
        surf.tags[idx] = ("mouth_skin", lower)
        x = core_x + .080 * cos(angle)
        z = middle_z + .015 * t + .004 * cos(angle)
        y = face_y(x, z) - .009 - .002 * abs(t)
        edge.append(surf.vertex((x, y, z), "Head", ("lip", lower)))
        ix = core_x + .071 * cos(angle)
        iz = middle_z + (.0048 if t > 0 else .0062) * t + .0034 * cos(angle)
        inner.append(surf.vertex((ix, face_y(ix, iz) - .005, iz), "Head", ("lip", lower)))
        hollow.append(surf.vertex((core_x + .063 * cos(angle), -.134, iz + .014 * t),
                                  "Head", ("lip", lower)))
    for i, index in enumerate(boundary):
        nxt = (i + 1) % len(boundary)
        vertices = (index, boundary[nxt], edge[nxt], edge[i])
        uv = []
        for vertex in vertices:
            x, _, z = surf.vertices[vertex]
            width = profile(z)[0]
            uv.append(skin_uv(asin(max(-1, min(1, (x - HEAD_X) / width))), z))
        surf.face(vertices, uv, 0)
    surf.join(edge, inner, .22, .58, 1)
    surf.join(inner, hollow, .34, .71, 2)
    surf.cap(hollow, (core_x, -.112, middle_z), "Head", 2)


def eye(surf, sign, side):
    center = HEAD_X + sign * .091
    zc = 1.588 + (.003 if sign > 0 else -.003)
    for width, h, slot, depth, steep in [
        (.051, .019, 3, .0084, .62),
        (.043, .0114, 4, .0120, .52),
        (.0121, .0085, 5, .0155, .78),
        (.0059, .0063, 6, .0170, .83),
    ]:
        # The dark lid edge and the nested sclera, iris and pupil use the surface curvature.
        eye_x = center + (-.004 if slot > 4 else 0)
        ring = []
        for j in range(24):
            angle = j * tau / 24
            xd = cos(angle) * width
            z = zc + sin(angle) * h * (1 if sin(angle) < 0 else steep) + xd * .105 * sign
            x = eye_x + xd
            y = face_y(x, z) - depth
            ring.append(surf.vertex((x, y, z), "Head", ("eye", center, zc, sign, slot)))
        middle = surf.vertex((eye_x, face_y(eye_x, zc) - depth - .0006, zc),
                             "Head", ("eye", center, zc, sign, slot))
        for j in range(len(ring)):
            surf.face((middle, ring[j], ring[(j + 1) % len(ring)]), ((.40, .52), (.30, .32), (.59, .66)), slot)
    # Thick irregular brows form a separate controlled silhouette over each orbit.
    rib = []
    for j in range(8):
        t = j / 7
        x = center + (t - .5) * .109
        z = zc + .030 + .006 * sin(pi * t) + sign * (t - .5) * .014
        taper = .3 + .7 * sin(pi * t) ** .5
        a = surf.vertex((x, face_y(x, z) - .005, z), "Head", ("brow", center, sign))
        b = surf.vertex((x, face_y(x, z + .010 * taper) - .005, z + .010 * taper),
                        "Head", ("brow", center, sign))
        if rib:
            surf.face((rib[1], rib[0], a, b), ((0, .8), (0, .2), (1, .2), (1, .8)), 7)
        rib = [a, b]


def ear(surf, sign):
    rings = []
    for r, (base, radius, depth) in enumerate(((.184, .72, .011), (.211, 1, .022),
                                               (.229, .86, .025), (.232, .63, .018), (.221, .45, .012))):
        ring = []
        for j in range(12):
            a = j * tau / 12
            x = HEAD_X + sign * (base + .009 * sin(a) * radius)
            y = -.035 + cos(a) * depth
            z = 1.555 + sin(a) * .052 * radius + .008 * cos(a)
            ring.append(surf.vertex((x, y, z), "Head"))
        if r:
            surf.join(rings[-1], ring, .36 + r * .08, .44 + r * .08, 1 if r == 4 else 0)
        rings.append(ring)
    surf.cap(rings[0], (HEAD_X + sign * .18, -.03, 1.55), "Head")
    surf.cap(rings[-1], (HEAD_X + sign * .215, -.032, 1.55), "Head", 1)


def teeth(surf):
    for lower in (0, 1):
        for i in range(8):
            x = (i - 3.5) * .0143 + HEAD_X - .007
            y = -.194 + .012 * abs(i - 3.5) / 3.5
            z = 1.463 + (0.014 if not lower else -.007) - .0015 * abs(i - 3.5)
            rise = .013 if not lower else .011
            ids = []
            for row, (offset, half) in enumerate(((-rise / 2, .0050), (-rise * .34, .0066), (rise / 2, .0070))):
                ring = [surf.vertex((x + dx, y + dy, z + offset), "Head", ("tooth", lower))
                        for dx, dy in ((-half, -.006), (half, -.006), (half, .006), (-half, .006))]
                if ids:
                    surf.join(ids[-1], ring, row / 3, (row + 1) / 3, 8)
                ids.append(ring)
            surf.cap(ids[0], (x, y, z - rise / 2), "Head", 8, ("tooth", lower))
            surf.cap(ids[-1], (x, y, z + rise / 2), "Head", 8, ("tooth", lower))


def expression_point(point, tag, expression):
    point = point.copy()
    if tag is None:
        return point
    kind = tag[0]
    opening, pull, bias = {
        "Blink": (0, 0, 0), "Fear": (.047, .004, .0), "Anger": (.019, .011, -.002),
        "Scream": (.101, .015, .001), "Hurt": (.043, -.006, .012),
    }[expression]
    x, y, z = point
    if kind in {"lip", "tooth", "mouth_skin"}:
        lower = tag[1]
        move = .78 if kind == "tooth" else 1.0
        point.z += opening * (.16 - lower * move) + bias * (x - HEAD_X) / .11
        point.y -= opening * .23 * lower
        point.x += pull * (x - HEAD_X) * 7
    elif kind == "skin":
        front = max(0, min(1, (-y - .045) / .095))
        jaw = (bell(x, HEAD_X, .151) * max(0, min(1, (1.488 - z) / .043)) *
               max(0, min(1, (z - 1.303) / .123)))
        point.z -= opening * .87 * jaw * front
        point.y -= opening * .19 * jaw * front
        point.z += opening * .15 * bell(z, 1.497, .023) * bell(x, HEAD_X, .10) * front
    elif kind == "eye":
        _, center, zc, sign, slot = tag
        squash = {"Blink": .045, "Fear": 1.28, "Anger": .65,
                  "Scream": .58, "Hurt": .24 if sign > 0 else .51}[expression]
        line = zc + (x - center) * .105 * sign
        point.z = line + (z - line) * squash
        if slot in (4, 5, 6) and expression in {"Blink", "Hurt"}:
            point.y += .0038 if expression == "Blink" else .0012
    elif kind == "brow":
        _, center, sign = tag
        height = {"Blink": -.002, "Fear": .020, "Anger": -.011, "Scream": -.007, "Hurt": .012}[expression]
        inner = -(x - center) * sign
        point.z += height + inner * {"Fear": .16, "Anger": -.27, "Scream": -.20, "Hurt": .25}.get(expression, 0)
    return point


def hair(materials, rig):
    s = Surface()
    n = 48
    rings = []
    for row in range(10):
        fraction = row / 10
        ring = []
        for j in range(n):
            angle = (j / n - .5) * tau
            c = cos(angle)
            fringe = (.017 * sin(angle * 2.4 + .7) + .015 * sin(angle * 9) +
                      .010 * cos(angle * 17 + .6))
            rim_z = 1.56 + .107 * max(c, 0) - .069 * max(-c, 0) + fringe
            crown = 1.814 + .008 * sin(angle + .40) * (1 - fraction)
            z = rim_z + (crown - rim_z) * fraction
            width, depth, center = profile(min(1.784, z - .008))
            fold = .008 * sin(angle * 13 + fraction * 3) + .005 * sin(angle * 31 + 1.1)
            taper = 1 - .38 * max(0, (fraction - .76) / .24)
            x = HEAD_X + (width * taper + .012 + fold) * sin(angle) - fraction * .010
            y = center - (depth * taper + .015 + fold) * cos(angle)
            ring.append(s.vertex((x, y, z), "Head"))
        if row:
            s.join(rings[-1], ring, (row - 1) / 10, row / 10, 0)
        rings.append(ring)
    s.cap(rings[-1], (HEAD_X - .018, -.008, 1.811), "Head")
    # Layered cut fringe with narrow lock sections. The left forelock crosses an eyebrow.
    for i, (start, end, low, width) in enumerate([
        (-.114, -.165, 1.585, .046), (-.088, -.112, 1.603, .055), (-.060, -.064, 1.622, .056),
        (-.024, -.008, 1.631, .055), (.022, .021, 1.654, .049),
        (.064, .084, 1.646, .047), (.113, .145, 1.637, .060), (.153, .178, 1.625, .045),
    ]):
        strips = []
        for k in range(5):
            f = k / 4
            x = HEAD_X + start * (1 - f) + end * f
            z = 1.745 * (1 - f) + low * f
            z += .009 * sin(f * pi)
            half = width * .5 * (1 - .91 * f)
            spots = []
            for u, scale in ((-1, 0), (0, 1), (1, 0)):
                sx = x + u * half
                sz = z - u * .007 * f
                sy = face_y(sx, sz) - .013 - .014 * scale - .006 * f + .044 * max(0, 1 - f * 3)
                spots.append(s.vertex((sx, sy, sz), "Head"))
            spots.append(s.vertex((x, face_y(x, z) - .006, z + .004), "Head"))
            if strips:
                s.join(strips[-1], spots, (k - 1) / 4, f, 1)
            strips.append(spots)
        s.cap(strips[0], (HEAD_X + start, face_y(HEAD_X + start, 1.745) + .012, 1.746), "Head", 1)
        s.cap(strips[-1], (HEAD_X + end, face_y(HEAD_X + end, low) - .017, low - .008), "Head", 1)
    return s.create("Hair", materials, rig)

"""Paint the opening's family skin and textile maps with NumPy and Python."""

import math
from pathlib import Path
import struct
import zlib

import numpy as np


SIZE = 512
ROOT = Path(__file__).resolve().parents[2] / "Assets/_Game/Art/Textures/Opening"
U, IMAGE_Y = np.meshgrid((np.arange(SIZE) + .5) / SIZE, (np.arange(SIZE) + .5) / SIZE)
V = 1 - IMAGE_Y
TAU = math.tau


def chunk(name, data):
    payload = name + data
    return struct.pack(">I", len(data)) + payload + struct.pack(">I", zlib.crc32(payload))


def save(name, field):
    ROOT.mkdir(parents=True, exist_ok=True)
    colors = np.clip(np.round(field), 0, 255).astype(np.uint8)
    rows = b"".join(b"\x00" + row.tobytes() for row in colors)
    header = struct.pack(">IIBBBBB", SIZE, SIZE, 8, 2, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"sRGB", b"\x00")
    png += chunk(b"IDAT", zlib.compress(rows, 8)) + chunk(b"IEND", b"")
    (ROOT / (name + ".png")).write_bytes(png)


def field(rgb):
    return np.broadcast_to(np.array(rgb, dtype=np.float64), (SIZE, SIZE, 3)).copy()


def wash(paint, mask, rgb):
    paint += mask[:, :, np.newaxis] * np.asarray(rgb)


def blob(u, v, radius_u, radius_v, rotate=0):
    delta_u = (U - u + .5) % 1 - .5
    delta_v = V - v
    cosine, sine = math.cos(rotate), math.sin(rotate)
    x = (delta_u * cosine + delta_v * sine) / radius_u
    y = (delta_v * cosine - delta_u * sine) / radius_v
    return np.exp(-.5 * (x ** 2 + y ** 2))


def paint_mark(paint, u, v, radius_u, radius_v, rgb, rotate=0):
    wash(paint, blob(u, v, radius_u, radius_v, rotate), rgb)


def crease(paint, center, width, v_at_center, bend, strength, radius=.0036):
    delta = (U - center) / width
    path = v_at_center + bend * delta ** 2 + .0014 * np.sin(delta * 6.2 + center * 13.7)
    mask = np.exp(-.5 * ((V - path) / radius) ** 2) * np.maximum(0, 1 - delta ** 2) ** 1.7
    wash(paint, mask, strength)
    offset = np.exp(-.5 * ((V - path - radius * 2) / (radius * 1.45)) ** 2)
    wash(paint, offset * np.maximum(0, 1 - delta ** 2) ** 2.2, (1.7, 1.5, 1.3))


def skin(role, base, cheek, shadow, wrinkles, stubble, seed):
    rng = np.random.default_rng(seed)
    paint = field(base)
    broad = np.sin(TAU * (3 * U + V) + 1.3) + .64 * np.sin(TAU * (7 * U - 5 * V))
    broad += .25 * np.sin(TAU * (19 * U + 17 * V) - .7)
    wash(paint, broad, (1.8, 1.4, 1.1))
    wash(paint, .51 * rng.standard_normal(U.shape), (1.8, 1.3, 1.2))

    paint_mark(paint, .493, .66, .113, .137, (6.2, 5.2, 3.8))
    paint_mark(paint, .50, .78, .38, .11, (3, .7, -.1))
    paint_mark(paint, .49, .96, .33, .09, (-6.5, -7, -6.8))
    paint_mark(paint, .5, .065, .14, .086, (-7.4, -6.1, -6.0))
    paint_mark(paint, .5, .18, .042, .040, (7, 6, 4))
    paint_mark(paint, .499, .436, .026, .111, (7.2, 6.7, 5))
    paint_mark(paint, .51, .387, .023, .033, (4.2, -1.6, -2))
    paint_mark(paint, .5, .317, .018, .020, (-6, -5, -4.7))
    paint_mark(paint, .5, .221, .039, .017, (-5.3, -4.1, -3.2))

    for direction in (-1, 1):
        imbalance = .84 if direction < 0 else 1.07
        paint_mark(paint, .5 + direction * .09, .407, .049, .066,
                   tuple(tone * imbalance for tone in cheek), -direction * .24)
        paint_mark(paint, .5 + direction * .122, .422, .035, .034, (4, 3, 2), -direction * .4)
        paint_mark(paint, .5 + direction * .077, .493, .046, .022,
                   tuple(tone * imbalance for tone in shadow), -direction * .13)
        paint_mark(paint, .5 + direction * .075, .546, .044, .014,
                   tuple(tone * .60 for tone in shadow), direction * .16)
        paint_mark(paint, .5 + direction * .045, .377, .013, .050, (-5, -4.4, -3.5), direction * .19)
        paint_mark(paint, .5 + direction * .111, .224, .024, .061, (-5.1, -5, -3.9), -direction * .23)
        paint_mark(paint, .5 + direction * .162, .580, .071, .123, (-6.6, -6.5, -5.3))
        paint_mark(paint, .5 + direction * .223, .381, .094, .171, (4, 1, .2))
        crease(paint, .5 + direction * .079, .044, .467, .015, (-4.2, -4.4, -3.6))
        crease(paint, .5 + direction * .098, .031, .452, .013, (-2.0, -2.6, -2.1))

    for index in range(wrinkles):
        offset = .019 * index
        crease(paint, .5 + .01 * (-1) ** index, .112 - index * .015, .667 + offset, -.010,
               (-3.7, -3.3, -2.9), .0027)

    if stubble:
        chin = blob(.500, .149, .093, .060)
        beard_sides = blob(.394, .213, .042, .090, -.24) + blob(.603, .217, .045, .092, .24)
        upper_lip = (blob(.467, .304, .023, .022) + blob(.532, .304, .023, .022)) * .7
        beard = np.minimum(chin + .76 * beard_sides + upper_lip, 1.35)
        pores = np.maximum(0, rng.random(U.shape) - .62) * 2.9
        wash(paint, beard * stubble, (-6, -7.7, -7.5))
        wash(paint, pores * beard * stubble, (-13, -12, -10.5))

    marks = {
        "Mother": ((.592, .376, .0031, .0028, (-9, -10, -9)),),
        "Father": ((.628, .436, .0032, .0026, (-8, -8, -8)), (.429, .20, .0070, .0025, (-8, -5, -4))),
        "Aunt": ((.411, .406, .0032, .0029, (-13, -10, -8)), (.586, .379, .0032, .0027, (-8, -8, -8))),
        "Uncle": ((.575, .357, .0039, .0031, (-16, -12, -10)), (.386, .474, .0054, .0022, (-7, -6, -4))),
    }
    for mark in marks[role]:
        paint_mark(paint, *mark)
    save("Face-" + role, paint)


def fiber(paint, rng, x_count=140, y_count=174):
    x = TAU * x_count * U
    y = TAU * y_count * V
    yarn = .8 * np.cos(x) * np.sin(y * .5) + .66 * np.cos(y) * np.sin(x * .5)
    wear = np.sin(TAU * (3 * U - 2 * V)) + .61 * np.cos(TAU * (5 * U + 7 * V))
    wear += .47 * np.sin(TAU * (11 * U - 5 * V))
    wash(paint, yarn, (2.9, 2.8, 2.7))
    wash(paint, wear, (3.3, 3.0, 2.8))
    wash(paint, rng.standard_normal(U.shape) * .55, (2.4, 2.1, 1.9))


def ribbed_cardigan():
    paint = field((100, 58, 60))
    knit = TAU * 58 * U
    purl = TAU * 88 * V
    strand = np.cos(knit + .6 * np.sin(purl * .5))
    wash(paint, strand, (6, 4.1, 4.4))
    wash(paint, np.cos(knit * .5) * np.cos(purl + .35 * np.cos(knit)), (3.7, 3.1, 3))
    double_rib = .44 * np.cos(TAU * 7 * U) + .14 * np.sin(TAU * 14 * U)
    wash(paint, double_rib, (9, 7, 7))
    fiber(paint, np.random.default_rng(1284), 108, 158)
    save("Cloth-Mother", paint)


def jacquard():
    paint = field((94, 86, 62))
    stagger = V * 8 + .5
    row = (stagger % 1) - .5
    column = ((U * 14 + (np.floor(stagger) % 2) * .5 + .5) % 1) - .5
    stepped = np.floor(np.abs(column) * 11) / 11 + np.floor(np.abs(row) * 11) / 11
    diamond = (stepped > .20) & (stepped < .37)
    core = stepped < .13
    wash(paint, diamond.astype(float), (-16, -13, -6))
    wash(paint, core.astype(float), (16, 10, 4))
    wash(paint, (np.abs(row) > .429).astype(float), (-6, -6, -4))
    wash(paint, np.sin(TAU * 98 * U), (3.5, 3.2, 2.7))
    fiber(paint, np.random.default_rng(1425), 126, 130)
    save("Cloth-Father", paint)


def teardrop(x, y, radius_x, radius_y, angle):
    cosine, sine = math.cos(angle), math.sin(angle)
    local_x = (cosine * x + sine * y) / radius_x
    local_y = (-sine * x + cosine * y) / radius_y
    profile = (local_x * (1.18 + .4 * np.clip(local_y, -.82, 1))) ** 2 + local_y ** 2
    return np.clip((1 - profile) * 3.0, 0, 1)


def faded_floral():
    rng = np.random.default_rng(24242)
    paint = field((83, 82, 82))
    for row in range(6):
        for column in range(6):
            u = (column + .34 + row % 2 * .42 + rng.uniform(-.11, .13)) / 6
            v = (row + .39 + rng.uniform(-.10, .12)) / 6
            x = (U - u + .5) % 1 - .5
            y = (V - v + .5) % 1 - .5
            azimuth = rng.uniform(-.8, .8)
            for side in (-1, 1):
                leaf = teardrop(x - .026 * side, y + .028, .009, .028, -.91 * side + azimuth)
                wash(paint, leaf, (-7, 5.8, -2.8))
            tone = (18, 7.5, 6) if (row + column) % 3 else (25, 16, 7)
            for segment in range(5):
                angle = TAU * segment / 5 + azimuth
                petal = teardrop(x + .014 * math.sin(angle), y - .014 * math.cos(angle),
                                 .0094, .0167, angle)
                wash(paint, petal, tone)
            center = teardrop(x, y, .006, .007, 0)
            wash(paint, center, (16, 14, 8))
    fiber(paint, rng, 118, 170)
    save("Cloth-Aunt", paint)


def checks():
    paint = field((67, 75, 79))
    stripe_u = (np.cos(TAU * 7 * U) > .04).astype(float)
    stripe_v = (np.cos(TAU * 6 * V) > .18).astype(float)
    wash(paint, stripe_u, (9, 8.5, 9.5))
    wash(paint, stripe_v, (7.5, 6.5, 8))
    wash(paint, stripe_u * stripe_v, (4.3, 3.4, 4.6))
    narrow_warp = np.exp(-((np.cos(TAU * 7 * U) - .81) / .073) ** 2)
    narrow_weft = np.exp(-((np.cos(TAU * 6 * V) - .78) / .085) ** 2)
    wash(paint, narrow_warp * (.8 + .2 * np.cos(TAU * 96 * V)), (16, 12, 8))
    wash(paint, narrow_weft * (.76 + .24 * np.cos(TAU * 94 * U)), (10, 8, 5))
    fiber(paint, np.random.default_rng(319), 122, 158)
    save("Cloth-Uncle", paint)


def main():
    skin("Mother", (191, 152, 135), (6.6, -5, -6), (-10, -10, -7), 2, 0, 63)
    skin("Father", (180, 138, 113), (8.5, -4.4, -8), (-9, -9, -6), 3, 1.12, 206)
    skin("Aunt", (187, 142, 125), (11, -7.1, -7), (-8, -9, -8), 1, 0, 713)
    skin("Uncle", (175, 140, 123), (7.5, -2.5, -4.8), (-11.6, -12, -8.7), 2, .90, 948)
    ribbed_cardigan()
    jacquard()
    faded_floral()
    checks()


if __name__ == "__main__":
    main()

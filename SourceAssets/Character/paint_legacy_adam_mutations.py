"""Bake two original face/neck paint layers onto the approved old Adam's UV atlas.
Run: blender -b -t 2 -P SourceAssets/Character/paint_legacy_adam_mutations.py
The FBX and source texture are only read. NumPy and Pillow use Blender's Python.
"""
from pathlib import Path
import bpy
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
INTRO = ROOT / "Assets/_Game/Cinematics/Intro"
OUT = ROOT / "Assets/_Game/Resources/AdamMutations"


def ramp(lo, hi, value):
    t = np.clip((value - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def line(x, y, points, width):
    nearest = np.full(x.shape, 1.)
    for (a, b), (c, d) in zip(points, points[1:]):
        u = np.clip(((x - a) * (c - a) + (y - b) * (d - b)) / ((c - a)**2 + (d - b)**2), 0, 1)
        nearest = np.minimum(nearest, np.hypot(x - (a + u * (c - a)), y - (b + u * (d - b))))
    return 1 - ramp(width * .32, width, nearest)


def masks(pos, normal):
    # Source in Blender meters: X across the face, Y into the head, Z up.
    x, depth, h = pos.T
    x = x - .012
    side = np.abs(x)
    front = ramp(.06, .48, -normal[:, 1]) * (1 - ramp(-.061, -.020, depth))
    grain = .87 + .13 * np.sin(x * 878 + np.sin(h * 532)) * np.sin(h * 779 + depth * 44)
    # Mute: bruised half-moons underneath both eyes and powder-grey corners of the mouth.
    eye_line = 1.629 - .35 * (side - .038)
    hollow = np.exp(-((side - .044) / .037)**2 - ((h - eye_line) / .017)**2)
    mouth = np.exp(-((side - .031) / .016)**2 - ((h - 1.575) / .010)**2)
    mute = front * grain * np.maximum(.92 * hollow, .59 * mouth)

    # Screaming Inside: muted rust, overlaid with three broken capillary branches.
    # Structured lines follow one side of the jaw into the throat instead of reading as face paint.
    neckfront = ramp(-.03, .44, -normal[:, 1]) * (1 - ramp(-.032, .005, depth))
    heat = np.exp(-((x - .019) / .041)**2 - ((h - 1.532) / .045)**2)
    branches = np.maximum.reduce([
        line(x, h, [(.043, 1.579), (.054, 1.558), (.031, 1.543), (.035, 1.519),
                    (.018, 1.500), (.020, 1.472)], .006),
        .86 * line(x, h, [(.031, 1.543), (.006, 1.533), (-.004, 1.513), (-.020, 1.497)], .004),
        .72 * line(x, h, [(.054, 1.558), (.066, 1.550), (.068, 1.536)], .004)
    ])
    voice = neckfront * grain * np.maximum(.47 * heat, .94 * branches)
    return mute, voice


def bake(obj, width, height):
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers.active.data
    results = [np.zeros((height, width), dtype=np.uint8) for _ in range(2)]
    for tri in mesh.loop_triangles:
        verts = [mesh.vertices[v] for v in tri.vertices]
        points = np.array([v.co[:] for v in verts])
        if points[:, 2].max() < 1.445 or points[:, 2].min() > 1.702 or points[:, 1].min() > .005:
            continue
        normals = np.array([v.normal[:] for v in verts])
        uvs = np.array([uv[j].uv[:] for j in tri.loops]) * [width, -height] + [0, height]
        a, b, c = uvs
        ab, ac = b - a, c - a
        det = ab[0] * ac[1] - ab[1] * ac[0]
        if abs(det) < 1e-8:
            continue
        lo = np.maximum(np.floor(uvs.min(axis=0)).astype(int), [0, 0])
        hi = np.minimum(np.ceil(uvs.max(axis=0)).astype(int), [width - 1, height - 1])
        xx, yy = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        dx, dy = xx + .5 - a[0], yy + .5 - a[1]
        u = (dx * ac[1] - dy * ac[0]) / det
        v = (ab[0] * dy - ab[1] * dx) / det
        interior = (u >= 0) & (v >= 0) & (u + v <= 1)
        if not interior.any():
            continue
        weights = np.array([1 - u[interior] - v[interior], u[interior], v[interior]]).T
        iy, ix = yy[interior], xx[interior]
        for dest, mask in zip(results, masks(weights @ points, weights @ normals)):
            dest[iy, ix] = np.maximum(dest[iy, ix], np.uint8(np.clip(mask, 0, 1) * 255))
    # A few pixels of seam padding to avoid losing the marks at UV island edges.
    return [Image.fromarray(mask).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(.9))
            for mask in results]


def tint(image, mask, scales, chroma):
    base = np.asarray(image).astype(np.float32)
    alpha = np.asarray(mask).astype(np.float32)[..., None] / 255
    tinted = base * np.array(scales) + np.array(chroma)
    return Image.fromarray(np.uint8(np.round(np.clip(base + (tinted - base) * alpha, 0, 255))))


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(INTRO / "Young Man Opening Body.fbx"), use_anim=False)
    base = Image.open(INTRO / "Young Man Opening Color.png").convert("RGB")
    mute, voice = bake(bpy.data.objects["Body"], *base.size)
    bruised = tint(base, mute, (.44, .53, .69), (19, 13, 19))
    arteries = lambda img: tint(img, voice, (.50, .33, .45), (67, 13, 22))
    OUT.mkdir(parents=True, exist_ok=True)
    for name, art in (("AdamMuteSkin", bruised), ("AdamScreamSkin", arteries(base)),
                      ("AdamCombinedSkin", arteries(bruised))):
        art.save(OUT / (name + ".png"), optimize=True)

"""Bake reproducible intro-only character surfaces; Python 3 + NumPy/Pillow.

The adult face/wardrobe sources are the project's own hand-painted maps. This
pass retains their UV and identity, repainting broad-form accents and adding
material-specific microstructure rather than importing a generic face texture.
"""
from pathlib import Path
from uuid import NAMESPACE_URL, uuid5

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
GAME = ROOT / "Assets/_Game"
SOURCE = GAME / "Art/Textures/Opening"
OUTPUT = GAME / "Cinematics/Intro/ModernCast/Textures"
PI = np.pi
TAU = np.pi * 2


def output(name, pixels):
    target = OUTPUT / f"{name}.png"
    Image.fromarray(np.uint8(np.clip(pixels + .5, 0, 255))).save(target, optimize=True)
    # Copy the canonical 2K project importer version and strip its Windows override.
    meta_source = (GAME / "Cinematics/Intro/Young Man Opening Color.png.meta").read_text()
    meta = meta_source.splitlines()
    meta[1] = 'guid: ' + uuid5(NAMESPACE_URL, "family-portrait/intro-modern-texture/" + name).hex
    meta = "\n".join(meta) + "\n"
    if name.endswith("Normal") or name == "AdamSurface":
        import re
        meta = re.sub(r"(?m)^( +sRGBTexture: )\d+$", r"\g<1>0", meta)
        meta = re.sub(r"(?m)^( +overridden: )1$", r"\g<1>0", meta)
        if name == "AdamSurface":
            meta = re.sub(r"(?m)^(  alphaUsage: )0$", r"\g<1>1", meta)
        if name.endswith("Normal"):
            meta = re.sub(r"(?m)^(  textureType: )\d+$", r"\g<1>1", meta)
            meta = re.sub(r"(?m)^( +wrap[UVW]: )1$", r"\g<1>0", meta)
            meta = re.sub(r"(?m)^( +aniso: )1$", r"\g<1>8", meta)
    target.with_suffix(".png.meta").write_text("\n".join(line.rstrip() for line in meta.splitlines()) + "\n")


def coords(size):
    axis = (np.arange(size, dtype=np.float32) + .5) / size
    return np.meshgrid(axis, axis)


def bell(x, center, width):
    return np.exp(-((x - center) / width) ** 2)


def smooth_noise(size, grid, seed):
    rng = np.random.default_rng(seed)
    tiny = Image.fromarray(rng.integers(32, 224, (grid, grid), dtype=np.uint8))
    return np.asarray(tiny.resize((size, size), Image.Resampling.BICUBIC), np.float32) / 128 - 1


def source(stem, size):
    im = Image.open(SOURCE / (stem + ".png")).convert("RGB")
    # Keep recognizable paint, soften the source's speckled texels before adding
    # a millimetre-scale physically separate relief.
    im = im.filter(ImageFilter.GaussianBlur(radius=.44))
    return np.asarray(im.resize((size, size), Image.Resampling.BICUBIC), np.float32)


def skin(role, seed):
    size = 1024
    u, v = coords(size)
    base = source("Face-" + role, size)
    rng = np.random.default_rng(seed)
    pore = rng.normal(0, .61, (size, size))
    # UV wrap front is u=.5; nose and eyelids lie below mid-height in the front UV.
    cheek = bell(abs(u - .5), .082, .045) * bell(v, .59, .086)
    bridge = bell(u, .50, .025) * bell(v, .64, .06)
    under_eye = bell(abs(u - .5), .073, .027) * bell(v, .523, .024)
    forehead = bell(u,.5,.13) * bell(v,.30,.13)
    pigment = smooth_noise(size, 57, seed + 101) * (1.4 + cheek + bridge)
    base += pigment[...,None] + pore[...,None]
    base += cheek[...,None] * [4, -.4, -1.6]
    base += under_eye[...,None] * [-2.7,-3.0,.0]
    base += forehead[...,None] * [2.4,1.9,1.0]
    if role == "Father":
        jaw = bell(u,.50,.16) * bell(v,.80,.095)
        base += jaw[...,None] * (1 + smooth_noise(size, 97, seed + 41)[...,None]) * [-2.8,-1.7,-.5]
    if role == "Aunt":
        freckles = (rng.random((size, size)) > .998) * (cheek + bridge)
        freckle = np.asarray(Image.fromarray(np.uint8(np.minimum(255,freckles*210))).filter(ImageFilter.GaussianBlur(.53)),np.float32)/255
        base += freckle[...,None] * [-11,-14,-13]
    output(role+"Skin",base)


def cloth(role, seed, warp, weft):
    size = 1024
    u,v = coords(size)
    base = source("Cloth-" + role, size)
    crossover = np.cos(TAU * warp * u + .20 * np.sin(TAU * weft * v)) * np.sin(TAU * weft * v)
    knots = .6*np.cos(TAU * warp*.5*u + TAU*weft*v) + .4*np.cos(TAU * warp*u)
    fade = smooth_noise(size, 19, seed + 1) * 2.8 + smooth_noise(size, 86, seed + 2)
    base += (fade + .95*crossover + .45 * knots)[...,None]
    output(role+"Cloth",base)


def iris(role, seed, center, middle, rim):
    size = 256
    u,v = coords(size)
    xx,yy = 2*u-1,2*v-1
    r = np.sqrt(xx*xx+yy*yy)
    a = np.arctan2(yy,xx)
    # Layered radial crypts fade into a limbal ring; no painted studio catchlight.
    spokes = (.55*np.sin(35*a+8*r)+.27*np.cos(57*a-21*r)+.18*np.sin(79*a+23*r))
    spokes *= bell(r,.62,.44)
    inner = np.maximum(0,1-r/.49)**.62
    edge = np.clip((r-.72) / .28,0,1)**.7
    pigment = np.array(middle) + inner[...,None]*(np.array(center)-middle)
    pigment += edge[...,None]*(np.array(rim)-middle)
    pigment += (spokes*11+smooth_noise(size,48,seed)*2.1)[...,None]
    output(role+"Iris",pigment)


def normal(name, field, strength):
    # Texture coordinates point up; PNG rows point down.
    dx = (np.roll(field,-1,axis=1)-np.roll(field,1,axis=1))*strength
    dy = (np.roll(field,-1,axis=0)-np.roll(field,1,axis=0))*strength
    n=np.stack((-dx,dy,np.ones_like(field)),axis=-1)
    n /= np.maximum(1e-6,np.linalg.norm(n,axis=-1,keepdims=True))
    output(name,(.5+.5*n)*255)


def adam_surface():
    # Keep Adam's 2K atlas and mesh untouched; bake a conservative smoothness
    # estimate directly in the same UV. Bright warm skin islands have a slightly
    # more defined lobe than matte denim. No metal signal is written.
    source = GAME / "Cinematics/Intro/Young Man Opening Color.png"
    color = np.asarray(Image.open(source).convert("RGB"),np.float32)
    red, green, blue = color.transpose(2,0,1)
    warm=np.clip((red-blue-9)/33,0,1)*np.clip((green-53)/57,0,1)
    out=np.zeros((*red.shape,4),dtype=np.float32)
    out[:,:,3]=53+34*warm+4*np.clip((red+green+blue)/480,0,1)
    output("AdamSurface",out)


def build():
    OUTPUT.mkdir(parents=True,exist_ok=True)
    adam_surface()
    for role,seed,warp,weft in (("Mother",763,120,176),("Father",318,104,144),("Aunt",205,116,188)):
        skin(role,seed)
        cloth(role,seed,warp,weft)
    iris("Mother",763,(111,77,52),(74,59,48),(36,31,26))
    iris("Father",318,(116,105,73),(84,91,77),(40,47,37))
    iris("Aunt",205,(134,93,61),(80,65,56),(35,30,27))
    s = 256
    xx,yy = coords(s)
    normal("SkinPoreNormal", smooth_noise(s,105,761)*.92 + smooth_noise(s,51,193)*.28,.32)
    weave = np.sin(TAU*24*xx + .27*np.sin(TAU*24*yy)) * np.cos(TAU*24*yy)
    normal("CottonWeaveNormal", weave*.80 + smooth_noise(s,96,157)*.14,.42)
    ribs = np.cos(TAU*18*xx + .8*np.sin(TAU*10*yy)) + .33*np.cos(TAU*34*yy+TAU*18*xx)
    normal("KnitWeaveNormal", ribs*.75 + smooth_noise(s,98,162)*.11,.34)
    filaments = .67*np.sin(TAU*39*xx+.41*np.sin(TAU*4*yy)) + .33*np.sin(TAU*29*xx+TAU*2*yy)
    normal("HairFibreNormal",filaments,.24)


if __name__ == "__main__":
    build()

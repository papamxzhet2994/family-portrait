"""Author-owned procedural diffuse paint for the 512 px character textures."""
from pathlib import Path

import bpy
import numpy as np


SETTINGS = {
    # Material ID, sRGB ink, surface response, paint recipe.
    "Skin": ("B9927C", .88, "skin"),
    "Hands": ("B9927C", .91, "skin_plain"),
    "Lips": ("875A54", .87, "grain"),
    "Mouth": ("3B2528", .91, "grain"),
    "Lid": ("57403E", .90, "grain"),
    "Sclera": ("B7AA92", .71, None),
    "Iris": ("596358", .67, None),
    "Pupil": ("242124", .70, None),
    "Brow": ("322929", .98, None),
    "Teeth": ("BBAA8F", .83, None),
    "Jersey": ("7B7D6E", .97, "tshirt"),
    "Seams": ("626357", .98, "cotton"),
    "Denim": ("42484B", .98, "denim"),
    "Cuff": ("515452", .97, "cotton"),
    "Canvas": ("554A43", .95, "cotton"),
    "Sole": ("ABA18B", .96, "rubber"),
    "Hair": ("352E2E", .91, "hair"),
    "Fringe": ("3D3331", .91, "hair"),
    "Headphones": ("343334", .91, "rubber"),
    "Tape": ("A45A49", .95, "cotton"),
}


def srgb(code):
    return tuple(int(code[i:i + 2], 16) / 255 for i in (0, 2, 4))


def linear(value):
    return value / 12.92 if value < .04045 else ((value + .055) / 1.055) ** 2.4


def make_paint(name, base, recipe, directory):
    size = 512
    u, v = np.meshgrid(np.linspace(0, 1, size, endpoint=False, dtype=np.float32),
                       np.linspace(0, 1, size, endpoint=False, dtype=np.float32))
    random = np.random.default_rng(seed=sum(ord(c) for c in name) + 2917)
    noise = random.uniform(-1, 1, u.shape).astype(np.float32)
    wear = (.48 * np.sin(u * 39 + 2 * np.cos(v * 18)) * np.sin(v * 27 + u * 15) +
            .26 * np.sin((u + v) * 67 + np.sin(v * 45)) +
            .26 * np.cos(u * 123 + v * 97)) * .042
    strength = .022
    paint = 1 + wear
    if recipe in ("cotton", "tshirt", "denim"):
        strand = np.sin(u * 480 + v * (520 if recipe == "denim" else 45))
        weft = np.sin(v * 500 + u * 72)
        paint += .019 * strand + .014 * weft
        paint += .043 * np.sin(u * 36 + 2 * np.sin(v * 17)) * (0.20 + .80 * v)
    if recipe == "denim":
        knee = np.exp(-((v - .58) / .16) ** 2) * np.exp(-((u - .5) / .26) ** 2)
        paint += knee * .25
        stitch = (np.abs(u - .48 + .012 * np.sin(v * 21)) < .003) & (np.sin(v * 180) > -.3)
        paint = np.where(stitch, paint + .26, paint)
    if recipe == "tshirt":
        paint += .13 * np.exp(-((v - .55) / .28) ** 2) - .17 * np.exp(-((v - .11) / .13) ** 2)
    if recipe == "rubber":
        paint -= .16 * (np.sin(u * 98 + 2 * np.sin(v * 16)) > .90) * np.exp(-v * 2)
    if recipe == "hair":
        paint += .073 * np.sin(u * 260 + 2 * v + .85 * np.sin(v * 10)) + .07 * np.cos(u * 39 + v * 8)
    if recipe in ("skin", "skin_plain"):
        strength = .025
        paint += .048 * np.sin(u * 31 + v * 16)
    rgb = np.broadcast_to(np.array(base, dtype=np.float32), (size, size, 3)).copy()
    rgb *= (paint + strength * noise)[:, :, None]
    if recipe == "skin":
        # UV landmarks on the primary head loft, softened at the temples and under the eyes.
        cheeks = np.exp(-((abs(u - .5) - .107) / .062) ** 2 - ((v - .44) / .16) ** 2)
        eye_bags = np.exp(-((abs(u - .5) - .075) / .042) ** 2 - ((v - .516) / .046) ** 2)
        side_shadow = np.exp(-((abs(u - .5) - .18) / .073) ** 2 - ((v - .255) / .13) ** 2)
        rgb = rgb * (1 - .52 * eye_bags - .16 * side_shadow)[:, :, None]
        rgb += cheeks[:, :, None] * np.array([.039, .001, -.003], dtype=np.float32)
        rgb += eye_bags[:, :, None] * np.array([-.018, -.017, .011], dtype=np.float32)
        freckles = (noise > .935) * np.exp(-((abs(u - .5) - .08) / .070) ** 2 - ((v - .469) / .071) ** 2)
        rgb -= freckles[:, :, None] * np.array([.032, .046, .046], dtype=np.float32)
    if recipe == "tshirt":
        # An original cassette diagram, rubbed off across the ribs and hem.
        x, y = (u - .5) / .108, (v - .51) / .108
        edge = np.maximum(abs(x), abs(y) * 1.19)
        border = (edge < 1) & (edge > .91)
        hubs = np.zeros_like(u, dtype=bool)
        for cx in (-.43, .43):
            hub = np.sqrt((x - cx) ** 2 + (y - .04) ** 2)
            hubs |= (hub < .24) & (hub > .134)
        torn = (abs(y + .44 - .16 * np.sin(x * 11)) < .046) & (abs(x) < .75)
        ink = (border | hubs | torn) & (noise + wear * 5 > -.69)
        rust = (.35 * np.sin(x * 11 + y * 4) + .4 * np.sin(y * 6 + x) > .27)
        tint = np.where(rust[:, :, None], [.39, .29, .25], [.67, .64, .50])
        rgb = np.where(ink[:, :, None], .68 * tint + .32 * rgb, rgb)
    rgba = np.concatenate((np.clip(rgb, 0, 1), np.ones((size, size, 1), dtype=np.float32)), axis=2)
    path = Path(directory) / f"Hero_{name}.png"
    image = bpy.data.images.new(f"Hero_{name}", width=size, height=size)
    image.colorspace_settings.name = "sRGB"
    image.pixels.foreach_set(rgba.astype(np.float32).reshape(-1))
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    image.pack()
    return image


def build_materials(directory):
    materials = {}
    for name, (value, roughness, recipe) in SETTINGS.items():
        color = srgb(value)
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        mat.diffuse_color = (*map(linear, color), 1)
        shader = mat.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value = mat.diffuse_color
        shader.inputs["Roughness"].default_value = roughness
        shader.inputs["Specular IOR Level"].default_value = .24
        if recipe:
            node = mat.node_tree.nodes.new("ShaderNodeTexImage")
            node.name = "Character diffuse"
            node.image = make_paint(name, color, recipe, directory)
            node.location = (-350, 240)
            mat.node_tree.links.new(node.outputs["Color"], shader.inputs["Base Color"])
        materials[name] = mat
    return materials

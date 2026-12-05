"""Paint repeatable two-metre floor modules without external textures."""
from math import pi
from pathlib import Path
from random import Random

import bpy
import numpy as np


def paint():
    target = Path(__file__).resolve().parents[3] / "Assets/_Game/Art/Environment/Stage04/Textures"
    target.mkdir(exist_ok=True)
    pixels = 256
    coords = np.arange(pixels, dtype=np.float32) / pixels
    x, y = np.meshgrid(coords, coords)
    rng = Random(4420)
    grain = np.array([rng.gauss(0, .013) for _ in range(pixels * pixels)]).reshape(x.shape)
    wear = (.016 * np.sin(2 * pi * (x * 3 - y * 2)) + .013 * np.cos(2 * pi * (x * 11 + y * 3))
            + .011 * np.sin(2 * pi * (x + y * 6)) + grain)
    stains = ((.24, .69, .06, .048, .11), (.52, .31, .06, .11, .13),
              (.67, .84, .09, .064, .071), (.84, .13, .057, .082, .09))
    for cx, cy, dx, dy, dark in stains:
        wear -= dark * .67 * np.exp(-((x - cx) / dx) ** 2 - ((y - cy) / dy) ** 2)

    def tile(frequency, a, b, mortar, shape="square"):
        columns, rows = frequency if isinstance(frequency, tuple) else (frequency, frequency)
        u, v = x * columns, y * rows
        if shape == "offset":
            u += (np.floor(v) % 2) * .5
        uu, vv = u % 1, v % 1
        seam = np.minimum(np.minimum(uu, 1 - uu), np.minimum(vv, 1 - vv))
        second = (np.floor(u) + np.floor(v)) % 2 == 0
        base = np.where(second[..., None], a, b)
        base = np.where((seam < .022)[..., None], mortar, base)
        light = (wear + np.where(seam < .064, np.maximum(0, .037 - seam), 0))[..., None]
        return base + light

    def floor(name, rgb):
        image = bpy.data.images.new(name, width=pixels, height=pixels, alpha=False)
        rgba = np.concatenate((np.clip(rgb, .016, .96), np.ones((*x.shape, 1))), axis=-1)
        image.pixels.foreach_set(np.asarray(rgba, dtype=np.float32).reshape(-1))
        image.filepath_raw = str(target / (name + ".png"))
        image.file_format = "PNG"
        image.save()

    floor("HallLinoleum", tile(6, (.43, .39, .29), (.25, .31, .26), (.19, .20, .15)))
    floor("WashroomTile", tile(8, (.33, .45, .43), (.28, .36, .34), (.16, .21, .19), "offset"))
    floor("ColdConcrete", np.array((.36, .41, .40)) + (wear * 1.21)[..., None])
    floor("BedroomParquet", tile((3, 8), (.46, .32, .27), (.52, .37, .30), (.32, .23, .18), "offset")
          + (.022 * np.sin(2 * pi * (y * 52 + .8 * np.cos(2 * pi * x * 2))))[..., None])
    floor("MutedMosaic", tile(8, (.39, .35, .43), (.46, .40, .43), (.25, .24, .29))
          + (.025 * np.cos(2 * pi * x * 16) * np.sin(2 * pi * y * 16))[..., None])


if __name__ == "__main__":
    paint()


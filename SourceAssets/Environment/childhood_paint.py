"""Paint the original low-resolution surfaces for CHILDHOOD. Requires Pillow."""
from math import cos, sin
from pathlib import Path
from random import Random
import argparse

from PIL import Image, ImageChops, ImageDraw, ImageFilter


SURFACES = (
    "Pine", "Oak", "Edge", "Wainscot", "Plaster", "Concrete", "Rust", "Black",
    "Sage", "Bedspread", "Pillow", "Curtain", "Rug", "BrownCloth", "Glass", "Paper",
    "Cardboard", "Tape", "Ivory", "Bakelite", "Speaker", "Maroon", "BlueToy", "Brass",
    "FamilyA", "FamilyB", "DrawingA", "DrawingB", "Poster", "Book", "Clock", "Damp",
    "Mattress", "YellowToy", "GreenToy", "Grate", "DarkOak", "Lamp", "ScreenRim", "Lining",
)

PALETTES = (
    (124, 92, 63), (93, 65, 48), (129, 111, 77), (81, 103, 87),
    (150, 131, 101), (94, 99, 99), (105, 78, 64), (47, 45, 42),
    (119, 133, 111), (103, 115, 123), (169, 150, 123), (116, 135, 125),
    (101, 57, 55), (93, 74, 58), (76, 110, 110), (164, 146, 111),
    (145, 114, 76), (166, 142, 96), (163, 153, 117), (63, 54, 51),
    (55, 55, 52), (122, 62, 53), (89, 118, 134), (157, 125, 68),
    (138, 116, 86), (157, 133, 101), (182, 162, 124), (168, 152, 116),
    (120, 115, 104), (134, 97, 74), (155, 140, 113), (119, 114, 88),
    (142, 122, 101), (162, 121, 61), (102, 130, 102), (60, 71, 72),
    (68, 51, 42), (191, 157, 91), (55, 68, 65), (71, 71, 63),
)


def shade(rgb, amount):
    return tuple(max(0, min(255, int(value + amount))) for value in rgb)


def aged(size, rgb, rng, detail=8):
    """Blend broad fading and paper grain with deliberate wear applied later."""
    width, height = size
    field = Image.new("L", (max(3, width // 30), max(3, height // 30)))
    field.putdata([rng.randrange(41, 214) for _ in range(field.width * field.height)])
    field = field.resize(size, Image.Resampling.BICUBIC)
    colors = [shade(rgb, (value - 128) * .21 + rng.gauss(0, detail * .30)) for value in field.getdata()]
    image = Image.new("RGB", size)
    image.putdata(colors)
    return image


def scratch(draw, rgb, rng, size, count=35, vertical=False):
    w, h = size
    for _ in range(count):
        x, y = rng.randrange(w), rng.randrange(h)
        length = rng.randrange(3, max(5, (h if vertical else w) // 6))
        end = (x + rng.choice((-1, 0, 1)), y + length) if vertical else (x + length, y + rng.choice((-1, 0, 1)))
        draw.line(((x, y), end), fill=shade(rgb, rng.choice((-21, -11, 12, 21))))


def portrait(draw, variant, w, h):
    paper = (161, 130, 96) if variant else (149, 123, 92)
    draw.rectangle((0, 0, w - 1, h - 1), fill=shade(paper, 28))
    draw.rectangle((7, 7, w - 8, h - 13), fill=paper)
    draw.rectangle((12, 14, w - 13, h - 22), outline=shade(paper, -25), width=1)
    people = [(28, 54, 10), (53, 40, 13), (82, 47, 11), (68, 73, 8)] if variant else [(31, 48, 12), (79, 45, 13), (55, 73, 9)]
    for n, (x, y, radius) in enumerate(people):
        jacket = shade((88, 85, 72), n * 9)
        draw.polygon(((x - radius * 2, 96), (x - radius * 1.65, y + radius + 7),
                      (x, y + radius - 1), (x + radius * 1.75, y + radius + 5), (x + radius * 2, 96)), fill=jacket)
        draw.ellipse((x - radius, y - radius, x + radius, y + radius), fill=shade(paper, 35))
        draw.pieslice((x - radius - 1, y - radius - 3, x + radius + 1, y + radius + 1), 171, 356,
                      fill=shade((78, 68, 58), n * 4))
        draw.point((x - 3, y + 1), fill=(97, 80, 68))
        draw.point((x + 3, y + 1), fill=(97, 80, 68))
    draw.line(((79, 12), (72, 30), (77, 42)), fill=shade(paper, 31))


def drawing(draw, variant):
    if variant:
        draw.line([(22, 75), (20, 45), (54, 22), (93, 49), (95, 78), (22, 75)], fill=(108, 66, 64), width=4)
        draw.rectangle((34, 50, 49, 64), outline=(79, 99, 105), width=3)
        draw.rectangle((63, 53, 76, 78), outline=(87, 95, 72), width=3)
        draw.line([(9, 94), (34, 87), (65, 98), (96, 93), (108, 86)], fill=(96, 112, 80), width=4)
        draw.ellipse((83, 18, 106, 40), outline=(154, 111, 62), width=3)
    else:
        for x, y, scale, color in [(26, 42, .90, (89, 107, 104)), (60, 29, 1.10, (117, 70, 63)),
                                    (88, 52, .69, (110, 100, 68))]:
            draw.ellipse((x - 8 * scale, y - 10 * scale, x + 8 * scale, y + 8 * scale), outline=color, width=3)
            draw.line([(x, y + 8 * scale), (x, y + 32 * scale), (x - 10 * scale, y + 49 * scale)], fill=color, width=3)
            draw.line([(x + 11 * scale, y + 47 * scale), (x, y + 31 * scale), (x - 13 * scale, y + 19 * scale)], fill=color, width=3)
            draw.line([(x, y + 23 * scale), (x + 13 * scale, y + 16 * scale)], fill=color, width=3)
        draw.line([(7, 99), (48, 95), (67, 101), (108, 96)], fill=(122, 108, 76), width=3)


def tile(name, rgb, rng):
    w = h = 112
    image = aged((w, h), rgb, rng, 7)
    draw = ImageDraw.Draw(image)
    if name in {"Pine", "Oak", "DarkOak", "Edge", "Cardboard", "Wainscot"}:
        for y in range(2, 112, 3):
            xc = rng.uniform(.03, .14)
            draw.line([(x, y + 1.1 * sin(x * xc + y) + .4 * cos(x * .16)) for x in range(112)], fill=shade(rgb, rng.randint(-16, 11)))
        if name == "Wainscot":
            for x in range(0, 114, 28):
                draw.rectangle((x, 0, x + 1, 111), fill=shade(rgb, -22))
                draw.line((x + 2, 1, x + 2, 110), fill=shade(rgb, 9))
        if name == "Cardboard":
            draw.rectangle((55, 0, 65, 111), fill=shade(rgb, 17))
            draw.line((61, 0, 60, 111), fill=shade(rgb, -15))
    elif name in {"Bedspread", "Mattress", "Pillow", "Curtain", "BrownCloth", "Rug", "Lining"}:
        for y in range(0, 112, 3):
            draw.line((0, y, 111, y), fill=shade(rgb, rng.randrange(-8, 6)))
        if name == "Bedspread":
            for x in (11, 15, 44, 75, 96):
                for size, tone in [(7, -13), (2, 16)]:
                    draw.line((x, 0, x, 111), fill=shade(rgb, tone), width=size)
            for y in (16, 51, 81):
                draw.line((0, y, 111, y), fill=shade(rgb, -13), width=2)
        if name == "Curtain":
            for x in range(0, 112, 14):
                draw.rectangle((x, 0, x + 5, 111), fill=shade(rgb, -15))
                draw.line((x + 7, 0, x + 7, 111), fill=shade(rgb, 14))
        if name == "Rug":
            for inset, tint, width in [(4, -26, 4), (9, 27, 4), (15, -12, 3), (19, 16, 1)]:
                draw.rectangle((inset, inset, 111 - inset, 111 - inset), outline=shade(rgb, tint), width=width)
            for x in (32, 55, 78):
                for y in (31, 55, 79):
                    draw.polygon(((x, y - 8), (x + 9, y), (x, y + 8), (x - 9, y)), outline=shade(rgb, 18))
        if name in {"Pillow", "Mattress"}:
            draw.rectangle((6, 6, 105, 105), outline=shade(rgb, -14), width=1)
            for x, y, r in [(40, 65, 14), (80, 44, 18)]:
                draw.ellipse((x - r, y - r / 3, x + r, y + r / 3), fill=shade(rgb, -12))
    elif name in {"FamilyA", "FamilyB"}:
        portrait(draw, name == "FamilyB", w, h)
    elif name in {"DrawingA", "DrawingB"}:
        drawing(draw, name == "DrawingB")
    elif name == "Poster":
        draw.rectangle((0, 0, 111, 111), fill=(100, 109, 105))
        draw.polygon([(14, 84), (47, 31), (59, 51), (75, 34), (102, 84)], fill=(67, 76, 78))
        draw.ellipse((56, 14, 73, 31), fill=(169, 135, 90))
        for y in (91, 94, 102):
            draw.line((18, y, 89 - (y % 10), y), fill=(168, 151, 119), width=2)
    elif name == "Clock":
        draw.ellipse((9, 9, 103, 103), outline=shade(rgb, -25), width=3)
        for i in range(12):
            angle = i * 6.283185 / 12
            draw.line((56 + 38 * sin(angle), 56 - 38 * cos(angle), 56 + 43 * sin(angle), 56 - 43 * cos(angle)),
                      fill=(76, 66, 55), width=2)
        draw.line((56, 56, 74, 34), fill=(64, 55, 45), width=4)
        draw.line((56, 56, 44, 42), fill=(64, 55, 45), width=4)
    elif name in {"Speaker", "Grate"}:
        for x in range(3, 110, 7):
            for y in range(3, 110, 7):
                draw.ellipse((x, y, x + 4, y + 4), fill=shade(rgb, -21))
    elif name == "Glass":
        draw.polygon([(3, 89), (91, 5), (111, 5), (19, 102)], fill=shade(rgb, 11))
        draw.line([(99, 0), (91, 23), (94, 27), (84, 37), (61, 38), (52, 48)], fill=shade(rgb, -25), width=2)
    elif name == "Book":
        draw.rectangle((11, 9, 101, 103), outline=shade(rgb, 23), width=3)
        draw.line((33, 36, 76, 36), fill=shade(rgb, 31), width=3)
        draw.line((41, 44, 67, 44), fill=shade(rgb, 20), width=2)
    else:
        scratch(draw, rgb, rng, (w, h), 42)
    # Edge wear and isolated dirt rather than an even noise overlay.
    for _ in range(49):
        x, y = rng.randrange(w), rng.randrange(h)
        current = image.getpixel((x, y))
        draw.line((x, y, min(w - 1, x + rng.randint(1, 5)), y), fill=shade(current, rng.choice((-22, -11, 10))))
    return image


def atlas(folder, rng):
    image = Image.new("RGB", (1024, 1024), (76, 68, 57))
    for i, (name, rgb) in enumerate(zip(SURFACES, PALETTES, strict=True)):
        inset = tile(name, rgb, rng)
        x, y = (i % 8) * 128, (7 - i // 8) * 128
        image.paste(inset, (x + 8, y + 8))
        for src, dest, dims in [((0, 0, 112, 1), (x + 8, y), (112, 8)),
                                ((0, 111, 112, 112), (x + 8, y + 120), (112, 8)),
                                ((0, 0, 1, 112), (x, y + 8), (8, 112)),
                                ((111, 0, 112, 112), (x + 120, y + 8), (8, 112))]:
            image.paste(inset.crop(src).resize(dims), dest)
    image.save(folder / "Household.png")


def floor(folder, rng):
    image = Image.new("RGB", (512, 512))
    for i in range(9):
        x = i * 57
        grain = (119, 91, 66)
        base = shade(grain, rng.randint(-19, 13))
        board = aged((57, 512), base, rng, 7)
        draw = ImageDraw.Draw(board)
        gasket = rng.randrange(52, 421)
        draw.line((0, gasket, 57, gasket), fill=shade(base, -49), width=3)
        draw.line((0, gasket + 3, 57, gasket + 3), fill=shade(base, 19))
        for stripe in range(57):
            color = shade(base, rng.randint(-23, 16))
            draw.line([(stripe + 1.7 * sin(y * .014 + stripe * .3), y) for y in range(0, 514, 4)], fill=color)
        draw.line((0, 0, 0, 511), fill=shade(base, -45), width=2)
        draw.line((2, 0, 2, 511), fill=shade(base, 17))
        draw.line((0, gasket, 57, gasket), fill=shade(base, -43), width=3)
        for n in (7, 47):
            draw.ellipse((n, gasket - 8, n + 4, gasket - 4), fill=shade(base, -38))
        scratch(draw, base, rng, board.size, 40, True)
        image.paste(board, (x, 0))
    image.save(folder / "Floorboards.png")


def wallpaper(folder, rng):
    image = aged((512, 512), (164, 142, 111), rng, 8)
    draw = ImageDraw.Draw(image)
    for x in range(0, 512, 128):
        draw.rectangle((x + 46, 0, x + 83, 511), fill=(151, 128, 99))
        for k in (42, 44, 84, 86):
            draw.line((x + k, 0, x + k, 511), fill=(143, 121, 93))
        for y in range(37 + (x // 128 % 2) * 32, 512, 64):
            cx = x + 65
            points = [(cx, y - 16), (cx + 15, y), (cx, y + 16), (cx - 15, y), (cx, y - 16)]
            draw.line(points, fill=(116, 111, 91), width=2)
            draw.ellipse((cx - 5, y - 4, cx + 5, y + 4), outline=(123, 100, 84), width=2)
    stains = Image.new("L", image.size)
    mark = ImageDraw.Draw(stains)
    for box, alpha in [((289, -36, 530, 190), 82), ((92, 227, 188, 395), 38), ((4, 412, 143, 533), 46)]:
        mark.ellipse(box, fill=alpha)
    image = Image.composite(Image.new("RGB", image.size, (85, 89, 63)), image, stains.filter(ImageFilter.GaussianBlur(28)))
    draw = ImageDraw.Draw(image)
    for x, y in [(46, 102), (431, 389), (301, 261), (182, 486)]:
        trace = [(x, y), (x + 3, y + 10), (x - 4, y + 21), (x + 7, y + 40), (x + 5, y + 55)]
        draw.line(trace, fill=(111, 94, 77), width=2)
        draw.line([(a + 2, b) for a, b in trace], fill=(176, 154, 122))
    for _ in range(700):
        x, y = rng.randrange(512), rng.randrange(512)
        draw.point((x, y), fill=shade(image.getpixel((x, y)), rng.choice((-13, -7, 12))))
    image.save(folder / "Wallpaper.png")


def signals(folder, rng):
    screen = Image.new("RGB", (256, 256))
    draw = ImageDraw.Draw(screen)
    for y in range(256):
        scan = 14 * sin(y * .092) + 10 * sin(y * .27) + (13 if y % 4 == 2 else -5)
        for x in range(256):
            edge = max(0, 13 - ((x - 128) ** 2 + (y - 128) ** 2) * .0007)
            tone = rng.gauss(0, 9) + scan + edge
            draw.point((x, y), fill=shade((51, 79, 76), tone))
    draw.line((0, 96, 255, 96), fill=(136, 154, 142), width=2)
    draw.line((0, 173, 255, 173), fill=(21, 43, 45), width=4)
    screen.save(folder / "Television.png")
    dust = Image.new("RGBA", (32, 32))
    brush = ImageDraw.Draw(dust)
    for y in range(32):
        for x in range(32):
            radius = ((x - 15.5) ** 2 + (y - 15.5) ** 2) ** .5 / 15.5
            alpha = int(max(0, 1 - radius) ** 1.8 * 205)
            brush.point((x, y), fill=(255, 235, 193, alpha))
    dust.save(folder / "Dust.png")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    args = parser.parse_args()
    folder = args.root / "Assets/_Game/Art/Environment/Childhood/Textures"
    folder.mkdir(parents=True, exist_ok=True)
    rng = Random(124437)
    atlas(folder, rng)
    floor(folder, rng)
    wallpaper(folder, rng)
    signals(folder, rng)


if __name__ == "__main__":
    main()

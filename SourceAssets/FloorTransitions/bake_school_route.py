"""Bake the handwritten route overlay for the CHILDHOOD II → SCHOOL I handoff."""
from pathlib import Path
import math
import random
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
RESULT = ROOT / "Assets/_Game/Floors/ChildhoodII/Resources/FloorTransitions/InterludeRouteSchool.png"
W, H, S = 432, 85, 3
rng = random.Random(6031)
paper = Image.new("RGBA", (W * S, H * S))
draw = ImageDraw.Draw(paper)
old, next_, faint = (176, 156, 125, 232), (192, 212, 199, 255), (145, 133, 111, 178)


def ink(points, color, width=1.6):
    xy = [(round(x * S), round(y * S)) for x, y in points]
    draw.line(xy, fill=color, width=round(width * S), joint="curve")


def fill(points, color):
    draw.polygon([(round(x * S), round(y * S)) for x, y in points], fill=color)


def rule(x, end, on):
    for i in range(math.ceil((end - x - 6) / 8)):
        a = x + 8 * i
        b = min(a + rng.uniform(4.0, 5.8), end - 6)
        y = 41 + rng.uniform(-0.9, 0.9)
        ink([(a, y), (b, y + rng.uniform(-0.7, 0.7))], faint, 0.9)
    ink([(end - 7, 35), (end, 41), (end - 7, 47)], next_ if on else old, 1.3)


def tile(x, n, done):
    contour = [(x - 19, 20), (x + 19, 21), (x + 18, 54),
               (x - 20, 53), (x - 19, 20)]
    fill(contour, (65, 53, 44, 225) if done else (39, 50, 47, 237))
    ink(contour, old if done else next_, 1.45)
    ink([(x - 17, 22), (x - 17, 49), (x + 16, 51)], (150, 139, 120, 73), 0.75)
    for i in range(13):
        y = rng.uniform(24, 50)
        a = x + rng.uniform(-16, 14)
        ink([(a, y), (min(a + rng.uniform(1, 5), x + 16), y + 0.35)],
            (204, 194, 169, rng.randint(8, 24)), .65)
    if done:
        ink([(x - 8, 40), (x - 2, 46), (x + 8, 33)], old)
    else:
        # A low lintel, four panes and a set of steps read as a school rather than a house.
        ink([(x - 12, 35), (x, 28), (x + 12, 35)], next_, 1.12)
        ink([(x - 10, 35), (x - 10, 47), (x + 10, 47), (x + 10, 35)], next_, 1.08)
        ink([(x - 3, 46), (x - 3, 38), (x + 3, 38), (x + 3, 46)], next_, 1.02)
        ink([(x - 7, 38), (x - 7, 41)], next_, 1.3)
        ink([(x + 7, 38), (x + 7, 41)], next_, 1.3)
        ink([(x - 5, 50), (x + 6, 50)], next_, 0.8)
        fill([(x, 8), (x + 3.1, 11), (x, 13.8), (x - 2.8, 11)], next_)
    for j in range(n):
        xx = x + (j - (n - 1) * .5) * 4.0
        ink([(xx + rng.uniform(-.75, .75), 62), (xx + .25, 70)],
            old if done else next_, .92)


rule(136, 186, False)
rule(236, 286, True)
tile(109, 1, True)
tile(209, 2, True)
tile(309, 3, False)
paper.resize((W, H), Image.Resampling.LANCZOS).save(RESULT, optimize=True)

"""Renders the Chinese models with the tools of `../preview.py`, on the plain of the Yellow River.

`bun run blender -b --factory-startup -P art/buildings/china/preview.py -- farm-home outside open near inside stages`. The
view `street` shows all of them. `draft` makes small pictures fast.
"""

import math
import random
import sys
from pathlib import Path

import bpy

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent), str(HERE)]  # the tools have the name of this file, so their folder comes first
sys.dont_write_bytecode = True
words = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
sys.argv = sys.argv[:1]  # the tools read the same words and would draw too

import preview as tools  # noqa: E402
from kit import bake  # noqa: E402
from kit.mesh import Part  # noqa: E402
from kit.model import add_object, painted_material  # noqa: E402
from shared import palette as p, plants  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")
# The town: name, x, y, turn. Streets of the Han are straight and look to the south.
STREET = [
    ("mountain-shrine", 1.0, 16.5, 0),
    ("courtyard-house", -18.5, 14.6, 0),
    ("steam-kitchen", 17.6, 9.6, 0),
    ("farm-home", 32.5, 11.4, 0),
    ("silkworm-house", -24.5, -8.4, 180),
    ("well", -12.6, -5.4, 180),
    ("granary", -1.6, -7.6, 180),
    ("paper-workshop", 13.4, -8.6, 180),
    ("farm-home", 28.6, -8.4, 180),
]
TREES = [(-32, 21, 1.7), (-31, 9, 1.5), (-8, 27, 1.8), (10.5, 23, 1.6), (22, 20, 1.7), (42, 14, 1.7), (40, -6, 1.6), (5.6, -14.8, 1.0), (-16.6, -14.2, 1.0), (-36, -9, 1.6), (-26, 29, 1.8), (33, 24, 1.8), (0, 33, 1.9), (-46, 16, 1.8), (-13, 34, 1.7), (20, 32, 1.8), (48, 25, 1.8), (-41, 30, 1.9)]
PATH = 4.4  # the width of the street

plain = tools.scene


def scene():
    s = plain()
    s.collection.objects["Ground"].data.materials[0] = tools.material("Loess", (0.62, 0.64, 0.38))
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene


def people(places):
    for i, (x, y) in enumerate(places):
        tools.person(x, y, tunic=p.CLOTH[i % len(p.CLOTH)])


def tree(part, x, y, scale):
    """An elm with a wide crown."""
    with part.placed(x, y, 0, scale=scale):
        part.lathe(0, 0, 0, [(0.34, 0), (0.2, 0.3), (0.16, 2.0)], p.BARK, sides=7)
        for k in range(7):
            a, d = k * 1.05, 1.05 if k else 0
            part.lump(math.cos(a) * d, math.sin(a) * d, 1.7 + (k % 2) * 0.35 + (0.7 if k == 0 else 0), (1.9, 1.9, 1.15), p.LEAF, sides=8, rough=0.15, vary=0.05)


def land():
    """Meadows, a straight street of beaten earth, square fields and rows of mulberry trees."""
    part = Part(random.Random(11))
    r, step, count = part.rng, 2.4, 30
    at = {(i, j): (i * step + r.uniform(-0.6, 0.6), j * step + r.uniform(-0.6, 0.6), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(p.GRASS, 0.02))
    for k in range(-24, 24):
        for lane in range(2):
            y = 1.6 - PATH / 2 + lane * PATH / 2
            part.face([(k * 2.5, y, 0.012), (k * 2.5 + 2.5, y, 0.012), (k * 2.5 + 2.5, y + PATH / 2, 0.012), (k * 2.5, y + PATH / 2, 0.012)], part.pick(p.GROUND, 0.025))
    for x0, y0, wide, rows, tone in ((-34, -31, 20, 12, p.MILLET), (-11, -31, 20, 12, p.LEAF), (12, -31, 24, 12, p.MILLET)):
        part.face([(x0 - 0.6, y0 - 0.8, 0.014), (x0 + wide + 0.6, y0 - 0.8, 0.014), (x0 + wide + 0.6, y0 + rows * 0.95, 0.014), (x0 - 0.6, y0 + rows * 0.95, 0.014)], p.EARTH_FOOT)
        for k in range(rows):
            part.box(x0 + wide / 2, y0 + k * 0.95, 0, wide, 0.5, 0.4, tone, bevel=0.0, jitter=0.06)
    for k in range(18):
        plants.mulberry(part, -33 + k * 4.0, -17.6 + (k % 2) * 0.3, 0, 1.15, seed=k)
    for x, y, scale in TREES:
        tree(part, x, y, scale)
    shape = bake.tree_of([part])
    bake.paint(part, shape, shape)
    add_object("Scenery", part, painted_material())


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, x, y, turn in STREET:
        if (tools.MODELS / "china" / f"{name}.glb").exists():
            tools.load(f"china/{name}", x, y, turn)
    land()
    people([(-2, 2.4), (-0.9, 1.8), (6, 1.0), (-9.5, 2.4), (12, 2.9), (13, 2.3), (-22, 1.6), (24, 2.2), (-12.4, -1.2), (-18.4, 3.2), (-28, 1.2), (1.2, 9.4), (0.4, 10.4), (30, 0.8), (36, 2.6), (-18.4, 9.8), (-5, 0.4), (19, 0.9)])
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(54), 0, math.radians(-50))
    sun.data.color, sun.data.energy = (1.0, 0.84, 0.64), 3.5
    tools.camera((2.0, 2.5, 0), 90, side=-12, up=37, lens=42)
    tools.render("china/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    tools.camera((-4.0, 2.4, 2.9), 24, side=-83, up=1.5, lens=22)
    tools.render("china/street-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"china/{item}", view)
if "street" in views:
    street()

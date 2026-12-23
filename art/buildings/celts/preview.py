"""Renders the Celtic models with the tools of `../preview.py`, on the green land of Gaul.

`bun run blender -b --factory-startup -P art/buildings/celts/preview.py -- house outside open near inside stages`. The view
`street` shows all of them. `draft` makes small pictures fast.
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
from shared import palette as p, walls  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")
# The town: name, x, y, turn. The path bends between the courts, because no street of the Celts is straight here.
STREET = [
    ("hall", -14.5, 14.8, 4),
    ("sanctuary", 9.5, 16.8, -5),
    ("granary", 27.5, 11.5, -16),
    ("house", -27.5, -6.5, 158),
    ("smithy", -15, -8.4, 10),
    ("well", -4.2, -5.0, 4),
    ("weaver", 6.0, -8.6, -8),
    ("salt-works", 21.0, -7.0, 6),
    ("house", -31, 9.5, 24),
]
LOWER = [(-62, -20), (-34, -16.5), (-16, -16.2), (-4, -14.6), (8, -17.2), (22, -14.6), (40, -9), (54, 1)]
PATH = [(-60, -5), (-34, 0.6), (-24, 2.0), (-12, 1.6), (0, 1.4), (10, 2.6), (20, 3.4), (30, 1.2), (44, 3), (62, 0)]
TREES = [(-38, 14, 1.5), (-27, 22, 1.7), (-37, -9, 1.4), (-24, -17.5, 1.3), (-2.6, 27, 1.7), (-3, 11.5, 1.1), (22, 24, 1.6), (36, 17, 1.5), (34, -12, 1.5), (13.2, -10, 1.1), (-9.2, -12.4, 0.9), (-14, 31, 1.8), (12, 33, 1.7), (31, 29, 1.8), (43, 9, 1.6), (-46, 3, 1.6), (-45, 24, 1.8), (0, 38, 1.8), (-29, 34, 1.7), (46, 26, 1.8)]

plain = tools.scene


def scene():
    s = plain()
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
    with part.placed(x, y, 0, scale=scale):
        part.lathe(0, 0, 0, [(0.4, 0), (0.24, 0.3), (0.18, 2.0)], p.BARK, sides=7)
        for k in range(6):
            a, d = k * 1.26, 0.95 if k else 0
            part.lump(math.cos(a) * d, math.sin(a) * d, 1.5 + (k % 2) * 0.55 + (1.0 if k == 0 else 0), (2.1, 2.1, 1.7), p.LEAF, sides=8, rough=0.15, vary=0.05)


def _path(part, line, z):
    for n, (a, b) in enumerate(zip(line, line[1:])):
        wide = [1.7 + 0.25 * math.sin(k * 0.8) for k in (n, n + 1)]
        ways = [(line[min(k + 1, len(line) - 1)] - line[max(k - 1, 0)]).normalized() for k in (n, n + 1)]
        (ax, ay), (bx, by) = [(-w.y * h, w.x * h) for w, h in zip(ways, wide)]
        part.face([(a.x - ax, a.y - ay, z), (b.x - bx, b.y - by, z), (b.x + bx, b.y + by, z), (a.x + ax, a.y + ay, z)], part.pick(p.EARTH, 0.025))


def land():
    """Meadows, a path that bends, fields behind woven fences, and oaks."""
    part = Part(random.Random(11))
    r, step, count = part.rng, 2.4, 30
    at = {(i, j): (i * step + r.uniform(-0.6, 0.6), j * step + r.uniform(-0.6, 0.6), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(p.GRASS, 0.02))
    for points in (PATH, LOWER):
        _path(part, tools.spline(points, 1.5), 0.012 if points is PATH else 0.018)
    for x0, y0, wide, rows in ((-30, -31, 24, 10), (0, -32, 26, 10)):
        for k in range(rows):
            part.box(x0 + wide / 2, y0 + k * 0.9, 0, wide, 0.55, 0.42, p.GRAIN if x0 < -5 else p.LEAF, bevel=0.0, jitter=0.06)
        walls.fence(part, [(x0 - 0.8, y0 - 1.0), (x0 - 0.8, y0 + rows * 0.9 + 0.3), (x0 + wide + 0.8, y0 + rows * 0.9 + 0.3), (x0 + wide + 0.8, y0 - 1.0)], 0.9, bay=1.3, row=0.22)
    for x, y, scale in TREES:
        tree(part, x, y, scale)
    shape = bake.tree_of([part])
    bake.paint(part, shape, shape)
    add_object("Scenery", part, painted_material())


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, x, y, turn in STREET:
        if (tools.MODELS / "celts" / f"{name}.glb").exists():
            tools.load(f"celts/{name}", x, y, turn)
    land()
    people([(-2, 2.2), (-1, 1.4), (6, 1.8), (-9.5, 2.2), (13, 3.4), (18.5, 2.6), (-22, 1.4), (24, 3.2), (3.4, -1.4), (-14.8, 4.6), (-26, 2.8), (9.5, 7.0), (10.6, 6.4), (30, 2.0), (-14, 7.5), (-12, -13.6), (5, -14.8), (18, -13)])
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(56), 0, math.radians(-54))
    sun.data.color, sun.data.energy = (1.0, 0.82, 0.60), 3.6
    tools.camera((0.0, 3.0, 0), 90, side=-10, up=36, lens=42)
    tools.render("celts/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    tools.camera((-4.0, 4.2, 2.6), 22, side=-80, up=2, lens=22)
    tools.render("celts/street-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"celts/{item}", view)
if "street" in views:
    street()

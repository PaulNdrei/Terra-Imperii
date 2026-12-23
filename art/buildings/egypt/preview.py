"""Renders the Egyptian models with the tools of `../preview.py`, on the ground of Egypt.

`bun run blender -b --factory-startup -P art/buildings/egypt/preview.py -- house outside open near inside stages`. The view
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
from shared import palette as e, plants  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")
# The street: name, x, y, turn. The road goes along x, and the river lies in front.
STREET = [
    ("temple", 1.5, 16.5, 0),
    ("court-house", -16.5, 14, 0),
    ("granary", 17.5, 12, 0),
    ("house", -6.6, -6.5, 180),
    ("bakery", 25, -7.5, 180),
    ("market", 4.6, -6.5, 180),
    ("papyrus-workshop", 14.8, -8.0, 180),
    ("well", -16.5, -7.5, 170),
]
PALMS = [(-26.5, 8, 5.2), (-26, 20, 6), (-6.6, 9, 5), (-7.4, 24, 6), (10.3, 9.0, 5.2), (10.8, 25, 6.3), (27, 7, 5), (27.5, 18, 6), (-0.3, -12.4, 5), (-11.6, -13.0, 5.6), (-23, -9, 5), (31, -3, 5.4), (20, 26, 6), (-18, 29, 6.4), (33, 14, 5.8), (-33, 14, 6)]

plain = tools.scene


def scene():
    s = plain()
    s.collection.objects["Ground"].data.materials[0] = tools.material("Sand", (0.82, 0.73, 0.55))
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene


def people(places):
    for i, (x, y) in enumerate(places):
        tools.person(x, y, tunic=[(0.95, 0.92, 0.84), (0.93, 0.88, 0.76), (0.95, 0.92, 0.84), (0.55, 0.70, 0.80)][i % 4])


def land():
    """Sand, green fields at the river, and palms."""
    part = Part(random.Random(7))
    r, step, count = part.rng, 2.2, 24
    at = {(i, j): (i * step + r.uniform(-0.5, 0.5), j * step + r.uniform(-0.5, 0.5), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            tones = e.SAND
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(tones, 0.02))
    # The green land and the river follow one soft line.
    line = [(x * 2.0, math.sin(x * 0.21) * 1.1) for x in range(-30, 31)]
    for low, high, tones, z in ((-23.5, -14.5, [(0.60, 0.65, 0.33), (0.56, 0.62, 0.31)], 0.015), (-70, -21.5, [e.WATER], 0.03), (-21.6, -21.1, [e.SILT], 0.035)):
        for (x0, y0), (x1, y1) in zip(line, line[1:]):
            part.face([(x0, low + y0, z), (x1, low + y1, z), (x1, high + y1, z), (x0, high + y0, z)], part.pick(tones, 0.025))
    points = [(-46, -1.9), (-20, -1.2), (0, -1.7), (20, -1.3), (46, -1.8)]
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        for k in range(10):
            a, b = x0 + (x1 - x0) * k / 10, x0 + (x1 - x0) * (k + 1) / 10
            c, d = y0 + (y1 - y0) * k / 10, y0 + (y1 - y0) * (k + 1) / 10
            part.face([(a, c, 0.012), (b, d, 0.012), (b, d + 3.8, 0.012), (a, c + 3.8, 0.012)], part.pick(e.FLOOR, 0.02))
    for n, (x, y, tall) in enumerate(PALMS):
        plants.palm(part, x, y, 0, tall, (0.7 if n % 2 else -0.6, 0.3), size=1.25, seed=n)
    for n in range(26):
        plants.papyrus(part, -44 + n * 3.4 + r.uniform(-1, 1), -21.4 + r.uniform(-0.6, 0.6), 0, 2.0, stalks=6, spread=0.5)
    tree = bake.tree_of([part])
    bake.paint(part, tree, tree)
    add_object("Scenery", part, painted_material())


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, x, y, turn in STREET:
        if (tools.MODELS / "egypt" / f"{name}.glb").exists():
            tools.load(f"egypt/{name}", x, y, turn)
    land()
    people([(-2, 1), (-1, 0.2), (6, 1.6), (-9, 0), (12, 1), (19, 0.4), (-20, 1), (23, 1.8), (3.5, 3.4), (-14.8, 2.2), (-10, 2.2), (8.5, -0.6), (1.4, 5.0), (27, 0.2)])
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(55), 0, math.radians(-52))
    sun.data.color, sun.data.energy = (1.0, 0.83, 0.60), 3.6
    tools.camera((1.5, 3.0, 0), 69, side=-14, up=33, lens=42)
    tools.render("egypt/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    tools.camera((2.0, 5.5, 2.0), 23, side=-52, up=11, lens=26)
    tools.render("egypt/street-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"egypt/{item}", view)
if "street" in views:
    street()

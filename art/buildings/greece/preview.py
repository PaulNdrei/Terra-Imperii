"""Renders the Greek models with the tools of `../preview.py`, on dry land with olive trees.

`bun run blender -b --factory-startup -P art/buildings/greece/preview.py -- house outside open near inside stages`. The view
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
from kit import bake, props  # noqa: E402
from kit.mesh import Part  # noqa: E402
from kit.model import add_object, painted_material  # noqa: E402
from shared import palette as g, plants, site  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")
# The street: name, x, y, turn. Two roads go along x, and the sea lies in front.
STREET = [
    ("porch-house", -21.5, 11.0, 0),
    ("stoa", -1.0, 8.6, 0),
    ("temple", 17.0, 11.5, 0),
    ("house", -23.5, -10.6, 0),
    ("oil-press", -10.6, -10.8, 0),
    ("store", 2.4, -10.6, 0),
    ("bakery", 14.8, -11.2, 0),
    ("pottery", 27.6, -10.6, 0),
]
OLIVES = [(-32, 4, 1.5), (-33, 13, 1.7), (-11.6, 17.5, 1.6), (-4.5, 18.5, 1.4), (4.5, 17.6, 1.6), (27, 17, 1.7), (31, 9.5, 1.5), (26.5, 5.5, 1.3), (35, 2, 1.6), (-31.5, -8, 1.4), (-32, -15.5, 1.5), (36, -12, 1.5), (-37, 21, 1.8), (13, 24, 1.7), (-20, 24.5, 1.6), (36, 21, 1.8)]
CYPRESSES = [(9.6, 6.0, 5.4), (9.8, 18.6, 6.2), (24.0, 20.5, 6.6), (24.2, 4.2, 5.2), (-30.8, 21.5, 6.4), (-17, -15.8, 4.6), (8.6, -6.4, 5.0)]

plain = tools.scene


def scene():
    s = plain()
    s.collection.objects["Ground"].data.materials[0] = tools.material("Dry grass", (0.70, 0.70, 0.42))
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene


def people(places):
    tones = [(0.93, 0.88, 0.78), (0.48, 0.30, 0.42), (0.92, 0.86, 0.72), (0.72, 0.30, 0.23), (0.88, 0.69, 0.30), (0.55, 0.60, 0.32)]
    for i, (x, y, z) in enumerate(places):
        tools.person(x, y, z, tunic=tones[i % len(tones)])


def land():
    """Dry grass, two roads of beaten earth, olive trees, and the sea."""
    part = Part(random.Random(5))
    r, step, count = part.rng, 2.4, 24
    at = {(i, j): (i * step + r.uniform(-0.6, 0.6), j * step + r.uniform(-0.6, 0.6), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(g.GRASS, 0.02))
    line = [(x * 2.0, math.sin(x * 0.19) * 1.0) for x in range(-30, 31)]
    beds = ((-1.6, 1.7, g.EARTH, 0.012), (-20.8, -17.6, g.EARTH, 0.012), (-25.6, -22.6, [(0.88, 0.80, 0.62)], 0.018), (-80, -24.6, [(0.27, 0.56, 0.66)], 0.03))
    for low, high, tones, z in beds:
        for (x0, y0), (x1, y1) in zip(line, line[1:]):
            part.face([(x0, low + y0, z), (x1, low + y1, z), (x1, high + y1, z), (x0, high + y0, z)], part.pick(tones, 0.025))
    for n, (x, y, size) in enumerate(OLIVES):
        plants.olive(part, x, y, 0, size, seed=n + 20)
    for x, y, tall in CYPRESSES:
        props.cypress(part, x, y, 0, tall, tall * 0.23)
    tree = bake.tree_of([part])
    bake.paint(part, tree, tree)
    add_object("Scenery", part, painted_material())


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, x, y, turn in STREET:
        if (tools.MODELS / "greece" / f"{name}.glb").exists():
            tools.load(f"greece/{name}", x, y, turn)
    land()
    people([(-2, 1, 0), (-1, 0.2, 0), (6.4, 1.6, 0), (-9, 0, 0), (12, 0.6, 0), (19.5, 0.4, 0), (-20, 0.2, 0), (15.8, 1.6, 0), (2.0, 3.0, 0), (-14.8, -18.6, 0), (-12, -19.2, 0), (8.5, -19.8, 0), (9.3, -19.2, 0), (24, -19, 0), (-4.4, 8.2, 0.4), (-3.7, 8.5, 0.4), (4.5, 8.0, 0.4), (-24, -18.4, 0)])
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(54), 0, math.radians(-50))
    sun.data.color, sun.data.energy = (1.0, 0.85, 0.63), 3.6
    tools.camera((1.0, -1.5, 0), 88, side=-13, up=37, lens=44)
    tools.render("greece/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    tools.camera((6.0, 5.0, 2.7), 22, side=-74, up=-2.4, lens=25)
    tools.render("greece/street-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"greece/{item}", view)
if "street" in views:
    street()

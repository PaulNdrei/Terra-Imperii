"""Renders the Maya models with the tools of `../preview.py`, on a dry hill in the forest.

`bun run blender -b --factory-startup -P art/buildings/maya/preview.py -- house outside open near inside stages`. The view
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
from shared import palette as p, plants  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")
# The city: name, x, y, turn. The white causeway goes along x, and the pyramid closes the square behind it.
STREET = [
    ("temple", -2.0, 17.5, 0),
    ("palace", -23.5, 11.0, 0),
    ("market", 15.6, 9.0, 0),
    ("reservoir", 33.5, 12.5, 0),
    ("house", -31.0, -8.5, 180),
    ("cookhouse", -19.5, -8.0, 180),
    ("round-store", -8.8, -8.6, 180),
    ("house", 2.8, -8.8, 180),
    ("house", 15.4, -8.6, 172),
    ("lime-kiln", 28.6, -9.6, 180),
]
CEIBAS = [(-13.0, 27, 11.5), (15.0, 23.5, 12.5), (-40, 20, 12), (47, 26, 12), (31, 31, 12.5), (-28, 32, 12), (44, -8, 11), (-43, -3, 11)]
TREES = [(-34.5, 16, 4.6), (-12.3, 8.6, 3.6), (8.2, 14.6, 4.4), (22.6, 17.5, 4.8), (-25.5, -12.6, 4.2), (-3.0, -13.6, 4.4), (9.4, -13.4, 4.2), (21.8, -12.4, 4.6), (-34, 24, 5), (6, 33, 5), (-18, 24.5, 5), (24, 27, 5)]
PALMS = [(-14.4, 15.5, 7), (10.0, 8.0, 6.4), (24.6, 6.4, 6.6), (-34.0, 9.5, 7), (-13.8, -12.4, 6.2), (22.0, -6.0, 6), (-37.6, -12, 7), (43, 14, 7), (12, 30, 7.4), (-9, 30, 7)]
WAY = 5.0  # the width of the causeway

plain = tools.scene


def scene():
    s = plain()
    s.collection.objects["Ground"].data.materials[0] = tools.material("Forest", (0.55, 0.65, 0.35))
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene


def people(places):
    """Figures for the scale. They have the clothes and the skin of part 5 of the handbook."""
    for i, (x, y) in enumerate(places):
        tools.person(x, y, tunic=(p.COTTON[0], p.RED[0], p.COTTON[1], p.BLUE_GREEN)[i % 4])
    for made in bpy.data.materials:
        if made.name.startswith("Person"):
            color = made.node_tree.nodes["Principled BSDF"].inputs["Base Color"]
            if abs(color.default_value[0] - 0.80**2.2) < 0.01 or abs(color.default_value[0] - 0.78**2.2) < 0.01:
                color.default_value = (*(v**2.2 for v in p.SKIN[1]), 1)


def field(part, x0, y0, columns, rows):
    """Maize with beans and squash between it. The farmers burned the forest here before."""
    part.box(x0 + columns * 0.325, y0 - rows * 0.375, 0, columns * 0.65 + 0.8, rows * 0.75 + 0.7, 0.05, p.DARK_EARTH[0], bevel=0.0)
    for i in range(columns):
        for j in range(rows):
            x, y = x0 + i * 0.65 + 0.32 + part.rng.uniform(-0.12, 0.12), y0 - j * 0.75 - 0.37 + part.rng.uniform(-0.12, 0.12)
            plants.maize(part, x, y, 0.04, part.rng.uniform(1.8, 2.3), ear=j % 2 == 0)
            if (i + j) % 3 == 0:
                part.lump(x + 0.42, y + 0.3, 0.02, (0.6, 0.5, 0.24), p.LEAF[2], sides=6, small=True)


def land():
    part = Part(random.Random(5))
    r, step, count = part.rng, 2.4, 30
    at = {(i, j): (i * step + r.uniform(-0.6, 0.6), j * step + r.uniform(-0.6, 0.6), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(p.GRASS, 0.02))
    # The causeway of white plaster lies a little over the land, with an edge of stones.
    for k in range(-27, 27):
        for lane in range(2):
            y = 0.6 - WAY / 2 + lane * WAY / 2
            part.face([(k * 2.4, y, 0.16), (k * 2.4 + 2.4, y, 0.16), (k * 2.4 + 2.4, y + WAY / 2, 0.16), (k * 2.4, y + WAY / 2, 0.16)], part.pick(p.FLOOR, 0.02))
        for side in (-1, 1):
            part.box(k * 2.4 + 1.2, 0.6 + side * (WAY / 2 + 0.12), 0, 2.36, 0.3, 0.2, p.LIMESTONE, bevel=0.04, jitter=0.02)
    field(part, -22, -16.5, 20, 10)
    field(part, 1, -17, 22, 10)
    for n, (x, y, tall) in enumerate(CEIBAS):
        plants.ceiba(part, x, y, 0, tall, tall * 0.5, seed=n + 1)
    for n, (x, y, tall) in enumerate(TREES):
        plants.tree(part, x, y, 0, tall, tall * 0.72, seed=n + 1, fruit=p.AVOCADO[0] if n % 2 else p.SQUASH[0])
    for n, (x, y, tall) in enumerate(PALMS):
        plants.palm(part, x, y, 0, tall, seed=n + 1)
    shape = bake.tree_of([part])
    bake.paint(part, shape, shape)
    add_object("Scenery", part, painted_material())


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, x, y, turn in STREET:
        if (tools.MODELS / "maya" / f"{name}.glb").exists():
            tools.load(f"maya/{name}", x, y, turn)
    land()
    walkers = [(-4.6, 1.6), (-3.6, 0.9), (5.6, -0.6), (-11.5, 1.6), (9.8, 1.8), (13, 0.2), (-21, 1.0), (20.4, 1.2), (-0.2, 6.6), (-3.4, 7.0), (-28, 0.6), (30, 0.8), (31.2, 1.5)]
    people(walkers)
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(54), 0, math.radians(-48))
    sun.data.color, sun.data.energy = (1.0, 0.85, 0.66), 3.4
    tools.camera((1.0, 3.0, 1.0), 96, side=-9, up=33, lens=42)
    tools.render("maya/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    # The eyes of a person who walks on the causeway.
    tools.camera((-6.0, 6.4, 3.6), 24, side=66, up=-3.6, lens=22)
    tools.render("maya/street-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"maya/{item}", view)
if "street" in views:
    street()

"""Renders the Indian models with the tools of `../preview.py`, on the plain of the Ganges.

`bun run blender -b --factory-startup -P art/buildings/india/preview.py -- village-home outside open near inside stages`. The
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
# The town: name, x, y, turn. All fronts look to the road, which is a line at y = 1.6.
STREET = [
    ("rich-home", -20.0, 12.2, 0),
    ("shrine", -4.0, 11.6, 0),
    ("shop-street", 9.6, 9.2, 0),
    ("village-home", 24.6, 9.8, 0),
    ("storehouse", 39.6, 10.4, 0),
    ("village-home", -27.4, -6.6, 180),
    ("weaving-house", -12.6, -6.6, 180),
    ("ring-well", -1.8, -4.6, 180),
    ("sugar-house", 9.0, -6.4, 180),
    ("village-home", 23.4, -6.2, 180),
]
TREES = [(-31.5, 10, 1.25), (-11.2, 19.5, 1.2), (3.2, 18.4, 1.35), (17.2, 16, 1.2), (31.6, 18, 1.3), (48.5, 9, 1.3), (33.4, -7, 1.3), (-37, -3, 1.2), (-23, 22.5, 1.4), (13, 22, 1.3), (-37, 17, 1.4), (42, 21, 1.4)]
PALMS = [(-29.4, 19.4), (2.6, 15.4), (16.6, 12.6), (32.2, 13.4), (1.4, -8.6), (-4.8, -9.2), (30.4, -11), (-19.6, -12), (16.8, -10.8)]
PATH = 4.4  # the width of the street

plain = tools.scene


def scene():
    s = plain()
    s.collection.objects["Ground"].data.materials[0] = tools.material("Meadow", (0.60, 0.66, 0.36))
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene


def people(places):
    for i, (x, y) in enumerate(places):
        tools.person(x, y, tunic=p.CLOTH[i % len(p.CLOTH)])


def palm(part, x, y, tall):
    """A palmyra palm: a bare trunk and a round head of leaves like fans."""
    part.lathe(x, y, 0, [(0.26, 0), (0.17, 0.5), (0.15, tall)], p.BARK, sides=7)
    for k in range(16):
        a, up = k * 2.4, (0.15, 0.7, 1.15, -0.35)[k % 4]
        with part.placed(x, y, tall - 0.1, turn=math.degrees(a)), part.placed(tilt=-math.degrees(up)):
            fan = [(0.0, 0.25)] + [(math.sin(t) * (1.0 if n % 2 else 0.78) * 0.75, 0.75 + math.cos(t) * (1.0 if n % 2 else 0.78) * 0.7) for n, t in enumerate(math.radians(110 - m * 220 / 10) for m in range(11))]
            shade = part.pick(p.LEAF, 0.06)
            part.face([(u, -v, 0.0) for u, v in fan], shade)
            part.face([(u, -v, -0.012) for u, v in fan[::-1]], tuple(q * 0.85 for q in shade))


def rice(part, x, y):
    """A tuft of young rice: thin leaves that lean out."""
    for k in range(6):
        a, long = k * 1.047 + part.rng.uniform(-0.2, 0.2), part.rng.uniform(0.45, 0.62)
        u, v = math.cos(a), math.sin(a)
        points = [(x - v * 0.045, y + u * 0.045, 0.16), (x + v * 0.045, y - u * 0.045, 0.16), (x + u * 0.24, y + v * 0.24, 0.16 + long)]
        shade = part.pick(p.CANE_LEAF, 0.05)
        part.face(points, shade)
        part.face(points[::-1], shade)


def land():
    """Meadows, a road of earth, flooded fields of rice, and a field of cane."""
    part = Part(random.Random(11))
    r, step, count = part.rng, 2.4, 30
    at = {(i, j): (i * step + r.uniform(-0.6, 0.6), j * step + r.uniform(-0.6, 0.6), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(p.GRASS, 0.02))
    for k in range(-26, 26):
        for lane in range(2):
            y = 1.6 - PATH / 2 + lane * PATH / 2
            part.face([(k * 2.5, y, 0.012), (k * 2.5 + 2.5, y, 0.012), (k * 2.5 + 2.5, y + PATH / 2, 0.012), (k * 2.5, y + PATH / 2, 0.012)], part.pick(p.GROUND, 0.025))
    for x0, wide in ((-36, 11), (-24, 13), (-10, 12)):
        for row in range(2):
            y0 = -18.4 - row * 7.6
            part.box(x0 + wide / 2, y0 - 3.4, 0, wide + 0.7, 7.2, 0.16, p.MUD_FOOT, bevel=0.05)
            part.face([(x0, y0 - 6.7, 0.17), (x0 + wide, y0 - 6.7, 0.17), (x0 + wide, y0 - 0.1, 0.17), (x0, y0 - 0.1, 0.17)], (0.40, 0.56, 0.55))
            for k in range(7):
                for n in range(round(wide / 0.8)):
                    rice(part, x0 + 0.5 + n * 0.8 + r.uniform(-0.08, 0.08), y0 - 0.7 - k * 0.9)
    for k in range(9):
        for n in range(4):
            plants.cane(part, 5 + k * 1.5, -15.2 - n * 1.5, 0, 4, 2.7, seed=k * 9 + n)
    for n, (x, y, scale) in enumerate(TREES):
        plants.banyan(part, x, y, 0, scale, seed=n)
    for n, (x, y) in enumerate(PALMS):
        palm(part, x, y, 5.4 + (n * 7 % 5) * 0.4)
    shape = bake.tree_of([part])
    bake.paint(part, shape, shape)
    add_object("Scenery", part, painted_material())


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, x, y, turn in STREET:
        if (tools.MODELS / "india" / f"{name}.glb").exists():
            tools.load(f"india/{name}", x, y, turn)
    land()
    people([(-2, 2.4), (-0.9, 1.8), (6, 1.0), (-9.5, 2.4), (8.6, 4.4), (10.4, 4.2), (13.0, 4.3), (-20, 3.4), (20, 2.2), (-1.8, -1.0), (-13.0, -0.6), (-28, 1.2), (-4.0, 5.4), (-3.2, 6.0), (30, 0.8), (36, 2.6), (39.6, 4.6), (19, 0.9)])
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(54), 0, math.radians(-50))
    sun.data.color, sun.data.energy = (1.0, 0.84, 0.64), 3.5
    tools.camera((5.0, 0.0, 0), 92, side=-10, up=33, lens=42)
    tools.render("india/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    tools.camera((2.0, 3.4, 2.7), 24, side=-80, up=1.5, lens=22)
    tools.render("india/street-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"india/{item}", view)
if "street" in views:
    street()

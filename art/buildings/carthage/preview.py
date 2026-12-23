"""Renders the Carthaginian models with the tools of `../preview.py`, on the coast of Carthage.

`bun run blender -b --factory-startup -P art/buildings/carthage/preview.py -- house outside open near inside stages`. The
view `street` shows all of them at the round harbor. `draft` makes small pictures fast.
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
from shared import boats, ground, palette as p, plants  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")

MIDDLE = (0.0, -30.0)
SHORE = 19.9
# The name, the angle on the circle in degrees, and the distance of the origin from the middle of the harbor.
TOWN = [
    ("dye-works", -52, 28.5), ("warehouse", -27, 29.2), ("ship-shed", -1, 30.4), ("ship-shed", 22.5, 30.4), ("market", 45, 27.6), ("ship-shed", 70, 30.4),
    ("bakery", -39, 50.0), ("mansion", -20, 54.5), ("house", -7.6, 51.5), ("house", -0.3, 51.9), ("temple", 10.8, 56.5), ("bakery", 24.0, 50.0),
]  # fmt: skip
TREES = [(-56, 45, 1.7), (-49, 53, 2.0), (-29.5, 45, 1.5), (-9.8, 64, 2.1), (3.8, 62, 1.8), (30, 61, 2.0), (41, 52, 1.8), (46, 44, 1.9), (-31, 64, 2.2), (-42, 66, 2.0), (-12.6, 46.5, 1.4), (20, 64, 2.1), (52, 56, 2.1), (-60, 56, 2.2), (0, 73, 2.0), (38, 66, 2.3)]
PALMS = [(-39.5, 28, 5.2), (33, 46, 5.4), (17.8, 46.5, 5.0), (57, 27.5, 5.2), (10.8, 30, 5.6), (-14.5, 27.5, 5.0)]

plain = tools.scene


def scene():
    s = plain()
    s.collection.objects["Ground"].data.materials[0] = tools.material("Earth", (0.72, 0.70, 0.46))
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene


def at(angle, far):
    a = math.radians(angle)
    return MIDDLE[0] + math.sin(a) * far, MIDDLE[1] + math.cos(a) * far


def land(part):
    r, step, count = part.rng, 2.4, 36
    spots = {(i, j): (i * step + r.uniform(-0.5, 0.5), j * step + r.uniform(-0.5, 0.5), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    tones = [(0.72, 0.70, 0.45), (0.68, 0.68, 0.42), (0.76, 0.72, 0.49), (0.66, 0.67, 0.40)]
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [spots[i, j], spots[i + 1, j], spots[i + 1, j + 1], spots[i, j + 1]]
            for a, b, c in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[c]], part.pick(tones, 0.015))


def ring(part, low, high, z, colors, angles=(-180, 180), step=4, vary=0.02):
    for n in range(round((angles[1] - angles[0]) / step)):
        a, b = angles[0] + n * step, angles[0] + (n + 1) * step
        points = [(*at(a, low), z), (*at(b, low), z), (*at(b, high), z), (*at(a, high), z)]
        part.face(points, part.pick(colors, vary))


def harbor(part):
    for low, high in ((0.0, 7.0), (7.0, 13.5), (13.5, SHORE)):
        ring(part, low, high, 0.1, p.WATER[:1], step=10, vary=0.004)
    sheds = [angle for name, angle, _ in TOWN if name == "ship-shed"]
    for a in range(-92, 92, 4):
        if any(abs(a + 2 - s) < 13 for s in sheds):
            continue
        with part.solid():
            corners = [at(a + 0.05, SHORE), at(a + 0.05, SHORE + 1.5), at(a + 3.95, SHORE + 1.5), at(a + 3.95, SHORE)]
            part.loft([[(*q, z) for q in reversed(corners)] for z in (0.0, 0.27)], p.SANDSTONE, smooth=False)
    # The street between the two rows, and the open place at the water.
    ring(part, SHORE, 42.6, 0.012, p.EARTH, (-66, 78))
    ring(part, 42.6, 45.6, 0.012, p.EARTH, (-62, 62))


def street():
    s = tools.scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, angle, far in TOWN:
        if (tools.MODELS / "carthage" / f"{name}.glb").exists():
            tools.load(f"carthage/{name}", *at(angle, far), -angle)
    part = Part(random.Random(7))
    land(part)
    harbor(part)
    for n, (angle, far, size) in enumerate(TREES):
        ground.tree(part, *at(angle, far), 0, size, fruit=p.FRUIT if n % 3 == 0 else None, leaves=p.OLIVE if n % 3 else p.LEAF)
    for n, (angle, far, tall) in enumerate(PALMS):
        plants.palm(part, *at(angle, far), 0, tall, (0.5 if n % 2 else -0.5, 0.2), seed=n, size=1.1)
    for x, y, turn in ((-9.5, -21.5, 35), (7.0, -19.0, -60), (12.5, -27, 20)):
        boats.horse_boat(part, x, y, -0.12, length=5.2, turn=turn, cradle=False)
    tree = bake.tree_of([part])
    bake.paint(part, tree, tree)
    add_object("Scenery", part, painted_material())
    spots = [(-44, 21.0), (-34, 20.8), (-30, 21.0), (-14, 21.5), (9, 41.4), (30, 21.0), (37, 23.5), (43, 24), (-8, 44), (-20, 43.5), (-4, 43.6), (1, 41.8), (13, 44), (23, 43.6), (33, 44), (-36, 43), (47, 21.2)]
    for i, (angle, far) in enumerate(spots):
        x, y = at(angle, far)
        tools.person(x, y, 0.27 if far < 21.4 else 0.0, tunic=[(0.94, 0.89, 0.78), (0.79, 0.64, 0.42), (0.48, 0.25, 0.39), (0.31, 0.50, 0.61), (0.66, 0.34, 0.25)][i % 5])
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(54), 0, math.radians(-46))
    sun.data.color, sun.data.energy = (1.0, 0.84, 0.62), 3.5
    tools.camera((-1.0, -1.0, 0), 98, side=-13, up=37, lens=40)
    tools.render("carthage/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    tools.camera((1.5, -4.0, 3.2), 24, side=-38, up=7, lens=24)
    tools.render("carthage/street-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"carthage/{item}", view)
if "street" in views:
    street()

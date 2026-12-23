"""Renders the Kushite models with the tools of `../preview.py`, on the savannah.

`bun run blender -b --factory-startup -P art/buildings/kush/preview.py -- house outside open near inside stages`. The view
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
from shared import animals, palette as e, plants  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")
# The street: name, x, y, turn. The road goes along x.
STREET = [
    ("temple", 1.0, 15.5, 0),
    ("pyramid", -17.0, 16.5, 0),
    ("weaver", 17.5, 11.0, 0),
    ("house", -6.6, -7.0, 180),
    ("granary", 5.2, -8.5, 180),
    ("iron-works", 19.4, -9.0, 180),
    ("hut", -15.2, -6.5, 165),
    ("hafir", -29.5, -13.5, 190),
]
ACACIAS = [(-8.0, 9, 5.4), (10.4, 21, 5.8), (27.5, 7, 5.6), (-30, 6, 5.2), (30.5, -4.6, 5), (-12.5, -19.5, 4.6), (13.2, -22, 4.6), (-31, 24, 6), (28, 24, 6), (-7, 29, 5.6), (36, 14, 5.6), (-43, 8, 5.4), (34, -18, 5)]
PALMS = [(9.6, 8.5, 6), (-8.4, 15.5, 6.6), (-19.6, -3.6, 5.4), (26.0, 14.5, 6.4), (-27.5, 13.5, 6.6), (11.5, 28, 6.8), (-38, 16, 6), (-14, 30, 6.4)]
CATTLE = [(-12.4, 2.5, 80, 0, False), (-14.6, 1.6, 96, 1, False), (-16.9, 2.8, 84, 2, False), (-19.0, 1.8, 92, 0, False), (30.5, 1.5, 40, 1, True), (32.6, -1.0, 130, 0, True), (-3.5, -16.8, 210, 2, True), (-0.4, -18.6, 140, 0, True), (-6.0, -20.0, 60, 1, True)]

plain = tools.scene


def scene():
    s = plain()
    s.collection.objects["Ground"].data.materials[0] = tools.material("Earth", (0.80, 0.64, 0.42))
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene


def people(places):
    cloth = [(0.94, 0.90, 0.82), (0.31, 0.47, 0.66), (0.71, 0.28, 0.23), (0.94, 0.90, 0.82), (0.54, 0.35, 0.22)]
    for i, (x, y) in enumerate(places):
        tools.person(x, y, tunic=cloth[i % len(cloth)])
    for made in bpy.data.materials:
        if made.name.startswith("Person"):
            color = made.node_tree.nodes["Principled BSDF"].inputs["Base Color"]
            if color.default_value[0] > 0.5 and color.default_value[2] < 0.2:  # the skin of the Roman figure
                color.default_value = (*(v**2.2 for v in e.SKIN), 1)


def land():
    """Red earth with dry grass, a road, trees and cattle."""
    part = Part(random.Random(7))
    r, step, count = part.rng, 2.2, 26
    at = {(i, j): (i * step + r.uniform(-0.5, 0.5), j * step + r.uniform(-0.5, 0.5), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            green = math.sin(i * 0.33 + 1) + math.sin(j * 0.41) + 0.6 * math.sin((i + j) * 0.23)
            tones = [(0.80, 0.68, 0.40), (0.76, 0.66, 0.37)] if green > 0.5 else [(0.83, 0.63, 0.42), (0.80, 0.60, 0.40)]
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(tones, 0.025))
    points = [(-56, -0.6), (-34, -1.9), (-16, -0.9), (0, -1.7), (20, -1.1), (56, -1.8)]
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        for k in range(8):
            a, b = x0 + (x1 - x0) * k / 8, x0 + (x1 - x0) * (k + 1) / 8
            c, d = y0 + (y1 - y0) * k / 8, y0 + (y1 - y0) * (k + 1) / 8
            part.face([(a, c, 0.012), (b, d, 0.012), (b, d + 3.6, 0.012), (a, c + 3.6, 0.012)], part.pick(e.FLOOR, 0.02))
    for n, (x, y, tall) in enumerate(ACACIAS):
        plants.acacia(part, x, y, 0, tall, tall * 0.62, seed=n + 2)
    for n, (x, y, tall) in enumerate(PALMS):
        plants.dom_palm(part, x, y, 0, tall, 1.35, seed=n + 1)
    for x, y, turn, coat, graze in CATTLE:
        animals.cow(part, x, y, 0.012, turn, 1.0, e.COATS[coat], graze=graze)
    for _ in range(150):
        x, y = r.uniform(-46, 46), r.uniform(-26, 40)
        if abs(y - 0.4) > 4 and not any(math.hypot(x - a, y - b) < 11 for _, a, b, _ in STREET):
            plants.grass(part, x, y, 0, r.uniform(0.5, 0.95), blades=5)
    tree = bake.tree_of([part])
    bake.paint(part, tree, tree)
    add_object("Scenery", part, painted_material())


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, x, y, turn in STREET:
        if (tools.MODELS / "kush" / f"{name}.glb").exists():
            tools.load(f"kush/{name}", x, y, turn)
    land()
    people([(-2, 1), (-1, 0.2), (6, 1.6), (-9, 0), (10.5, -1.4), (19, 0.4), (-21, 1), (23, 1.8), (3.5, 3.0), (-10.8, 1.6), (-20.6, 3.4), (8.5, -0.6), (1.4, 4.2), (27, 0.2), (-26, 0.6)])
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(55), 0, math.radians(-52))
    sun.data.color, sun.data.energy = (1.0, 0.83, 0.62), 3.5
    tools.camera((-4.5, 1.5, 0), 86, side=-8, up=36, lens=42)
    tools.render("kush/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    # The eyes of a person who walks on the road are 1.7 m above it.
    tools.camera((-6.0, 5.2, 2.6), 22, side=78, up=-2.35, lens=22)
    tools.render("kush/street-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"kush/{item}", view)
if "street" in views:
    street()

"""Renders the Aksumite models with the tools of `../preview.py`, on the green steps of the highlands.

`bun run blender -b --factory-startup -P art/buildings/aksum/preview.py -- hut outside open near inside stages`. The view
`street` shows all of them, also from the eyes of a person. `draft` makes small pictures fast.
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
from kit.palette import rgb  # noqa: E402
from shared import ground, palette as p, plants  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")

# The town: name, x, y, turn. A lane goes between the two rows.
STREET = [
    ("tusk-camp", -33.0, 14.0, 12),
    ("ivory-workshop", -14.5, 9.6, 0),
    ("holy-place", 1.0, 13.0, 0),
    ("reservoir", 20.5, 13.5, 0),
    ("hut", -24.5, -6.4, 0),
    ("town-house", -10.2, -8.4, 0),
    ("town-house", -0.5, -8.4, 0),
    ("jar-cellar", 11.6, -8.0, 0),
    ("bread-kitchen", 23.8, -7.6, 0),
    ("hut", 36.5, 1.0, -25),
]
LAND = [rgb(c) for c in ("9FAC5C", "A7B164", "97A456", "AFB26A")]
DRY = [rgb(c) for c in ("BDB070", "B5A766")]
CLIFF = [rgb(c) for c in ("A98F7C", "9C8474", "B59C86", "8F7A6E")]
FIELDS = [p.CROP, p.TURF, p.SOIL, p.GRASS]

plain = tools.scene


def scene():
    s = plain()
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene

def lane(x):
    return 1.6 + math.sin(x * 0.07) * 0.9


def step(x, k):
    """The edge of the terrace with the number k."""
    return 27 + k * 5.4 + math.sin(x * 0.045 + k * 0.5) * 4.5 + math.sin(x * 0.13 + k) * 1.1


def land():
    """A green shelf of the highlands, with a lane, terraces up the hill, and mountains with flat tops far away."""
    part = Part(random.Random(11))
    r, size, count = part.rng, 2.6, 46
    at = {(i, j): (i * size + r.uniform(-0.7, 0.7), j * size + r.uniform(-0.7, 0.7), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            dry = math.sin(i * 0.27 + 1.2) * math.cos(j * 0.33 + 0.4) > 0.55
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(DRY if dry else LAND, 0.02))
    for k in range(-24, 24):
        a, b = k * 3.0, k * 3.0 + 3.0
        part.face([(a, lane(a) - 1.8, 0.016), (b, lane(b) - 1.8, 0.016), (b, lane(b) + 1.8, 0.016), (a, lane(a) + 1.8, 0.016)], part.pick(p.EARTH, 0.02))
    high = 1.15
    for k in range(6):
        line = [(x, step(x, k)) for x in range(-96, 97, 3)]
        ground.dry_wall(part, line[::-1], high + 0.1, 0.7, step=1.1, rows=3, z=k * high)
        for (x0, y0), (x1, y1) in zip(line, line[1:]):
            field = FIELDS[int((x0 + 96) // 15 + k * 3) % 4]
            for n in range(4):
                a, b = n / 4, (n + 1) / 4
                far0, far1 = step(x0, k + 1) - y0, step(x1, k + 1) - y1
                z = (k + 1) * high
                part.face([(x0, y0 + far0 * a, z), (x1, y1 + far1 * a, z), (x1, y1 + far1 * b, z), (x0, y0 + far0 * b, z)], part.pick(field, 0.035))
            if field is p.CROP and abs(x0) < 60:
                for _ in range(9):
                    x, t = r.uniform(x0, x1), r.uniform(0.15, 0.85)
                    plants.ears(part, x, step(x, k) + (step(x, k + 1) - step(x, k)) * t, z, 0.75)
    for k in range(11):  # the flat mountains of Tigray
        a = 2.75 - 2.35 * k / 10 + r.uniform(-0.06, 0.06)
        far, tall = r.uniform(150, 210), r.uniform(26, 50)
        x, y, w = math.cos(a) * far * 1.2, math.sin(a) * far + 10, tall * r.uniform(0.9, 1.5)
        part.lathe(x, y, 0, [(w * 1.9, 0), (w * 1.25, tall * 0.45), (w * 1.0, tall * 0.56), (w * 0.92, tall * 0.94), (w * 0.8, tall)], lambda n, _s: part.pick(CLIFF if n != 0 else LAND + CLIFF, 0.04), sides=11, smooth=False, wobble=0.12)
    for n, (x, y, tall) in enumerate([(-6.4, 21, 5.4), (9.6, 21.5, 5.8), (5.8, -4.6, 4.2), (-43, 4, 5.4), (30.5, 22, 5.6)]):
        plants.juniper(part, x, y, 0, tall, tall * 0.5, seed=n + 3)
    for n, (x, y, tall) in enumerate([(-23.5, 11.5, 3.8), (31.8, 9, 3.8), (-17.4, -12.6, 3.6), (17.8, -12.6, 3.4), (42, -8, 3.8)]):
        plants.olive(part, x, y, 0, tall, tall * 0.8, seed=n + 2)
    for n, (x, y, tall) in enumerate([(-30.5, -13, 5), (-44, -6, 5.2), (31.5, -15, 4.8), (46, 11, 5.4), (-21.5, 21, 5.2), (13, -19, 4.6)]):
        plants.acacia(part, x, y, 0, tall, tall * 0.62, seed=n + 2)
    for n, (x, y) in enumerate([(-21.6, 7.4), (10.4, 5.2), (-36, 1), (32, -2)]):
        plants.euphorbia(part, x, y, 0, 3.6, seed=n + 1)
    for _ in range(170):
        x, y = r.uniform(-50, 50), r.uniform(-24, 24)
        if abs(y - lane(x)) > 3 and not any(math.hypot(x - a, y - b) < 10.5 for _, a, b, _ in STREET):
            plants.grass(part, x, y, 0, r.uniform(0.4, 0.8), blades=5)
    shape = bake.tree_of([part])
    bake.paint(part, shape, shape)
    add_object("Scenery", part, painted_material())


def people():
    places = [(-26, 0.8), (-19, 1.2), (-11.0, 3.4), (-20.4, 2.4), (-6, 0.7), (-1.5, 2.2), (1.6, 3.4), (0.2, 3.0), (7.4, 1.2), (13, 2.8), (17.8, 2.6), (24.6, 1.4), (28, 2.2), (11, -12.4), (21.6, -12.2), (-9.4, -13), (-1.2, -13.2), (-22.6, -11.6), (-31.4, 5.6)]
    for i, (x, y) in enumerate(places):
        tools.person(x, y, tunic=p.WOOL[i % len(p.WOOL)])
    for made in bpy.data.materials:
        if made.name.startswith("Person"):
            color = made.node_tree.nodes["Principled BSDF"].inputs["Base Color"]
            if abs(color.default_value[2] - 0.40**2.2) < 0.01 or abs(color.default_value[2] - 0.38**2.2) < 0.01:  # the skin of the Roman figure
                color.default_value = (*(v**2.2 for v in rgb("8F5F40")), 1)


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    s.collection.objects["Ground"].data.materials[0] = tools.material("Land", LAND[0])
    for name, x, y, turn in STREET:
        if (tools.MODELS / "aksum" / f"{name}.glb").exists():
            tools.load(f"aksum/{name}", x, y, turn)
    land()
    people()
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(54), 0, math.radians(-50))
    sun.data.color, sun.data.energy = (1.0, 0.85, 0.66), 3.4
    tools.camera((-1.0, 9.5, 0), 98, side=-8, up=24, lens=40)
    tools.render("aksum/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    tools.camera((-3.0, 7.0, 2.4), 17, side=-62, up=1.5, lens=22)
    tools.render("aksum/street-near.png", 1600, 900)
    bpy.data.objects.remove(s.camera)
    tools.camera((2.0, -7.0, 2.2), 19, side=-48, up=2, lens=24)
    tools.render("aksum/lane-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"aksum/{item}", view)
if "street" in views:
    street()

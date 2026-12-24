"""Renders the Persian models with the tools of `../preview.py`, on the dry plain of Parsa with its mountains.

`bun run blender -b --factory-startup -P art/buildings/persia/preview.py -- house outside open near inside stages`. The view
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
from kit.palette import rgb  # noqa: E402
from shared import ground, palette as p, plants  # noqa: E402

DRAFT = "draft" in words
VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street")
# The town: name, x, y, turn. A straight canal with cypresses runs between the two rows.
STREET = [
    ("altar-hall", -24.5, 20.5, 0),
    ("garden", 0.5, 20.0, 0),
    ("treasury", 25.0, 18.0, 0),
    ("post-station", -30.0, -8.5, 0),
    ("mansion", -9.5, -8.6, 0),
    ("granary", 8.0, -8.5, 0),
    ("bakery", 20.5, -8.2, 0),
    ("house", 31.5, -8.6, 0),
    ("house", 41.0, 12.0, -8),
]
CANAL = 4.4
PLAIN = [rgb(c) for c in ("CDB488", "C6AB7E", "D3BC92", "C2AA7A")]
GRASS = [rgb(c) for c in ("A9AE66", "B3B46E", "9FA85F")]
FIELD = [rgb(c) for c in ("8FA653", "C9B35A", "7F9B4C")]
ROCK = [rgb(c) for c in ("B19A92", "A88F8B", "BCA69A", "9D8787")]
COATS = [rgb(c) for c in ("8A5534", "E4D8C4", "5C4032", "A9713F")]

plain = tools.scene


def scene():
    s = plain()
    if DRAFT:
        s.eevee.taa_render_samples = 8
        s.eevee.use_raytracing = False
        s.render.resolution_percentage = 60
    return s


tools.scene = scene


def horse(part, x, y, turn=0.0, coat=COATS[0], cloth=None, graze=False):
    """A horse of the royal road. It looks to -y."""
    dark = tuple(v * 0.55 for v in coat)
    with part.placed(x, y, 0, turn=turn):
        rings = []
        for py, z, w, h in ((-0.72, 1.18, 0.15, 0.2), (-0.5, 1.12, 0.24, 0.31), (0.0, 1.08, 0.26, 0.3), (0.48, 1.13, 0.27, 0.31), (0.74, 1.2, 0.14, 0.18)):
            rings.append([(math.cos(a) * w, py, z + math.sin(a) * h) for a in (math.tau * i / 9 for i in range(9))])
        part.loft(rings[::-1], lambda *_: coat, bottom=True)
        head = (0, -1.18, 0.62) if graze else (0, -1.12, 1.86)
        part.rod((0, -0.58, 1.22), head, 0.21, coat, sides=8, radius_b=0.12)
        part.beam((0, -0.52, 1.44), (0, head[1] + 0.1, head[2] + 0.12), 0.06, 0.12, dark)
        with part.placed(*head, tilt=62 if graze else 32):
            part.loft([[(-w, py, -h), (w, py, -h), (w * 0.8, py, h), (-w * 0.8, py, h)] for py, w, h in ((-0.46, 0.065, 0.07), (-0.18, 0.09, 0.1), (0.1, 0.11, 0.14))][::-1], lambda *_: coat, smooth=False, bottom=True)
            for s in (-1, 1):
                part.rod((s * 0.07, 0.03, 0.12), (s * 0.08, 0.02, 0.27), 0.035, coat, sides=4, radius_b=0.008)
        for s in (-1, 1):
            for py in (-0.5, 0.52):
                part.rod((s * 0.15, py, 1.0), (s * 0.15, py + 0.03, 0.5), 0.1, coat, sides=6, radius_b=0.055)
                part.rod((s * 0.15, py + 0.03, 0.5), (s * 0.15, py, 0), 0.05, dark, sides=6)
        part.rod((0, 0.74, 1.28), (0, 0.92, 0.62), 0.07, dark, sides=6, radius_b=0.03)
        if cloth:
            for less, tone in ((0.0, cloth), (0.09, p.CREAM)):
                arc = [math.radians(a) for a in (-14, 20, 55, 90, 125, 160, 194)]
                line = [(math.cos(a) * (0.275 + less * 0.05), 1.08 + math.sin(a) * (0.32 + less * 0.05)) for a in arc]
                for (x0, z0), (x1, z1) in zip(line, line[1:]):
                    part.face([(x0, -0.3 + less, z0), (x0, 0.34 - less, z0), (x1, 0.34 - less, z1), (x1, -0.3 + less, z1)][::-1], tone)


def land():
    """A dry plain that is green near the water, the straight canal, fields and bare mountains."""
    part = Part(random.Random(7))
    r, step, count = part.rng, 2.6, 46
    at = {(i, j): (i * step + r.uniform(-0.7, 0.7), j * step + r.uniform(-0.7, 0.7), 0) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                y = quad[a][1] + r.uniform(-1.6, 1.6)
                green = CANAL - 3.6 < y < CANAL + 3.4 or math.sin(i * 0.23 + 1.4) * math.cos(j * 0.31) > 0.62
                part.face([quad[a], quad[b], quad[d]], part.pick(GRASS if green else PLAIN, 0.015))
    for y in (CANAL - 3.7, -18.6):
        for k in range(46):
            x0, x1 = -115 + k * 5, -110 + k * 5
            part.face([(x0, y - 1.3 + math.sin(k) * 0.12, 0.016), (x1, y - 1.3 + math.sin(k + 1) * 0.12, 0.016), (x1, y + 1.3 + math.cos(k + 1) * 0.12, 0.016), (x0, y + 1.3 + math.cos(k) * 0.12, 0.016)], part.pick(p.EARTH, 0.015))
    ground.channel(part, (-110, CANAL), (110, CANAL), 0, wide=1.5, curb=0.3, high=0.26, block=3.0)
    for x in range(-108, 110, 4):
        for side in (-1, 1):
            if abs(x - 0.5) > 3 or side < 0:
                plants.cypress(part, x + side * 0.4, CANAL + side * 1.75, 0, r.uniform(3.6, 4.6), 0.9)
    for x in (-24.5, 0.5, 25.0):  # bridges lead to the gates
        ground.slab(part, x, CANAL, 0.02, 2.6, 3.0, 0.34)
    for x, y in ((-41, 13), (-42, -4), (37.5, 21), (38.5, -10.5), (-21, -13.6), (14.4, -13.9), (47, 3), (13.6, -2.2)):
        plants.plane(part, x, y, 0, r.uniform(1.0, 1.3))
    for x0, y0, wide, rows in ((-46, -36, 20, 12), (-22, -36, 20, 12), (2, -36, 20, 12), (26, -36, 20, 12), (-30, 38, 24, 9), (6, 38, 26, 9)):
        tone = FIELD[(x0 // 4) % 3]
        for k in range(rows):
            part.box(x0 + wide / 2, y0 + k * 1.1, 0, wide, 0.6, 0.34, tone, bevel=0.0, jitter=0.05)
        ground.channel(part, (x0, y0 + rows * 1.1), (x0 + wide, y0 + rows * 1.1), 0, block=5)
    for k in range(34):
        a = 2.75 - 2.4 * k / 33 + r.uniform(-0.03, 0.03)
        far, high = r.uniform(128, 175), r.uniform(16, 38)
        x, y, w = math.cos(a) * far * 1.25, math.sin(a) * far + 14, high * r.uniform(1.6, 2.3)
        part.lathe(x, y, -1, [(w, 0), (w * 0.62, high * 0.36), (w * 0.34, high * 0.72), (w * 0.05, high)], ROCK, sides=9, smooth=False, wobble=0.16)
    horses = [(-35.2, -7.3, 176, 0, None, 0), (-33.0, -7.2, 184, 1, None, 0), (-30.4, -7.4, 180, 3, None, 0), (-26.6, -11.7, 60, 2, p.RED, 0), (-34, -18.2, 80, 0, p.BLUE, 0), (-31, -18.9, 84, 1, p.RED, 0), (44, -24, 40, 3, None, 1), (47, -22, 200, 0, None, 1)]
    for x, y, turn, coat, cloth, graze in horses:
        horse(part, x, y, turn, COATS[coat], cloth, bool(graze))
    shape = bake.tree_of([part])
    bake.paint(part, shape, shape)
    add_object("Scenery", part, painted_material())


def people():
    places = [(-24, 1.0), (-23, 0.2), (-10, 0.6), (-4, 1.2), (1.4, 0.4), (2.2, 1.0), (9, 0.6), (17, 1.0), (24, 0.2), (26, 1.2), (34, 0.8), (-32, 0.8), (0.4, 7.6), (25.6, 7.4), (-24.0, 8.0), (-9.5, -18.2), (-3, -19), (7, -18.0), (17, -18.8), (21, -14.2), (22.4, -13.6), (31, -18), (-16, -18.4), (-27.4, -11.4), (4.6, -13.4)]
    for i, (x, y) in enumerate(places):
        tools.person(x, y, tunic=p.WOOL[i % len(p.WOOL)])


def street():
    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    s.collection.objects["Ground"].data.materials[0] = tools.material("Plain", PLAIN[0])
    for name, x, y, turn in STREET:
        if (tools.MODELS / "persia" / f"{name}.glb").exists():
            tools.load(f"persia/{name}", x, y, turn)
    land()
    people()
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(55), 0, math.radians(-52))
    sun.data.color, sun.data.energy = (1.0, 0.83, 0.62), 3.5
    tools.camera((0.0, 6.0, 0), 104, side=-9, up=33, lens=42)
    tools.render("persia/street.png", 1600, 1000)
    bpy.data.objects.remove(s.camera)
    tools.camera((-3.0, -11.5, 2.6), 25, side=-52, up=5, lens=24)
    tools.render("persia/street-near.png", 1600, 900)
    bpy.data.objects.remove(s.camera)
    tools.camera((2.0, 6.0, 2.8), 26, side=-76, up=5, lens=24)
    tools.render("persia/canal-near.png", 1600, 900)


views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS and w != "draft"]:
    for view in views:
        if view != "street":
            tools.one(f"persia/{item}", view)
if "street" in views:
    street()

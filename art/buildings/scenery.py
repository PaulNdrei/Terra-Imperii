"""Ground, a road and trees for the group picture only. The game does not use them."""

import math
import random

from mathutils import Vector

from kit import bake, palette as c, props
from kit.mesh import Part
from kit.model import add_object, painted_material

GRASS = [c.rgb(v) for v in ("8FA653", "9BAE59", "86A04E", "A3B160")]
ROAD = [c.rgb(v) for v in ("CDBB98", "C3B08C", "D6C6A4", "BBA985")]


def dress(trees, road, size=46, step=2.0):
    """trees is a list of (x, y, kind, scale). road(x, y) is the distance to the middle of a road."""
    part = Part(random.Random(5))
    count = round(size / step)
    r = part.rng
    points = {(i, j): Vector((i * step + r.uniform(-0.5, 0.5), j * step + r.uniform(-0.5, 0.5), 0)) for i in range(-count, count + 1) for j in range(-count, count + 1)}
    for i in range(-count, count):
        for j in range(-count, count):
            quad = [points[i, j], points[i + 1, j], points[i + 1, j + 1], points[i, j + 1]]
            for a, b, d in ((0, 1, 2), (0, 2, 3)):
                part.face([quad[a], quad[b], quad[d]], part.pick(GRASS, 0.015))
    # Uneven flat stones make the road.
    x = -size
    while x < size:
        y = -size
        while y < size:
            if road(x, y) < 2.5 + r.uniform(-0.35, 0.25):
                w, turn = r.uniform(0.36, 0.5), r.uniform(0, 1)
                ring = [(x + (0.0 if round(y) % 2 else 0.45) + math.cos(turn + k * math.tau / 6) * w, y + math.sin(turn + k * math.tau / 6) * w, 0.03) for k in range(6)]
                part.face(ring, part.pick(ROAD, 0.03))
            y += 0.82
        x += 0.9
    for x, y, kind, scale in trees:
        with part.placed(x, y, 0, scale=scale):
            if kind == "cypress":
                props.cypress(part, 0, 0, 0, 5.5, 1.3)
            elif kind == "bush":
                props.bush(part, 0, 0, 0, 1.0)
            else:
                part.rod((0, 0, 0), (0.1, 0, 1.9), 0.17, c.BARK, sides=7, radius_b=0.12)
                for k in range(5):
                    a = k * 1.3
                    part.lump(math.cos(a) * (0.75 if k else 0), math.sin(a) * (0.75 if k else 0), 1.5 + (k % 2) * 0.5 + (0.6 if k == 0 else 0), (1.9, 1.9, 1.6), c.LEAF, sides=8, rough=0.14, vary=0.05)
    tree = bake.tree_of([part])
    bake.paint(part, tree, tree)
    add_object("Scenery", part, painted_material())

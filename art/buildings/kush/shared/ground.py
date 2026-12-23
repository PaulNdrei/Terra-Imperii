"""The red earth of a yard, stairs, and the three steps of a Kushite building site."""

import math

from kit import furniture

from . import goods, palette as e
from .outline import corner
from .walls import LEAN


def yard(part, points, z=0.02, color=None, soft=2):
    """Red earth in front of a building."""
    furniture.ground(part, points, z, color=color or e.EARTH, soft=soft)


def round_yard(part, x, y, r, z=0.02, color=None, squash=1.0, count=10, soft=2):
    yard(part, [(x + math.cos(math.tau * i / count) * r, y + math.sin(math.tau * i / count) * r * squash) for i in range(count)], z, color, soft)


def stair(part, x, y, way, width, height, count, color=None, run=0.29):
    """A solid stair. It starts at (x, y) and goes up along `way`, a direction in degrees."""
    with part.placed(x, y, 0, turn=way):
        for i in range(count):
            part.box(run * (i + 0.5), 0, 0, run + 0.004, width, height * (i + 1) / count, color or ([e.MUD_PALE] if i % 2 else [e.MUD]), bevel=0.0)


# --- the building site -----------------------------------------------------------------------------------


def marked(part, x0, y0, x1, y1, bricks=True):
    """Pegs with ropes, and new bricks that dry in the sun."""
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    yard(part, [(x0 - 0.6, y0 - 0.6), (cx, y0 - 0.9), (x1 + 0.6, y0 - 0.6), (x1 + 0.8, cy), (x1 + 0.6, y1 + 0.6), (cx, y1 + 0.8), (x0 - 0.6, y1 + 0.6), (x0 - 0.8, cy)], 0.03)
    pegs(part, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)])
    if bricks:
        drying(part, cx - (x1 - x0) * 0.14, cy, min(6, round((x1 - x0) * 0.7)), 4)
        pit(part, x1 - (x1 - x0) * 0.2, y0 + (y1 - y0) * 0.35)


def pegs(part, points):
    for p, q in zip(points, points[1:] + points[:1]):
        part.rod((*p, 0), (*p, 0.62), 0.045, e.ACACIA, sides=5)
        part.beam((*p, 0.5), (*q, 0.5), 0.028, 0.028, e.COTTON[0], ends=False)


def drying(part, x, y, across, rows, colors=None):
    """Wet bricks in rows."""
    for i in range(across):
        for j in range(rows):
            part.box(x + (i - (across - 1) / 2) * 0.36, y + (j - (rows - 1) / 2) * 0.52, 0.03, 0.2, 0.38, 0.11, colors or (e.WET_BRICKS if j < rows // 2 else e.MUD_BRICKS), bevel=0.0, jitter=0.01)


def pit(part, x, y, size=0.6):
    """A shallow pit with wet mud and straw, and a hoe."""
    part.lathe(x, y, 0.02, [(size, 0), (size * 0.92, 0.12), (size * 0.75, 0.13), (size * 0.68, 0.05)], e.SILT, sides=10, smooth=False, top=False, wobble=0.05)
    part.lathe(x, y, 0.03, [(size * 0.72, 0.02), (size * 0.2, 0.05)], e.WET_BRICKS[2], sides=10)
    goods.tool(part, x + size * 1.15, y + size * 0.3, 0.02, "hoe", turn=70, tilt=10)


def brick_walls(part, corners, height, share=1.0, door=(), thick=0.36, wide=1.3, lean=LEAN, colors=None):
    """Bricks with no plaster yet. With share under 1 the walls end in steps. door lists (side, from, to)."""
    for n in range(len(corners)):
        a, b = corners[n], corners[(n + 1) % len(corners)]
        length = math.dist(a, b)
        spans, at = [], 0.0
        for _side, low, high in sorted(d for d in door if d[0] == n):
            spans.append((at, low))
            at = high
        spans.append((at, length))
        with part.along(a, b):
            for low, high in spans:
                count = max(1, round((high - low) / wide))
                step = (high - low) / count
                for i in range(count if high - low > 0.15 else 0):
                    tall = height * (share * part.rng.uniform(0.72, 1.12) if share < 1 else 1.0)
                    rows = max(2, round(tall / 0.48))
                    for row in range(rows):
                        z = tall * row / rows
                        # A wall that leans has a corner that moves in with it.
                        left = lean * z if i == 0 and low == 0 else 0.004
                        right = lean * z if i == count - 1 and high == length else 0.004
                        w = step - left - right
                        part.box(low + i * step + left + w / 2, lean * z + (thick - lean * z) / 2 + (row % 2) * 0.012, z, w, thick - lean * z, tall / rows - 0.01, colors or e.MUD_BRICKS, bevel=0.0)


def beams(part, corners, height, inset=0.2, mats=True):
    """Trunks of acacia over the walls, and the first mats of the roof on them."""
    low, high = corner(corners, 0, inset), corner(corners, 2, inset)
    count = max(2, round((high.y - low.y) / 0.9))
    for i in range(count):
        v = low.y + 0.15 + (high.y - low.y - 0.3) * i / (count - 1)
        part.rod((low.x - 0.42, v, height + 0.09), (high.x + 0.42, v, height + 0.09), 0.085, e.ACACIA, sides=6, end_color=e.WOOD[1])
    count = max(3, round((high.x - low.x) / 0.9))
    w = (high.x - low.x) / count
    for i in range(count if mats else 0):
        deep = (high.y - low.y) * 0.55 - part.rng.uniform(0, 0.3)
        part.box(low.x + w * (i + 0.5), low.y + deep / 2, height + 0.18, w - 0.03, deep, 0.05, e.MAT, bevel=0.0, bottom=True)


def stack(part, x, y, w=2.0, colors=None):
    """Finished bricks in a stack, and a basket of straw."""
    for i in range(4):
        for row in range(3 - (i == 3)):
            part.box(x - w * 0.3 + i * 0.32, y + (row % 2) * 0.03, 0.03 + row * 0.13, 0.29, 0.6, 0.12, colors or e.MUD_BRICKS, bevel=0.0, jitter=0.008)
    goods.basket(part, x + w * 0.42, y + 0.1, 0.03, 0.55, fill=e.THATCH)


def ladder(part, foot, head):
    furniture.ladder(part, foot, head)

"""The ground of a yard, and the three steps of an Egyptian building site."""

import math

from kit import furniture, props

from . import goods, palette as e
from .outline import corner
from .walls import LEAN


def yard(part, points, z=0.02, color=None, soft=2):
    """Sand and beaten earth in front of a building."""
    furniture.ground(part, points, z, color=color or e.SAND, soft=soft)


def stair(part, x, y, way, width, height, count):
    """A solid stair of mud brick. It starts at (x, y) and goes up along `way`, a direction in degrees."""
    run, rise = 0.29, height / count
    with part.placed(x, y, 0, turn=way):
        for i in range(count):
            part.box(run * (i + 0.5), 0, 0, run + 0.004, width, rise * (i + 1), e.MUD_PALE if i % 2 else e.MUD, bevel=0.0)


# --- the building site ---------------------------------------------------------------------------------


def marked(part, x0, y0, x1, y1, bricks=True):
    """Pegs with ropes, silt in a pit, and rows of new bricks that dry in the sun."""
    yard(part, [(x0 - 0.6, y0 - 0.6), ((x0 + x1) / 2, y0 - 0.9), (x1 + 0.6, y0 - 0.6), (x1 + 0.8, (y0 + y1) / 2), (x1 + 0.6, y1 + 0.6), ((x0 + x1) / 2, y1 + 0.8), (x0 - 0.6, y1 + 0.6), (x0 - 0.8, (y0 + y1) / 2)], 0.03)
    pegs = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    for p, q in zip(pegs, pegs[1:] + pegs[:1]):
        part.box(*p, 0, 0.09, 0.09, 0.6, e.PALM_WOOD, bevel=0.0, taper=0.8)
        part.beam((*p, 0.48), (*q, 0.48), 0.028, 0.028, e.LINEN[0], ends=False)
    if bricks:
        drying(part, (x0 + x1) / 2 - (x1 - x0) * 0.16, (y0 + y1) / 2, min(6, round((x1 - x0) * 0.7)), 4)
        pit(part, x1 - (x1 - x0) * 0.2, y0 + (y1 - y0) * 0.35)


def drying(part, x, y, across, rows):
    """Wet bricks in rows. Each one comes out of a wooden mold."""
    for i in range(across):
        for j in range(rows):
            part.box(x + (i - (across - 1) / 2) * 0.36, y + (j - (rows - 1) / 2) * 0.52, 0.03, 0.2, 0.38, 0.11, e.WET_BRICKS if j < rows // 2 else e.BRICKS, bevel=0.0, jitter=0.01)
    mold_y = y - (rows / 2 + 0.35) * 0.52
    for side in (-1, 1):
        part.box(x + side * 0.13, mold_y, 0.03, 0.04, 0.62, 0.12, e.WOOD, bevel=0.0)
        part.box(x, mold_y + side * 0.2, 0.03, 0.22, 0.04, 0.12, e.WOOD, bevel=0.0)


def pit(part, x, y, size=0.6):
    """A shallow pit with wet silt and straw, and a hoe."""
    part.lathe(x, y, 0.02, [(size, 0), (size * 0.92, 0.12), (size * 0.75, 0.13), (size * 0.68, 0.05)], e.SILT, sides=10, smooth=False, top=False, wobble=0.05)
    part.lathe(x, y, 0.03, [(size * 0.72, 0.02), (size * 0.2, 0.05)], e.WET_BRICKS[2], sides=10)
    goods.hoe(part, x + size * 0.5, y + size * 0.3, 0.05, turn=60, tilt=20)


def brick_walls(part, corners, height, share=1.0, door=(), thick=0.4, wide=1.3, lean=LEAN, rest=None):
    """Bricks with no plaster yet. With share under 1 the walls end in steps. door lists (side, from, to).

    rest is (side, u): a ladder leans on the inside of the wall there.
    """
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
                    if share < 1 and rest and rest[0] == n and low + i * step <= rest[1] <= low + (i + 1) * step:
                        tall = height * share
                        _ladder(part, rest[1], thick, tall)
                    rows = max(2, round(tall / 0.48))
                    for row in range(rows):
                        z = tall * row / rows
                        # A wall that leans has a corner that moves in with it.
                        left = lean * z if i == 0 and low == 0 else 0.004
                        right = lean * z if i == count - 1 and high == length else 0.004
                        w = step - left - right
                        part.box(low + i * step + left + w / 2, lean * z + (thick - lean * z) / 2 + (row % 2) * 0.012, z, w, thick - lean * z, tall / rows - 0.01, e.BRICKS, bevel=0.0)


def beams(part, corners, height, way="x", mats=True, inset=0.2):
    """Palm logs over the walls, and the first mats of the roof on them."""
    low, high = corner(corners, 0, inset), corner(corners, 2, inset)
    long, across = (high.y - low.y, (low.x, high.x)) if way == "x" else (high.x - low.x, (low.y, high.y))
    count = max(2, round(long / 0.9))
    for i in range(count):
        v = (low.y if way == "x" else low.x) + 0.15 + (long - 0.3) * i / (count - 1)
        a, b = across[0] - 0.42, across[1] + 0.42
        points = ((a, v, height + 0.09), (b, v, height + 0.09)) if way == "x" else ((v, a, height + 0.09), (v, b, height + 0.09))
        part.rod(*points, 0.09, e.PALM_WOOD, sides=6, end_color=e.REED[1])
    if mats:
        x1, y1 = low.x + (high.x - low.x) * (1.0 if way == "x" else 0.55), low.y + (high.y - low.y) * (0.55 if way == "x" else 1.0)
        count = max(3, round((x1 - low.x) / 0.9))
        for i in range(count):
            w = (x1 - low.x) / count
            part.box(low.x + w * (i + 0.5), (low.y + y1) / 2, height + 0.185, w - 0.03, y1 - low.y - part.rng.uniform(0, 0.3), 0.05, e.MAT, bevel=0.0, bottom=True)


def heaps(part, x, y, w=2.0):
    """Finished bricks in a stack, a jar of water and a basket of straw."""
    for i in range(4):
        for row in range(3 - (i == 3)):
            part.box(x - w * 0.3 + i * 0.32, y + (row % 2) * 0.03, 0.03 + row * 0.13, 0.29, 0.6, 0.12, e.BRICKS, bevel=0.0, jitter=0.008)
    props.basket(part, x + w * 0.35, y + 0.1, 0.03, 0.55, fill=e.REED)


def _ladder(part, u, y, height):
    """A ladder in the frame of a wall. It touches the inner edge of the top, and goes on a little over it."""
    far = 0.9
    furniture.ladder(part, (u, y + far, 0.03), (u, y + 0.05 - far * 0.35 / height, height + 0.38))


def ladder(part, foot, head):
    furniture.ladder(part, foot, head)

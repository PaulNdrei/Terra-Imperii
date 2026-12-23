"""The three steps of a building site: marks on the ground, half of the walls, and all but the roof.

A brick building uses `brick_site`. An open or a special building draws its own steps with the smaller
functions and with its own real parts, so that the site already looks like the result.
"""

import math
from dataclasses import dataclass

from mathutils import Vector

from . import furniture, palette as c, props


@dataclass
class Shape:
    """One block of a building. The roof frame is `x` or `y` (the way of the ridge), `cone` or `none`."""

    corners: list
    height: float
    rise: float
    frame: str = "x"
    door: tuple = (0, None)  # the side with the door, and where its middle is

    @property
    def box(self):
        xs, ys = [p[0] for p in self.corners], [p[1] for p in self.corners]
        return min(xs), min(ys), max(xs), max(ys)


def brick_site(model, *shapes, scaffold=((0, 0), (0, 1))):
    """Draws all three stages. scaffold lists (shape, side) for the poles and boards."""
    one, two, three = model.stages
    boxes = [s.box for s in shapes]
    marked(one, min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))
    for n, shape in enumerate(shapes):
        first_stones(one, shape)
        for part, share in ((two, 0.5), (three, 1.0)):
            part.loft([[(x, y, z) for x, y in _grown(shape.corners, 0.12)] for z in (0, 0.2 - n * 0.012)], c.STONE[1], smooth=False)
            walls(part, shape, share)
        frame(three, shape)
    for n, side in scaffold:
        corners = shapes[n].corners
        boards(two, corners[side], corners[(side + 1) % len(corners)], shapes[n].height * 0.5)
    goods(two, *shapes[0].box)


def _grown(corners, out):
    x, y = sum(p[0] for p in corners) / len(corners), sum(p[1] for p in corners) / len(corners)
    return [(p[0] + math.copysign(out, p[0] - x), p[1] + math.copysign(out, p[1] - y)) for p in corners]


# --- the first stage ---------------------------------------------------------------------------------


def marked(part, x0, y0, x1, y1, pile=True, earth=True):
    """Stakes with ropes around a patch of open earth, and the first goods."""
    if earth:
        points = [(x0 - 0.7, y0 - 0.7), ((x0 + x1) / 2, y0 - 1.0), (x1 + 0.7, y0 - 0.7), (x1 + 0.9, (y0 + y1) / 2), (x1 + 0.7, y1 + 0.7), ((x0 + x1) / 2, y1 + 0.9), (x0 - 0.7, y1 + 0.7), (x0 - 0.9, (y0 + y1) / 2)]
        furniture.ground(part, points, 0.03)
    a, b, d, e = x0 - 0.45, y0 - 0.45, x1 + 0.45, y1 + 0.45
    stakes = [(a, b), (d, b), (d, e), (a, e)]
    for p, q in zip(stakes, stakes[1:] + stakes[:1]):
        part.box(*p, 0, 0.09, 0.09, 0.85, c.PALE_WOOD, bevel=0.0, taper=0.8)
        part.beam((*p, 0.66), (*q, 0.66), 0.025, 0.025, c.LINEN, ends=False)
    if pile:
        goods(part, x0, y0, x1, y1)


def first_stones(part, shape):
    """The lowest stones, with holes where the work goes on."""
    for n, (length, place) in enumerate(_sides(part, shape)):
        with place:
            count = round(length / 0.85)
            for i in range(count):
                u = (i + 0.5) * length / count
                if _in_door(shape, n, u, length) or part.rng.random() < (0.12 if n < 2 else 0.4):
                    continue
                part.box(u, 0.2, 0, length / count - 0.05, 0.42, part.rng.uniform(0.2, 0.32), c.STONE, bevel=0.045, jitter=0.02)


def goods(part, x0, y0, x1, y1):
    """Boards, blocks and sand that wait inside the walls."""
    x, y = (x0 + x1) / 2, (y0 + y1) / 2
    props.plank_pile(part, x - (x1 - x0) * 0.2, y, 0.02, length=min(2.6, (y1 - y0) * 0.5), rows=3, turn=6)
    for i in range(6):
        part.box(x + (x1 - x0) * 0.2 + (i % 3) * 0.42 - 0.4, y + (i // 3) * 0.04, 0.03 + (i // 3) * 0.3, 0.38, 0.5, 0.29, c.STONE, bevel=0.03, jitter=0.03)
    part.lump(x + (x1 - x0) * 0.16, y - (y1 - y0) * 0.25, 0, (1.3, 1.0, 0.42), c.EARTH[1], sides=8, rough=0.1)


# --- walls and scaffolding ---------------------------------------------------------------------------


def _sides(part, shape):
    corners = shape.corners
    for a, b in zip(corners, corners[1:] + corners[:1]):
        yield math.dist(a, b), part.along(a, b)


def _in_door(shape, side, u, length, half=0.75):
    middle = length / 2 if shape.door[1] is None else shape.door[1]
    return side == shape.door[0] and abs(u - middle) < half


def walls(part, shape, share, thick=0.32):
    """Brick courses. A wall that is not ready ends in steps, because the work goes on."""
    around = sum(math.dist(a, b) for a, b in zip(shape.corners, shape.corners[1:] + shape.corners[:1]))
    wide = 1.15 if around < 40 else 1.6
    for n, (length, place) in enumerate(_sides(part, shape)):
        with place:
            middle = length / 2 if shape.door[1] is None else shape.door[1]
            spans = [(0.0, middle - 0.65), (middle + 0.65, length)] if n == shape.door[0] else [(0.0, length)]
            for low, high in spans:
                count = max(1, round((high - low) / wide))
                step = (high - low) / count
                for i in range(count if high - low > 0.1 else 0):
                    ragged = part.rng.uniform(0.68, 1.12) if share < 1 else 1.0
                    rows = 4 if share < 1 else max(5, round(shape.height / 0.5))
                    tall = (shape.height * share * ragged - 0.2) / rows
                    for row in range(rows):
                        color = c.STONE if row % 3 == 0 else c.BRICK
                        part.box(low + (i + 0.5) * step, thick / 2, 0.2 + row * tall, step - 0.012, thick - (row % 2) * 0.03, tall - 0.012, color, bevel=0.0)


def boards(part, a, b, height, ladder=True):
    """Poles and a walking board in front of a wall."""
    length = math.dist(a, b)
    count = max(2, round(length / 2.2))
    with part.along(a, b):
        for i in range(count + 1):
            x = length * i / count
            part.rod((x, -1.15, 0), (x + 0.05, -1.12, height + 1.5), 0.055, c.PALE_WOOD, sides=5)
            part.beam((x, -1.3, height + 0.1), (x, 0.25, height + 0.1), 0.08, 0.08, c.WOOD)
            if i < count:
                part.beam((x, -1.2, 0.2), (x + length / count, -1.2, height + 0.9), 0.05, 0.05, c.WOOD, ends=False)
        for i, y in enumerate((-1.0, -0.72, -0.44)):
            part.box(length / 2 + (i - 1) * 0.1, y, height + 0.14, length + 0.5, 0.25, 0.05, c.PALE_WOOD, bevel=0.0, bottom=True)
        part.beam((-0.2, -1.17, height + 1.05), (length + 0.2, -1.17, height + 1.05), 0.06, 0.06, c.PALE_WOOD)
        if ladder:
            furniture.ladder(part, (0.9, -2.0, 0), (0.9, -1.1, height + 0.6))


# --- the wood of the roof ----------------------------------------------------------------------------


def frame(part, shape):
    x0, y0, x1, y1 = shape.box
    if shape.frame == "x":
        trusses(part, x0, y0, x1, y1, shape.height, shape.rise)
    elif shape.frame == "y":
        with part.placed((x0 + x1) / 2, (y0 + y1) / 2, 0, turn=90):
            w, d = (y1 - y0) / 2, (x1 - x0) / 2
            trusses(part, -w, -d, w, d, shape.height, shape.rise)
    elif shape.frame == "cone":
        top = Vector(((x0 + x1) / 2, (y0 + y1) / 2, shape.height + shape.rise - 0.1))
        rims = [Vector((*p, shape.height + 0.06)) for p in shape.corners]
        for p, q in zip(rims, rims[1:] + rims[:1]):
            part.beam(p, q, 0.16, 0.16, c.WOOD)
            part.beam(p + (p - top) * 0.1, top, 0.12, 0.15, c.PALE_WOOD)
            for t in (0.35, 0.7):
                part.beam(p.lerp(top, t) + Vector((0, 0, 0.08)), q.lerp(top, t) + Vector((0, 0, 0.08)), 0.07, 0.07, c.PALE_WOOD)


def trusses(part, x0, y0, x1, y1, height, rise, step=1.7, post=True):
    """Triangles of wood across the building, a ridge and long battens."""
    middle, half = (y0 + y1) / 2, (y1 - y0) / 2
    out, pitch, top = 0.3, rise / half, height + rise - 0.08
    count = max(2, round((x1 - x0) / step))
    for i in range(count + 1):
        x = x0 + 0.12 + (x1 - x0 - 0.24) * i / count
        part.beam((x, y0 - 0.1, height + 0.05), (x, y1 + 0.1, height + 0.05), 0.13, 0.16, c.WOOD)
        if post:
            part.beam((x, middle, height + 0.1), (x, middle, top - 0.05), 0.13, 0.13, c.WOOD)
        for side in (-1, 1):
            part.beam((x, middle + side * (half + out), height - out * pitch), (x, middle, top), 0.11, 0.15, c.PALE_WOOD)
    part.beam((x0 - 0.3, middle, top + 0.05), (x1 + 0.3, middle, top + 0.05), 0.13, 0.16, c.WOOD)
    for side in (-1, 1):
        for t in (0.3, 0.65):
            part.beam((x0 - 0.3, middle + side * half * (1 - t), height + rise * t + 0.03), (x1 + 0.3, middle + side * half * (1 - t), height + rise * t + 0.03), 0.08, 0.07, c.PALE_WOOD)

"""Yards, dry stone walls, terraces with grain, stairs, and the three steps of a building site with walls of stone."""

import math

from kit import furniture, stages
from mathutils import Vector

from . import goods, palette as p, plants, roofs


def yard(part, points, z=0.02, color=None, soft=2, rings=3):
    furniture.ground(part, points, z, color=color or p.EARTH, soft=soft, rings=rings)


def around(x0, y0, x1, y1, out=0.6):
    """The outline of a yard that is a little larger than a rectangle."""
    return [(x0 - out, y0 - out), (x1 + out, y0 - out), (x1 + out, y1 + out), (x0 - out, y1 + out)]


def round_floor(part, x, y, r, z, color=p.FLOOR, count=18, rings=2):
    furniture.ground(part, [(x + math.cos(math.tau * i / count) * r, y + math.sin(math.tau * i / count) * r) for i in range(count)], z, color=color, soft=0, rings=rings)


def flags(part, x0, y0, x1, y1, z, size=0.85, color=p.FLAG):
    furniture.paving(part, x0, y0, x1, y1, z, size=size, colors=color, gap=0.0)


def dry_wall(part, points, high=0.8, thick=0.42, color=p.RUBBLE, step=0.55, rows=3, z=0.0, closed=False):
    """Stones on stones with no mortar. The top is uneven, and the wall is thicker at its foot."""
    line = [Vector(points[0])]
    for a, b in zip(points, points[1:] + (points[:1] if closed else [])):
        count = max(1, round(math.dist(a, b) / step))
        line += [Vector(a).lerp(Vector(b), k / count) for k in range(1, count + 1)]
    if closed:
        line.pop()
    r, rings = part.rng, []
    for n, here in enumerate(line):
        last = len(line) - 1
        before = (here - line[n - 1]).normalized() if n or closed else (line[1] - here).normalized()
        after = (line[(n + 1) % len(line)] - here).normalized() if n < last or closed else before
        a, b = Vector((-before.y, before.x)), Vector((-after.y, after.x))
        side = (a + b) / (1 + a.dot(b))
        shape = [(1 - 0.3 * k / rows, k / rows) for k in range(rows + 1)]
        shape = shape + [(-s, t) for s, t in shape[::-1]]
        top = high * r.uniform(0.9, 1.08)
        rings.append([(*(here + side * (s * thick / 2 + r.uniform(-0.02, 0.02))), z + (t * top + (r.uniform(-0.03, 0.03) if 0 < t < 1 else 0))) for s, t in shape])
    if closed:
        rings.append(rings[0])
    part.loft(rings, lambda _r, _s: part.pick(color, 0.05), smooth=False, bottom=not closed, top=not closed)


def terrace(part, points, high, rows=2, crop=p.CROP, gap=0.42, size=0.45, wall=0.36, z=0.0, stone=0.55, grow=True, turn=None):
    """A step of the hill: dark soil behind a dry stone wall, with rows of grain. points turn left, seen from above."""
    dry_wall(part, points, high + 0.05, wall, step=stone, rows=rows, z=z, closed=True)
    part.face([(*q, z + high - 0.06) for q in points], part.pick(p.SOIL, 0.02))
    if not grow:
        return
    low, top = [min(q[k] for q in points) for k in (0, 1)], [max(q[k] for q in points) for k in (0, 1)]
    turn = (top[0] - low[0] < top[1] - low[1]) if turn is None else turn
    long, short = (1, 0) if turn else (0, 1)
    lines = max(1, round((top[short] - low[short] - wall * 1.6) / gap))
    for k in range(lines):
        s = low[short] + (top[short] - low[short]) * (k + 0.5) / lines
        steps = max(1, round((top[long] - low[long]) / gap))
        for n in range(steps):
            t = low[long] + (top[long] - low[long]) * (n + 0.5) / steps + part.rng.uniform(-0.06, 0.06)
            x, y = (s, t) if turn else (t, s)
            if _inside(points, x, y, wall * 0.75):
                plants.ears(part, x, y, z + high - 0.07, size * part.rng.uniform(0.85, 1.15), crop)


SLOPE = ((1, 0), (0.8, 0.4), (0.5, 0.62), (0.24, 0.95), (-0.02, 1.0))  # a small step in the middle, as cattle make it


def bank(part, path, high, wide, tufts=(), color=p.TURF, slope=SLOPE):
    """Earth against a wall. path holds the places at the wall, turning right seen from above: x, y, the way out, and the shares of height and width.

    tufts are the numbers of the places with grass.
    """
    rows, r = [], part.rng
    for x, y, a, c, h, w in path:
        far = wide * w * r.uniform(0.9, 1.12)
        rows.append([(x + a * far * t, y + c * far * t, high * h * z * r.uniform(0.94, 1.05)) for t, z in slope])
    for one, two in zip(rows, rows[1:]):
        for k in range(len(slope) - 1):
            tone = p.EARTH if k == 1 else color
            quad = [one[k], one[k + 1], two[k + 1], two[k]]
            part.face(quad[:3], part.pick(tone, 0.04))
            part.face([quad[0], *quad[2:]], part.pick(tone, 0.04))
    for n in tufts:
        for k in (1, 3):
            x, y, z = rows[n][k]
            plants.grass(part, x, y, z - 0.04, 0.5)


def _inside(points, x, y, room):
    """Whether a place lies in the outline, at least `room` metres from its edge."""
    for a, b in zip(points, points[1:] + points[:1]):
        way = Vector(b) - Vector(a)
        if (way.x * (y - a[1]) - way.y * (x - a[0])) / way.length < room:
            return False
    return True


def stair(part, x, y, way, width, height, count, run=0.3, z=0.0, color=p.GRAY, bevel=0.0):
    """Solid steps of stone. They start at (x, y) and go up along `way`, a direction in degrees."""
    with part.placed(x, y, z, turn=way):
        for k in range(count):
            part.box(run * (k + 0.5), 0, 0, run + 0.004, width, height / count * (k + 1), color, bevel=bevel)


def ladder(part, foot, head, width=0.46, steps=7):
    turn = math.degrees(math.atan2(head[1] - foot[1], head[0] - foot[0])) - 90
    with part.placed(*foot, turn=turn):
        furniture.ladder(part, (0, 0, 0), (0, math.dist(foot[:2], head[:2]), head[2] - foot[2]), width, steps)


# --- the building site -----------------------------------------------------------------------------------


def marked(part, x0, y0, x1, y1, pile=None, beams=None, out=0.45, turn=90.0):
    """Stakes and ropes, a heap of rough stones and beams that wait. pile and beams are their places."""
    yard(part, around(x0, y0, x1, y1, out), 0.03)
    stages.marked(part, x0 + 0.35, y0 + 0.35, x1 - 0.35, y1 - 0.35, pile=False, earth=False)
    x, y, w, d = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0
    stones(part, *(pile or (x + w * 0.2, y + d * 0.12)))
    bx, by = beams or (x - w * 0.2, y - d * 0.1)
    wood(part, bx, by, min(2.6, d * 0.5), turn=turn)


def stones(part, x, y, count=11, color=p.RUBBLE, z=0.02):
    """Rough stones from the hill, in a low heap. The last three lie on the middle of the others."""
    for k in range(count):
        n = k - count + 3
        a, far, up = (k * 2.4, 0.33 * math.sqrt(k), 0.0) if n < 0 else (n * 2.1 + 0.8, 0.24, 0.2)
        part.box(x + math.cos(a) * far, y + math.sin(a) * far, z + up * 0.98, part.rng.uniform(0.38, 0.55), part.rng.uniform(0.3, 0.42), 0.21, color, bevel=0.0, jitter=0.03, bottom=up > 0)


def wood(part, x, y, length=2.4, count=5, z=0.03, turn=90.0):
    """Beams on two short logs, so that they stay dry."""
    with part.placed(x, y, z, turn=turn):
        for s in (-0.32, 0.32):
            part.box(length * s, 0, 0, 0.14, count * 0.24 + 0.1, 0.12, p.STICKS, bevel=0.0)
        for k in range(count):
            part.box(part.rng.uniform(-0.08, 0.08), (k - (count - 1) / 2) * 0.235, 0.118, length, 0.17, 0.17, p.BEAM, bevel=0.0, bottom=True)


def inside(part, x0, y0, x1, y1, z=0.03):
    """Earth up to the corners of a room. A round yard alone leaves green corners inside the walls."""
    roofs.floor(part, x0 + 0.1, y0 + 0.1, x1 - 0.1, y1 - 0.1, z, p.EARTH, 2.6)


def fill(part, places, z=0.036, color=p.EARTH, size=2.4):
    """Earth inside a foundation that goes in and out. places are rectangles that touch and do not lie on each other."""
    for place in places:
        roofs.floor(part, *place, z, color, size)


def layers(part, corners, height, share=1.0, doors=(), thick=0.42, bay=1.5, row=0.34, closed=True, color=p.SANDSTONE, wood=(1.0, 2.1), low=0.0):
    """Layers of stone with long beams between them. A wall that is not ready ends in steps. doors holds (side, from, to)."""
    for n in range(len(corners) if closed else len(corners) - 1):
        a, b = corners[n], corners[(n + 1) % len(corners)]
        length, at, spans = math.dist(a, b), 0.0, []
        for _side, start, end in sorted(d for d in doors if d[0] == n):
            spans.append((at, start))
            at = end
        spans.append((at, length))
        with part.along(a, b):
            for start, end in spans:
                if end - start < 0.12:
                    continue
                pieces = max(1, round((end - start) / bay))
                step = (end - start) / pieces
                for i in range(pieces):
                    tall = (height - low) * (share * part.rng.uniform(0.66, 1.14) if share < 1 else 1.0)
                    rows = max(2, round(tall / row))
                    for k in range(rows):
                        z, high = low + tall * k / rows, tall / rows
                        beam = any(z <= w < z + high for w in wood)
                        shift = 0.0 if beam else 0.03 if k % 2 else 0.018
                        part.box(start + (i + 0.5) * step, thick / 2, z, step - 0.01, thick - shift * 2, high - 0.008, p.BEAM if beam else color, bevel=0.0, bottom=k > 0)


def beams(part, x0, y0, x1, y1, z, share=0.5, step=0.75):
    """Cross beams on the walls, and the first branches of the roof on them."""
    count = max(2, round((x1 - x0) / step))
    for k in range(count + 1):
        x = x0 + 0.12 + (x1 - x0 - 0.24) * k / count
        part.box(x, (y0 + y1) / 2, z - 0.012, 0.16, y1 - y0 + 0.4, 0.15, p.BEAM, bevel=0.0, bottom=True)
    lines = max(1, round((y1 - y0) * share / 0.3))
    for k in range(lines if share else 0):
        part.box((x0 + x1) / 2 + part.rng.uniform(-0.08, 0.08), y1 - 0.3 * (k + 0.5), z + 0.135, x1 - x0, 0.24, 0.06, p.STICKS, bevel=0.0, bottom=True)


def scaffold(part, a, b, height, ladder=True):
    stages.boards(part, a, b, height, ladder)


def heaps(part, x, y):
    """Stones, a basket of mud and a hammer that wait at the wall."""
    stones(part, x, y, 9)
    goods.basket(part, x + 1.05, y - 0.15, 0.03, 0.5, fill=p.SOIL[0])

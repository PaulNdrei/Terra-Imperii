"""Lines around a building, and the solid things that follow them: parapets, yard walls and basins."""

import math

from mathutils import Vector

from . import palette as p


def inset(corners, i, size):
    """The corner i of the line that lies `size` metres farther in. The corners turn left, seen from above."""
    here = Vector(corners[i][:2])
    one = (here - Vector(corners[i - 1][:2])).normalized()
    two = (Vector(corners[(i + 1) % len(corners)][:2]) - here).normalized()
    a, b = Vector((-one.y, one.x)), Vector((-two.y, two.x))
    return here + (a + b) * (size / (1 + a.dot(b)))


def _cut(corners, size, bevel):
    """All corners of the line with a small cut, so that no edge is sharp."""
    tips = [inset(corners, i, size) for i in range(len(corners))]
    result = []
    for i, tip in enumerate(tips):
        for other in (tips[i - 1], tips[(i + 1) % len(tips)]):
            result.append(tip + (other - tip).normalized() * bevel)
    return result


def parapet(part, corners, low, high, color=p.LIME, thick=0.22, out=0.0, cap=None):
    """A closed wall around a flat roof, with soft edges. Corners that turn right make the edge of a hole in the roof."""
    bevel = 0.05
    levels = [(-out, low), (-out, high - bevel), (bevel - out, high), (thick - bevel, high), (thick, high - bevel), (thick, low)]
    rings = [[(*point, z) for point in _cut(corners, size, 0.05)] for size, z in levels]
    tones = [part.pick(color, 0.015), part.pick(cap or color, 0.015)]
    part.loft(rings, lambda r, _s: tones[1 if 0 < r < 4 else 0], smooth=False, top=False)


def merlons(part, corners, z, step=1.0, size=0.6, color=p.LIME, thick=0.2, sides=None):
    """Battlements in steps, as on the shrines of Phoenicia. They stand on a parapet."""
    for i in range(len(corners)) if sides is None else sides:
        a, b = corners[i], corners[(i + 1) % len(corners)]
        length = math.dist(a, b)
        count = max(1, round((length - size) / step))
        with part.along(a, b, z):
            for k in range(count + 1):
                if k == count and sides is None:
                    continue  # the next side starts with this one
                u = size / 2 + (length - size) * k / count
                for row, share in enumerate((1.0, 0.62, 0.27)):
                    part.box(u, thick / 2, size * 0.36 * row, size * share, thick - 0.02 - row * 0.012, size * 0.36, color, bevel=0.0)


def slab(part, shape, y0, y1, color):
    """A flat shape with a thickness and no hollow corner. The shape turns left, seen from the front (-y), and holds (x, z)."""
    tone = part.pick(color, 0.02)
    with part.solid():
        for points, y, way in ((shape, y0, 1), (shape, y1, -1)):
            part.face([(x, y, z) for x, z in points][::way], tone)
        for (ax, az), (bx, bz) in zip(shape, shape[1:] + shape[:1]):
            part.face([(ax, y0, az), (ax, y1, az), (bx, y1, bz), (bx, y0, bz)], tone)


def fence(part, points, height, thick=0.28, color=p.LIME, cap=None, step=1.5, foot=None):
    """The wall of a yard along open points. Its ends are the posts of a gate. foot is the color of its lowest part."""
    line = [Vector(points[0])]
    for a, b in zip(points, points[1:]):
        count = max(1, round(math.dist(a, b) / step))
        line += [Vector(a).lerp(Vector(b), k / count) for k in range(1, count + 1)]
    bevel, half = 0.05, thick / 2
    shape = [(half, 0), (half, 0.4), (half, height - bevel), (half - bevel, height), (bevel - half, height), (-half, height - bevel), (-half, 0.4), (-half, 0)]
    rings = []
    for n, here in enumerate(line):
        before = (here - line[n - 1]).normalized() if n else (line[1] - here).normalized()
        after = (line[n + 1] - here).normalized() if n < len(line) - 1 else before
        a, b = Vector((-before.y, before.x)), Vector((-after.y, after.x))
        side = (a + b) / (1 + a.dot(b))
        rings.append([(*(here + side * s), z) for s, z in shape])
    tone, top, low = part.pick(color, 0.012), part.pick(cap or color, 0.012), part.pick(foot or color, 0.012)
    part.loft(rings, lambda _r, s: top if 2 <= s <= 4 else low if s in (0, 6) else tone, smooth=False, bottom=True)


def stadium(length, width, inner=0.0, points=5):
    """A long shape with round ends, as the cisterns of Carthage have. It lies along x."""
    r = width / 2 - inner
    far = max(0.0, length / 2 - width / 2)
    result = []
    for side in (1, -1):
        for k in range(points + 1):
            a = -math.pi / 2 + math.pi * k / points
            result.append((side * (far + math.cos(a) * r), side * math.sin(a) * r))
    return result


def basin(part, x, y, z, length, width, height=0.45, turn=0.0, color=p.SANDSTONE, fill=p.WATER, level=0.12, rim=0.18, inside=None):
    """A cistern head, a vat or a bath: a low wall with round ends, and what it holds `level` metres under its edge."""
    with part.placed(x, y, z, turn=turn):
        tone, deep = part.pick(color, 0.02), part.pick(inside or color, 0.02)
        steps = [(0, 0), (0, height - 0.04), (0.04, height), (rim - 0.03, height), (rim, height - 0.03), (rim, height - level - 0.03)]
        part.loft([[(*q, h) for q in stadium(length, width, k)] for k, h in steps], lambda r, _s: deep if r > 3 else tone, smooth=False, top=False)
        if fill:
            part.face([(*q, height - level) for q in stadium(length, width, rim - 0.01)], part.pick(fill, 0.02))

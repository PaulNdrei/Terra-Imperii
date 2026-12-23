"""The line around a building, with round corners. Mud plaster never keeps a sharp edge."""

import math

from mathutils import Vector

BEND = 3  # the pieces of one round corner


def _way(a, b):
    way = Vector((b[0] - a[0], b[1] - a[1]))
    return way.normalized(), way.length


def inward(way):
    return Vector((-way.y, way.x))


def corner(corners, i, inset):
    """The corner i of the outline that lies `inset` metres farther in."""
    before, _ = _way(corners[i - 1], corners[i])
    after, _ = _way(corners[i], corners[(i + 1) % len(corners)])
    one, two = inward(before), inward(after)
    return Vector(corners[i][:2]) + (one + two) * (inset / (1 + one.dot(two)))


def arc(corners, i, inset, radius):
    """The points of a round corner, and the directions that look out of it."""
    before, _ = _way(corners[i - 1], corners[i])
    after, _ = _way(corners[i], corners[(i + 1) % len(corners)])
    tip = corner(corners, i, inset)
    a, b = tip - before * radius, tip + after * radius
    result = []
    for k in range(BEND + 1):
        t = k / BEND
        point = a * (1 - t) ** 2 + tip * 2 * t * (1 - t) + b * t**2
        out = -(inward(before) * (1 - t) + inward(after) * t)
        result.append((point, out.normalized()))
    return result


def _between(corners, i, low, high, share, radius):
    """A point of the side i. An end that is None moves with its corner, and the edge of a gap stays in its place."""
    way, _ = _way(corners[i], corners[(i + 1) % len(corners)])
    start = Vector(corners[i][:2])

    def point(inset):
        one = (corner(corners, i, inset) - start).dot(way) + radius if low is None else low
        two = (corner(corners, (i + 1) % len(corners), inset) - start).dot(way) - radius if high is None else high
        return start + way * (one + (two - one) * share) + inward(way) * inset

    return point


def runs(corners, gaps=(), step=1.2, radius=0.18):
    """The line as pieces without the gaps. A gap is (side, from, to). Each point is a function of the inset.

    One closed piece comes back when there is no gap. The same call with another inset gives the same number of points.
    """
    points = []  # each is a function of the inset, or None for a gap
    for i in range(len(corners)):
        for k in range(BEND + 1):
            points.append(lambda inset, i=i, k=k: arc(corners, i, inset, radius)[k][0])
        _, length = _way(corners[i], corners[(i + 1) % len(corners)])
        holes = sorted((low, high) for side, low, high in gaps if side == i)
        spans, at = [], radius
        for low, high in holes:
            spans.append((at, low))
            at = high
        spans.append((at, length - radius))
        for n, (low, high) in enumerate(spans):
            count = max(1, round((high - low) / step))
            shares = [j / count for j in range(count + 1)]
            shares = shares[(n == 0) : len(shares) - (n == len(spans) - 1)]  # the round corners hold these points
            points += [_between(corners, i, None if n == 0 else low, None if n == len(spans) - 1 else high, t, radius) for t in shares]
            if n < len(spans) - 1:
                points.append(None)
    if None not in points:
        return [points], True
    first = points.index(None)
    points = points[first + 1 :] + points[: first + 1]
    result, now = [], []
    for point in points:
        if point is None:
            result.append(now)
            now = []
        else:
            now.append(point)
    return result, False


def rim(part, corners, low, high, color, inset=0.0, thick=0.26, lean=0.07, gaps=(), radius=0.18, step=1.2, bands=(), wave=0.02, soft=0.07, cap=None):
    """A wall that nobody looks through: a parapet, or the wall of a yard. Its top is round and a little uneven.

    bands is a list of (up to this height, color), and cap is the color of the top. The outer face leans in, and the inner face is upright.
    """
    pieces, closed = runs(corners, gaps, step, radius)
    tall = high - low
    count = max(1, round(tall / 0.9))
    levels = sorted({low, high - soft, *(low + (tall - soft) * i / count for i in range(1, count)), *(b[0] for b in bands if low < b[0] < high - soft)})
    for points in pieces:
        rise = [part.rng.uniform(-wave, wave) for _ in points]
        rings = [[(*p(inset + lean * (z - low)), z + (rise[n] if z == levels[-1] else 0)) for n, p in enumerate(points)] for z in levels]
        top = inset + lean * tall
        inner = max(inset + thick, top + soft * 2.4)
        rings.append([(*p(top + soft), high + rise[n]) for n, p in enumerate(points)])
        rings.append([(*p(inner - soft), high + rise[n]) for n, p in enumerate(points)])
        rings += [[(*p(inner), z + (rise[n] if z == levels[-1] else 0)) for n, p in enumerate(points)] for z in (levels[-1], low)]

        def shade(r, _s, levels=levels):
            if cap and len(levels) - 2 < r < len(levels) + 2:
                return part.pick(cap, 0.02)
            height = levels[r] if r < len(levels) else high
            return part.pick(next((b[1] for b in bands if height < b[0] - 0.01), color), 0.022)

        part.loft(rings, shade, closed=closed, top=False)
        if not closed:
            for n, other in ((0, 1), (-1, -2)):
                end = [Vector(ring[n]) for ring in rings]
                away = end[0] - Vector(rings[0][other])
                if (end[1] - end[0]).cross(end[-1] - end[0]).dot(away) < 0:
                    end.reverse()
                part.face(end, part.pick(color, 0.02))


def cornice(part, corners, z, height=0.5, out=0.28, inset=0.0, colors=(), step=0.24, roll=None, floor=None, sunk=0.2):
    """The hollow Egyptian cornice with painted leaves, and a round bar under it.

    With floor, a color, its top is the edge of a flat roof that lies `sunk` metres deeper.
    """
    points = runs(corners, step=step, radius=0.06)[0][0]
    few = runs(corners, step=4.0, radius=0.06)[0][0]  # one color needs few points
    if roll:
        size = 0.075
        ring = [(math.cos(a) * size, math.sin(a) * size) for a in (math.tau * i / 6 - math.pi / 2 for i in range(6))]
        ring = ring[:4]
        part.loft([[(*p(inset - x), z + y) for p in few] for x, y in ring], lambda *_: roll, top=False)
        z += size
    profile = [(0.0, 0.0), (0.03, 0.4), (0.3, 0.76), (1.0, 1.0)]
    tones = [part.pick(tone, 0.02) for tone in colors]
    rings = [[(*p(inset - out * x), z + height * y) for p in points] for x, y in profile]
    part.loft(rings, lambda _r, s: tones[s % len(tones)], smooth=False, top=False)
    edge = colors[1]
    if floor:
        back = 0.34
        rings = [[(*p(inset - out - 0.02 + k), z + height + y) for p in few] for k, y in ((0.06, -0.006), (0, 0), (0, 0.12), (0.04, 0.16), (back, 0.16), (back, 0.16 - sunk))]
        part.loft(rings, lambda *_: edge, smooth=False, top=False)
        surface(part, corners, z + height + 0.17 - sunk, floor, inset=inset - out + back - 0.06, size=1.8)
        return
    rings = [[(*p(inset - out - 0.02 + k), z + height + y) for p in few] for k, y in ((0.06, -0.006), (0, 0), (0, 0.12), (0.04, 0.16))]
    part.loft(rings, lambda *_: edge, smooth=False)


def surface(part, corners, z, color, inset=0.3, size=1.5):
    """A flat floor or roof inside a rectangle. A grid gives the soft shadow its points."""
    low, high = corner(corners, 0, inset), corner(corners, 2, inset)
    nx, ny = max(1, round((high.x - low.x) / size)), max(1, round((high.y - low.y) / size))
    shift = {(i, j): part.rng.uniform(-0.18, 0.18) for i in range(nx + 1) for j in range(ny + 1)}

    def at(i, j):
        x = low.x + (high.x - low.x) * (i + (shift[i, j] if 0 < i < nx else 0)) / nx
        y = low.y + (high.y - low.y) * (j + (shift[j % (nx + 1), i % (ny + 1)] if 0 < j < ny else 0)) / ny
        return (x, y, z)

    for i in range(nx):
        for j in range(ny):
            part.face([at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], part.pick(color, 0.02))

"""The line around a building: a rectangle with round corners. With large corners it is a house with round ends, or a circle."""

import math


def rounded(hx, hy, r, cx=0.0, cy=0.0, bend=4, step=9.0):
    """Points that turn left, seen from above. The line starts in the middle of the front, at (cx, cy - hy).

    r is the radius of a corner, and bend the pieces of one corner. step is the longest straight piece.
    """
    r = max(0.0, min(r, hx, hy))
    corners = []
    for sx, sy, start in ((1, -1, -90), (1, 1, 0), (-1, 1, 90), (-1, -1, 180)):
        for k in range(bend + 1 if r > 0 else 1):
            a = math.radians(start + 90 * k / bend)
            corners.append((cx + sx * (hx - r) + math.cos(a) * r, cy + sy * (hy - r) + math.sin(a) * r))
    line = [(cx, cy - hy), *corners]
    points = []
    for a, b in zip(line, line[1:] + line[:1]):
        long = math.dist(a, b)
        if long < 1e-4:
            continue
        count = max(1, math.ceil(long / step - 1e-6))
        points += [(a[0] + (b[0] - a[0]) * k / count, a[1] + (b[1] - a[1]) * k / count) for k in range(count)]
    return points


def length(points):
    return sum(math.dist(a, b) for a, b in zip(points, points[1:]))


def cut(points, low, high):
    """The piece of an open line between two distances from its start."""
    result, gone = [], 0.0
    for a, b in zip(points, points[1:]):
        long = math.dist(a, b)
        for at in (low, high):
            if gone - 1e-6 <= at <= gone + long + 1e-6:
                t = min(1.0, max(0.0, (at - gone) / long))
                point = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
                if not result or math.dist(result[-1], point) > 1e-3:
                    result.append(point)
        gone += long
        if low + 1e-3 < gone < high - 1e-3 and math.dist(result[-1], b) > 1e-3:
            result.append(b)
    return result


def at(points, distance):
    """The place at a distance from the start, and the angle of the line there in degrees."""
    gone = 0.0
    for a, b in zip(points, points[1:]):
        long = math.dist(a, b)
        if distance <= gone + long + 1e-6:
            t = (distance - gone) / long
            return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
        gone += long
    raise ValueError(f"the line has only {gone:.2f} m, not {distance:.2f} m")


def clip(piece, line):
    """The part of a flat piece that lies inside a closed line. The line turns left and has no corner that goes in."""
    for a, b in zip(line, [*line[1:], line[0]]):
        sides = [(b[0] - a[0]) * (q[1] - a[1]) - (b[1] - a[1]) * (q[0] - a[0]) for q in piece]
        kept = []
        for k, (q, s) in enumerate(zip(piece, sides)):
            before, r = piece[k - 1], sides[k - 1]
            if (s < 0) != (r < 0):
                t = r / (r - s)
                kept.append(tuple(u + (v - u) * t for u, v in zip(before, q)))
            if s >= 0:
                kept.append(q)
        piece = [q for k, q in enumerate(kept) if math.dist(q, kept[k - 1]) > 1e-4]
    return piece


def offset(points, inward, closed=False):
    """The same line farther to the left, which is the inside of a line that turns left."""
    result, count = [], len(points)
    for i, point in enumerate(points):
        before = points[i - 1] if i or closed else None
        after = points[(i + 1) % count] if i < count - 1 or closed else None
        ways = []
        for a, b in ((before, point), (point, after)):
            if a and b:
                long = math.dist(a, b)
                ways.append((-(b[1] - a[1]) / long, (b[0] - a[0]) / long))
        x, y = sum(w[0] for w in ways), sum(w[1] for w in ways)
        size = math.hypot(x, y)
        x, y = x / size, y / size
        k = inward / max(0.3, x * ways[0][0] + y * ways[0][1])
        result.append((point[0] + x * k, point[1] + y * k))
    return _unfold(points, result)


def _unfold(points, moved):
    """A round corner that moves farther in than its radius folds over itself. All its points become one sharp corner."""

    def turned(i):
        a, b, c, d = points[i], points[i + 1], moved[i], moved[i + 1]
        return (b[0] - a[0]) * (d[0] - c[0]) + (b[1] - a[1]) * (d[1] - c[1]) < 1e-9

    i, last = 0, len(points) - 1
    while i < last:
        if not turned(i):
            i += 1
            continue
        end = i
        while end < last and turned(end):
            end += 1
        if 0 < i and end < last:
            tip = _cross(moved[i - 1], points[i - 1], points[i], moved[end + 1], points[end], points[end + 1])
            if tip:
                moved[i : end + 1] = [tip] * (end + 1 - i)
        i = end
    return moved


def _cross(p1, a, b, p2, c, d):
    """The place where the line through p1 with the direction a to b meets the line through p2 with the direction c to d."""
    ux, uy, vx, vy = b[0] - a[0], b[1] - a[1], d[0] - c[0], d[1] - c[1]
    under = ux * vy - uy * vx
    if abs(under) < 1e-9:
        return None
    t = ((p2[0] - p1[0]) * vy - (p2[1] - p1[1]) * vx) / under
    return (p1[0] + ux * t, p1[1] + uy * t)

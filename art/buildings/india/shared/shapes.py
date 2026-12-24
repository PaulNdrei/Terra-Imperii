"""Small forms that many pieces share."""

import math

from . import palette as p


def disc(part, x, y, z, r, color, sides=8):
    """A flat round face that looks up."""
    part.face([(x + math.cos(k * math.tau / sides) * r, y + math.sin(k * math.tau / sides) * r, z) for k in range(sides)], part.pick(color, 0.03))


def prism(part, outline, y0, y1, color):
    """A flat shape with a thickness. The outline holds (x, z) and turns left, seen from the front (-y)."""
    shade = part.pick(color)
    with part.solid():
        part.face([(x, y0, z) for x, z in outline], shade)
        part.face([(x, y1, z) for x, z in outline[::-1]], shade)
        for (ax, az), (bx, bz) in zip(outline, outline[1:] + outline[:1]):
            part.face([(ax, y0, az), (ax, y1, az), (bx, y1, bz), (bx, y0, bz)], shade)


def ogee(half, rise, fine=True, foot=0.0):
    """The pointed arch of a gable, as (x, z) from the right foot to the left one. It bulges, and it ends in a soft point.

    foot is a straight piece under the arch. Without `fine` it has fewer corners.
    """
    side = [(half * u, foot + rise * v) for u, v in ((1.0, 0.0), (1.04, 0.24), (0.95, 0.5), (0.72, 0.74), (0.4, 0.89), (0.14, 0.97), (0.0, 1.1))]
    if not fine:
        side = [side[k] for k in (0, 2, 4, 6)]
    if foot:
        side = [(half, 0.0), *side]
    return side + [(-x, z) for x, z in side[-2::-1]]


def strip(part, line, wide, y0, y1, color):
    """A bent beam that follows a line of (x, z) from right to left over the top. `wide` goes to the outside of the arch."""
    shade = part.pick(color)
    outer = []
    count = len(line)
    for k, (x, z) in enumerate(line):
        (ax, az), (bx, bz) = line[max(0, k - 1)], line[min(count - 1, k + 1)]
        way = math.hypot(bx - ax, bz - az)
        outer.append((x + (bz - az) / way * wide, z - (bx - ax) / way * wide))
    with part.solid():
        for k in range(count - 1):
            (ax, az), (bx, bz), (cx, cz), (dx, dz) = line[k], outer[k], outer[k + 1], line[k + 1]
            part.face([(ax, y0, az), (bx, y0, bz), (cx, y0, cz), (dx, y0, dz)], shade)
            part.face([(dx, y1, dz), (cx, y1, cz), (bx, y1, bz), (ax, y1, az)], shade)
            part.face([(bx, y0, bz), (bx, y1, bz), (cx, y1, cz), (cx, y0, cz)], tuple(v * 0.96 for v in shade))
            part.face([(ax, y1, az), (ax, y0, az), (dx, y0, dz), (dx, y1, dz)], tuple(v * 0.8 for v in shade))
        for k, flip in ((0, 1), (count - 1, -1)):
            (ax, az), (bx, bz) = line[k], outer[k]
            part.face([(ax, y0, az), (ax, y1, az), (bx, y1, bz), (bx, y0, bz)][::flip], shade)


def lotus(part, x, y, z, r, petals=8, color=p.LOTUS, heart=p.GOLD, ground=None):
    """The open lotus that the carvers love, flat on a wall. It looks to -y. Pointed petals fill the whole round field."""
    dark = tuple(v * 0.8 for v in color)
    with part.solid():
        if ground:
            part.face([(x + math.cos(k * math.tau / 16) * r * 1.14, y + 0.008, z + math.sin(k * math.tau / 16) * r * 1.14) for k in range(16)], ground)
        for row, (low, high, tone) in enumerate(((0.42, 1.0, color), (0.2, 0.56, dark))):
            for k in range(petals):
                a, w = math.tau * (k + row * 0.5) / petals, math.pi / petals * 0.93
                points = [(low, -w * 0.8), (low + (high - low) * 0.55, -w), (high, 0.0), (low + (high - low) * 0.55, w), (low, w * 0.8)]
                part.face([(x + math.cos(a + t) * d * r, y - row * 0.008, z + math.sin(a + t) * d * r) for d, t in points], part.pick(tone, 0.04))
        part.face([(x + math.cos(k * math.tau / 10) * r * 0.24, y - 0.016, z + math.sin(k * math.tau / 10) * r * 0.24) for k in range(10)], heart)

"""The upper half of a plastered stone building: two mouldings, a painted band between them, and the pointed vault of each room."""

import math

from . import ground, outline, palette as p


def facade(part, hx, hy, z, h, cx=0.0, cy=0.0, color=p.RED, trim=p.LIME, lean=0.0, parapet=0.14, floor=p.FLOOR, r=0.12, step=1.6):
    """The outside from the top of the walls to the flat roof. lean moves the upper edge to the inside."""
    points = outline.rounded(hx, hy, r, cx, cy, bend=2, step=step)
    low, high = 0.24, 0.2
    levels = [(0.0, 0.0), (-0.13, 0.0), (-0.15, low - 0.05), (-0.1, low), (0.0, low + 0.01), (lean, h - high), (lean - 0.14, h - high + 0.02), (lean - 0.16, h - 0.04), (lean - 0.12, h), (lean + 0.16, h), (lean + 0.16, h - parapet)]
    tones = [trim, trim, trim, trim, color, trim, trim, trim, trim, trim]
    rings = [[(x, y, z + up) for x, y in outline.offset(points, inward, closed=True)] if abs(inward) > 1e-6 else [(x, y, z + up) for x, y in points] for inward, up in levels]
    part.loft(rings, lambda k, _s: part.pick(tones[min(k, len(tones) - 1)], 0.02), smooth=False, top=False)
    k = lean + 0.12
    ground.floor(part, cx - hx + k, cy - hy + k, cx + hx - k, cy + hy - k, z + h - parapet, floor, size=1.6)


def vault(part, x0, y0, x1, y1, z, rise, color=p.LIME, along="x", cap=0.3):
    """The inside of a corbel vault over a room: two long slopes, two upright ends and the row of capstones."""
    if along == "y":
        with part.placed((x0 + x1) / 2, (y0 + y1) / 2, 0, turn=90):
            w, d = (y1 - y0) / 2, (x1 - x0) / 2
            vault(part, -w, -d, w, d, z, rise, color)
        return
    middle, half = (y0 + y1) / 2, cap / 2
    top = z + rise
    with part.indoors():
        count = max(1, round((x1 - x0) / 1.5))
        for i in range(count):
            a, b = x0 + (x1 - x0) * i / count, x0 + (x1 - x0) * (i + 1) / count
            part.face([(b, y0, z), (a, y0, z), (a, middle - half, top), (b, middle - half, top)][::-1], part.pick(color, 0.02))
            part.face([(a, y1, z), (b, y1, z), (b, middle + half, top), (a, middle + half, top)][::-1], part.pick(color, 0.02))
            part.face([(a, middle - half, top), (a, middle + half, top), (b, middle + half, top), (b, middle - half, top)], part.pick(p.RED, 0.02))
        for x, way in ((x0, 1), (x1, -1)):
            points = [(x, y0, z), (x, y1, z), (x, middle + half, top), (x, middle - half, top)]
            part.face(points[::way], part.pick(color, 0.02))


# --- paint: flat pictures 12 mm before a wall. x goes along it, and -y looks out -------------------------


def _plate(part, points, color, y=-0.012):
    with part.solid():
        part.face([(a, y, b) for a, b in points], color)


def mat(part, x0, x1, z, h, band=0.12, back=p.CREAM, one=p.DARK_RED, disc=p.JADE):
    """The woven mat, the sign of the rule: two bands cross each other at 45 degrees, over and under."""
    _plate(part, [(x0, z), (x1, z), (x1, z + h), (x0, z + h)], back)
    count = max(1, round((x1 - x0) / h))
    w = (x1 - x0) / count
    t = band / 2 * math.sqrt(2)
    for i in range(count):
        a, b = x0 + w * i, x0 + w * (i + 1)
        up = [(a, z), (a + t, z), (b, z + h - t), (b, z + h), (b - t, z + h), (a, z + t)]
        down = [(b, z), (b, z + t), (a + t, z + h), (a, z + h), (a, z + h - t), (b - t, z)]
        first, second = (up, down) if i % 2 else (down, up)
        _plate(part, first, p.RED[0], -0.018)
        _plate(part, second, one, -0.024)
        if disc:
            k = min(w, h) * 0.13
            for u, v in ((a + w / 2, z + h * 0.87 - k * 0.3), (a + w / 2, z + h * 0.13 + k * 0.3)):
                _plate(part, [(u + math.cos(n * math.tau / 6) * k, v + math.sin(n * math.tau / 6) * k) for n in range(6)], disc, -0.018)


def band(part, x0, x1, z0, z1, color, y=-0.012):
    count = max(1, round((x1 - x0) / 1.4))
    for i in range(count):
        a, b = x0 + (x1 - x0) * i / count, x0 + (x1 - x0) * (i + 1) / count
        _plate(part, [(a, z0), (b, z0), (b, z1), (a, z1)], color, y)


def discs(part, x0, x1, z, r, count, color=p.CREAM, inner=p.JADE, sides=8):
    """A row of round discs of stucco, each with a middle of jade color."""
    for i in range(count):
        x = x0 + (x1 - x0) * (i + 0.5) / count
        for k, (size, deep, tone) in enumerate(((1.0, 0.05, color), (0.55, 0.09, inner))):
            with part.solid():
                ring = [(x + math.cos(n * math.tau / sides) * r * size, z + math.sin(n * math.tau / sides) * r * size) for n in range(sides)]
                shade = part.pick(tone, 0.02)
                part.face([(a, -deep, b) for a, b in ring], shade)
                for (a, b), (c, d) in zip(ring, ring[1:] + ring[:1]):
                    part.face([(a, -deep, b), (a, 0.02, b), (c, 0.02, d), (c, -deep, d)], shade)

"""Painted signs: compass flowers, bands of diamonds, three turning arms, shields. All look to -y, in the frame of a wall."""

import math

from . import palette as p


def flat(part, points, y, color):
    """A flat piece of paint from (x, z) corners that turn left, seen from the front."""
    with part.solid():
        part.face([(x, y, z) for x, z in points], part.pick(color, 0.015))


def _circle(x, z, r, count=16, spin=0.0, tall=1.0):
    return [(x + math.cos(spin + math.tau * i / count) * r, z + math.sin(spin + math.tau * i / count) * r * tall) for i in range(count)]


def rosette(part, x, z, r, y=-0.012, color=p.BLUE, ground=p.CREAM, rim=p.RED):
    """The flower of six petals that a compass draws, as on the painted walls of Batilly."""
    flat(part, _circle(x, z, r), y, rim)
    flat(part, _circle(x, z, r * 0.86), y - 0.007, ground)
    for i in range(6):
        a = math.tau * i / 6 + math.pi / 6
        c, s = math.cos(a), math.sin(a)
        shape = [(0.03, 0), (0.25, -0.13), (0.42, -0.165), (0.6, -0.13), (0.82, 0), (0.6, 0.13), (0.42, 0.165), (0.25, 0.13)]
        flat(part, [(x + (u * c - v * s) * r, z + (u * s + v * c) * r) for u, v in shape], y - 0.014, color)


def arms(part, x, z, r, y=-0.012, color=p.YELLOW, count=3, spin=0.0):
    """Three arms that turn around a middle point."""
    for i in range(count):
        a0 = spin + math.tau * i / count
        steps, outer, inner = 6, [], []
        for k in range(steps + 1):
            t = k / steps
            a, far, wide = a0 + t * 2.3, r * (0.1 + 0.78 * math.sin(t * math.pi * 0.62)), r * 0.17 * (1 - t * 0.55)
            outer.append((x + math.cos(a) * (far + wide), z + math.sin(a) * (far + wide)))
            inner.append((x + math.cos(a) * (far - wide), z + math.sin(a) * (far - wide)))
        with part.solid():
            shade = part.pick(color, 0.015)
            for k in range(steps):
                quad = [inner[k], outer[k], outer[k + 1], inner[k + 1]]
                part.face([(u, y, v) for u, v in quad], shade)


def frieze(part, x0, x1, z, tall=0.34, y=-0.012, ground=p.CREAM, colors=(p.RED, p.YELLOW), line=p.SOOT):
    """Diamonds in a row between two lines, as at Lyon."""
    flat(part, [(x0, z), (x1, z), (x1, z + tall), (x0, z + tall)], y, ground)
    for low in (z, z + tall - 0.05):
        flat(part, [(x0, low), (x1, low), (x1, low + 0.05), (x0, low + 0.05)], y - 0.007, line)
    count = max(1, round((x1 - x0) / (tall * 1.05)))
    w, h = (x1 - x0) / count, tall / 2 - 0.075
    for i in range(count):
        u = x0 + w * (i + 0.5)
        flat(part, [(u - w * 0.4, z + tall / 2), (u, z + tall / 2 - h), (u + w * 0.4, z + tall / 2), (u, z + tall / 2 + h)], y - 0.007, colors[i % len(colors)])


def plate(part, outline, y0, y1, color, side=None):
    """A flat thing with a thickness, from (x, z) corners that turn left, seen from the front y0."""
    shade = part.pick(color, 0.02)
    dark = part.pick(side, 0.02) if side else tuple(v * 0.8 for v in shade)
    with part.solid():
        part.face([(x, y0, z) for x, z in outline], shade)
        part.face([(x, y1, z) for x, z in outline][::-1], dark)
        for (ax, az), (bx, bz) in zip(outline, outline[1:] + outline[:1]):
            part.face([(ax, y0, az), (ax, y1, az), (bx, y1, bz), (bx, y0, bz)], dark)


def shield(part, x, y, z, tall=1.25, color=p.BLUE, sign=p.YELLOW, turn=0.0, tilt=-8.0):
    """The long oval shield, with a rib of wood and an iron boss. z is its lowest point, and it leans to the back."""
    with part.placed(x, y, z, turn=turn, tilt=tilt):
        r, up = tall * 0.24, tall / 2
        outline = _circle(0, up, r, 14, spin=math.pi / 14, tall=up / r)
        plate(part, outline, -0.025, 0.025, color, side=p.LEATHER[0])
        for k in (-1, 1):
            arms(part, 0, up + k * tall * 0.26, r * 0.62, y=-0.034, color=sign, count=3, spin=0.5 * k)
        part.beam((0, -0.045, tall * 0.13), (0, -0.045, tall * 0.87), 0.05, 0.05, p.PALE_OAK, up=(0, 1, 0))
        with part.placed(0, -0.05, up, tilt=90):
            part.lathe(0, 0, 0, [(tall * 0.1, 0), (tall * 0.085, 0.045), (tall * 0.03, 0.085)], p.IRON, sides=8)

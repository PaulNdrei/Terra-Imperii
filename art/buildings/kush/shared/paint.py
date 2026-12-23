"""Painted signs, pictures and columns: stars, the lion god, the queen, and the snake with the head of a lion.

Everything flat lies in the frame of a wall: -y looks out, x goes along the wall and z goes up.
"""

import math

from . import palette as e

PAINT = 0.014  # metres: paint lies so far in front of its wall, so that the two never flicker
UP = 0.007  # each next layer of paint


def plate(part, points, x, z, s, color, layer=0, look=1, y=0.0):
    """A flat form of paint. Its points turn left, seen from the front. look -1 mirrors it."""
    points = [(px * look, pz) for px, pz in points][::look]
    with part.solid():
        part.face([(x + px * s, y - PAINT - layer * UP, z + pz * s) for px, pz in points], color)


def disc(part, x, z, r, color, layer=0, y=0.0, sides=10):
    plate(part, [(math.cos(math.tau * i / sides), math.sin(math.tau * i / sides)) for i in range(sides)], x, z, r, color, layer, y=y)


def star(part, x, z, r, color=e.YELLOW, layer=0, y=0.0, turn=0.0):
    """A star with five points, as on the feet of the pyramids. It is five flat kites."""
    for i in range(5):
        a = math.pi / 2 + turn + math.tau * i / 5
        tip = (math.cos(a), math.sin(a))
        one, two = ((math.cos(a + d) * 0.45, math.sin(a + d) * 0.45) for d in (-math.pi / 5, math.pi / 5))
        plate(part, [(0, 0), one, tip, two], x, z, r, color, layer, y=y)


def stars(part, x0, x1, z, r, gap=0.75, color=e.YELLOW, y=0.0):
    count = max(1, round((x1 - x0) / gap))
    for i in range(count):
        star(part, x0 + (x1 - x0) * (i + 0.5) / count, z, r, color, y=y)


def stripe(part, x0, x1, z, h, color, layer=0, y=0.0):
    plate(part, [(x0, 0), (x1, 0), (x1, h), (x0, h)], 0, z, 1, color, layer, y=y)


def _person(part, x, z, s, look, skirt, wide, skin):
    """The feet, the skirt, the body and the arms, which all figures share. wide is the width of the hips."""
    w = wide

    def put(points, color, layer=0):
        plate(part, points, x, z, s, color, layer, look)

    put([(-0.12, 0), (0.06, 0), (0.0, 0.2), (-0.12, 0.2)], skin)
    put([(0.1, 0), (0.28, 0), (0.18, 0.2), (0.08, 0.2)], skin)
    put([(-w * 0.8, 0.12), (w * 0.95, 0.12), (w, 0.34), (w * 0.55, 0.56), (-w * 0.6, 0.56), (-w, 0.36)], skirt, 1)
    put([(-w * 0.55, 0.54), (w * 0.5, 0.54), (0.17, 0.82), (-0.17, 0.82)], skin)
    put([(-0.17, 0.74), (0.17, 0.74), (0.12, 0.84), (-0.12, 0.84)], e.GOLD, 1)
    put([(-0.05, 0.82), (0.05, 0.82), (0.06, 0.9), (-0.05, 0.9)], skin)
    return put


def queen(part, x, z, s, look=1):
    """The ruling queen, large and strong, with a sword in her hand and the stole of a warrior."""
    put = _person(part, x, z, s, look, e.HEMATITE, 0.27, e.SKIN)
    for i in range(3):
        put([(-0.2 + i * 0.15, 0.16), (-0.1 + i * 0.15, 0.16), (-0.1 + i * 0.15, 0.5), (-0.17 + i * 0.13, 0.5)], [e.OCHRE, e.BLUE, e.OCHRE][i], 2)
    put([(0.1, 0.72), (0.42, 0.84), (0.4, 0.91), (0.1, 0.81)], e.SKIN, 2)
    put([(0.36, 0.8), (0.42, 0.8), (0.47, 1.28), (0.4, 1.34)], e.DEEP_BLUE, 3)
    put([(-0.17, 0.8), (-0.11, 0.78), (-0.2, 0.52), (-0.27, 0.54)], e.SKIN, 2)
    _head(put, e.SKIN)
    put([(-0.09, 1.04), (0.11, 1.04), (0.1, 1.1), (-0.09, 1.1)], e.GOLD, 3)
    for k in (0.0, 0.07):  # two snakes on the brow
        put([(0.06 - k, 1.1), (0.1 - k, 1.1), (0.12 - k, 1.2), (0.08 - k, 1.2)], e.GOLD, 2)


def _head(put, skin):
    put([(-0.08, 0.89), (0.07, 0.88), (0.13, 0.94), (0.1, 1.07), (-0.02, 1.12), (-0.1, 1.05)], skin, 1)
    put([(-0.11, 0.94), (-0.03, 0.95), (-0.01, 1.05), (0.09, 1.07), (0.0, 1.14), (-0.11, 1.07)], e.BLACK, 2)


def lion_god(part, x, z, s, look=1):
    """Apedemak: the body of a man, the head of a lion, and a tall crown."""
    put = _person(part, x, z, s, look, e.OCHRE, 0.2, e.SKIN)
    put([(-0.12, 0.34), (0.12, 0.34), (0.1, 0.54), (-0.1, 0.54)], e.BLUE, 2)
    put([(0.1, 0.7), (0.36, 0.66), (0.36, 0.73), (0.1, 0.8)], e.SKIN, 2)
    put([(0.32, 0.1), (0.37, 0.1), (0.37, 1.12), (0.32, 1.12)], e.GOLD, 3)
    put([(-0.17, 0.8), (-0.11, 0.78), (-0.17, 0.5), (-0.24, 0.52)], e.SKIN, 2)
    put([(-0.17, 0.84), (0.08, 0.84), (0.1, 1.0), (0.04, 1.12), (-0.1, 1.13), (-0.2, 1.0)], e.HEMATITE, 1)
    put([(-0.02, 0.9), (0.2, 0.91), (0.22, 0.98), (0.12, 1.08), (0.0, 1.09)], e.GOLD, 2)
    put([(0.17, 0.96), (0.225, 0.97), (0.2, 1.01), (0.16, 1.01)], e.BLACK, 3)
    put([(-0.09, 1.08), (-0.02, 1.08), (-0.05, 1.16)], e.GOLD, 2)
    for k, tone in ((-0.13, e.BLUE), (-0.03, e.WHITE), (0.07, e.BLUE)):
        put([(k - 0.045, 1.14), (k + 0.045, 1.14), (k + 0.055, 1.3), (k, 1.42), (k - 0.055, 1.3)], tone, 2)
    put([(-0.2, 1.12), (0.14, 1.12), (0.14, 1.16), (-0.2, 1.16)], e.GOLD, 3)


def snake_god(part, x, z, s, look=1):
    """A snake that rises from a flower, with the arms and the head of a lion, as on the temple of Naqa."""

    def put(points, color, layer=0):
        plate(part, points, x, z, s, color, layer, look)

    for a, b in ((-0.3, -0.08), (-0.1, 0.1), (0.08, 0.3)):
        put([((a + b) / 2 * 0.3 - 0.03, 0), ((a + b) / 2 * 0.3 + 0.03, 0), (b, 0.24), ((a + b) / 2, 0.36), (a, 0.24)], e.BLUE if a == -0.1 else e.GREEN, a == -0.1)
    curve = [(math.sin(t * 5.2) * 0.13 * (1 - t * 0.4), 0.28 + t * 0.98) for t in (i / 9 for i in range(10))]
    for i, ((x0, z0), (x1, z1)) in enumerate(zip(curve, curve[1:])):
        put([(x0 - 0.075, z0), (x0 + 0.075, z0), (x1 + 0.075, z1), (x1 - 0.075, z1)], e.OCHRE if i % 2 else e.HEMATITE, 2)
    top = curve[-1][0]
    put([(top - 0.17, 1.2), (top + 0.05, 1.2), (top + 0.08, 1.4), (top - 0.05, 1.5), (top - 0.19, 1.4)], e.HEMATITE, 3)
    put([(top - 0.04, 1.25), (top + 0.18, 1.26), (top + 0.18, 1.34), (top + 0.08, 1.44), (top - 0.04, 1.44)], e.GOLD, 4)
    put([(top + 0.13, 1.31), (top + 0.19, 1.32), (top + 0.16, 1.36)], e.BLACK, 5)


def sun(part, x, z, wide, size, y=0.0):
    """The sun with two wings of two rows, over a gate."""
    disc(part, x, z, size, e.HEMATITE, 1, y)
    disc(part, x, z, size * 0.66, e.GOLD, 2, y)
    for side in (-1, 1):
        for n, tone in enumerate((e.BLUE, e.OCHRE)):
            tip, low = wide / 2 * (1 - n * 0.2) / size, 0.0 - n * 0.55
            plate(part, [(0.8, low), (tip * 0.94, low + 0.3), (tip, low + 0.75), (0.8, low + 0.5)], x, z, size, tone, 0, side, y)


# --- columns -------------------------------------------------------------------------------------------


def column(part, x, y, z, h=2.6, r=0.2, sides=9, body=e.LIME, bell=True):
    """A plastered column of brick with a red foot, painted bands and a flower for its head."""
    head = r * 2.4 if bell else r * 1.1
    neck = h - head - r * 0.45
    part.lathe(x, y, z, [(r * 1.45, 0), (r * 1.4, r * 0.5)], e.SANDSTONE, sides=sides, smooth=False)
    marks = [(r * 1.06, r * 0.5), (r * 1.03, neck * 0.3), (r * 1.02, neck * 0.34), (r * 0.92, neck - r * 1.2), (r * 0.93, neck - r * 0.8), (r * 0.93, neck - r * 0.4), (r * 0.92, neck)]
    tones = [e.HEMATITE, e.OCHRE, body, e.BLUE, e.OCHRE, e.HEMATITE]
    part.lathe(x, y, z, marks, lambda i, _s: tones[min(i, 5)], sides=sides, top=False, smooth=False)
    if bell:
        paint = [e.GREEN, e.WHITE]
        part.lathe(x, y, z, [(r * 0.88, neck), (r * 1.02, neck + head * 0.4), (r * 1.4, neck + head * 0.8), (r * 1.7, neck + head)], lambda i, s: paint[s % 2] if i else e.BLUE, sides=sides + sides % 2, smooth=False)
    else:
        part.lathe(x, y, z, [(r * 0.95, neck), (r * 1.4, neck + head * 0.7), (r * 1.4, neck + head)], e.OCHRE, sides=sides, smooth=False)
    part.box(x, y, z + neck + head - 0.01, r * 2.1, r * 2.1, r * 0.45 + 0.01, e.PALE_STONE, bevel=0.0, bottom=True)


def hathor_column(part, x, y, z, h, r):
    """A column whose head is the face of a goddess with the ears of a cow."""
    column(part, x, y, z, h - r * 1.9, r, bell=False)
    top = z + h - r * 1.9
    part.box(x, y, top - 0.005, r * 1.9, r * 1.9, r * 1.9, e.OCHRE, bevel=0.0)
    with part.placed(x, y - r * 0.95, top):
        plate(part, [(-0.5, 0.15), (0.5, 0.15), (0.62, 1.5), (-0.62, 1.5)], 0, 0, r, e.DEEP_BLUE)
        plate(part, [(-0.2, 0.3), (0.2, 0.3), (0.38, 0.8), (0.34, 1.4), (-0.34, 1.4), (-0.38, 0.8)], 0, 0, r, e.SKIN, 1)

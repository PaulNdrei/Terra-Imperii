"""The standing loom with its weights of clay, a spindle, and cotton."""

from . import goods, palette as e


def loom(part, x, y, z, turn=0.0, w=1.35, h=1.85, cloth=e.COTTON[0], stripe=e.BLUE, done=0.45):
    """Two posts carry a beam, and stones of clay pull the threads down. The weaver stands at -y.

    done is how much of the cloth is ready. The work begins at the top, so the cloth hangs there.
    """
    with part.placed(x, y, z, turn=turn):
        for s in (-1, 1):
            part.beam((s * w / 2, 0.42, 0), (s * w / 2, 0, h), 0.08, 0.08, e.ACACIA)
            part.box(s * w / 2, 0.42, 0, 0.16, 0.2, 0.08, e.WOOD, bevel=0.0)
            part.beam((s * w / 2, 0.02, h * 0.5), (s * w / 2, -0.2, h * 0.5 + 0.03), 0.045, 0.045, e.WOOD)
        part.rod((-w / 2 - 0.16, 0, h), (w / 2 + 0.16, 0, h), 0.055, e.WOOD, sides=6)
        part.rod((-w / 2 - 0.06, -0.12, h * 0.52), (w / 2 + 0.06, -0.12, h * 0.52), 0.028, e.WOOD, sides=5)
        inner, tall = w - 0.24, h - 0.1
        goods.hanging(part, 0, -0.04, h - 0.03, inner, tall * done, cloth, stripe, fringe=False)
        count = 9
        for i in range(count):
            u = -inner / 2 + inner * (i + 0.5) / count
            part.beam((u, -0.04, h - 0.05 - tall * done), (u, -0.04, 0.24), 0.022, 0.022, e.COTTON[2], ends=False)
            if i % 2 == 0:
                part.lathe(u, -0.04, 0.1, [(0.045, 0), (0.07, 0.05), (0.03, 0.15)], e.MUD_DARK, sides=6)


def line(part, a, b, z, cloths, post=True):
    """A rope between two posts with cloth on it. cloths is a list of (share of the way, width, height, ground, stripe)."""
    length = ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) ** 0.5
    if post:
        for x, y in (a, b):
            part.rod((x, y, 0), (x, y, z + 0.12), 0.055, e.ACACIA, sides=6)
    with part.along(a, b):
        part.beam((0, 0, z), (length, 0, z), 0.03, 0.03, e.ROPE, ends=False)
        for share, w, h, tone, stripe in cloths:
            goods.hanging(part, length * share, 0, z + 0.02, w, h, tone, stripe)


def dye_jar(part, x, y, z, color=e.BLUE, size=0.75):
    """A wide jar with dye. Some cloth hangs over its edge."""
    s = size
    part.lathe(x, y, z, [(0.3 * s, 0), (0.5 * s, 0.3 * s), (0.5 * s, 0.7 * s), (0.44 * s, 0.86 * s), (0.5 * s, 0.94 * s)], e.CLAY, sides=10, top=False)
    part.lathe(x, y, z + 0.8 * s, [(0.46 * s, 0), (0.1 * s, 0.01)], lambda *_: color, sides=10)
    part.box(x + 0.44 * s, y, z + 0.5 * s, 0.2 * s, 0.34 * s, 0.47 * s, color, bevel=0.024, bottom=True)


def spindles(part, x, y, z, turn=0.0):
    """A basket of cotton with two spindles in it."""
    goods.basket(part, x, y, z, 0.46, fill=e.COTTON)
    for i, tone in enumerate((e.BLUE, e.COTTON[1])):
        with part.placed(x + (i - 0.5) * 0.12, y, z + 0.24, turn=turn + i * 70, tilt=24):
            part.beam((0, 0, 0), (0, 0, 0.42), 0.022, 0.022, e.WOOD, up=(0, 1, 0))
            part.lathe(0, 0, 0.16, [(0.02, 0), (0.06, 0.05), (0.02, 0.17)], tone, sides=6)

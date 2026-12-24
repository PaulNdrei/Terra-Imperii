"""The sugar house: an open shed where a long beam presses the cane, and three pans boil the juice over one long fire.

The look of such a house is not known. The press, the pans and the shed are our choice.
"""

import math

from shared import frame, goods, palette as p, plants, vault
from shared.hut import Hut, ground, site
from shared.shapes import disc

W, D, Y = 4.7, 2.7, 1.15  # half of the shed, and its middle
SHED = Hut(W * 2, D * 2, 2.6, 1.75, y=Y, eave=0.5, side=0.4, prow=0.4, drop=0.3, layers=7, cell=0.8, finials=0, wall=None, tips=3, bays=(3, 1))
TOP = 2.6 + 1.75 * vault.TOP  # the crest of the shed
VENT = Hut(3.8, 1.3, 0.75, 0.62, z=TOP - 0.2, x=1.6, y=Y, eave=0.24, side=0.25, prow=0.2, drop=0.14, layers=4, cell=0.8, finials=2, wall=None, tips=2, thick=0.13, crest=0.09)
FIRE = (1.85, 2.2)  # the middle of the long stove
PRESS = (-2.6, 0.9)
POSTS = [(W - 0.12) * k / 3 for k in (-3, -1, 1, 3)]  # as the site places them


def build(m):
    b = m.body
    ground(b, [(-5.3, -3.6), (0, -4.2), (5.3, -3.6), (5.7, 0), (5.3, 4.2), (0, 4.6), (-5.3, 4.2), (-5.7, 0)], 0.02)
    ground(b, [(-W - 0.2, Y - D - 0.2), (W + 0.2, Y - D - 0.2), (W + 0.2, Y + D + 0.2), (-W - 0.2, Y + D + 0.2)], 0.05, soft=0, color=p.MUD_FOOT)
    _shed(b)
    _press(b)
    _long_fire(b)
    _yard(b)
    SHED.roof(m.roof)
    _vent(m.roof)
    _goods(m.interior)
    m.marker("Door", -0.3, -4.1, 0)
    m.work((1.4, 1.05, 0.05, 180), (-4.05, 1.85, 0.05, 90), (2.9, 1.05, 0.05, 180), (2.5, -2.6, 0.02, -90))
    m.marker("Store", -1.2, 2.45, 0.05)
    _site(m)


def _posts():
    return [(x, Y + s * (D - 0.12)) for x in POSTS for s in (-1, 1)]


def _shed(b):
    for x, y in _posts():
        frame.post(b, x, y, 0.04, 2.5, 0.19, brace=0.5, arms=[s for s in (-1, 1) if abs(x + s) < W])
    for s in (-1, 1):
        b.beam((-W - 0.15, Y + s * (D - 0.12), 2.6), (W + 0.15, Y + s * (D - 0.12), 2.6), 0.19, 0.18, p.TIMBER)
    for x in POSTS:
        b.beam((x, Y - D - 0.1, 2.76), (x, Y + D + 0.1, 2.76), 0.17, 0.17, p.TIMBER)


def _vent(r):
    """A small roof over the ridge lets the steam and the smoke out."""
    with VENT.at(r):
        w, d = VENT.w / 2, VENT.d / 2
        r.box(0, 0, -0.35, w * 2 - 0.1, d * 2 - 0.12, VENT.h + 0.32, p.SOOT, bevel=0.0)
        for s in (-1, 1):
            for k in range(6):
                r.box(-w + 0.08 + (w * 2 - 0.16) * k / 5, s * (d - 0.06), -0.35, 0.1, 0.1, VENT.h + 0.37, p.TIMBER, bevel=0.0)
            r.box(0, s * (d - 0.05), VENT.h - 0.12, w * 2, 0.12, 0.12, p.TIMBER, bevel=0.0, bottom=True)
            r.box(s * (w - 0.05), 0, VENT.h - 0.12, 0.12, d * 2, 0.12, p.TIMBER, bevel=0.0, bottom=True)
    VENT.roof(r)


def _press(b):
    """A thick beam turns in a post. A stone pulls it down on a basket of cut cane, and the juice runs into a jar."""
    x, y = PRESS
    with b.placed(x, y, 0.05):
        for s in (-1, 1):
            b.box(-1.35, s * 0.2, 0, 0.24, 0.18, 1.75, p.DARK_TIMBER, bevel=0.0)
        b.box(-1.35, 0, 1.62, 0.3, 0.7, 0.16, p.DARK_TIMBER, bevel=0.02, bottom=True)
        # The bed is a round stone with a spout.
        b.lathe(-0.45, 0, 0, [(0.62, 0), (0.62, 0.34), (0.55, 0.34), (0.52, 0.28)], p.STONE, sides=12, smooth=False, top=False)
        disc(b, -0.45, 0, 0.285, 0.54, p.JUICE, 12)
        b.box(-0.45, -0.72, 0.22, 0.2, 0.36, 0.1, p.STONE, bevel=0.0, bottom=True)
        b.box(-0.45, -0.72, 0.318, 0.1, 0.37, 0.012, p.JUICE, bevel=0.0)
        goods.vat(b, -0.45, -1.02, 0, 0.17, 0.2, fill=p.JUICE)
        b.lathe(-0.45, 0, 0.29, [(0.4, 0), (0.43, 0.18), (0.4, 0.36)], p.CANE, sides=10, smooth=False)
        b.lathe(-0.45, 0, 0.65, [(0.42, 0), (0.42, 0.12)], p.TIMBER, sides=10, smooth=False, bottom=True)
        b.box(-0.45, 0, 0.77, 0.3, 0.3, 0.24, p.DARK_TIMBER, bevel=0.0)
        b.beam((-1.6, 0, 1.13), (1.35, 0, 0.98), 0.22, 0.24, p.TIMBER, bevel=0.03)
        for k in (-1, 1):
            b.beam((1.1, k * 0.13, 1.12), (1.1, k * 0.13, 0.54), 0.035, 0.035, p.OLD_THATCH, up=(0, 1, 0), ends=False)
        b.box(1.1, 0, 1.105, 0.05, 0.3, 0.035, p.OLD_THATCH, bevel=0.0, bottom=True)
        b.box(1.1, 0, 0.12, 0.55, 0.5, 0.44, p.STONE, bevel=0.06, bottom=True)


def _long_fire(b):
    """One fire burns at the left end. Its heat goes under all three pans to the chimney."""
    x, y = FIRE
    with b.placed(x, y, 0.05):
        half, deep, h = 2.15, 0.5, 0.62
        clay = b.pick(p.MUD, 0.02)
        for s in (-1, 1):
            b.box(-half + 0.2, s * 0.36, 0, 0.4, 0.28, h, clay, bevel=0.0)
        b.box(-half + 0.2, 0, 0.4, 0.4, 0.46, h - 0.4, clay, bevel=0.0, bottom=True)
        b.box(0.2, 0, 0, half * 2 - 0.4, deep * 2, h, clay, bevel=0.0)
        b.box(-half + 0.37, 0, 0, 0.05, 0.44, 0.4, p.SOOT, bevel=0.0)
        b.box(0, 0, h - 0.01, half * 2 + 0.1, deep * 2 + 0.12, 0.07, p.MUD_FOOT, bevel=0.02, bottom=True)
        for k in (-1, 0, 1):
            b.rod((-half - 0.4, k * 0.1, 0.04), (-half + 0.25, k * 0.05, 0.07), 0.04, p.BARK, sides=5, end_color=p.EMBER)
        goods.flames(b, -half + 0.12, 0, 0.05, 0.5)
        b.box(half - 0.16, 0, h, 0.34, 0.4, 1.05, clay, bevel=0.0, taper=0.82)
        b.box(half - 0.16, 0, h + 1.03, 0.36, 0.42, 0.09, p.MUD_FOOT, bevel=0.0, bottom=True)
        b.box(half - 0.16, 0, h + 1.117, 0.18, 0.22, 0.012, p.SOOT, bevel=0.0)
        # The juice gets darker from pan to pan.
        for k, tone in enumerate((p.JUICE, p.SUGAR[1], p.SUGAR[2])):
            u = -1.45 + k * 1.05
            b.lathe(u, 0, h + 0.05, [(0.36, 0), (0.48, 0.14), (0.5, 0.16), (0.45, 0.16), (0.42, 0.1)], p.IRON, sides=12, smooth=False, top=False)
            disc(b, u, 0, h + 0.165, 0.43, tone, 12)
            for n in range(4):
                a = n * 2.4 + k
                b.lump(u + math.cos(a) * 0.2, math.sin(a) * 0.2, h + 0.15, (0.12, 0.12, 0.045), p.COTTON if k == 0 else p.GOLD, sides=5, small=True)
        goods.ladle(b, -1.3, 0.1, h + 0.19, turn=-150)
        goods.ladle(b, 0.72, 0.05, h + 0.19, turn=160)


def _yard(b):
    """Cane waits in bundles, and brown cakes of sugar dry on mats."""
    for k, (x, y, z) in enumerate(((-4.0, -2.15, 0.02), (-4.05, -2.5, 0.02), (-4.0, -2.85, 0.02), (-4.02, -2.33, 0.215), (-3.98, -2.68, 0.215))):
        plants.bundle(b, x, y, z, 1.9, turn=(3, -2, 2, -3, 4)[k])
    for k, x in enumerate((-4.7, -4.1, -3.5, -2.9)):
        plants.cane(b, x, -3.75 - 0.1 * (k % 2), 0, 4, 2.5, seed=20 + k)
    goods.bench(b, 1.1, -2.6, 0.02, 1.9, 0.95, 0.42)
    goods.mat(b, 1.1, -2.6, 0.445, 1.8, 0.85)
    for k in range(15):
        b.lathe(0.42 + (k % 5) * 0.34, -2.86 + (k // 5) * 0.26, 0.462, [(0.12, 0), (0.115, 0.07), (0.05, 0.13)], p.SUGAR, sides=7)
    # What is left of the cane feeds the fire and the oxen.
    b.lump(4.35, -2.3, 0, (1.7, 1.3, 0.75), p.HUSK, sides=9, rough=0.14, vary=0.08)
    for k in range(7):
        a = k * 0.9
        b.beam((4.35 + math.cos(a) * 0.35, -2.3 + math.sin(a) * 0.25, 0.42), (4.35 + math.cos(a) * 0.82, -2.3 + math.sin(a) * 0.6, 0.1), 0.05, 0.03, p.HUSK)


def _goods(i):
    z = 0.05
    for x, fill in ((-0.35, p.JUICE), (-0.95, None), (-1.55, p.JUICE)):
        goods.store_jar(i, x, 3.2, z, 0.8, lid=fill is None, fill=fill)
    goods.firewood(i, -0.35, 0.4, z, 0.8, 5, 3, turn=90)
    goods.shelf(i, 2.95, 3.55, z, 2.2, 1.1, 0.4, 2, _cone, 0.3)
    goods.basket(i, 4.3, 0.2, z, 0.6, fill=p.SUGAR[1], things=p.SUGAR, count=7)
    goods.basket(i, 4.35, -0.55, z, 0.55, fill=p.SUGAR[0], things=p.SUGAR, count=7)
    goods.pot(i, -3.9, 3.2, z, 0.5, fill=p.WATER, ring=True)
    # Short pieces of cane beside the press.
    for k in range(7):
        x, up = (-2.2 + k * 0.095, 0.045) if k < 4 else (-2.1525 + (k - 4) * 0.095, 0.122)
        i.rod((x, -0.75, z + up), (x - 0.05, 0.0, z + up), 0.045, p.CANE, sides=5, end_color=p.JUICE)


def _cone(part, x, y, z, n):
    """A clay form with sugar in it."""
    part.lathe(x, y, z, [(0.07, 0), (0.13, 0.2), (0.14, 0.24)], p.CLAY, sides=7, smooth=False, top=False)
    disc(part, x, y, z + 0.22, 0.125, p.SUGAR[n % 3], 7)


def _site(m):
    def frame_of_shed(part, share):
        for x in POSTS:
            part.beam((x, Y - D - 0.1, 2.76), (x, Y + D + 0.1, 2.76), 0.17, 0.17, p.TIMBER)
        x, y = FIRE
        for r in range(1 if share < 1 else 3):
            for k in range(6):
                if share == 1 or k % 3:
                    part.box(x - 1.8 + k * 0.72, y, 0.03 + r * 0.19, 0.7, 0.96 - 0.03 * (r % 2), 0.18, p.BRICK, bevel=0.0)

    site(m, [SHED], base=(-W, -2.4, W, Y + D), extra=frame_of_shed)

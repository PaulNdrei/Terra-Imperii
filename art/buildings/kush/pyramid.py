"""The tomb of a queen: a steep pyramid with a flat top, stars at its foot, and a small chapel with a gate before it.

The handbook chose 14 m of height. This one has 8.6 m, so that it stays in the measure of a city.
"""

import math

from shared import animals, goods, ground, paint, palette as e, plants, walls
from shared.outline import cornice, rim, surface

PX, PY, HALF, TIP, TALL = -1.4, 2.6, 3.5, 0.5, 8.6
SMALL = (4.6, 3.7, 1.75, 0.3, 4.1)  # the tomb of a prince
F = 0.12
CW, CF, CB, CH = 1.5, -4.0, -0.62, 2.55  # the chapel: half its width, its front, its back, its height
HOUSE = walls.rectangle(PX - CW, CF, PX + CW, CB)
T = 0.3


def build(m):
    b = m.body
    ground.yard(b, [(-6.3, -4.6), (-1.4, -7.4), (5.8, -4.8), (7.4, 2.0), (6.6, 6.6), (-1.4, 7.2), (-5.8, 6.4), (-6.6, 1.0)], 0.024)
    _pyramid(b, PX, PY, HALF, TIP, TALL, 17)
    _pyramid(b, *SMALL, 9)
    _little_chapel(b)
    _chapel(m)
    _court(b)
    m.marker("Door", PX, -5.8, 0)
    m.work((PX, -2.35, F, 180), (PX, -5.3, 0.03, 180), (2.6, -2.95, 0.03, 0))
    m.marker("Store", 1.4, -4.4, 0.03)
    _site(m.stages)


def _at(half, tip, tall, z):
    return half + (tip - half) * z / tall


def _pyramid(part, x, y, half, tip, tall, rows, share=1.0, painted=True):
    """Courses of stone, each a little farther in, with a smooth band on every edge."""
    step = tall / rows
    foot = round(rows * 0.19) if painted else 0
    if foot:
        _foot(part, x, y, half, tip, tall, foot * step, hidden=CW if x == PX else 0)
    for r in range(foot, round(rows * share)):
        z = r * step
        w = _at(half, tip, tall, z)
        nxt = _at(half, tip, tall, z + step) if r < rows - 1 else tip * 0.96
        count = max(1, round(w * 2 / 0.95))
        color = e.PALE_STONE if painted and r == foot else e.SANDSTONE
        for side in range(4):
            with part.placed(x, y, 0, turn=side * 90):
                for i in range(count):
                    shift = 0.5 / count if r % 2 and count > 1 else 0
                    a, c = (max(0, i / count - shift), (i + 1) / count - shift if i < count - 1 else 1)
                    tone = part.pick(color, 0.05)
                    low, high = -w + 2 * w * a, -w + 2 * w * c
                    top = w - 0.035
                    part.face([(low, -w, z), (high, -w, z), (min(high, top), -top, z + step), (max(low, -top), -top, z + step)], tone)
                    part.face([(max(low, -top), -top, z + step), (min(high, top), -top, z + step), (max(-nxt, min(nxt, high)), -nxt, z + step), (min(nxt, max(-nxt, low)), -nxt, z + step)], tuple(min(1, v * 1.05) for v in tone))
    if share == 1.0:
        k = tip * 0.96
        part.face([(x - k, y - k, tall), (x + k, y - k, tall), (x + k, y + k, tall), (x - k, y + k, tall)], e.PALE_STONE[2])
    height = round(rows * share) * step
    if share < 1:
        # The work goes on, so the last row is a flat floor.
        k = _at(half, tip, tall, height)
        part.face([(x - k, y - k, height), (x + k, y - k, height), (x + k, y + k, height), (x - k, y + k, height)], part.pick(e.DARK_SANDSTONE))
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        # The bands lie a little outside, so they cover the steps of the courses.
        out = 0.03 + 0.009 * half
        a, c = _at(half, tip, tall, 0) + out, _at(half, tip, tall, height) + out
        low, z = 0.022 * half + 0.085, foot * step
        middle = _at(half, tip, tall, z) + out
        if painted:
            part.rod((x + sx * a, y + sy * a, 0), (x + sx * middle, y + sy * middle, z), low, e.HEMATITE, sides=6, radius_b=low * 0.93)
        part.rod((x + sx * middle, y + sy * middle, z), (x + sx * c, y + sy * c, height + (0.03 if share == 1 else 0)), low * 0.93, e.PALE_STONE[0] if painted else e.SANDSTONE[2], sides=6, radius_b=0.14 if half > 2 else 0.12)


def _foot(part, x, y, half, tip, tall, high, hidden=0.0):
    """The foot has smooth plaster, red with golden stars, and a line of ochre over it. The chapel hides a part of the front."""
    lean = math.degrees(math.atan((half - tip) / tall))
    levels = [(0, None), (high * 0.42, e.HEMATITE), (high * 0.86, e.HEMATITE), (high, e.OCHRE)]
    for side in range(4):
        with part.placed(x, y, 0, turn=side * 90):
            count = max(2, round(half * 1.4))
            for (z0, _), (z1, tone) in zip(levels, levels[1:]):
                w0, w1 = _at(half, tip, tall, z0), _at(half, tip, tall, z1)
                for i in range(count):
                    a, c = 2 * i / count - 1, 2 * (i + 1) / count - 1
                    part.face([(w0 * a, -w0, z0), (w0 * c, -w0, z0), (w1 * c, -w1, z1), (w1 * a, -w1, z1)], part.pick(tone, 0.02))
            with part.placed(0, -half, 0, tilt=-lean):
                w, size = _at(half, tip, tall, high * 0.5) - 0.3, high * 0.27
                spans = [(-w, w)]
                if hidden and side == 0:
                    spans = [(-w, -hidden - 0.1), (hidden + 0.1, w)]
                for low, top in spans:
                    paint.stars(part, low, top, high * 0.44, size, gap=size * 3)


def _chapel(m):
    b, r, i = m.body, m.roof, m.interior
    doorway = [walls.gap(CW, 0.96, 2.05, F)]
    walls.enclosure(b, HOUSE, CH, [doorway], [(0.55, e.HEMATITE), (0.62, e.OCHRE), (9, e.LIME)], [(0.6, e.HEMATITE), (0.68, e.WHITE), (9, e.OCHRE)], thick=T, lean=0.02, step=1.2, radius=0.08, cut=e.SANDSTONE[1])
    with b.indoors():
        surface(b, HOUSE, F, e.SANDSTONE, inset=T - 0.02, size=1.0)
        # The queen and the lion god stand on both walls.
        for s in (-1, 1):
            with b.placed(PX + s * (CW - T), (CF + CB) / 2, F, turn=-90 * s):
                paint.queen(b, 0.62, 0.72, 1.12, 1 if s > 0 else -1)
                paint.lion_god(b, -0.45, 0.72, 1.0, -1 if s > 0 else 1)
    # Two small towers make the gate.
    for s in (-1, 1):
        x0, x1 = sorted((PX + s * 0.62, PX + s * 2.05))
        tower = walls.rectangle(x0, CF - 0.75, x1, CF + 0.15)
        rim(b, tower, 0, 3.05, e.LIME, thick=0.4, lean=0.05, radius=0.07, step=1.5, bands=[(0.62, e.HEMATITE), (0.72, e.OCHRE)], wave=0.0, soft=0.02)
        cornice(b, tower, 3.0, 0.32, 0.16, inset=0.16, colors=[e.HEMATITE, e.WHITE, e.BLUE, e.WHITE], step=0.24, roll=e.OCHRE, floor=e.PALE_STONE, sunk=0.1)
        with b.placed((x0 + x1) / 2, CF - 0.75, 0, tilt=-2.86):
            if s < 0:
                paint.queen(b, 0, 0.95, 1.3, 1)
            else:
                paint.lion_god(b, 0, 0.95, 1.22, -1)
            paint.stars(b, -0.55, 0.55, 0.3, 0.13, gap=0.36)
    b.box(PX, CF - 0.3, 2.2, 1.3, 0.8, 0.42, e.LIME, bevel=0.0, bottom=True)
    b.box(PX, CF - 0.3, 2.62, 1.36, 0.92, 0.12, e.HEMATITE, bevel=0.03, bottom=True)
    paint.sun(b, PX, 2.41, 1.1, 0.13, y=CF - 0.7)
    b.box(PX, CF - 0.45, 0, 1.25, 1.35, 0.1, e.PALE_STONE, bevel=0.03)
    # The chapel grows out of the tomb, so its sides go on to the sloping stones.
    for low, tall, wide, tone in ((0, 0.56, CW - 0.02, e.HEMATITE), (0.55, CH - 0.57, CW - 0.03, e.LIME)):
        b.box(PX, CB / 2 - 0.04, low, wide * 2, -CB + 0.12, tall, tone, bevel=0.0)
    r.box(PX, CB / 2 + 0.02, CH - 0.03, CW * 2 - 0.1, -CB + 0.2, 0.42, e.PALE_STONE[0], bevel=0.0)
    # The flat roof of the chapel.
    rim(r, HOUSE, CH, CH + 0.2, e.PALE_STONE[0], inset=0.05, thick=0.3, lean=0.0, radius=0.08, step=2.0, wave=0.0, soft=0.02)
    cornice(r, HOUSE, CH + 0.12, 0.3, 0.16, inset=0.06, colors=[e.HEMATITE, e.WHITE, e.BLUE, e.WHITE], step=0.28, roll=e.OCHRE, floor=e.SANDSTONE, sunk=0.14)
    r.face([(PX - 1.3, CF + 0.25, CH + 0.03), (PX - 1.3, CB - 0.2, CH + 0.03), (PX + 1.3, CB - 0.2, CH + 0.03), (PX + 1.3, CF + 0.25, CH + 0.03)], e.DEEP_BLUE)
    # A stone with writing, a table for gifts, food and drink for the queen.
    y = CB - T - 0.14
    i.box(PX, y, F, 0.95, 0.16, 1.45, e.PALE_STONE[0], bevel=0.03)
    i.lathe(PX, y + 0.001, F + 1.42, [(0.3, 0), (0.28, 0.1), (0.1, 0.16)], e.PALE_STONE[0], sides=8)
    with i.placed(PX, y - 0.08, F):
        paint.sun(i, 0, 1.24, 0.8, 0.09)
        for k in range(5):
            paint.stripe(i, -0.36, 0.36 - (k % 2) * 0.12, 0.3 + k * 0.15, 0.05, e.BLUE if k % 2 else e.HEMATITE)
    i.box(PX, y - 0.62, F, 0.8, 0.5, 0.36, e.BLACK_STONE, bevel=0.03)
    goods.flat_breads(i, PX - 0.18, y - 0.6, F + 0.36, 3, 0.28)
    goods.cup(i, PX + 0.2, y - 0.68, F + 0.36, 0.17, fill=e.HEMATITE)
    goods.jar(i, PX + 0.95, y - 0.05, F, 0.8, painted=True)
    goods.jar(i, PX - 0.95, y - 0.05, F, 0.7)
    for s in (-1, 1):
        i.lathe(PX + s * 0.92, CF + 0.6, F, [(0.14, 0), (0.04, 0.07), (0.04, 0.66), (0.17, 0.8)], e.GOLD, sides=8, smooth=False)
        goods.flames(i, PX + s * 0.92, CF + 0.6, F + 0.78, 0.17)


def _little_chapel(b):
    """The chapel of the small tomb is closed: a painted door marks it."""
    x, y, half = SMALL[0], SMALL[1] - SMALL[2], 0.62
    b.box(x, y - 0.45, 0, half * 2, 1.3, 1.3, e.LIME, bevel=0.0, taper=0.97)
    b.box(x, y - 0.45, 0, half * 2 + 0.05, 1.35, 0.3, e.HEMATITE, bevel=0.0)
    b.box(x, y - 0.45, 1.3, half * 2 + 0.16, 1.46, 0.13, e.HEMATITE, bevel=0.03, bottom=True)
    b.box(x, y - 1.11, 0, 0.56, 0.12, 1.02, e.WOOD, bevel=0.0)
    b.box(x, y - 0.95, 0, 0.8, 0.5, 0.09, e.PALE_STONE, bevel=0.024)


def _court(b):
    for s in (-1, 1):
        animals.soul(b, PX + s * 1.55, -5.75, 0.02)
    goods.mat(b, 2.6, -3.75, 0.03, 1.5, 1.0, border=e.BLUE)
    for k, tone in enumerate((e.MILLET, e.BREAD)):
        goods.basket(b, 2.25 + k * 0.6, -3.7, 0.05, 0.42, fill=tone)
    goods.jar(b, 1.55, -3.55, 0.03, 0.8, painted=True)
    plants.dom_palm(b, 6.5, -1.6, 0, 5.0, 1.1, seed=8)
    for x, y in ((-6.0, 5.6), (6.6, 6.2), (7.1, 0.4), (-6.2, -3.9), (0.9, 7.0), (4.7, -4.5)):
        plants.grass(b, x, y, 0, 0.6)


def _site(parts):
    one, two, three = parts
    corners = walls.rectangle(PX - HALF, PY - HALF, PX + HALF, PY + HALF)
    ground.yard(one, [(-6.3, -4.6), (-1.4, -7.4), (5.8, -4.8), (7.4, 2.0), (6.6, 6.6), (-1.4, 7.2), (-5.8, 6.4), (-6.6, 1.0)], 0.03)
    ground.pegs(one, corners)
    ground.pegs(one, HOUSE)
    ground.pegs(one, walls.rectangle(SMALL[0] - 1.75, SMALL[1] - 1.75, SMALL[0] + 1.75, SMALL[1] + 1.75))
    # First the stair down to the room under the tomb. It starts before the chapel.
    with one.solid():
        one.face([(PX - 0.8, -6.9, 0.045), (PX + 0.8, -6.9, 0.045), (PX + 0.8, -4.5, 0.045), (PX - 0.8, -4.5, 0.045)], e.SOOT)
    for k in range(6):
        one.box(PX, -6.75 + k * 0.4, 0.03, 1.6 - 0.02 * k, 0.2, 0.03 + 0.004 * (6 - k), e.DARK_SANDSTONE, bevel=0.0)
    for k in range(8):
        one.box(2.6 + (k % 4) * 0.62, -2.6 + (k // 4) * 0.7, 0.03, 0.56, 0.62, 0.4, e.SANDSTONE, bevel=0.03, jitter=0.03)
    for part, share in ((two, 0.42), (three, 0.83)):
        ground.yard(part, [(-6.0, -4.6), (6.4, -4.4), (7.0, 6.4), (-5.6, 6.6)], 0.03)
        _pyramid(part, PX, PY, HALF, TIP, TALL, 17, share, painted=False)
        _pyramid(part, *SMALL, 9, 0.35 if share < 0.5 else 1.0, painted=False)
        ground.brick_walls(part, HOUSE, CH, 0.5 if share < 0.5 else 1.0, [(0, CW - 0.5, CW + 0.5)], thick=T, colors=e.SANDSTONE, lean=0.02)
        _crane(part, round(17 * share) * TALL / 17)
    for k in range(5):
        two.box(2.4 + (k % 3) * 0.62, -2.6 + (k // 3) * 0.7, 0.03, 0.56, 0.62, 0.4, e.SANDSTONE, bevel=0.03, jitter=0.03)


def _crane(part, z):
    """A pole on a post lifts the stones, like the one that lifts water. It stands in the middle of the tomb."""
    x, y = PX, PY
    part.rod((x, y, z - 0.1), (x, y, z + 1.1), 0.09, e.ACACIA, sides=6)
    part.rod((x + 1.0, y + 0.9, z + 0.8), (x - 1.9, y - 1.7, z + 1.42 - 0.02), 0.06, e.WOOD, sides=6)
    part.lump(x + 1.0, y + 0.9, z + 0.55, (0.5, 0.5, 0.42), e.SILT, sides=7)
    part.beam((x - 1.85, y - 1.66, z + 0.5), (x - 1.85, y - 1.66, z + 1.4), 0.03, 0.03, e.ROPE, ends=False)
    part.box(x - 1.85, y - 1.66, z + 0.12, 0.5, 0.42, 0.4, e.PALE_STONE, bevel=0.03, bottom=True)

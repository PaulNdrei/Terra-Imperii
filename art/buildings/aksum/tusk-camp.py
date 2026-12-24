"""The camp of the elephant hunters, far from the city: a fence of thorn branches, two huts of grass, a lookout and a heap of tusks."""

import math

from kit import furniture

from shared import goods, ground, palette as p, plants, roofs

RX, RY = 6.9, 6.0
GATE = 0.21  # half of the gap in the fence, in radians
HUTS = [(-3.0, 1.35, 14), (2.5, 1.85, -16)]
HW, HD, HH = 1.75, 2.8, 2.75  # half of the width, the depth and the height of a hut
WATCH = (4.55, -2.2)
FLOOR = 2.75


def build(m):
    b = m.body
    ground.yard(b, [(math.cos(a) * (RX + 0.2), math.sin(a) * (RY + 0.2)) for a in (math.tau * k / 10 for k in range(10))], 0.022, soft=1)
    _fence(b)
    _gate(b)
    for x, y, turn in HUTS:
        with b.placed(x, y, 0, turn=turn):
            _frame(b)
        with m.roof.placed(x, y, 0, turn=turn):
            _straw(m.roof)
        with m.interior.placed(x, y, 0, turn=turn):
            _room(m.interior)
    _heap(b)
    _fire(b)
    _spears(b)
    _lookout(b)
    _hide(b)
    m.marker("Door", 0, -RY - 1.2, 0)
    m.work((-0.35, -2.75, 0.022, 180), (-3.45, -1.55, 0.022, 43), (2.35, -2.95, 0.022, 0), (4.35, 0.5, 0.022, 108))
    m.marker("Store", 0.2, -1.95, 0.022)
    _site(m.stages)


def _fence(part, share=1.0, low=False):
    """A wall of dry thorn branches. Hands push them into each other, with the thorns to the outside."""
    r, count = part.rng, 38
    ends = -math.pi / 2 + GATE, -math.pi / 2 + GATE + (math.tau - 2 * GATE) * share
    rings, points = [], int(count * 1.2 * share)
    for k in range(points + 1):  # the low mass of the branches, as one ragged bank
        a, thick = ends[0] + (ends[1] - ends[0]) * k / points, 0.46 if 0 < k < points else 0.3
        shape = [(1.0, 0.0), (0.6, 0.13), (-0.1, 0.24), (-0.65, 0.12), (-1.0, 0.0)]
        rings.append([(math.cos(a) * (RX + u * thick * r.uniform(0.5, 1.5)), math.sin(a) * (RY + u * thick * r.uniform(0.5, 1.5)), v * r.uniform(0.35, 1.5)) for u, v in shape[::-1]])
    part.loft(rings, lambda _r, _s: part.pick(p.DRY, 0.12), smooth=False, closed=False, bottom=True)
    for k in range(int(count * share)):
        a = -math.pi / 2 + GATE + (math.tau - 2 * GATE) * (k + 0.5) / count
        with part.placed(math.cos(a) * RX, math.sin(a) * RY, 0, turn=math.degrees(math.atan2(math.cos(a) * RX, -math.sin(a) * RY))):
            way = 1 if k % 2 else -1
            part.rod((-way * 0.6, r.uniform(-0.2, 0.2), 0.06), (way * 0.6, r.uniform(-0.3, 0.2), r.uniform(0.7, 1.15)), 0.05, p.THORNS, sides=3, radius_b=0.012)
            for n in range(2 if low else 4):  # thin twigs cross each other along the fence, and some stand out of it
                lean = (math.pi if n % 2 else 0.0) + r.uniform(-0.7, 0.7)
                plants.thorn(part, r.uniform(-0.5, 0.5), r.uniform(-0.25, 0.25), 0.08, lean, r.uniform(0.5, 1.1), r.uniform(0.45, 1.1), p.THORNS)


def _gate(b):
    y = -RY + 0.05
    for s in (-1, 1):
        b.rod((s * 1.12, y, 0), (s * 1.08, y, 2.65), 0.1, p.BEAM, sides=6, end_color=p.PALE_WOOD[0])
    b.rod((-1.5, y, 2.4), (1.5, y, 2.4), 0.075, p.BEAM, sides=6, end_color=p.PALE_WOOD[0])
    for s in (-1, 1):
        b.lathe(s * 1.08, y, 2.31, [(0.12, 0), (0.135, 0.09), (0.12, 0.18)], p.ROPE, sides=7, top=False, smooth=False)
    goods.shield(b, 0, y - 0.127, 1.98, 0.66)
    for s in (-1, 1):  # two spears cross between the beam and the shield
        goods.spear(b, (s * 0.72, y - 0.084 - 0.022 * s, 1.95), (-s * 0.72, y - 0.084 - 0.022 * s, 2.95))
    with b.placed(1.02, y - 0.04, 0, turn=62):  # a gate of branches stands open
        for k in range(4):
            b.rod((0.1 + k * 0.56, 0, 0.03), (0.1 + k * 0.56 + b.rng.uniform(-0.1, 0.1), 0, b.rng.uniform(1.15, 1.45)), 0.035, p.STICKS, sides=5)
        for z in (0.35, 0.95):
            b.rod((0.0, -0.05, z), (1.9, -0.05, z + 0.05), 0.04, p.STICKS, sides=5)


def _frame(part, rafters=2):
    """Two pairs of poles that cross at the ridge, and the ridge."""
    for y in (-HD / 2 + 0.1, HD / 2 - 0.1) if rafters == 2 else [(-HD / 2 + 0.1) + k * (HD - 0.2) / (rafters - 1) for k in range(rafters)]:
        for s in (-1, 1):
            top = 1.16
            part.rod((s * HW, y + s * 0.06, 0), (s * HW * (1 - top), y + s * 0.06, HH * top), 0.07, p.STICKS, sides=5, end_color=p.PALE_WOOD[0])
    part.rod((0, -HD / 2 - 0.35, HH + 0.02), (0, HD / 2 + 0.2, HH + 0.02), 0.07, p.BEAM, sides=6, end_color=p.PALE_WOOD[0])


def _straw(r):
    long = HD + 0.5
    for turn in (90, -90):
        with r.placed(0, 0, 0, turn=turn):
            roofs.lean(r, -long / 2, -HW - 0.12, long / 2, -0.02, 0.0, HH + 0.06, rows=3, cell=0.5, poles=False)
    # A bundle of grass closes the ridge, and the back is round, so the hut does not look like a tent.
    r.rod((0, -long / 2 - 0.04, HH + 0.14), (0, long / 2 - 0.1, HH + 0.14), 0.17, p.OLD_THATCH, sides=7)
    y, count, rings = HD / 2 + 0.27, 6, []
    for share, up, ragged in ((1.06, 0.0, 0.0), (0.72, 0.36, 0.0), (0.76, 0.34, 0.045), (0.38, 0.7, 0.0), (0.42, 0.68, 0.045), (0.04, 1.06, 0.0)):
        arc = [(math.cos(math.pi * k / count) * HW * share, y + math.sin(math.pi * k / count) * 0.65 * share, HH * up + r.rng.uniform(-ragged, 0)) for k in range(count + 1)]
        under = max(0.02, (HW + 0.12) * (1 - HH * up / (HH + 0.06)) - (0.04 if ragged else 0.12))  # its two ends go under the straw of the sides
        rings.append([(under, y - 0.3, HH * up), *arc, (-under, y - 0.3, HH * up)])
    tones = [r.pick([p.THATCH[0], p.THATCH[1]], 0.05) for _ in range(count + 2)]
    r.loft(rings, lambda _r, s: tones[s], smooth=False, closed=False, top=False)
    inner = [[(math.cos(math.pi * k / count) * HW * share, y + math.sin(math.pi * k / count) * 0.6 * share, HH * up) for k in range(count + 1)][::-1] for share, up in ((0.96, 0.0), (0.02, 0.97))]
    r.loft(inner, p.OLD_THATCH[2], smooth=False, closed=False, top=False)


def _room(i):
    i.box(0, 0.12, 0.022, 2.0, 2.4, 0.03, p.HIDE[1], bevel=0.0)
    for s, tone in ((-1, p.HIDE[2]), (1, p.HIDE[0])):
        goods.hide(i, s * 0.82, 0.3, 0.05, 0.85, 1.7, turn=s * 4, color=tone, thick=0.07)
        i.box(s * 0.82, 0.98, 0.115, 0.5, 0.26, 0.12, p.COTTON[1], bevel=0.04)
    goods.basket(i, 0.0, 1.12, 0.05, 0.42, lid=True)
    goods.pot(i, -0.02, 0.66, 0.05, 0.28)


def _heap(b):
    """The tusks lie on two beams, away from the wet ground."""
    x, y = 0.15, -0.5
    goods.hide(b, x, y, 0.022, 2.4, 2.2, turn=8, color=p.HIDE[2], thick=0.02)
    for s in (-1, 1):
        b.box(x, y + s * 0.5, 0.045, 1.95, 0.15, 0.15, p.BEAM, bevel=0.0)
    goods.tusk_pile(b, x, y, 0.19, rows=(4, 3, 2), length=1.8, thick=0.14, sides=5, pieces=3)
    goods.tusk(b, x + 1.2, y - 0.9, 0.04, 1.7, turn=-30, thick=0.1, sides=5, pieces=4)


def _fire(b):
    x, y = -2.6, -2.45
    furniture.hearth(b, x, y, 0.022, 0.42, stones=5)
    for s in (-1, 1):
        b.rod((x + s * 0.85, y, 0), (x + s * 0.8, y, 1.18), 0.045, p.STICKS, sides=5)
        for t in (-1, 1):
            b.rod((x + s * 0.8, y, 1.12), (x + s * 0.8, y + t * 0.13, 1.3), 0.03, p.STICKS, sides=5)
    b.rod((x - 1.0, y, 1.19), (x + 1.0, y, 1.19), 0.032, p.STICKS, sides=5)
    b.beam((x, y, 0.98), (x, y, 1.17), 0.022, 0.022, p.ROPE, ends=False)
    for s in (-1, 1):  # two ropes hold the rim of the pot
        b.beam((x + s * 0.2, y, 0.85), (x, y, 1.0), 0.02, 0.02, p.ROPE, ends=False)
    goods.pot(b, x, y, 0.47, 0.46)
    # Meat dries in the wind.
    for x0 in (-5.15, -4.0):
        for t in (-1, 1):
            b.rod((x0, -1.05 + t * 0.32, 0), (x0, -1.05 - t * 0.05, 1.62), 0.04, p.STICKS, sides=5)
    b.rod((-5.3, -1.05, 1.52), (-3.85, -1.05, 1.52), 0.03, p.STICKS, sides=5)
    for k in range(5):
        b.box(-5.0 + k * 0.2, -1.05, 0.88 + (k % 3) * 0.07, 0.1, 0.045, 0.64 - (k % 3) * 0.07, p.MEAT, bevel=0.0, bottom=True)


def _spears(b):
    """The rack for the iron spears and the shields."""
    x, y = 2.2, -3.75
    for s in (-1, 1):
        b.rod((x + s * 0.95, y, 0), (x + s * 0.95, y, 1.3), 0.05, p.BEAM, sides=6, end_color=p.PALE_WOOD[0])
    b.rod((x - 1.05, y, 1.18), (x + 1.05, y, 1.18), 0.04, p.BEAM, sides=6)
    for k in range(4):
        u = x - 0.66 + k * 0.44
        goods.spear(b, (u, y - 0.49, 0.02), (u + 0.02, y + 0.26, 2.2 + 0.08 * (k % 2)))
    for u, tone in ((x - 0.42, p.HIDE[1]), (x + 0.42, p.HIDE[0])):
        goods.shield(b, u, y + 0.055, 0.6, 0.62, turn=180, color=tone)
        b.box(u, y + 0.005, 1.13, 0.05, 0.13, 0.1, p.ROPE, bevel=0.0, bottom=True)  # its strap goes over the rail


def _lookout(b):
    """Four poles with a floor of branches. From there a boy sees the herd first."""
    x, y = WATCH
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.rod((x + sx * 0.92, y + sy * 0.92, 0), (x + sx * 0.7, y + sy * 0.7, FLOOR + 0.95), 0.075, p.BEAM, sides=5, end_color=p.PALE_WOOD[0])
    for s in (-1, 1):
        b.rod((x - 0.95, y + s * 0.74, FLOOR - 0.06), (x + 0.95, y + s * 0.74, FLOOR - 0.06), 0.06, p.BEAM, sides=6)
        b.rod((x - 0.86, y + s * 0.84, 0.9), (x + 0.78, y + s * 0.78, 2.1), 0.045, p.STICKS, sides=5)
    for k in range(6):
        b.box(x - 0.8 + k * 0.32, y, FLOOR, 0.29, 1.85, 0.06, p.PALE_WOOD, bevel=0.0, bottom=True)
    for s in (-1, 1):
        b.rod((x - 0.8, y + s * 0.72, FLOOR + 0.8), (x + 0.8, y + s * 0.72, FLOOR + 0.8), 0.035, p.STICKS, sides=5)
    b.rod((x + 0.72, y - 0.8, FLOOR + 0.8), (x + 0.72, y + 0.8, FLOOR + 0.8), 0.035, p.STICKS, sides=5)
    ground.ladder(b, (x - 1.75, y, 0.02), (x - 0.88, y, FLOOR + 0.55), 0.5, 8)
    goods.basket(b, x + 0.3, y + 0.3, FLOOR + 0.06, 0.4)


def _hide(b):
    """A skin dries in a frame."""
    with b.placed(5.15, 0.75, 0, turn=-72, tilt=-10):
        for s in (-1, 1):
            b.rod((s * 0.95, 0, 0), (s * 0.95, 0, 2.0), 0.045, p.STICKS, sides=5)
            b.rod((-1.1, 0, 1.0 + s * 0.85), (1.1, 0, 1.0 + s * 0.85), 0.04, p.STICKS, sides=5)
        b.rod((0, 1.15, 0.2), (0, 0.04, 1.84), 0.045, p.STICKS, sides=5)  # it holds the frame from behind
        with b.placed(0, 0, 1.0, tilt=90):
            goods.hide(b, 0, 0, -0.015, 1.45, 1.28, color=p.HIDE[0], back=True)
        for s in (-1, 1):
            for t in (-1, 1):
                b.beam((s * 0.68, 0, 1.0 + t * 0.62), (s * 0.95, 0, 1.0 + t * 0.85), 0.022, 0.022, p.ROPE, ends=False)
    plants.acacia(b, -5.2, 4.0, 0, 4.4, 2.5, seed=6, sides=6)


def _site(parts):
    one, two, three = parts
    for part in parts:
        ground.yard(part, [(math.cos(a) * RX, math.sin(a) * RY) for a in (math.tau * k / 10 for k in range(10))], 0.022, soft=1)
    for x, y in ((-3.6, -1.6), (3.4, -1.2)):
        for k in range(11):  # each branch stands on the ground and leans on the others
            with one.placed(x, y, 0, turn=k * 33 + one.rng.uniform(-8, 8)):
                one.rod((-one.rng.uniform(0.7, 0.95), 0, 0.04), (0.32, 0, one.rng.uniform(0.5, 0.68)), 0.045, p.THORNS, sides=4, radius_b=0.015)
    ground.wood(one, 0.2, 1.4, 3.0, 5)
    for x, y in ((-1.8, 2.6), (1.9, 2.3)):
        goods.heap(one, x, y, 0.022, 1.7, 1.2, 0.6, p.THATCH[0])
    _fence(one, 0.3, low=True)
    _fence(two, 0.65, low=True)
    _fence(three, 1.0, low=True)
    for x, y, turn in HUTS:
        with two.placed(x, y, 0, turn=turn):
            _frame(two)
        with three.placed(x, y, 0, turn=turn):
            _frame(three, 4)
            for s in (-1, 1):
                for k in range(5):
                    t = 0.12 + k * 0.17
                    three.beam((s * (HW * (1 - t) + 0.07), -HD / 2, HH * t + 0.05), (s * (HW * (1 - t) + 0.07), HD / 2, HH * t + 0.05), 0.05, 0.05, p.STICKS)
    goods.heap(two, 0.2, 0.2, 0.022, 1.9, 1.4, 0.7, p.THATCH[0])
    _lookout(three)

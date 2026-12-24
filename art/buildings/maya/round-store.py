"""The round store: a wall of poles with gaps for the air, on a round white platform with two steps, under a pointed roof.

Nobody knows what the round houses were for. Our choice is a store for maize.
"""

import math

from shared import goods, ground, home, outline, palette as p, thatch, walls

R, H, F = 2.65, 2.3, 0.6
CY = 0.8
WALL = outline.rounded(R, R, R, 0, CY, bend=6)
POLES = outline.offset(WALL, 0.09, closed=True)
LOW = outline.rounded(R + 1.35, R + 1.35, R + 1.35, 0, CY, bend=7)
HIGH = outline.rounded(R + 0.68, R + 0.68, R + 0.68, 0, CY, bend=6)
AROUND = outline.length([*WALL, WALL[0]])
DOOR = walls.Hole(0, 1.2, 0, 2.05)


def _base(b):
    ground.tier(b, LOW, 0, 0.3)
    ground.furniture.ground(b, outline.offset(LOW, 0.02, closed=True), 0.3, color=p.FLOOR, soft=0, rings=4)
    ground.tier(b, HIGH, 0.3, F)
    ground.furniture.ground(b, outline.offset(HIGH, 0.02, closed=True), F, color=p.FLOOR, soft=0, rings=3)
    for y, z in ((CY - R - 1.5, 0.15), (CY - R - 0.82, 0.45)):
        b.box(0, y, 0, 1.7, 0.42, z, p.LIME, bevel=0.03)


def _wall(b, every=0.2, foot=True):
    walls.poles(b, POLES, F, F + H, [DOOR], every=every, size=0.062, ties=(0.42, 0.68, 0.95), sides=5)
    if foot:
        # A low wall of plaster keeps the mice and the rain away from the maize.
        walls.wall(b, WALL, F, F + 0.5, [walls.Hole(0, 1.2, 0, 9)], 0.2, bands=[(F + 0.14, p.RED), (99, p.LIME)], inside=p.LIME, smooth=True, cut=p.LIME)
    with b.placed(0, CY - R + 0.03, F):
        walls.door_frame(b, DOOR.w, DOOR.high, 0.16)


def _roof():
    return thatch.Roof(R, R, R, F + H, pitch=1.22, eave=0.55, cy=CY)


def build(m):
    b = m.body
    ground.yard(b, [(-3.6, -2.2), (-4.4, -3.8), (-2.4, -4.9), (0.6, -5.1), (3.4, -4.7), (4.6, -3.4), (3.7, -2.0), (0, -1.4)], 0.024)
    _base(b)
    _wall(b)
    b.rod((0, CY, F), (0, CY, F + H + 0.05), 0.11, p.WOOD, sides=7, end_color=p.CUT_WOOD)
    roof = _roof()
    roof.straw(m.roof, 6)
    roof.frame(m.roof, every=3, battens=2)
    m.roof.rod((0, CY, F + H + 0.06), (0, CY, roof.high - roof.deep), 0.1, p.WOOD, sides=6)
    _yard(b)
    _room(m.interior)
    m.marker("Door", 0, -3.9, 0)
    m.work((0.0, CY - 1.05, F, 180), (2.0, -2.85, 0.02, 180))
    m.marker("Store", 0.0, CY - 1.7, F)
    _site(m, roof)


def _yard(b):
    # Ears of maize dry on a mat in the sun, and a carrier left the basket for the back.
    home.mat(b, 2.55, -3.75, 0.022, 1.7, 1.1, turn=8)
    for k in range(14):
        goods.ear(b, 1.95 + (k % 7) * 0.2, -3.95 + (k // 7) * 0.38, 0.045, turn=8 + b.rng.uniform(-14, 14), length=0.21, color=p.MAIZE[k * 3 % 4])
    goods.pack(b, -2.05, -3.35, 0.02, 0.62, fill=p.MAIZE[0], turn=20)
    goods.pack(b, -2.75, -3.0, 0.02, 0.56, fill=p.MAIZE[2], turn=-30)
    goods.jar(b, 1.15, CY - R - 0.36, F, 0.5)
    home.turkey(b, -0.95, -4.25, 0.02, turn=-70)
    home.turkey(b, -3.5, -3.75, 0.02, turn=150, size=0.85)


def _room(i):
    # The maize lies like firewood around the wall, one color beside the other.
    for k, a in enumerate((8, 47, 86, 125, 172)):
        t = math.radians(a)
        with i.placed(math.cos(t) * 1.98, CY + math.sin(t) * 1.98, F, turn=a - 90):
            i.box(0, 0, 0, 1.12, 0.62, 0.1, p.PALE_WOOD, bevel=0.0)
            goods.ears(i, 0, 0, 0.1, 1.0, 0.5, 4 + k % 2)
    for a, fill, size in ((-34, p.BEANS, 0.6), (-62, p.CACAO, 0.5), (212, p.SQUASH, 0.62), (240, p.CHILI, 0.5)):
        t = math.radians(a)
        goods.basket(i, math.cos(t) * 1.95, CY + math.sin(t) * 1.95, F, size, fill=fill, small=0.4 if fill is p.SQUASH else 0.2, count=4 if fill is p.SQUASH else 6)
    for a, long in ((25, 0.75), (150, 0.6)):
        t = math.radians(a)
        goods.braid(i, math.cos(t) * 0.45, CY + math.sin(t) * 0.45, F + 2.1, long)
    # Two short beams on the middle post hold the maize that hangs.
    for a in (25, 150):
        t = math.radians(a)
        i.rod((0, CY, F + 2.1), (math.cos(t) * 0.6, CY + math.sin(t) * 0.6, F + 2.1), 0.035, p.PALE_WOOD, sides=5)


def _site(m, roof):
    one, two, three = m.stages
    ground.yard(one, outline.offset(LOW, -0.5, closed=True), 0.03, soft=1, stones=True)
    ground.pegs(one, LOW, every=2)
    ground.stones(one, -1.2, CY + 0.6)
    home.wood_pile(one, 1.2, CY - 0.4, 0.03, length=2.4, across=6, rows=3, turn=70, radius=0.075)
    ground.rubble(two, LOW, 0.3)
    ground.rubble(two, HIGH, F)
    walls.poles(two, POLES, F * 0.7, F + H, [DOOR], every=0.6, size=0.06, ties=(0.42, 0.95), sides=5)
    ground.plaster_pit(two, 1.6, -3.4, 0.6)
    _base(three)
    _wall(three, 0.4)
    three.rod((0, CY, F), (0, CY, F + H + 0.05), 0.11, p.WOOD, sides=6)
    roof.frame(three, every=2, battens=4, color=p.PALE_WOOD)
    roof.straw(three, 6, upto=0.34)

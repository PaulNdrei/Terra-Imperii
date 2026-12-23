"""Four stalls around a small square: fruit, pots, cloth and fish, under striped cloth."""

from kit import carts, furniture, palette as c, props, stages


def build(m):
    b = m.body
    points = [(-4.9, -3.6), (0, -4.3), (4.9, -3.5), (5.3, 0.2), (4.8, 3.7), (0, 4.2), (-4.9, 3.7), (-5.3, 0)]
    furniture.ground(b, points, 0.02, color=c.EARTH[1])
    # (x, y, turn, width, cloth, goods). A stall looks to -y before its turn.
    stalls = [
        (-2.6, 2.1, 6, 3.1, [c.RED, c.LINEN], _fruit),
        (2.5, 2.3, -5, 2.9, [c.TEAL, c.LINEN], _pots),
        (-3.4, -1.75, 84, 2.6, [c.YELLOW, c.LINEN], _cloth),
        (3.5, -1.5, -82, 2.7, [c.ROSE, c.WHITE], _fish),
    ]
    for x, y, turn, width, cloth, goods in stalls:
        with b.placed(x, y, 0, turn=turn), m.roof.placed(x, y, 0, turn=turn), m.interior.placed(x, y, 0.02, turn=turn):
            _stall(m, width, cloth)
            goods(m.interior, width)
    _square(b)
    m.marker("Door", 0, -4.0, 0)
    m.work((-2.7, 3.15, 0, 6), (2.6, 3.3, 0, -5), (-4.45, -1.85, 0, 84), (4.55, -1.65, 0, -82))
    m.marker("Store", 0, 3.3, 0)
    stages.site(m, -4.4, -3.2, 4.4, 3.2, 1.6, rise=1.2)


def _stall(m, w, cloth):
    b = m.body
    for x in (-w / 2, w / 2):
        b.box(x, -0.75, 0, 0.11, 0.11, 2.2, c.WOOD, bevel=0.0)
        b.box(x, 1.05, 0, 0.11, 0.11, 2.75, c.WOOD, bevel=0.0)
        b.beam((x, -0.9, 2.02), (x, 1.12, 2.62), 0.08, 0.09, c.DARK_WOOD)
    b.beam((-w / 2 - 0.15, 1.05, 2.72), (w / 2 + 0.15, 1.05, 2.72), 0.09, 0.09, c.DARK_WOOD)
    b.beam((-w / 2 - 0.15, -0.75, 2.2), (w / 2 + 0.15, -0.75, 2.2), 0.09, 0.09, c.DARK_WOOD)
    b.box(0, -0.45, 0.8, w - 0.2, 0.95, 0.08, c.PALE_WOOD, bevel=0.02, bottom=True)
    count = 7
    for i in range(count):
        b.box((i - (count - 1) / 2) * (w - 0.3) / count, -0.82, 0.06, (w - 0.3) / count - 0.03, 0.05, 0.74, c.WOOD, bevel=0.0)
    props.awning(m.roof, -w / 2 - 0.2, w / 2 + 0.2, -1.3, 1.2, 2.18, 2.86, cloth, stripes=8 if w < 3 else 10, sag=0.1, valance=0.26)


def _fruit(i, w):
    for k in range(4):
        x = (k - 1.5) * (w - 0.4) / 4
        with i.placed(x, -0.48, 0.88, tilt=14):
            i.box(0, 0, 0, 0.58, 0.78, 0.13, c.WOOD, bevel=0.0)
            color = c.FRUIT[k]
            for n in range(9):
                i.lump((n % 3 - 1) * 0.17, (n // 3 - 1) * 0.23, 0.1, (0.19, 0.19, 0.17), i.pick(color, 0.08), sides=5, rough=0.05, smooth=True)
    props.basket(i, -w / 2 - 0.35, -1.0, 0, 0.6, fill=[c.FRUIT[0], c.FRUIT[1]])
    props.basket(i, w / 2 - 0.1, -1.25, 0, 0.55, fill=[c.FRUIT[3], c.LEAF[2]])
    props.crate(i, 0.3, 0.8, 0, 0.6, fill=c.LEAF[0])


def _pots(i, w):
    for k, (dx, dy, size, kind) in enumerate(((-1.05, -0.4, 0.55, 0), (-0.65, -0.6, 0.3, 1), (-0.3, -0.35, 0.42, 1), (0.1, -0.55, 0.5, 0), (0.5, -0.4, 0.36, 1), (0.95, -0.5, 0.6, 0))):
        color = [c.CLAY[k % 3], c.TEAL, c.RED, c.CLAY[1], c.OCHRE, c.CLAY[2]][k]
        (props.pot if kind else props.amphora)(i, dx, dy, 0.88, size, color)
    props.amphora(i, -w / 2 - 0.3, -1.0, 0, 0.95)
    props.amphora(i, -w / 2 - 0.05, -1.3, 0, 0.8)
    props.dolium(i, w / 2 + 0.4, -0.85, 0, 0.85)
    props.pot(i, w / 2 + 0.1, -1.35, 0, 0.5, fill=c.GRAIN)


def _cloth(i, w):
    tones = [c.RED, c.YELLOW, c.TEAL, c.LINEN, c.BLUE, c.DARK_RED]
    for k in range(6):
        x = (k - 2.5) * 0.36
        i.rod((x, -0.85, 0.99), (x, -0.1, 0.99), 0.13, tones[k], sides=7, end_color=c.LINEN)
    for k in range(3):
        i.rod((-0.7 + k * 0.62, -0.8, 1.2), (-0.7 + k * 0.62, -0.12, 1.2), 0.12, tones[(k + 3) % 6], sides=7, end_color=c.LINEN)
    # Long cloths hang from the back beam.
    for k in range(3):
        x, shade = (k - 1) * 0.75, (c.BLUE, c.ROSE, c.RED)[k]
        for side in (1, -1):
            points = [(x - 0.3, 1.0, 1.0), (x + 0.3, 1.0, 1.0), (x + 0.3, 1.0, 2.68), (x - 0.3, 1.0, 2.68)]
            i.face([(p[0], p[1] - 0.012 * side, p[2]) for p in points][::side], i.pick(shade, 0.02))
        i.box(x, 1.0, 1.15, 0.61, 0.045, 0.09, c.YELLOW, bevel=0.0, bottom=True)
    props.basket(i, -w / 2 - 0.3, -0.9, 0, 0.6, fill=[c.LINEN, c.WHITE])


def _fish(i, w):
    i.box(0, -0.48, 0.88, w - 0.5, 0.75, 0.05, c.MARBLE, bevel=0.0)
    silver = [(0.66, 0.72, 0.74), (0.55, 0.64, 0.68), (0.80, 0.62, 0.50)]
    for k in range(7):
        with i.placed(-0.95 + k * 0.31, -0.45, 0.93, turn=12 + i.rng.uniform(-10, 10)):
            shade = i.pick(silver, 0.04)
            half = [(0.0, -0.3), (0.085, -0.12), (0.07, 0.08), (0.02, 0.2), (0.09, 0.31), (-0.09, 0.31), (-0.02, 0.2), (-0.07, 0.08), (-0.085, -0.12)]
            i.loft([[(x, y, 0) for x, y in half], [(x * 0.55, y * 0.97, 0.07) for x, y in half]], lambda *_, shade=shade: shade, smooth=False)
    props.barrel(i, w / 2 + 0.45, -0.7, 0, 0.9)
    props.crate(i, -w / 2 - 0.3, -0.95, 0, 0.62, turn=9, fill=silver[0])
    props.basket(i, 0.4, -1.3, 0, 0.6, fill=silver)


def _square(b):
    """In the middle: a small altar stone with flowers, and a hand cart."""
    with b.placed(0.2, -0.2, 0.02):
        b.box(0, 0, 0, 1.0, 1.0, 0.2, c.STONE, bevel=0.04)
        b.box(0, 0, 0.2, 0.62, 0.62, 0.72, c.MARBLE, bevel=0.03)
        b.box(0, 0, 0.92, 0.84, 0.84, 0.14, c.MARBLE, bevel=0.04, bottom=True)
        props.potted(b, 0, 0, 1.06, 0.5, 1.2)
    with b.placed(0.1, -2.7, 0.02, turn=-18):
        carts.cart(b)

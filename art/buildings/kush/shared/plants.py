"""The trees of the savannah: the flat acacia and the dom palm, whose trunk forks. Also dry grass, sorghum and cotton."""

import math

from . import palette as e


def acacia(part, x, y, z=0.0, tall=3.4, wide=2.0, seed=1, sides=9):
    """An umbrella of thorns: thin arms carry two or three flat crowns."""
    with part.seeded(seed):
        r = part.rng
        lean = (r.uniform(-0.25, 0.25), r.uniform(-0.2, 0.2))
        fork = (x + lean[0], y + lean[1], z + tall * 0.42)
        part.rod((x, y, z - 0.02), fork, 0.17, e.ACACIA, sides=7, radius_b=0.12)
        spin = r.uniform(0, 6)
        for i in range(4):
            a = spin + i * math.tau / 4 + r.uniform(-0.3, 0.3)
            far = wide * (0.52 if i % 2 else 0.62)
            head = (fork[0] + math.cos(a) * far, fork[1] + math.sin(a) * far, z + tall * (0.78 + 0.07 * (i % 2)))
            part.rod(fork, head, 0.08, e.ACACIA, sides=5, radius_b=0.04)
            size = wide * r.uniform(1.0, 1.2)
            _crown(part, head[0], head[1], head[2] - 0.08, size, tall * 0.14, sides)
        _crown(part, fork[0], fork[1], z + tall * 0.9, wide * 1.35, tall * 0.13, sides)


def _crown(part, x, y, z, size, thick, sides):
    """A flat cloud of leaves. Its under side is darker."""
    r = part.rng
    shape = ((0.55, 0.0, 0.72), (1.0, 0.35, 0.86), (0.86, 0.75, 1.04), (0.42, 1.0, 1.12))
    grow = [r.uniform(0.86, 1.12) for _ in range(sides)]
    tones = [part.pick(e.THORN, 0.06) for _ in range(sides)]
    rings = [[(x + math.cos(math.tau * i / sides) * size / 2 * k * grow[i], y + math.sin(math.tau * i / sides) * size / 2 * k * grow[i], z + thick * up) for i in range(sides)] for k, up, _ in shape]
    part.loft(rings, lambda n, s: tuple(min(1, v * shape[n][2]) for v in tones[s]), smooth=False, bottom=True)


def dom_palm(part, x, y, z=0.0, tall=4.4, size=1.0, seed=1, leaves=7):
    """The dom palm: its trunk forks two times, and each arm ends in a ball of stiff fans."""
    with part.seeded(seed):
        r = part.rng
        turn = r.uniform(0, 3.1)
        fork = (x + r.uniform(-0.1, 0.1), y, z + tall * 0.42)
        _trunk(part, (x, y, z), fork, 0.17, 0.14)
        for side in (-1, 1):
            a = turn + (0 if side > 0 else math.pi) + r.uniform(-0.25, 0.25)
            up = tall * (0.96 if side > 0 else 0.82)
            head = (fork[0] + math.cos(a) * tall * 0.19, fork[1] + math.sin(a) * tall * 0.19, z + up)
            _trunk(part, fork, head, 0.125, 0.1)
            for i in range(leaves):
                b, tilt = i * 2.4 + r.uniform(-0.2, 0.2), 62 if i % 3 == 2 else 24 if i % 3 else 2
                with part.placed(*head, turn=math.degrees(b), tilt=tilt, scale=size):
                    _fan(part, 1.05 + r.uniform(-0.1, 0.12))
            for i in range(3):
                b = i * 2.1 + 0.4
                part.lump(head[0] + math.cos(b) * 0.17, head[1] + math.sin(b) * 0.17, head[2] - 0.36, (0.17, 0.17, 0.2), e.DOM_NUTS, sides=5, small=True)


def _trunk(part, a, b, r0, r1, pieces=3):
    for i in range(pieces):
        p, q = ([m + (n - m) * t / pieces for m, n in zip(a, b)] for t in (i, i + 1))
        k = r0 + (r1 - r0) * i / pieces
        part.rod(p, q, k * 0.9, e.ACACIA if i % 2 else e.WOOD, sides=7, radius_b=k * 1.05)


def _fan(part, length):
    """A stalk with a round, stiff leaf that is folded like a fan. It goes to +y."""
    part.beam((0, 0, 0), (0, length * 0.5, 0), 0.04, 0.04, e.PALM[1], ends=False)
    tone, count = part.pick(e.PALM, 0.06), 6
    with part.solid():
        rim = []
        for i in range(count + 1):
            a = math.radians(-78 + 156 * i / count)
            k = length * (0.62 if i % 2 else 0.55)
            rim.append((math.sin(a) * k, length * 0.42 + math.cos(a) * k, 0.07 if i % 2 else -0.03))
        for i, (p, q) in enumerate(zip(rim, rim[1:])):
            color = tuple(min(1, v * (1.08 if i % 2 else 0.95)) for v in tone)
            points = [(0, length * 0.42, 0), q, p]
            part.face(points, color)
            part.face([(a, b, c - 0.014) for a, b, c in points][::-1], tuple(v * 0.78 for v in color))


def grass(part, x, y, z=0.0, size=0.5, blades=6, color=None):
    """A tuft of dry grass."""
    r = part.rng
    for i in range(blades):
        a, d = i * 2.4 + r.uniform(-0.3, 0.3), size * r.uniform(0.25, 0.5)
        h, w = size * r.uniform(0.7, 1.15), 0.05
        tone = part.pick(color or e.DRY_GRASS, 0.07)
        foot, tip = (x + math.cos(a) * 0.05, y + math.sin(a) * 0.05), (x + math.cos(a) * d, y + math.sin(a) * d, z + h)
        sx, sy = -math.sin(a) * w, math.cos(a) * w
        points = [(foot[0] - sx, foot[1] - sy, z), (foot[0] + sx, foot[1] + sy, z), tip]
        with part.solid():
            part.face(points, tone)
            part.face([(p[0] - math.cos(a) * 0.012, p[1] - math.sin(a) * 0.012, p[2]) for p in points][::-1], tuple(v * 0.85 for v in tone))


def sorghum(part, x, y, z=0.0, tall=1.7):
    """One stalk with its long leaves and a red head of grain."""
    r = part.rng
    head = (x + r.uniform(-0.08, 0.08), y + r.uniform(-0.08, 0.08), z + tall * r.uniform(0.85, 1.0))
    part.beam((x, y, z), head, 0.04, 0.04, e.PALM, ends=False)
    part.lathe(head[0], head[1], head[2] - 0.05, [(0.03, 0), (0.1, 0.12), (0.08, 0.27), (0.02, 0.36)], e.SORGHUM, sides=5)
    for i in range(2):
        a = r.uniform(0, 6.2)
        k = tall * 0.24
        low = z + tall * (0.35 + 0.22 * i)
        points = [(x, y, low), (x + math.cos(a) * k - math.sin(a) * 0.06, y + math.sin(a) * k + math.cos(a) * 0.06, low + 0.25), (x + math.cos(a) * k * 1.7, y + math.sin(a) * k * 1.7, low + 0.02)]
        tone = part.pick(e.PALM, 0.06)
        with part.solid():
            part.face(points, tone)
            part.face([(p[0], p[1], p[2] - 0.012) for p in points][::-1], tuple(v * 0.8 for v in tone))


def cotton(part, x, y, z=0.0, size=0.75):
    """A small bush with white balls of cotton."""
    r = part.rng
    part.rod((x, y, z), (x, y, z + size * 0.4), 0.035, e.ACACIA, sides=5)
    part.lump(x, y, z + size * 0.22, (size * 0.85, size * 0.85, size * 0.75), e.PALM, sides=7, small=True, rough=0.2)
    for i in range(7):
        a, up = i * 2.4 + r.uniform(-0.2, 0.2), size * (0.42 + 0.075 * i)
        k = size * (0.42 if i < 4 else 0.25)
        part.lump(x + math.cos(a) * k, y + math.sin(a) * k, z + up, (0.15, 0.15, 0.14), e.COTTON, sides=5, small=True, smooth=True)

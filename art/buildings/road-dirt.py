"""A path of beaten earth, 2.4 m wide, with two tracks of wheels and grass between them."""

from kit import palette as c, roads

GRASS = c.rgb("8FA04E")
PALE, DARK = c.EARTH[1], c.EARTH[2]


def _profile():
    soft = roads.mix(DARK, GRASS, 0.45)
    half = [(1.5, -0.25, GRASS), (1.2, 0.03, soft), (0.92, 0.05, DARK), (0.6, 0.035, PALE), (0.3, 0.05, DARK)]
    return [(-x, z, color) for x, z, color in half] + [(0, 0.075, roads.mix(DARK, GRASS, 0.55))] + half[::-1]


def build(m):
    roads.make(m, _near, _end, lambda part: roads.bed(part, _profile()[::2], rows=4))


def _near(part, n):
    roads.bed(part, _profile(), rough=0.045)
    roads.pebbles(part, 7, 1.15)
    r = part.rng
    roads.grass(part, [(r.uniform(-0.15, 0.15), -r.uniform(0.2, 3.8)) for _ in range(4)], 0.16)
    roads.grass(part, [(side * r.uniform(1.08, 1.3), -r.uniform(0.2, 3.8)) for side in (-1, 1) for _ in range(6)], 0.24)


def _end(part):
    roads.bed(part, _profile(), rows=4, length=1.4, close=True)
    roads.pebbles(part, 3, 0.7, 1.0)

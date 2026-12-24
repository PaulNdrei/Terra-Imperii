"""The giant face of stucco: a god of the sun with large eyes, ear discs of jade and a band of shells on the head.

The front looks to -y. The face stands on z = 0, and its middle is x = 0.
"""

import math

from . import palette as p


def _disc(part, x, z, y0, y1, r, color, sides=8):
    """A short round thing that stands out of the wall from y0 to y1."""
    ring = [(x + math.cos(i * math.tau / sides + 0.39) * r, z + math.sin(i * math.tau / sides + 0.39) * r) for i in range(sides)]
    shade = part.pick(color, 0.02)
    with part.solid():
        part.face([(a, y1, b) for a, b in ring], shade)
        for (a, b), (c, d) in zip(ring, ring[1:] + ring[:1]):
            part.face([(a, y1, b), (a, y0, b), (c, y0, d), (c, y1, d)], shade)


def _block(part, x, z, w, h, y0, y1, color, top=1.0, cut=0.0):
    """A block that stands out of the wall. top is the share of its width at the upper edge."""
    a, b = w / 2, w / 2 * top
    front = [(x - a + cut, z), (x + a - cut, z), (x + a, z + cut), (x + b, z + h - cut), (x + b - cut, z + h), (x - b + cut, z + h), (x - b, z + h - cut), (x - a, z + cut)]
    if not cut:
        front = [(x - a, z), (x + a, z), (x + b, z + h), (x - b, z + h)]
    shade = part.pick(color, 0.02)
    with part.solid():
        part.face([(u, y1, v) for u, v in front], shade)
        for (u, v), (s, t) in zip(front, front[1:] + front[:1]):
            part.face([(u, y1, v), (u, y0, v), (s, y0, t), (s, y1, t)], shade)


def face(part, w, h, deep=0.35, skin=p.CREAM, back=p.DARK_RED, ears=True):
    """w is the whole width with the ears, h the height with the head band."""
    d = deep
    wide = w * (0.62 if ears else 1.0)
    # A dark field holds the whole picture together.
    _block(part, 0, 0, w, h, 0.1, -d * 0.16, back, cut=h * 0.05)
    _block(part, 0, h * 0.07, wide, h * 0.66, 0.0, -d * 0.55, skin, cut=h * 0.09)
    # The eyes are large and half closed under heavy brows, as a god of the sun has them.
    for s in (-1, 1):
        x = s * wide * 0.265
        _block(part, x, h * 0.4, wide * 0.36, h * 0.2, 0, -d * 0.62, p.DARK_RED, cut=h * 0.035)
        _block(part, x, h * 0.415, wide * 0.3, h * 0.125, 0, -d * 0.7, p.CREAM, cut=h * 0.02)
        _block(part, s * wide * 0.215, h * 0.415, wide * 0.12, h * 0.1, 0, -d * 0.76, p.BLACK)
        _block(part, x, h * 0.525, wide * 0.38, h * 0.055, 0, -d * 0.82, skin)
        _block(part, x, h * 0.61, wide * 0.42, h * 0.075, 0, -d * 0.86, p.RED[0], top=0.86)
        # A curl beside the mouth, as on the masks of the holy animals.
        _block(part, s * wide * 0.37, h * 0.13, wide * 0.13, h * 0.2, 0, -d * 0.7, p.RED[0], cut=h * 0.02)
        _block(part, s * wide * 0.345, h * 0.2, wide * 0.08, h * 0.075, 0, -d * 0.78, p.OCHRE)
        if ears:
            x = s * w * 0.405
            _disc(part, x, h * 0.42, 0, -d * 0.5, w * 0.088, p.JADE)
            _disc(part, x, h * 0.42, 0, -d * 0.62, w * 0.042, p.CREAM, sides=6)
            _block(part, x, h * 0.55, w * 0.12, h * 0.13, 0, -d * 0.42, p.OCHRE, top=0.6)
            _block(part, x, h * 0.13, w * 0.1, h * 0.17, 0, -d * 0.42, p.PALE_JADE, top=1.25)
    _block(part, 0, h * 0.3, wide * 0.25, h * 0.14, 0, -d * 1.0, skin, cut=h * 0.02)
    _block(part, 0, h * 0.43, wide * 0.15, h * 0.24, 0, -d * 0.92, skin, top=0.7)
    # The mouth is open, and the two front teeth have the form of a T.
    _block(part, 0, h * 0.1, wide * 0.52, h * 0.17, 0, -d * 0.66, p.BLACK, top=0.8)
    _block(part, 0, h * 0.215, wide * 0.44, h * 0.055, 0, -d * 0.8, p.RED[0])
    _block(part, 0, h * 0.175, wide * 0.2, h * 0.045, 0, -d * 0.76, p.CREAM)
    _block(part, 0, h * 0.12, wide * 0.085, h * 0.06, 0, -d * 0.76, p.CREAM)
    for s in (-1, 1):
        _block(part, s * wide * 0.19, h * 0.125, wide * 0.05, h * 0.09, 0, -d * 0.74, p.CREAM, top=1.8)
    # The band on the head.
    _block(part, 0, h * 0.745, w * 0.8, h * 0.15, 0, -d * 0.7, p.RED[1])
    for k in range(5):
        _disc(part, (k - 2) * w * 0.155, h * 0.82, 0, -d * (0.86 if k != 2 else 0.95), w * (0.045 if k != 2 else 0.068), p.JADE if k % 2 == 0 else p.CREAM, sides=6)
    _block(part, 0, h * 0.895, w * 0.62, h * 0.085, 0, -d * 0.45, p.OCHRE, top=0.75)

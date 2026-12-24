"""The signs of Persia: rosettes with round petals, and rows of lozenges. Draw them in the frame of a wall: -y looks out."""

import math

from . import palette as p


def rosette(part, x, y, z, r, petals=8, petal=p.CREAM, heart=p.YELLOW):
    """A flower with round petals, as on the doors of the Treasury."""
    count = petals * 2
    line = []
    for k in range(count):
        a, far = math.tau * (k + 0.5) / count, r * (1.0 if k % 2 == 0 else 0.98)
        line.append((x + math.cos(a) * far, y, z + math.sin(a) * far))
    with part.solid():
        for k in range(petals):
            a, b = line[2 * k - 1], line[2 * k]
            t = math.tau * k / petals
            inner = [(x + math.cos(t + side * math.pi / petals * 0.3) * r * 0.3, y, z + math.sin(t + side * math.pi / petals * 0.3) * r * 0.3) for side in (1, -1)]
            part.face([inner[1], a, b, inner[0]], part.pick(petal, 0.01))
    with part.solid():
        part.face([(x + math.cos(math.tau * k / 8) * r * 0.36, y - 0.006, z + math.sin(math.tau * k / 8) * r * 0.36) for k in range(8)], heart)


def band(part, x0, x1, y, z, h, count, field=p.BLUE, edge=p.YELLOW, petals=8):
    """A board of glazed color with a row of rosettes. y is the wall, and the board stands 3 cm before it."""
    part.box((x0 + x1) / 2, y, z, x1 - x0, 0.05, h, field, bevel=0.0, bottom=True)
    for low in (z, z + h - 0.045):
        part.box((x0 + x1) / 2, y - 0.004, low, x1 - x0 + 0.01, 0.062, 0.045, edge, bevel=0.0, bottom=True)
    for k in range(count):
        rosette(part, x0 + (x1 - x0) * (k + 0.5) / count, y - 0.034, z + h / 2, (h - 0.11) / 2, petals)


def lozenges(part, x0, x1, y, z, h, tones=(p.CREAM, p.YELLOW), field=p.BLUE, size=None):
    """A flat row of lozenges on a board."""
    part.box((x0 + x1) / 2, y, z, x1 - x0, 0.04, h, field, bevel=0.0, bottom=True)
    count = max(1, round((x1 - x0) / (size or h * 1.25)))
    wide = (x1 - x0) / count
    for k in range(count):
        x, m = x0 + wide * (k + 0.5), z + h / 2
        with part.solid():
            part.face([(x, y - 0.028, m - h * 0.42), (x + wide * 0.44, y - 0.028, m), (x, y - 0.028, m + h * 0.42), (x - wide * 0.44, y - 0.028, m)], tones[k % len(tones)])


def horse(part, x, y, z, size=1.0, color=p.CREAM, flip=1):
    """A flat horse that runs: the sign of the post station."""
    shapes = [
        [(-0.42, 0.06), (-0.1, 0.0), (0.3, 0.02), (0.42, 0.2), (0.3, 0.36), (-0.1, 0.32), (-0.38, 0.38), (-0.52, 0.22)],  # the body
        [(0.26, 0.1), (0.44, 0.18), (0.6, 0.42), (0.7, 0.56), (0.62, 0.7), (0.46, 0.66), (0.24, 0.34)],  # the neck
        [(0.6, 0.5), (0.8, 0.34), (0.89, 0.36), (0.9, 0.45), (0.7, 0.68), (0.66, 0.79), (0.58, 0.7)],  # the head
        [(0.18, 0.12), (0.4, 0.12), (0.62, 0.0), (0.58, -0.08), (0.36, -0.02)],  # the front legs: over the knee, and below it
        [(0.55, 0.02), (0.64, -0.01), (0.58, -0.24), (0.51, -0.24)],
        [(0.14, 0.08), (0.34, 0.06), (0.72, -0.12), (0.68, -0.2), (0.3, -0.06)],
        [(0.64, -0.1), (0.74, -0.13), (0.92, -0.28), (0.86, -0.33)],
        [(-0.48, 0.24), (-0.2, 0.06), (-0.4, -0.1), (-0.5, -0.06)],  # the back legs
        [(-0.38, -0.02), (-0.5, -0.12), (-0.74, -0.3), (-0.7, -0.37), (-0.42, -0.18)],
        [(-0.3, 0.14), (-0.08, 0.05), (-0.2, -0.14), (-0.3, -0.1)],
        [(-0.18, -0.06), (-0.3, -0.16), (-0.46, -0.38), (-0.4, -0.43), (-0.2, -0.22)],
        [(-0.48, 0.2), (-0.42, 0.34), (-0.64, 0.4), (-0.9, 0.26), (-0.98, 0.12), (-0.72, 0.26)],  # the tail
    ]
    for n, shape in enumerate(shapes):
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(shape, shape[1:] + shape[:1])) * flip
        points = [(x + a * size * flip, y - 0.0005 * n, z + b * size) for a, b in shape]
        with part.solid():
            part.face(points if area > 0 else points[::-1], color)

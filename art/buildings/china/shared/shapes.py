"""Small forms that many pieces share."""


def prism(part, outline, y0, y1, color, back=True):
    """A flat shape with a thickness. The outline holds (x, z) and turns left, seen from the front (-y)."""
    shade = part.pick(color)
    with part.solid():
        part.face([(x, y0, z) for x, z in outline], shade)
        if back:
            part.face([(x, y1, z) for x, z in outline[::-1]], shade)
        for (ax, az), (bx, bz) in zip(outline, outline[1:] + outline[:1]):
            part.face([(ax, y0, az), (ax, y1, az), (bx, y1, bz), (bx, y0, bz)], shade)


def tube(part, points, radius, color, sides=5):
    """A bent pole or a rope through many points."""
    for a, b in zip(points, points[1:]):
        part.rod(a, b, radius, color, sides=sides)

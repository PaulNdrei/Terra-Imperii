"""The flat roof of a brick house. People work and sleep on it."""

from . import palette as e
from .outline import corner, rim, surface
from .walls import LEAN

UP = 0.2  # from the top of the walls to the floor of the roof


def flat_roof(part, corners, height, color=e.MUD, parapet=0.4, cap=None, beams=True, horns=True, lean=LEAN):
    """A ceiling on trunks of acacia, a floor of mud and a parapet. All of it belongs to the part that the game hides.

    horns raises the corners a little, so the outline is not the flat box of an Egyptian house.
    """
    edge = lean * height
    rim(part, corners, height, height + UP + parapet, color, inset=edge, lean=lean, cap=cap)
    surface(part, corners, height + UP, e.ROOF, inset=edge + 0.12)
    low, high = corner(corners, 0, edge + 0.1), corner(corners, 2, edge + 0.1)
    part.face([(low.x, low.y, height + 0.03), (low.x, high.y, height + 0.03), (high.x, high.y, height + 0.03), (high.x, low.y, height + 0.03)], part.pick(e.OLD_THATCH))
    if horns:
        top = height + UP + parapet
        for i in range(4):
            x, y = corner(corners, i, edge + lean * (UP + parapet) + 0.15)
            part.lathe(x, y, top - 0.12, [(0.2, 0), (0.19, 0.16), (0.12, 0.32), (0.03, 0.4)], cap or color, sides=8)
    if beams:
        _beams(part, low, high, height)


def _beams(part, low, high, height):
    along = high.y - low.y
    count = max(2, round(along / 1.2))
    for i in range(count):
        y = low.y + along * (i + 0.5) / count + part.rng.uniform(-0.05, 0.05)
        a, b, z = low.x - 0.3 - part.rng.uniform(0, 0.08), high.x + 0.3 + part.rng.uniform(0, 0.08), height + 0.085
        part.rod((a, y, z), (b, y, z), 0.08, e.ACACIA, sides=6, end_color=e.WOOD[1])

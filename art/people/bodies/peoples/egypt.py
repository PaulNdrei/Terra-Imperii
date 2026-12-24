"""The people of Egypt: white linen, straight black wigs and broad collars."""

from kit.mesh import CLOTH, FIXED, SKIN, TRIM, rgb
from kit.weights import KNEE, SHOULDER, torso

from .. import extras, hair
from ..limbs import add_feet
from ..people import DRESS
from . import garments as g
from . import heads, jewels

OPTIONS = {
    "Man": ["Wig", "Cropped", "Hat", "Collar", "Tunic", "Cloak"],
    "Woman": ["LongWig", "Wig", "Collar", "Shawl"],
    "Boy": ["SideLock", "Cropped", "Cloak"],
    "Girl": ["SideLock", "Bob", "Braid", "Cloak"],
    "OldMan": ["Cropped", "Bald", "Collar", "Tunic", "Hat", "Cloak"],
    "OldWoman": ["LongWig", "Bun", "Shawl", "Collar"],
}
FAR = ("Hat", "Wig", "LongWig", "Tunic", "Shawl", "Cloak")
HEMS = {"Man": KNEE + 0.05, "Boy": KNEE + 0.06, "OldMan": KNEE - 0.17, "Woman": DRESS, "Girl": KNEE - 0.14, "OldWoman": DRESS}
PALM = rgb("BFA064")
TRUNK = ("Man", "Boy", "OldMan")


def clothes(skin, name, s, wide):
    hem = HEMS[name]
    belt = g.belt_of(s)
    border = [(0.0, 0.020, TRIM)]
    if name in TRUNK:
        g.bare_chest(skin, s)
        # A kilt with many folds, and the end of the sash before it.
        g.hang(skin, s, belt - 0.005, hem, out=0.004, deep=0.10, border=None, extra=g.hip_rows(skin, s))
        g.sash(skin, s)
        if name != "Boy":
            g.panel(skin, s, hem + 0.07, belt - 0.02, 0.034, top=belt - 0.005, hem=hem, out=0.0065, extra=g.hip_rows(skin, s))
    elif name == "OldWoman":
        g.hang(skin, s, belt - 0.005, hem, deep=0.05, border=border, extra=g.hip_rows(skin, s))
        g.upper(skin, s, edge=TRIM)
        g.sleeves(skin, s, SHOULDER + s.sleeve)
        return SHOULDER + s.sleeve - 0.03
    else:
        top = 1.215
        g.hang(skin, s, belt - 0.005, hem, deep=0.03, narrow=0.96 if name == "Woman" else 1.0, border=border, extra=g.hip_rows(skin, s))
        g.upper(skin, s, high=top, out=0.003)
        g.upper(skin, s, slot=SKIN, low=top - 0.03)
        if skin.level < 2:
            edge = [[(x, y, z) for x, y, z in g.ellipse(skin.by_level(16, 10), rx + 0.006, ry + 0.006, cy=cy, z=z, power=2.3)] for z, (rx, ry, cy) in ((h, g.outline(s, h)) for h in (top - 0.016, top + 0.002))]
            skin.loft(edge, torso, TRIM)
        straps(skin, s, top)
        if name == "Woman":
            g.sash(skin, s, out=0.004, tall=0.036)
    g.bare_shoulders(skin, s, wide)
    return SHOULDER + 0.055


def straps(skin, s, low):
    """Two broad bands of linen from the dress over the shoulders."""
    if skin.level > 2:
        return
    top = 1.366
    heights = skin.by_level((low - 0.005, 1.262, 1.308, 1.342), (low - 0.005, 1.30, 1.342), (low - 0.005, 1.33))
    for sign in (1, -1):
        rings = []
        for back in (False, True):
            part = []
            for z in heights:
                rx, _, _ = g.outline(s, z)
                middle = min(0.078, rx - 0.030)
                part.append([(x * sign, *g._front(s, x, z, 0.0095, back)) for x in (middle - 0.024, middle + 0.024)])
            rings += part if not back else [[(x * sign, 0.016, top + 0.011 - 0.25 * (x - 0.05)) for x in (0.050, 0.098)], *part[::-1]]
        skin.loft(rings, torso, CLOTH, closed=False, flip=sign < 0)


def tunic(skin, s):
    """A bag tunic of thin linen over the chest, with wide sleeves and a slit at the neck."""
    g.upper(skin, s, low=g.belt_of(s) + 0.006, out=0.005, edge=TRIM)
    g.sleeves(skin, s, SHOULDER + 0.20, wide=0.014, out=0.007)
    if skin.level == 0:
        slit = [(x, *g._front(s, x, z, 0.0085)) for x, z in ((-0.004, 1.350), (0.0, 1.272), (0.004, 1.350))]
        skin.patch(slit, torso, FIXED, rgb("6B4A33"))


def shawl(skin, s):
    extras.shawl(skin, s, slot=CLOTH)


def feet(skin, wide):
    add_feet(skin, wide, shoe=PALM)


def option(skin, name, face, s):
    on_head = {"Wig": heads.wig, "LongWig": heads.long_wig, "Cropped": hair.cropped, "Bald": hair.rim, "Bun": hair.bun, "Bob": hair.bob, "Braid": hair.braid, "SideLock": heads.side_lock, "Hat": heads.headcloth}
    if name in on_head:
        on_head[name](skin, face)
    else:
        {"Collar": jewels.collar, "Tunic": tunic, "Shawl": shawl, "Cloak": extras.cloak}[name](skin, s)

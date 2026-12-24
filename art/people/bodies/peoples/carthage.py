"""The people of Carthage: long loose robes with no belt, caps, full beards and gold."""

from kit.mesh import TRIM, rgb
from kit.weights import KNEE, SHOULDER, WRIST

from .. import extras, hair
from ..limbs import add_feet
from ..people import DRESS
from . import garments as g
from . import heads, jewels

OPTIONS = {
    "Man": ["Cropped", "Curly", "Beard", "Hat", "Cap", "Earrings", "Cloak"],
    "Woman": ["Veil", "Bun", "Braid", "Earrings", "Necklace", "Shawl"],
    "Boy": ["Cropped", "Curly", "Cap", "Cloak"],
    "Girl": ["Braid", "Bob", "Earrings", "Cloak"],
    "OldMan": ["Cropped", "Bald", "Beard", "LongBeard", "Hat", "Cap", "Shawl"],
    "OldWoman": ["Veil", "Bun", "Earrings", "Shawl"],
}
FAR = ("Hat", "Cap", "Cloak", "Veil", "Shawl")
HEMS = {"Man": KNEE - 0.27, "Boy": KNEE - 0.02, "OldMan": DRESS + 0.02, "Woman": DRESS, "Girl": KNEE - 0.16, "OldWoman": DRESS}
SHOE = rgb("6E3F2A")


def clothes(skin, name, s, wide):
    hem, chest = HEMS[name], 1.150
    long = name not in ("Boy", "Girl")
    flare = 0.030 if long else 0.020
    steps = (6, 4, 2, 1)
    # From the chest down it is one piece. It follows the waist, so that armor fits over it.
    belt = g.belt_of(s)
    extra = [belt + up for up in skin.by_level((-0.045, 0, 0.045, 0.10, 0.15), (-0.045, 0, 0.045, 0.10), (0,))]
    fall = {"top": chest, "hem": hem, "steps": steps, "flare": flare, "extra": extra, "loose": belt - 0.10}
    g.hang(skin, s, out=0.004, deep=0.05, **fall, border=[(0.0, 0.050 if long else 0.034, TRIM)])
    g.upper(skin, s, low=chest - 0.012, out=0.004, edge=TRIM)
    g.panel(skin, s, hem + 0.04, 1.335, 0.030 if long else 0.024, out=0.0062, **fall)
    end = WRIST - 0.075 if long else SHOULDER + 0.17
    g.sleeves(skin, s, end, wide=0.012 if long else 0.004)
    return end - 0.030


def feet(skin, wide):
    add_feet(skin, wide, shoe=SHOE)


def option(skin, name, face, s):
    on_head = {"Cropped": hair.cropped, "Curly": hair.curly, "Bald": hair.rim, "Bun": hair.bun, "Bob": hair.bob, "Braid": hair.braid, "Beard": hair.beard, "Hat": heads.pointed_cap, "Cap": heads.round_cap, "Earrings": heads.earrings}
    if name in on_head:
        on_head[name](skin, face)
    elif name == "LongBeard":
        hair.beard(skin, face, long=0.075)
    elif name == "Veil":
        # Without some hair at the forehead, a light veil looks like white hair.
        if skin.level < 2:
            hair.parted(skin, face, back=0.080, thick=0.008)
        extras.veil(skin, face, s, front=0.250)
    else:
        {"Cloak": extras.cloak, "Shawl": extras.shawl, "Necklace": jewels.necklace}[name](skin, s)

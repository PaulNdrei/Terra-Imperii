"""The six people. `make(name, level)` gives the mesh, and `OPTIONS` the parts that only some of them have."""

from kit.mesh import Skin
from kit.shade import bake
from kit.weights import ANKLE, HIPS, KNEE, SHOULDER, thin

from . import extras, hair
from .clothes import Shape, add_tunic
from .head import Face, add_head, add_neck
from .limbs import add_arms, add_feet, add_legs

# The number of the option is its place in the list. The game reads the same names.
OPTIONS = {
    "Man": ["Cropped", "Curly", "Bald", "Beard", "Hat", "Apron", "Cloak"],
    "Woman": ["Bun", "HighBun", "Braid", "Veil", "Hat", "Apron", "Shawl"],
    "Boy": ["Cropped", "Curly", "Hat", "Cloak"],
    "Girl": ["Pigtails", "Bob", "Braid", "Cloak"],
    "OldMan": ["Bald", "Cropped", "Beard", "LongBeard", "Hat", "Drape", "Cloak"],
    "OldWoman": ["Bun", "Veil", "Shawl", "Apron"],
}
DRESS = ANKLE - 0.005

FACES = {
    "Man": Face(brow=0.009, nose=1.05, lips=(0.86, 0.62, 0.56)),
    "Woman": Face(jaw=0.88, eyes=1.16, lid=0.80, brow=0.004, nose=0.80, lips=(0.93, 0.56, 0.51)),
    "Boy": Face(lid=0.88, size=1.27, jaw=0.94, eyes=1.22, brow=0.005, nose=0.68),
    "Girl": Face(size=1.30, jaw=0.90, eyes=1.32, lid=0.80, brow=0.003, nose=0.60, lips=(0.94, 0.62, 0.57)),
    "OldMan": Face(jaw=0.95, eyes=0.92, brow=0.012, nose=1.25, old=True),
    "OldWoman": Face(jaw=0.92, eyes=0.98, brow=0.005, nose=1.0, lips=(0.88, 0.60, 0.56), old=True),
}
SHAPES = {
    "Man": Shape(shoulders=1.06, chest=1.05),
    "Woman": Shape(shoulders=0.90, chest=0.88, waist=0.86, hips=0.98, bust=0.030, hem=DRESS, flare=1.02, sleeve=0.13, high_belt=0.055),
    "Boy": Shape(shoulders=0.92, chest=0.94, waist=1.0, hips=0.95, belly=0.008, sleeve=0.13),
    "Girl": Shape(shoulders=0.88, chest=0.90, waist=0.96, hips=0.98, hem=KNEE - 0.12, flare=1.12, sleeve=0.12),
    "OldMan": Shape(shoulders=0.98, chest=1.0, waist=1.12, hips=1.04, belly=0.030, hem=KNEE - 0.07, sleeve=0.20),
    "OldWoman": Shape(shoulders=0.94, chest=0.98, waist=1.08, hips=1.08, belly=0.018, bust=0.026, hem=DRESS, flare=1.02, sleeve=0.24, high_belt=0.03),
}
LIMBS = {"Man": 1.10, "Woman": 0.88, "Boy": 0.98, "Girl": 0.92, "OldMan": 0.96, "OldWoman": 0.94}


# From far, each hidden option is still work for the graphics card. So only these stay, and everybody has short hair.
FAR = ("Hat", "Cloak", "Veil", "Drape", "Shawl")
SHADOW = 4  # the level that only makes the shadow


def make(name, level):
    """Level 0 is for near and level 3 for far. The level `SHADOW` has no options, feet, neck or hair."""
    lean, only_shadow, level = level >= 3, level == SHADOW, min(level, 3)
    skin = Skin(level)
    face, shape, wide = FACES[name], SHAPES[name], LIMBS[name]
    add_head(skin, face)
    if not only_shadow:
        add_neck(skin, 0.88 if name in ("Woman", "Girl", "Boy") else 1.06)
    add_tunic(skin, shape)
    add_arms(skin, wide, SHOULDER + (shape.sleeve * 0.62 if level == 0 else shape.sleeve - 0.015))
    long = shape.hem < KNEE - 0.1
    if shape.hem > DRESS or level < 2:
        # From far, the leg has only two rows of points, and the upper one is over the knee.
        add_legs(skin, wide * thin(shape.hem), top=(KNEE + 0.03 if lean else KNEE - 0.02) if long else HIPS - 0.06)
    if not only_shadow:
        add_feet(skin, 1.0 if name in ("Man", "OldMan") else 0.92)
    if lean and not only_shadow:
        hair.cropped(skin, face)
    for bit, option in enumerate(OPTIONS[name]):
        if lean and (only_shadow or option not in FAR):
            continue
        skin.only(bit)
        _add(skin, option, face, shape)
    skin.only(None)
    bake(skin)
    return skin


def _add(skin, option, face, shape):
    on_head = {
        "Cropped": hair.cropped,
        "Curly": hair.curly,
        "Bald": hair.rim,
        "Bun": hair.bun,
        "HighBun": hair.high_bun,
        "Braid": hair.braid,
        "Pigtails": hair.pigtails,
        "Bob": hair.bob,
        "Beard": hair.beard,
        "Hat": hair.straw_hat,
    }
    if option in on_head:
        on_head[option](skin, face)
    elif option == "LongBeard":
        hair.beard(skin, face, long=0.075)
    elif option == "Veil":
        extras.veil(skin, face, shape)
    else:
        {"Apron": extras.apron, "Cloak": extras.cloak, "Shawl": extras.shawl, "Drape": extras.drape}[option](skin, shape)

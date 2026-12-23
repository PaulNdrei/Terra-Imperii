"""The other peoples. Each has its own six bodies, so the clothes of one people cost nothing in the city of another.

The file of a people gives `OPTIONS` (the parts that only some have), `FAR` (the ones that also show from far), `HEMS`,
and draws with `clothes`, `feet` and `option`.
"""

from kit.mesh import Skin
from kit.shade import bake
from kit.weights import ELBOW, HIPS, KNEE

from .. import hair
from ..head import add_head, add_neck
from ..limbs import add_arms, add_legs
from ..people import DRESS, FACES, LIMBS, SHADOW, SHAPES
from . import carthage, egypt, greece
from .garments import forearms

PEOPLES = {"egypt": egypt, "greece": greece, "carthage": carthage}


def _leg_top(hem, lean):
    """In a long robe, the knee of a runner would come through the cloth. So the leg begins below it."""
    if lean:
        # From far, the leg has only two rows of points, and the upper one is at the knee.
        return KNEE + 0.03 if hem < KNEE else HIPS - 0.06
    if hem < KNEE - 0.25:
        return KNEE - 0.10
    return KNEE - 0.02 if hem < KNEE - 0.1 else HIPS - 0.06


def make(people, name, level):
    """As `bodies.people.make`, with the same levels."""
    folk = PEOPLES[people]
    lean, only_shadow, level = level >= 3, level == SHADOW, min(level, 3)
    skin = Skin(level)
    face, shape, wide = FACES[name], SHAPES[name], LIMBS[name]
    add_head(skin, face)
    if not only_shadow:
        add_neck(skin, 0.88 if name in ("Woman", "Girl", "Boy") else 1.06)
    start = folk.clothes(skin, name, shape, wide)
    (forearms if start > ELBOW else add_arms)(skin, wide, start)
    hem = folk.HEMS[name]
    if hem > DRESS or level < 2:
        # Thin shins stay inside a long robe when the person walks.
        add_legs(skin, wide * (0.85 if hem < KNEE - 0.25 else 1), top=_leg_top(hem, lean))
    if not only_shadow:
        folk.feet(skin, 1.0 if name in ("Man", "OldMan") else 0.92)
    if lean and not only_shadow:
        hair.cropped(skin, face)
    for bit, option in enumerate(folk.OPTIONS[name]):
        if lean and (only_shadow or option not in folk.FAR):
            continue
        skin.only(bit)
        folk.option(skin, option, face, shape)
    skin.only(None)
    bake(skin)
    return skin


__all__ = ["PEOPLES", "make"]

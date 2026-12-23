"""Wounds, a fall, and the way up again. There is no blood and no cry: the body only loses its strength."""

import numpy as np

from kit.keys import wave
from kit.measure import LARGE_SHIELD, bulge
from kit.turns import unit

from .stance import ALL, BOW, GRIP, READY, SPEAR, SWORD, act

# On the back, with both feet on the ground, so that no foot slides. The things lie beside the hands.
DOWN = {
    "x": 0.0, "y": 0.44, "drop": 0.715, "yaw": -4.0, "pitch": -88.0, "bend": 0.0, "twist": 0.0, "side": 0.0, "look": -78.0, "face": 16.0,
    "left_foot": (0.15, -0.20, 10, 0, 0), "right_foot": (-0.17, 0.02, -16, 0, 0), "knee": (0.06, 0.6, 1.6),
    "guard": (0.55, 0.66, 0.068), "front": (0.04, 0, 1), "top": (0.12, 1, 0), "left_elbow": (0.6, -0.5, 0.4),
    "hand": (-0.50, 0.70, 0.045), "axis": (-0.45, -0.89, 0.0), "edge": (-0.89, 0.45, 0.0), "elbow": (-0.5, 0.2, 0.3),
}  # fmt: skip
FLAT = {
    SWORD: DOWN,
    SPEAR: DOWN | {"axis": (-0.22, -0.97, 0.0), "edge": (-0.97, 0.22, 0.0)},
    # The quiver is under the back.
    BOW: DOWN | {"drop": 0.650, "pitch": -80.0, "hand": (-0.44, 0.70, 0.060), "front": (0.0, 0.05, 1), "top": (-0.2, 1, 0), "guard": (0.48, 0.62, 0.050)},
}


def light(weapon):
    """A short pain: the shoulder goes back, and then the body bends over the pain."""
    return act(
        "LightWound", 0.6, weapon,
        twist=[(0.09, -36), (0.17, -35), (0.36, -2)], bend=[(0.09, -5), (0.26, 24), (0.36, 22)], side=[(0.10, -11), (0.30, 4)],
        y=[(0.10, 0.11), (0.22, 0.11)], drop=[(0.12, 0.10), (0.25, 0.16), (0.35, 0.15)], look=[(0.09, -16), (0.26, 20), (0.38, 12)],
        face=[(0.09, -24), (0.27, 6)], loose=[(0.06, 0.75), (0.40, 0.75)],
    )  # fmt: skip


def heavy(weapon):
    """The breath goes away. The person bends, one foot catches the weight, and the guard comes back late."""
    x, y, yaw, _, heel = READY[weapon]["right_foot"]
    far = (x - 0.03, y + 0.17, yaw)
    return act(
        "HeavyWound", 1.3, weapon,
        bend=[(0.12, 24), (0.45, 36), (0.75, 33)], pitch=[(0.14, 10), (0.55, 9)], twist=[(0.12, 12), (0.45, 8), (0.8, 4)],
        side=[(0.16, 4), (0.5, -5)], y=[(0.14, 0.07), (0.42, 0.15), (0.75, 0.13)], drop=[(0.14, 0.13), (0.46, 0.22), (0.78, 0.20)],
        look=[(0.14, 22), (0.50, 36), (0.85, 24)], loose=[(0.08, 0.8), (0.95, 0.8)],
        guard=[(0.14, (0.16, -0.46, 1.06)), (0.45, (0.18, -0.50, 1.16)), (0.8, (0.18, -0.50, 1.14))],
        right_foot=[(0.10, (x, y, yaw, 0, heel)), (0.24, (x - 0.02, y + 0.10, yaw, 0.045, 12)), (0.38, (*far, 0, 4)), (0.86, (*far, 0, 4)), (1.02, (x - 0.01, y + 0.07, yaw, 0.04, 14)), (1.18, (x, y, yaw, 0, heel))],
    )  # fmt: skip


def _path(weapon):
    """From the stance to the ground: the knees go first, then the person sits, and then the back lies down."""
    foot, flat = READY[weapon]["right_foot"], FLAT[weapon]
    way = np.asarray(flat["axis"])
    return {
        "right_foot": [(0.10, foot), (0.22, (-0.17, 0.13, -28, 0.05, 10)), (0.34, (-0.17, 0.02, -16, 0, 0))],
        "left_foot": [(0.36, READY[weapon]["left_foot"]), (0.40, (0.135, -0.20, 8, 0.012, 0)), (0.44, (0.15, -0.20, 10, 0, 0))],
        "knee": [(0.18, (0, -1, 0)), (0.50, (0.06, 0.2, 1.2))],
        "y": [(0.16, 0.05), (0.40, 0.24), (0.62, 0.43)],
        "drop": [(0.16, 0.13), (0.38, 0.40), (0.60, 0.705)],
        "yaw": [(0.35, -12), (0.62, -4)],
        "twist": [(0.14, -16), (0.5, -6)],
        "bend": [(0.10, 2), (0.30, 26), (0.60, 34), (0.82, 12)],
        "pitch": [(0.12, 2), (0.38, -6), (0.62, -38), (0.86, -80)],
        "look": [(0.12, -4), (0.36, 18), (0.62, 2), (0.88, -66)],
        "face": [(0.5, 0), (0.9, 12)],
        "guard": [(0.14, (0.18, -0.34, 0.98)), (0.30, (0.36, -0.16, 0.86)), (0.45, (0.42, 0.02, 0.70)), (0.66, (0.50, 0.34, 0.44)), (0.90, flat["guard"])],
        "front": [(0.30, (0.45, -0.85, 0.25)), (0.66, (0.55, -0.55, 0.62)), (0.90, flat["front"])],
        "top": [(0.30, (0, 0.25, 1)), (0.66, (0.1, 0.62, 0.62)), (0.92, flat["top"])],
        "hand": [(0.14, (-0.32, -0.16, 1.00)), (0.40, (-0.46, 0.02, 0.62)), (0.66, (-0.44, 0.42, 0.25)), (0.82, flat["hand"])],
        "axis": [(0.40, way + (0.1, -0.1, 0.16)), (0.66, way + (0, 0, 0.03)), (0.82, flat["axis"])],
        "edge": [(0.40, (-0.6, 0.1, -0.5)), (0.66, flat["edge"]), (0.82, flat["edge"])],
        "left_elbow": [(0.30, (0.85, 0.3, -0.5)), (0.86, flat["left_elbow"])],
        "elbow": [(0.40, (-0.8, 0.4, 0.0)), (0.7, flat["elbow"])],
    }  # fmt: skip


def above_ground(state, _):
    """The hand lifts a shield as far as its lowest corner needs."""
    front, top = unit(state["front"]), np.asarray(state["top"], float)
    top = unit(top - front * np.dot(top, front))
    high, wide = LARGE_SHIELD
    low = min(front[2] * (bulge(z) - 0.03) + top[2] * y + np.cross(front, top)[2] * z for y in (high, -high) for z in (wide, 0, -wide))
    x, y, z = state["guard"]
    state["guard"] = (x, y, max(z, 0.012 - low))


def fall(weapon):
    seconds = 1.3
    keys = {part: [(t * seconds, value) for t, value in track] for part, track in _path(weapon).items()}
    return act("Fall", seconds, weapon, end=FLAT[weapon], grip=(GRIP, 0.0), change=None if weapon == BOW else above_ground, **keys)


def get_up(weapon):
    """The same way back, but slowly: the back is heavy, and the legs need a moment before they lift the body."""
    seconds = 1.9
    keys = {part: [((1 - t) ** 1.08 * seconds, value) for t, value in reversed(track)] for part, track in _path(weapon).items()}
    return act("GetUp", seconds, weapon, start=FLAT[weapon], grip=(0.0, GRIP), change=None if weapon == BOW else above_ground, **keys)


def lie(weapon):
    def breathe(state, t):
        breath = 0.5 + 0.5 * wave(t, 3.4)
        state["bend"] += 2.4 * breath
        state["face"] += 4 * wave(t, 3.4, shift=0.3)

    return act("Lie", 3.4, weapon, start=FLAT[weapon], end=FLAT[weapon], change=breathe, grip=(0.0, 0.0), loop=True)


def clips():
    return [made(weapon) for weapon in ALL for made in (light, heavy, fall, lie, get_up)]

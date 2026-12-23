"""The one skeleton of all people, in metres. x is to the left hand, -y is the front and z is up.

The rest pose has the arms out to the sides (a T). Every bone has the same turn as the world in the rest pose, so the
turn of a bone in a pose is also its difference with the rest.
"""

import numpy as np

SCALE = 0.91  # The library is for a man of 1.77 m with a small head. Ours are 1.7 m with a large head.

# name: (parent, bone of the library, place in the library)
_CENTER = {
    "Hips": (None, "pelvis", (0, 0.05, 0.917)),
    "Spine": ("Hips", "spine_01", (0, 0.016, 1.051)),
    "Chest": ("Spine", "spine_03", (0, 0.005, 1.295)),
    "Neck": ("Chest", "neck_01", (0, 0.011, 1.488)),
    "Head": ("Neck", "Head", (0, -0.005, 1.569)),
}
_SIDE = {
    "Shoulder": ("Chest", "clavicle", (0.019, -0.03, 1.458)),
    "UpperArm": ("Shoulder", "upperarm", (0.186, 0.055, 1.436)),
    "LowerArm": ("UpperArm", "lowerarm", (0.460, 0.060, 1.436)),
    "Hand": ("LowerArm", "hand", (0.727, 0.055, 1.436)),
    "Fingers": ("Hand", None, (0.833, 0.055, 1.430)),
    "Tips": ("Fingers", None, (0.885, 0.055, 1.430)),
    "Thumb": ("Hand", None, (0.762, 0.027, 1.424)),
    "Thigh": ("Hips", "thigh", (0.092, 0.0, 0.932)),
    "Shin": ("Thigh", "calf", (0.092, 0.001, 0.532)),
    "Foot": ("Shin", "foot", (0.092, 0.036, 0.104)),
    "Toes": ("Foot", "ball", (0.092, -0.113, 0.022)),
}


def _bones():
    bones = {name: (parent, source, np.array(place) * SCALE) for name, (parent, source, place) in _CENTER.items()}
    for side, sign, end in (("L", 1, "_l"), ("R", -1, "_r")):
        for name, (parent, source, place) in _SIDE.items():
            above = parent if parent in _CENTER else parent + side
            at = np.array(place) * SCALE * (sign, 1, 1)
            bones[name + side] = (above, source and source + end, at)
    # What a person holds. The tool follows the right hand, and the load follows the chest.
    bones["Tool"] = ("HandR", None, bones["HandR"][2] + grip_offset("R"))
    bones["Load"] = ("Chest", None, bones["Chest"][2] + np.array((0, -0.3, 0)))
    return bones


def grip_offset(side):
    """From the wrist to the middle of the closed hand, in the rest pose."""
    return np.array((0.082 if side == "L" else -0.082, -0.004, -0.036))


# The two parts of the left thumb: open in the rest pose, and around a handle.
THUMB_WAY, THUMB_END = np.array((0.55, -0.80, -0.24)), np.array((0.98, -0.16, -0.10))
THUMB_CLOSED = np.array((0.42, -0.30, -0.86)), np.array((0.90, 0.22, -0.38))

BONES = _bones()
NAMES = list(BONES)
INDEX = {name: i for i, name in enumerate(NAMES)}
PARENT = [INDEX[parent] if parent else -1 for parent, _, _ in BONES.values()]
SOURCE = [source for _, source, _ in BONES.values()]
REST = np.array([place for _, _, place in BONES.values()])
OFFSET = np.array([REST[i] - (REST[p] if p >= 0 else 0) for i, p in enumerate(PARENT)])


def length(a, b):
    return float(np.linalg.norm(REST[INDEX[a]] - REST[INDEX[b]]))

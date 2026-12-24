"""A closed hand really holds a handle. No picture and no Blender is necessary."""

import sys
import unittest
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "art" / "people"))

from bodies.limbs import add_arms  # noqa: E402
from kit.mesh import Skin  # noqa: E402
from kit.pose import Pose  # noqa: E402
from kit.skeleton import INDEX, REST, grip_offset  # noqa: E402
from kit.turns import turned  # noqa: E402

HANDLE = 0.016  # half of the thickness of the handle of an axe, in metres
BONES = ("UpperArm", "LowerArm", "Hand", "Fingers", "Tips", "Thumb")


def closed(side, level=0):
    """Points on the edges of a hand around a handle: the main bone, the distance from the middle of the handle, and the angle."""
    skin = Skin(level)
    add_arms(skin)
    pose = Pose()
    pose.curl(side, 95)
    middle = REST[INDEX["Hand" + side]] + grip_offset(side)
    turns = {bone + side: (pose.place(bone + side), pose[bone + side], REST[INDEX[bone + side]]) for bone in BONES}
    at, names = [], []
    for p, weights in zip(skin.points, skin.weights):
        ours = {bone: w for bone, w in weights.items() if bone in turns}
        at.append(sum(w * (turns[bone][0] + turned(turns[bone][1], p - turns[bone][2])) for bone, w in ours.items()) if ours else None)
        names.append(max(weights, key=weights.get)[:-1])
    result = []
    for corners, *_ in skin.faces:
        if any(at[i] is None for i in corners):
            continue
        for a, b in zip(corners, corners[1:] + corners[:1]):
            for share in (0, 0.25, 0.5, 0.75):
                x, _, z = at[a] * (1 - share) + at[b] * share - middle
                result.append((names[a], np.hypot(x, z), np.degrees(np.arctan2(z, x))))
    return result


class Hands(unittest.TestCase):
    def test_the_fingers_and_the_thumb_close_around_the_handle(self):
        for side in "LR":
            with self.subTest(side):
                points = closed(side)
                held = [angle for _, far, angle in points if far < HANDLE + 0.010]
                empty = np.diff(np.sort([*held, min(held) + 360]))
                self.assertLess(max(empty), 90, "a side of the handle is free")
                for bone in ("Tips", "Thumb"):
                    self.assertLess(min(far for name, far, _ in points if name == bone), HANDLE + 0.004, bone)

    def test_the_handle_does_not_come_through_the_hand(self):
        for side in "LR":
            with self.subTest(side):
                self.assertGreater(min(far for _, far, _ in closed(side)), HANDLE - 0.008)


if __name__ == "__main__":
    unittest.main()

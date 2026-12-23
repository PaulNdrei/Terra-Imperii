"""The movements of combat, measured on their poses. No picture and no Blender is necessary."""

import sys
import unittest
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "art" / "people"))

from kit import measure  # noqa: E402
from kit.clip import FPS, local  # noqa: E402
from kit.skeleton import NAMES  # noqa: E402
from kit.turns import turned  # noqa: E402
from moves import combat  # noqa: E402

CLIPS = {clip.name: clip for clip in combat.clips()}
ARMED = [clip for clip in CLIPS.values() if not clip.name.endswith("Bow")]
ATTACKS = [clip for clip in ARMED if "times" in clip.facts]


def line(clip, pose):
    """The points of the weapon."""
    return measure.weapon_line(pose, *((-0.98, 1.2) if clip.name.endswith("Spear") else (0.0, 0.6)))


def tip(clip, pose):
    place, turn = pose.tool_frame()
    return place + turned(turn, (0, 0, 1.2 if clip.name.endswith("Spear") else 0.6))


def apart(a, b):
    """The largest distance in metres between the same bones of two poses."""
    return max(float(np.linalg.norm(a.place(name) - b.place(name))) for name in NAMES)


class Combat(unittest.TestCase):
    def test_no_foot_slides_and_no_hand_leaves_its_place(self):
        for clip in CLIPS.values():
            with self.subTest(clip.name):
                self.assertLess(measure.slide(clip), 2)
                self.assertLess(max(pose.miss for pose in clip.poses), 0.02)

    def test_no_weapon_goes_through_the_fighter_or_the_shield(self):
        for clip in ARMED:
            for i, pose in enumerate(clip.poses):
                with self.subTest(clip.name, frame=i):
                    points = line(clip, pose)
                    self.assertGreater(measure.room_to_body(pose, points), 0)
                    self.assertGreater(measure.room_to_arm(pose, points), 0)
                    self.assertFalse(measure.crosses_shield(pose, points))
                    self.assertLessEqual(measure.body_in_shield(pose), 0)

    def test_no_bone_turns_over_between_two_poses(self):
        """The game shows the moments between two poses too. There, a half turn would show the hand upside down."""
        for clip in CLIPS.values():
            turns = [local(pose)[0] for pose in clip.poses]
            for i, (a, b) in enumerate(zip(turns, turns[1:])):
                degrees = np.degrees(2 * np.arccos(np.clip(abs((a * b).sum(1)), 0, 1)))
                worst = int(np.argmax(degrees))
                self.assertLess(degrees[worst], 75, f"{NAMES[worst]} of {clip.name} at frame {i}")

    def test_nothing_goes_into_the_ground(self):
        for clip in CLIPS.values():
            for i, pose in enumerate(clip.poses):
                with self.subTest(clip.name, frame=i):
                    low = measure.lowest(pose, line(clip, pose))
                    self.assertGreater(low["body"], 0.02)
                    if clip in ARMED:
                        self.assertGreater(min(low["weapon"], low["shield"]), -0.005)

    def test_the_blade_is_fastest_in_the_hit(self):
        for clip in ATTACKS:
            with self.subTest(clip.name):
                start, hit, end = clip.facts["times"]
                self.assertAlmostEqual(clip.seconds, (start + hit + end) / 1000, delta=1 / FPS)
                way = [np.linalg.norm(tip(clip, b) - tip(clip, a)) for a, b in zip(clip.poses, clip.poses[1:])]
                moment = (int(np.argmax(way)) + 0.5) / len(way) * (start + hit + end)
                self.assertGreater(moment, start - 20)
                self.assertLess(moment, start + hit + 20)

    def test_the_hip_turns_before_the_blade(self):
        for clip in ATTACKS:
            with self.subTest(clip.name):
                hips = [turned(pose["Hips"], (0, -1, 0)) for pose in clip.poses]
                turn = [float(np.linalg.norm(b - a)) for a, b in zip(hips, hips[1:])]
                way = [np.linalg.norm(tip(clip, b) - tip(clip, a)) for a, b in zip(clip.poses, clip.poses[1:])]
                late = len(way) // 3  # after the first movement to the back
                self.assertLess(late + int(np.argmax(turn[late:])), late + int(np.argmax(way[late:])))

    def test_each_movement_goes_on_from_the_one_before(self):
        def end(name, weapon):
            return CLIPS[name + weapon].poses[-1]

        for weapon in ("", "Spear", "Bow"):
            ready = CLIPS["Ready" + weapon].poses[0]
            for clip in CLIPS.values():
                name = clip.name.removesuffix(weapon)
                if name + weapon != clip.name or (weapon == "" and clip.name.endswith(("Spear", "Bow"))):
                    continue
                if clip.loop:
                    self.assertLess(apart(clip.poses[0], clip.poses[-1]), 0.001, clip.name)
                elif name not in ("Blocked", "GetUp", "LowerShield", "ShieldHit", "Release"):
                    self.assertLess(apart(clip.poses[0], ready), 0.02, clip.name)
                if not clip.loop and name not in ("Fall", "RaiseShield", "ShieldHit", "Draw"):
                    self.assertLess(apart(clip.poses[-1], ready), 0.02, clip.name)
            self.assertLess(apart(end("Fall", weapon), CLIPS["Lie" + weapon].poses[0]), 0.04)
            self.assertLess(apart(CLIPS["GetUp" + weapon].poses[0], CLIPS["Lie" + weapon].poses[0]), 0.04)
        for weapon in ("", "Spear"):
            hold = CLIPS["HoldShield" + weapon].poses[0]
            for name in ("RaiseShield", "ShieldHit"):
                self.assertLess(apart(end(name, weapon), hold), 0.02)
            for name in ("LowerShield", "ShieldHit"):
                self.assertLess(apart(CLIPS[name + weapon].poses[0], hold), 0.02)
        self.assertLess(apart(end("Draw", "Bow"), CLIPS["AimBow"].poses[0]), 0.02)
        self.assertLess(apart(end("Aim", "Bow"), CLIPS["ReleaseBow"].poses[0]), 0.02)

    def test_the_arrow_lies_on_the_bow_when_the_hand_pulls(self):
        clip = CLIPS["DrawBow"]
        for i, pose in enumerate(clip.poses):
            if i / (len(clip.poses) - 1) >= clip.facts["string"]:
                bow = pose.left_frame()[0]
                room = min(float(np.linalg.norm(p - bow)) for p in measure.weapon_line(pose, 0.1, 0.69, 60))
                self.assertLess(room, 0.075, f"frame {i}")


if __name__ == "__main__":
    unittest.main()

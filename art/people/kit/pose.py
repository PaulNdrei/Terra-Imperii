"""One pose of the skeleton, with the tools to set it: bend the body, place a foot, or close a hand around a handle."""

import numpy as np

from .skeleton import INDEX, NAMES, OFFSET, PARENT, REST, THUMB_CLOSED, THUMB_END, THUMB_WAY, grip_offset, length
from .turns import NONE, around, back, between, euler, of_axes, times, toward, turned, unit

FRONT, LEFT, UP = np.array((0, -1.0, 0)), np.array((1.0, 0, 0)), np.array((0, 0, 1.0))
UPPER, LOWER = length("UpperArmL", "LowerArmL"), length("LowerArmL", "HandL")
THIGH, SHIN = length("ThighL", "ShinL"), length("ShinL", "FootL")
BALL = REST[INDEX["ToesL"]]
ANKLE = REST[INDEX["FootL"]]



def _frame(way, end):
    way, side = unit(way), unit(np.cross(way, end))
    return of_axes(way, np.cross(side, way), side)


# From the open thumb to the thumb around a handle, for the left hand.
CLOSED = times(_frame(*THUMB_CLOSED), back(_frame(THUMB_WAY, THUMB_END)))

# The same to the thumb of an empty hand.
AT_REST = times(_frame((0.90, -0.36, -0.30), (0.98, -0.10, -0.16)), back(_frame(THUMB_WAY, THUMB_END)))


def _twist(q, axis):
    """The part of a turn that goes around an axis."""
    part = axis * np.dot(q[1:], axis)
    result = np.concatenate(((q[0],), part))
    return unit(result) if np.linalg.norm(result) > 1e-6 else NONE


class Pose:
    def __init__(self):
        self.turn = np.tile(NONE, (len(NAMES), 1))
        self.hips = REST[0].copy()
        self.tool = None  # (place, turn) in the world. Without it, the tool sits in the hand.
        self.load = None
        self.grip = 0.0
        self.miss = 0.0  # metres between a hand and the place that it could not reach

    def copy(self):
        other = Pose()
        other.turn, other.hips = self.turn.copy(), self.hips.copy()
        other.tool, other.load = self.tool, self.load
        return other

    def __getitem__(self, name):
        return self.turn[INDEX[name]]

    def __setitem__(self, name, value):
        self.turn[INDEX[name]] = value

    def place(self, name):
        """Where the start of a bone is."""
        i = INDEX[name]
        if PARENT[i] < 0:
            return self.hips
        return self.place(NAMES[PARENT[i]]) + turned(self.turn[PARENT[i]], OFFSET[i])

    def on(self, bone, rest_point):
        """Where a point of the rest pose goes when it is fixed to a bone."""
        return self.place(bone) + turned(self[bone], np.asarray(rest_point) - REST[INDEX[bone]])

    # --- body ------------------------------------------------------------------------------------

    def body(self, x=0, y=0, drop=0, yaw=0, pitch=0, roll=0, bend=0, twist=0, side=0, look=0, face=None):
        """Hips, back and head, in degrees and metres. `look` is the pitch of the head in the world, `face` its yaw."""
        self.hips = REST[0] + np.array((x, y, -drop))
        self["Hips"] = euler(pitch, yaw, roll)
        self["Spine"] = times(self["Hips"], euler(bend * 0.45, twist * 0.4, side * 0.45))
        self["Chest"] = times(self["Spine"], euler(bend * 0.55, twist * 0.6, side * 0.55))
        self.head(look, yaw + twist if face is None else face)
        for end in "LR":
            self["Shoulder" + end] = self["Chest"]

    def head(self, look, face, lean=0):
        self["Head"] = euler(look, face, lean)
        self["Neck"] = between(self["Chest"], self["Head"], 0.5)

    # --- legs ------------------------------------------------------------------------------------

    def foot(self, side, x, y, yaw=0, heel=0, z=0, toe=0, knee=None):
        """Puts the ball of the foot at a place. `heel` lifts the heel, `toe` lifts the toes. Degrees."""
        flat = around(UP, yaw)
        turn = times(flat, around(LEFT, heel - toe))
        ball = np.array((x, y, BALL[2] + z))
        if toe:  # the foot stands on its heel
            pivot = np.array((0, 0.05, 0.0))
            ball = np.array((x, y, z)) + turned(flat, pivot) + turned(turn, np.array((0, 0, BALL[2])) - pivot)
        sign = 1 if side == "L" else -1
        ankle = ball + turned(turn, (ANKLE - BALL) * (sign, 1, 1))
        self.leg(side, ankle, turned(flat, FRONT) if knee is None else knee, turn, times(flat, around(LEFT, -toe)))

    def leg(self, side, ankle, knee, foot_turn, toes_turn=None):
        hip = self.place("Thigh" + side)
        up, low = self._bend(hip, np.asarray(ankle, float), THIGH, SHIN, unit(knee))
        self["Thigh" + side] = self._bone(up[0], up[1], -UP, FRONT)
        self["Shin" + side] = self._bone(low[0], low[1], -UP, FRONT)
        self["Foot" + side] = foot_turn
        self["Toes" + side] = foot_turn if toes_turn is None else toes_turn

    # --- arms ------------------------------------------------------------------------------------

    def arm(self, side, wrist, hand_turn=None, elbow=None, shrug=0.22):
        """Brings the wrist to a place. `elbow` is the direction in which the elbow points."""
        sign = 1 if side == "L" else -1
        wrist = np.asarray(wrist, float)
        base = self.place("Shoulder" + side)
        rest_way = turned(self["Chest"], OFFSET[INDEX["UpperArm" + side]])
        lift = between(NONE, toward(rest_way, wrist - base), shrug)
        self["Shoulder" + side] = times(lift, self["Chest"])
        start = self.place("UpperArm" + side)
        if elbow is None:
            elbow = turned(self["Chest"], (0.55 * sign, 0.35, -1))
        up, low = self._bend(start, wrist, UPPER, LOWER, unit(elbow))
        out, behind = LEFT * sign, -FRONT
        self["UpperArm" + side] = self._bone(up[0], up[1], out, behind)
        lower = self._bone(low[0], low[1], out, behind)
        if hand_turn is None:
            hand_turn = lower
        spin = _twist(times(hand_turn, back(lower)), low[0])
        self["LowerArm" + side] = times(between(NONE, spin, 0.5), lower)
        self["Hand" + side] = hand_turn
        self.curl(side, 25)
        self.miss = max(self.miss, float(np.linalg.norm(self.place("Hand" + side) - wrist)))

    def curl(self, side, degrees):
        sign = 1 if side == "L" else -1
        fingers = times(self["Hand" + side], around((0, sign, 0), degrees * 0.62))
        self["Fingers" + side] = fingers
        self["Tips" + side] = times(fingers, around((0, sign, 0), degrees * 0.92))
        # The thumb closes from the other side, next to the first finger. 95 degrees is a hand around a handle.
        w, x, y, z = between(NONE, CLOSED, min(degrees / 95, 1.1))
        self["Thumb" + side] = times(self["Hand" + side], (w, x, y * sign, z * sign))

    def rest(self, side):
        """An empty hand: the fingers are nearly straight, and the thumb lies near them."""
        self.curl(side, 15)
        sign = 1 if side == "L" else -1
        w, x, y, z = AT_REST
        self["Thumb" + side] = times(self["Hand" + side], (w, x, y * sign, z * sign))

    def hold(self, side, point, axis, reach=None, elbow=None, curl=95, shrug=0.22):
        """Closes the hand around a handle at a point. The thumb is at the side of `axis`."""
        sign = 1 if side == "L" else -1
        point, axis = np.asarray(point, float), unit(axis)
        if reach is None:
            reach = point - self.place("UpperArm" + side)
        reach = unit(np.asarray(reach, float) - axis * np.dot(reach, axis))
        # Rest: the thumb is at the front, the fingers point out and the palm looks down.
        out = reach * sign
        turn = of_axes(out, -axis, np.cross(out, -axis))
        self.arm(side, point - turned(turn, grip_offset(side)), turn, elbow, shrug)
        self.curl(side, curl)

    def touch(self, side, point, fingers, palm, elbow=None, curl=15, shrug=0.22):
        """Puts the open hand at a point. `fingers` is where they point, `palm` is where the palm looks."""
        sign = 1 if side == "L" else -1
        fingers = unit(fingers)
        palm = unit(np.asarray(palm, float) - fingers * np.dot(palm, fingers))
        out, top = fingers * sign, -palm
        turn = of_axes(out, np.cross(top, out), top)
        self.arm(side, np.asarray(point, float) - turned(turn, grip_offset(side)), turn, elbow, shrug)
        self.curl(side, curl)

    # --- what the person holds -------------------------------------------------------------------

    def tool_at(self, point, axis, blade):
        """A tool stands on its z axis with the blade to -y. Its origin is the place of the right hand."""
        axis = unit(axis)
        blade = unit(np.asarray(blade, float) - axis * np.dot(blade, axis))
        self.tool = (np.asarray(point, float), of_axes(np.cross(-blade, axis), -blade, axis))

    def tool_frame(self):
        if self.tool:
            return self.tool
        hand = self["HandR"]
        point = self.place("HandR") + turned(hand, grip_offset("R"))
        return point, times(hand, of_axes(-UP, LEFT, FRONT))

    def left_frame(self):
        """The place and the turn of a thing in the left hand. A fighter turns a shield up in the hand by `grip` degrees,
        because a wrist cannot bend that far. Without it, the thing looks to the back of the hand.
        """
        hand = self["HandL"]
        sits = times(of_axes(UP, -LEFT, FRONT), around(UP, -self.grip))
        return self.place("HandL") + turned(hand, grip_offset("L")), times(hand, sits)

    # --- inside ----------------------------------------------------------------------------------

    @staticmethod
    def _bone(way, tip, rest_way, rest_tip):
        """The turn of a bone that goes along `way`, with its elbow or knee to `tip`."""
        tip = unit(tip - way * np.dot(tip, way))
        now = np.column_stack((way, tip, np.cross(way, tip)))
        rest = np.column_stack((rest_way, rest_tip, np.cross(rest_way, rest_tip)))
        m = now @ rest.T
        return of_axes(m[:, 0], m[:, 1], m[:, 2])

    @staticmethod
    def _bend(start, end, first, second, tip):
        """Two bones between two points. A point that is too far gives a nearly straight limb."""
        way = end - start
        far = float(np.linalg.norm(way))
        way = unit(way)
        far = min(max(far, abs(first - second) + 0.01), (first + second) * 0.998)
        along = (first**2 - second**2 + far**2) / (2 * far)
        high = max(first**2 - along**2, 1e-8) ** 0.5
        tip = unit(tip - way * np.dot(tip, way))
        middle = way * along + tip * high
        return (unit(middle), tip), (unit(way * far - middle), tip)

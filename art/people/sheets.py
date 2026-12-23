"""The contact sheets of `preview.py move`: one row for each animation."""

import numpy as np
from bodies.people import make
from bodies.tools import LOADS, TOOLS, make_thing
from kit.clip import FPS
from kit.pose import Pose
from kit.turns import turned
from moves import all_clips
from preview import LOOKS, draw, draw_person, floor, render, scene

HELD = {
    "Chop": "Axe", "DigStone": "Pick", "Hammer": "Hammer", "Hoe": "Hoe", "Harvest": "Sickle", "DrawWater": "Rope", "Eat": "Bread",
    "WalkTool": "Axe", "CarryArms": "Block", "CarryShoulder": "Log", "HoldArms": "Basket", "HoldShoulder": "Amphora", "Sow": "Basket",
    "Take": "Block", "Put": "Block",
}  # fmt: skip


_things = {}


def draw_thing(name, pose, at, turn, size):
    skin = _things.setdefault(name, None) or make_thing(name)
    _things[name] = skin
    if name in TOOLS:
        place, way = pose.tool_frame()
    else:
        place, way = pose.load
    points = [place + turned(way, p) for p in skin.points]
    normals = [turned(way, n) for n in skin.normals]
    faces = [(corners, [tuple(a * b for a, b in zip(color, skin.light[i])) for i in corners]) for corners, _, color, _ in skin.faces]
    draw(points, normals, faces, at, turn, size)


def slide(clip):
    """How far the lowest foot moves over the ground in one step, in centimetres. A good clip has less than 2."""
    worst, steps = 0.0, len(clip.poses) - 1
    speed = clip.stride / steps
    run = {"L": 0.0, "R": 0.0}
    for a, b in zip(clip.poses, clip.poses[1:]):
        for side in "LR":
            p, q = a.place("Toes" + side), b.place("Toes" + side)
            on_ground = max(p[2], q[2]) < 0.022
            moved = np.array((q[0] - p[0], q[1] - p[1] - speed))
            run[side] = run[side] + moved if on_ground else np.zeros(2)
            worst = max(worst, float(np.linalg.norm(run[side])))
    return worst * 100


def show_moves(words, option):
    """`preview.py move Chop Hoe --side=40 --frames=10 --who=Man --hold=Hoe`."""
    count, who, side = int(option.get("frames", 10)), option.get("who", "Man"), float(option.get("side", 40))
    clips = {clip.name: clip for clip in all_clips()}
    names = [w for w in words if w in clips] or list(clips)
    wide, high = float(option.get("wide", 1.25)), float(option.get("high", 2.0))
    scene(count * wide, len(names) * high, int(option.get("width", 1700)))
    size = LOOKS[who][5]
    skin = make(who, int(option.get("level", 0)))
    for r, name in enumerate(names):
        clip = clips[name]
        z = (len(names) - 1 - r) * high + 0.12
        print(f"SLIDE {name}: {slide(clip):.1f} cm, {(len(clip.poses) - 1) / FPS:.2f} s, a hand misses by {max(p.miss for p in clip.poses) * 100:.1f} cm")
        for i in range(count):
            last = len(clip.poses) - 1
            pose = clip.poses[round(last * i / (count if clip.loop else count - 1))]
            at = ((i + 0.5) * wide, 0, z)
            floor(at[0], z, wide * 0.96)
            draw_person(who, at, side, pose, skin=skin)
            held = option.get("hold", HELD.get(name))
            if held and (held in TOOLS or (held in LOADS and pose.load)):
                draw_thing(held, pose, at, side, size)
    render(option.get("file", "move.png"))


__all__ = ["Pose", "show_moves"]

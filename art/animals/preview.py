"""Renders the animals in captures/: `bun run blender -b --factory-startup -P art/animals/preview.py -- <what> [names]`.

`sheet` shows each animal from the side, the front and three quarters beside a person, `head` its head from near, and
`levels` the levels of detail. The people come from `art/people/preview.py`.
"""

import sys
from pathlib import Path

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "people"))
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
from kinds import KINDS, LEVELS, make  # noqa: E402
from kit.stage import draw, floor, render, scene  # noqa: E402

_made = {}


def beast(name, level=0):
    if (name, level) not in _made:
        _made[name, level] = make(name, level)
        print(f"ANIMAL {name}{level}: {_made[name, level].triangles} triangles")
    return _made[name, level]


def draw_beast(name, at, turn=0.0, level=0, size=1.0, near=None):
    """`near` draws only the faces at this place."""
    skin = beast(name, level)
    faces = [(corners, [tuple(a * b for a, b in zip(color, skin.light[i])) for i in corners]) for corners, _, color, _ in skin.faces if near is None or np.linalg.norm(skin.points[corners[0]] - near) < 0.42]
    draw(skin.points, skin.normals, faces, at, turn, size)


def draw_man(at, turn=25, name="Man"):
    """The preview of the people has the same name as this file, so it comes from its path."""
    import importlib.util

    if "people_preview" not in sys.modules:
        spec = importlib.util.spec_from_file_location("people_preview", HERE.parent / "people" / "preview.py")
        sys.modules["people_preview"] = module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
    people = sys.modules["people_preview"]
    people.draw_person(name, at, turn, people.standing())


def show_sheet(words, option):
    names = words or list(KINDS)
    row = 2.5
    wide, high = 6.9, row * len(names)
    scene(wide, high, 1700, up=float(option.get("up", 8)))
    for r, name in enumerate(names):
        z = high - row * (r + 1) + 0.12
        for x, turn in ((1.0, 90), (2.75, 0), (4.35, 50)):
            floor(x, z, 1.5)
            draw_beast(name, (x, 0, z), turn)
        floor(6.1, z, 1.2)
        draw_man((6.1, 0, z), name=("Man", "Woman", "Girl")[r % 3])
    render(option.get("file", "animals.png"))


def show_head(words, option):
    names = words or list(KINDS)
    scene(3 * 0.9, 0.9 * len(names), 1500, up=4)
    for r, name in enumerate(names):
        skin = beast(name)
        middle = np.mean([p for p, bones in zip(skin.points, skin.weights) if bones.get("Head", 0) > 0.99 and abs(p[0]) < 0.12], axis=0)
        for i, turn in enumerate((90, 0, 45)):
            a = np.radians(turn)
            x, y = middle[0] * np.cos(a) - middle[1] * np.sin(a), middle[0] * np.sin(a) + middle[1] * np.cos(a)
            draw_beast(name, (0.45 + 0.9 * i - x, -y, 0.9 * (len(names) - r) - 0.5 - middle[2]), turn, near=middle)
    render(option.get("file", "animal-heads.png"))


def show_levels(words, option):
    names = words or list(KINDS)
    scene(len(names) * 1.9, LEVELS * 2.1, 1300)
    for i, name in enumerate(names):
        for level in range(LEVELS):
            draw_beast(name, (0.95 + 1.9 * i, 0, 2.1 * (LEVELS - 1 - level) + 0.08), 70, level)
    render(option.get("file", "animal-levels.png"))


if __name__ == "__main__":
    words = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    option = dict(w[2:].split("=") for w in words if w.startswith("--"))
    words = [w for w in words if not w.startswith("--")]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    {"sheet": show_sheet, "head": show_head, "levels": show_levels}[words[0]](words[1:], option)

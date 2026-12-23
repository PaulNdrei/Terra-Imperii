"""`preview.py hands`: the hands from very near, open and around a tool, a rope and a jar."""

import bpy
import numpy as np
from mathutils import Vector

from kit.pose import Pose
from kit.skeleton import REST, INDEX
from sheets import draw_thing
from preview import draw_person, make, render, scene

AXES = {"palm": ((0.35, -0.75, -0.75), (0, 0, 1)), "back": ((0.3, -0.75, 0.8), (0, 0, 1)), "side": ((0.0, -1, 0.05), (0, 0, 1))}


def show_hands(words, option):
    who = option.get("who", "Man")
    skin = make(who, 0)
    hand = REST[INDEX["HandR"]] + (-0.08, 0, 0)
    cells = [(c, t, v) for v in ("back", "palm") for c, t in ((0, None), (30, None), (95, "Axe"), (95, "Rope"))]
    size = 480
    files = []
    from preview import CAPTURES

    scene(0.30, 0.30, size)
    camera = bpy.context.scene.camera
    for i, (curl, thing, view) in enumerate(cells):
        for old in [o for o in bpy.data.objects if o.name.startswith("Drawn")]:
            bpy.data.objects.remove(old)
        pose = Pose()
        pose.curl("R", curl)
        pose.curl("L", curl)
        draw_person(who, (0, 0, 0), 0, pose, skin=skin)
        if thing:
            draw_thing(thing, pose, (0, 0, 0), 0, 1)
        way, _ = AXES[view]
        way = Vector((-way[0], way[1], way[2]))
        camera.location = Vector(hand) + way.normalized() * 5
        camera.rotation_euler = way.to_track_quat("Z", "Y").to_euler()
        camera.data.clip_start = 0.1
        files.append(CAPTURES / f"hand{i}.png")
        render(f"hand{i}.png")
    joined(files, 4, option.get("file", "hands.png"))


def joined(files, columns, name):
    from preview import CAPTURES

    images = []
    for file in files:
        image = bpy.data.images.load(str(file))
        w, h = image.size
        images.append(np.array(image.pixels[:]).reshape(h, w, 4))
        file.unlink()
    rows = [np.concatenate(images[i : i + columns], 1) for i in range(0, len(images), columns)]
    whole = np.concatenate(rows[::-1], 0)
    out = bpy.data.images.new("Joined", whole.shape[1], whole.shape[0])
    out.pixels = whole.ravel().tolist()
    out.filepath_raw, out.file_format = str(CAPTURES / name), "PNG"
    out.save()


def show_face(words, option):
    """One head, from the front, half from the side and from the side."""
    names = words or ["Man"]
    from preview import LOOKS, standing

    pose = standing()

    scene(0.36 * 3, 0.36 * len(names), 1500, up=2)
    for r, name in enumerate(names):
        size, skin = LOOKS[name][5], make(name, 0)
        middle = (REST[INDEX["Head"]][2] + 0.13) * size
        for i, turn in enumerate((0, 38, 90)):
            draw_person(name, (0.18 + 0.36 * i, -r * 2.0, 0.36 * (len(names) - 1 - r) + 0.18 - middle), turn, pose, skin=skin, options=None)
    render(option.get("file", "face.png"))

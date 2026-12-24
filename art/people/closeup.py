"""The pictures of `preview.py hands` and `preview.py face`: a hand and a head from very near."""

import bpy
import numpy as np
from kit.pose import Pose
from kit.skeleton import INDEX, REST
from mathutils import Vector
from preview import CAPTURES, LOOKS, choose, draw_person, make, render, scene, standing
from sheets import draw_thing

VIEWS = {"back": (-0.3, -0.75, 0.8), "palm": (-0.35, -0.75, -0.75)}  # from the hand to the camera
HANDS = [(0, None), (30, None), (95, "Axe"), (95, "Rope")]  # how far it is closed, and around what


def show_hands(words, option):
    """The right hand from above and from below: open, at rest, around a handle and around a rope."""
    choose(option.get("looks", "rome"))  # this module has its own copy of `preview`
    who = option.get("who", "Man")
    skin = make(who, 0)
    scene(0.30, 0.30, 480)
    camera = bpy.context.scene.camera
    camera.data.clip_start = 0.1
    files = []
    for view in VIEWS.values():
        for curl, thing in HANDS:
            for old in [o for o in bpy.data.objects if o.name.startswith("Drawn")]:
                bpy.data.objects.remove(old)
            pose = Pose()
            pose.curl("R", curl)
            draw_person(who, (0, 0, 0), 0, pose, skin=skin)
            if thing:
                draw_thing(thing, pose, (0, 0, 0), 0, 1)
            way = Vector(view)
            camera.location = Vector(REST[INDEX["HandR"]] + (-0.08, 0, 0)) + way.normalized() * 5
            camera.rotation_euler = way.to_track_quat("Z", "Y").to_euler()
            files.append(CAPTURES / f"hand{len(files)}.png")
            render(files[-1].name)
    _join(files, len(HANDS), option.get("file", "hands.png"))


def _join(files, columns, name):
    images = []
    for file in files:
        image = bpy.data.images.load(str(file))
        wide, high = image.size
        images.append(np.array(image.pixels[:]).reshape(high, wide, 4))
        file.unlink()
    rows = [np.concatenate(images[i : i + columns], 1) for i in range(0, len(images), columns)]
    whole = np.concatenate(rows[::-1], 0)
    out = bpy.data.images.new("Joined", whole.shape[1], whole.shape[0])
    out.pixels = whole.ravel().tolist()
    out.filepath_raw, out.file_format = str(CAPTURES / name), "PNG"
    out.save()


def show_face(words, option):
    """Each named head from the front, half from the side, and from the side."""
    choose(option.get("looks", "rome"))
    names = words or ["Man"]
    pose, wide = standing(), 0.36
    scene(wide * 3, wide * len(names), 1500, up=2)
    for r, name in enumerate(names):
        size, skin = LOOKS[name][5], make(name, 0)
        middle = (REST[INDEX["Head"]][2] + 0.13) * size
        for i, turn in enumerate((0, 38, 90)):
            draw_person(name, (wide * (i + 0.5), -r * 2.0, wide * (len(names) - r - 0.5) - middle), turn, pose, skin=skin)
    render(option.get("file", "face.png"))

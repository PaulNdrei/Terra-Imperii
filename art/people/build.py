"""Writes the models of the people for the game: `bun run people`.

`people.glb` has the Romans, the armor and all animations, `tools.glb` the things in the hands, and each other people has
a file with its six bodies. `bun run people egypt` writes only that one.
"""

import json
import sys
import time
from pathlib import Path

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
from bodies.armor import LEVELS as ARMOR_LEVELS  # noqa: E402
from bodies.armor import PIECES, WEARERS, make_armor  # noqa: E402
from bodies.people import OPTIONS, make  # noqa: E402
from bodies.peoples import PEOPLES  # noqa: E402
from bodies.peoples import make as make_of  # noqa: E402
from bodies.tools import LOADS, TOOLS, make_thing  # noqa: E402
from bodies.weapons import LEFT, WEAPONS, make_weapon  # noqa: E402
from kit.clip import FPS, local  # noqa: E402
from kit.model import add_clip, add_skin, armature, export, mesh_of  # noqa: E402
from kit.skeleton import NAMES, PARENT, REST  # noqa: E402
from moves import all_clips  # noqa: E402

OUTPUT = HERE.parents[1] / "src" / "Game" / "People" / "Models"
LEVELS = 5  # four for the picture, and one for the shadow


def frame(pose):
    turns, places = local(pose)
    return turns, np.array([places[i] for i in range(len(NAMES))])


def add_people(rig):
    for name in OPTIONS:
        for level in range(LEVELS):
            add_skin(rig, f"{name}{level}", make(name, level))
    for name in WEARERS:
        for level in range(ARMOR_LEVELS):
            add_skin(rig, f"{name}Armor{level}", make_armor(name, level))


def write_people(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig = armature(NAMES, PARENT, REST)
    options = PEOPLES[name].OPTIONS
    for figure in options:
        for level in range(LEVELS):
            add_skin(rig, f"{figure}{level}", make_of(name, figure, level))
    rig["options"] = json.dumps(options)
    export(OUTPUT / f"{name}.glb", False)


started = time.time()
wanted = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
for name in wanted or PEOPLES:
    write_people(name)
if wanted:
    print(f"DONE in {time.time() - started:.0f} s")
    sys.exit()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = FPS
rig = armature(NAMES, PARENT, REST)
add_people(rig)
clips = all_clips()
for clip in clips:
    add_clip(rig, NAMES, clip.name, [frame(pose) for pose in clip.poses], (len(clip.poses) - 1) / FPS, ("Hips", "Tool", "Load"))
# What the game must know about each clip and each person.
facts = {clip.name: {"loop": clip.loop, "stride": round(clip.stride, 4)} | clip.facts for clip in clips}
for clip in clips:
    if clip.strikes:
        facts[clip.name]["hit"] = round(clip.hit(), 3)
rig["clips"] = json.dumps(facts)
rig["options"] = json.dumps(OPTIONS)
rig["armor"] = json.dumps({name: PIECES for name in WEARERS})
export(OUTPUT / "people.glb", True)

bpy.ops.wm.read_factory_settings(use_empty=True)
for name in (*TOOLS, *LOADS, *WEAPONS, *LEFT):
    skin = make_thing(name) if name in TOOLS or name in LOADS else make_weapon(name)
    mesh_of(name, skin)
    print(f"TOOL {name}: {skin.triangles} triangles")
export(OUTPUT / "tools.glb", False)
print(f"DONE in {time.time() - started:.0f} s")

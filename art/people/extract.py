"""Takes the clips that we use from the Universal Animation Library and saves them for our skeleton.

Run it only to add a clip: `bun run blender -b -P art/people/extract.py -- <UAL1_Standard.glb> <UAL2_Standard.glb>`.
The library is free (CC0), but its large files stay outside of the repository. See docs/credits.md.
"""

import sys
from pathlib import Path

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
from kit.skeleton import SCALE, SOURCE  # noqa: E402

FPS = 30
CLIPS = {
    "Idle_Loop", "Idle_FoldArms_Loop", "Idle_Talking_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Walk_Carry_Loop",
    "Sitting_Idle_Loop", "Death01", "TreeChopping_Loop", "Farm_Harvest",
}  # fmt: skip


def frames_of(arm, action):
    scene = bpy.context.scene
    arm.animation_data.action = action
    arm.animation_data.action_slot = action.slots[0]
    first, last = action.frame_range
    seconds = (last - first) / scene.render.fps
    count = max(2, round(seconds * FPS) + 1)
    turns, hips = np.zeros((count, len(SOURCE), 4)), np.zeros((count, 3))
    turns[:, :, 0] = 1
    rests = {b.name: b.matrix_local.to_quaternion() for b in arm.data.bones}
    for f in range(count):
        at = first + (last - first) * f / (count - 1)
        scene.frame_set(int(at), subframe=at % 1)
        for i, name in enumerate(SOURCE):
            if name:
                now = arm.pose.bones[name].matrix.to_quaternion()
                turns[f, i] = now @ rests[name].inverted()
        hips[f] = arm.pose.bones["pelvis"].matrix.translation * SCALE
    return turns, hips


saved = {}
for file in sys.argv[sys.argv.index("--") + 1 :]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=file)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    arm.animation_data_create()
    for track in list(arm.animation_data.nla_tracks):
        arm.animation_data.nla_tracks.remove(track)
    for action in bpy.data.actions:
        if action.name in CLIPS and f"{action.name}.turns" not in saved:
            turns, hips = frames_of(arm, action)
            saved[f"{action.name}.turns"], saved[f"{action.name}.hips"] = turns.astype("f4"), hips.astype("f4")
            print("CLIP", action.name, len(hips))
missing = CLIPS - {key.split(".")[0] for key in saved}
if missing:
    raise SystemExit(f"Not in the files: {sorted(missing)}")
np.savez_compressed(HERE / "clips" / "library.npz", **saved)

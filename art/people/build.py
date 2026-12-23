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
from mathutils import Quaternion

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
from kit.skeleton import NAMES, OFFSET, PARENT, REST  # noqa: E402
from moves import all_clips  # noqa: E402

OUTPUT = HERE.parents[1] / "src" / "Game" / "People" / "Models"
LEVELS = 5  # four for the picture, and one for the shadow


def material():
    made = bpy.data.materials.get("Painted") or bpy.data.materials.new("Painted")
    if not any(node.type == "VERTEX_COLOR" for node in made.node_tree.nodes):
        color = made.node_tree.nodes.new("ShaderNodeVertexColor")
        color.layer_name = "Color"
        made.node_tree.links.new(color.outputs["Color"], made.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    return made


def mesh_of(name, skin):
    """The color holds the paint and the baked shade. The first UV holds the slot of the color and the option."""
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(p) for p in skin.points], [], [face[0] for face in skin.faces])
    colors = mesh.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
    marks = mesh.uv_layers.new(name="Marks")
    at, normals = 0, []
    for corners, slot, color, option in skin.faces:
        for i in corners:
            colors.data[at].color = (*(min(1.0, a * b) for a, b in zip(color, skin.light[i])), 1.0)
            # Blender and glTF turn the second number around, so this gives the number of the option in the file.
            marks.data[at].uv = (slot, 1 - option)
            normals.append(tuple(skin.normals[i]))
            at += 1
    mesh.normals_split_custom_set(normals)
    mesh.materials.append(material())
    thing = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(thing)
    return thing


def armature():
    rig = bpy.data.objects.new("Skeleton", bpy.data.armatures.new("Skeleton"))
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for i, name in enumerate(NAMES):
        bone = rig.data.edit_bones.new(name)
        # All the bones point to the back, so each one has the turn of the world in the rest pose.
        bone.head, bone.tail = tuple(REST[i]), tuple(REST[i] + (0, 0.05, 0))
        if PARENT[i] >= 0:
            bone.parent = rig.data.edit_bones[NAMES[PARENT[i]]]
    bpy.ops.object.mode_set(mode="OBJECT")
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
    return rig


def add_people(rig):
    for name in OPTIONS:
        for level in range(LEVELS):
            add_skin(rig, f"{name}{level}", make(name, level))
    for name in WEARERS:
        for level in range(ARMOR_LEVELS):
            add_skin(rig, f"{name}Armor{level}", make_armor(name, level))


def add_skin(rig, name, skin):
    thing = mesh_of(name, skin)
    groups = {bone: thing.vertex_groups.new(name=bone) for bone in NAMES}
    for i, weights in enumerate(skin.weights):
        for bone, weight in weights.items():
            groups[bone].add([i], weight, "REPLACE")
    thing.parent = rig
    thing.modifiers.new("Skeleton", "ARMATURE").object = rig
    print(f"PERSON {name}: {skin.triangles} triangles")


def add_clip(rig, clip):
    action = bpy.data.actions.new(clip.name)
    rig.animation_data_create()
    rig.animation_data.action = action
    count = len(clip.poses)
    turns, places = np.empty((count, len(NAMES), 4)), np.empty((count, len(NAMES), 3))
    for f, pose in enumerate(clip.poses):
        turns[f], at = local(pose)
        for i in range(len(NAMES)):
            places[f, i] = at[i]
    for i, name in enumerate(NAMES):
        for f in range(1, count):
            if np.dot(turns[f, i], turns[f - 1, i]) < 0:
                turns[f, i] *= -1
        bone = rig.pose.bones[name]
        moves = name in ("Hips", "Tool", "Load")
        for f in range(count):
            bone.rotation_quaternion = Quaternion(turns[f, i])
            bone.keyframe_insert("rotation_quaternion", frame=f)
            if moves:
                bone.location = tuple(places[f, i] - OFFSET[i])
                bone.keyframe_insert("location", frame=f)
    track = rig.animation_data.nla_tracks.new()
    track.name = clip.name
    track.strips.new(clip.name, 0, action)
    rig.animation_data.action = None
    print(f"CLIP {clip.name}: {(count - 1) / FPS:.2f} s")


def export(file, animations):
    OUTPUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=str(OUTPUT / file),
        export_format="GLB",
        export_yup=True,
        export_vertex_color="ACTIVE",
        export_all_vertex_colors=False,
        export_materials="EXPORT",
        export_extras=True,
        export_animations=animations,
        export_animation_mode="NLA_TRACKS",
        export_force_sampling=True,
        export_optimize_animation_size=False,
        export_def_bones=False,
    )


def write_people(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig = armature()
    options = PEOPLES[name].OPTIONS
    for figure in options:
        for level in range(LEVELS):
            add_skin(rig, f"{figure}{level}", make_of(name, figure, level))
    rig["options"] = json.dumps(options)
    export(f"{name}.glb", False)


started = time.time()
wanted = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
for name in wanted or PEOPLES:
    write_people(name)
if wanted:
    print(f"DONE in {time.time() - started:.0f} s")
    sys.exit()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = FPS
rig = armature()
add_people(rig)
clips = all_clips()
for clip in clips:
    add_clip(rig, clip)
# What the game must know about each clip and each person.
facts = {clip.name: {"loop": clip.loop, "stride": round(clip.stride, 4)} | clip.facts for clip in clips}
for clip in clips:
    if clip.strikes:
        facts[clip.name]["hit"] = round(clip.hit(), 3)
rig["clips"] = json.dumps(facts)
rig["options"] = json.dumps(OPTIONS)
rig["armor"] = json.dumps({name: PIECES for name in WEARERS})
export("people.glb", True)

bpy.ops.wm.read_factory_settings(use_empty=True)
for name in (*TOOLS, *LOADS, *WEAPONS, *LEFT):
    skin = make_thing(name) if name in TOOLS or name in LOADS else make_weapon(name)
    mesh_of(name, skin)
    print(f"TOOL {name}: {skin.triangles} triangles")
export("tools.glb", False)
print(f"DONE in {time.time() - started:.0f} s")

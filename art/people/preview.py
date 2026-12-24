"""Renders people and animations in captures/: `bun run blender -b -P art/people/preview.py -- <what> [names]`.

`people` shows all of them, `faces` their heads, `face Man` one head and `hands` a hand from very near, `levels` the levels of detail, `armor` the soldiers,
`armor-levels` their levels, `weapons` what they hold, and `move` a row of frames of each named animation. `--side=40` turns the people, and `--who=Woman` chooses the person.
`--looks=egypt` shows another people, and `groups` shows all the peoples together (`--winter=1` in warm clothes).
"""

import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
from bodies import people as rome  # noqa: E402
from bodies import peoples  # noqa: E402
from kit.mesh import CLOTH, HAIR, SKIN, TRIM, rgb  # noqa: E402
from kit.pose import Pose  # noqa: E402
from kit.skeleton import INDEX, REST  # noqa: E402
from kit.turns import turned  # noqa: E402

CAPTURES = HERE.parents[1] / "captures"
LOOKS = {
    # skin, hair, cloth, trim, options, height
    "Man": ("D9A07A", "3E2A1E", "E6D7B8", "B0503A", ["Cropped"], 1.0),
    "Woman": ("E3B08C", "5A3420", "B95540", "EAD9B4", ["Bun"], 0.95),
    "Boy": ("DDA680", "6A4526", "7FA08E", "E6D7B8", ["Curly"], 0.72),
    "Girl": ("E8B896", "4A2E1E", "E2B04E", "B0503A", ["Pigtails"], 0.68),
    "OldMan": ("D49C78", "D8D2C6", "D9CBAE", "8C4A55", ["Bald", "Beard", "Drape"], 0.97),
    "OldWoman": ("DBA682", "BDB6AB", "6388A3", "D9CBAE", ["Bun", "Shawl"], 0.92),
}
ROMANS = dict(LOOKS)
OTHER_LOOKS = {
    "egypt": {
        "Man": ("9C6B45", "1E1815", "F1E9D6", "3F7FB0", ["Wig", "Collar"], 1.0),
        "Woman": ("B58458", "1E1815", "F1E9D6", "B94A3E", ["LongWig", "Collar"], 0.95),
        "Boy": ("7F5337", "1E1815", "EFE6D0", "B94A3E", ["SideLock"], 0.72),
        "Girl": ("B58458", "241B16", "EFE6D0", "3E9C98", ["SideLock"], 0.68),
        "OldMan": ("9C6B45", "D8D2C6", "E9DDC2", "B94A3E", ["Bald", "Tunic", "Collar"], 0.97),
        "OldWoman": ("7F5337", "BDB6AB", "EFE6D0", "3F7FB0", ["LongWig", "Shawl"], 0.92),
    },
    "greece": {
        "Man": ("CF9B72", "3E2A1E", "EDE2CB", "7B4A6B", ["Curly", "Beard"], 1.0),
        "Woman": ("E2B48C", "5A3420", "E2B04A", "7B4A6B", ["HairCloth", "Fold"], 0.95),
        "Boy": ("CF9B72", "6A4526", "8C9A4F", "EDE2CB", ["Curly"], 0.72),
        "Girl": ("F0CFAE", "7C5634", "D98E73", "EDE2CB", ["Braid", "Fold"], 0.68),
        "OldMan": ("CF9B72", "D8D2C6", "EDE2CB", "B4483A", ["Bald", "LongBeard", "Drape"], 0.97),
        "OldWoman": ("E2B48C", "BDB6AB", "8E8A82", "7B4A6B", ["HairCloth", "Drape", "Fold"], 0.92),
    },
    "carthage": {
        "Man": ("B57F52", "2A1E18", "8F938C", "7B3F63", ["Cropped", "Beard", "Hat", "Earrings"], 1.0),
        "Woman": ("CF9A6C", "2A1E18", "A9573F", "E2B56A", ["Veil", "Earrings", "Necklace"], 0.95),
        "Boy": ("94623D", "2A1E18", "C9A36A", "A9573F", ["Cropped", "Cap"], 0.72),
        "Girl": ("CF9A6C", "3E2A1E", "EFE3C8", "7B3F63", ["Braid", "Earrings"], 0.68),
        "OldMan": ("B57F52", "D8D2C6", "EFE3C8", "7B3F63", ["Bald", "LongBeard", "Cap"], 0.97),
        "OldWoman": ("94623D", "BDB6AB", "7B3F63", "C9795A", ["Veil", "Earrings"], 0.92),
    },
}
OPTIONS = dict(rome.OPTIONS)
# What a person wears in winter: the first one that the figure has, as in `WearRules`.
WARM = ("Cloak", "Shawl", "Drape")
_people = "rome"


def choose(people):
    """All the next persons are of this people."""
    global _people
    _people = people
    OPTIONS.update(rome.OPTIONS if people == "rome" else peoples.PEOPLES[people].OPTIONS)
    LOOKS.update(OTHER_LOOKS.get(people, ROMANS))


def make(name, level):
    return rome.make(name, level) if _people == "rome" else peoples.make(_people, name, level)


def posed(skin, pose):
    """The points and the normals of a person in a pose."""
    pose = pose or Pose()
    places = {name: pose.place(name) for name in INDEX}
    points, normals = [], []
    for p, weights, n in zip(skin.points, skin.weights, skin.normals):
        point, normal = np.zeros(3), np.zeros(3)
        for bone, w in weights.items():
            turn = pose[bone]
            point += w * (places[bone] + turned(turn, p - REST[INDEX[bone]]))
            normal += w * turned(turn, n)
        points.append(point)
        normals.append(normal / max(np.linalg.norm(normal), 1e-9))
    return points, normals


def painted():
    material = bpy.data.materials.get("Painted")
    if material:
        return material
    material = bpy.data.materials.new("Painted")
    nodes = material.node_tree.nodes
    shader = nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = 0.9
    shader.inputs["Specular IOR Level"].default_value = 0.2
    color, linear = nodes.new("ShaderNodeVertexColor"), nodes.new("ShaderNodeGamma")
    color.layer_name = "Color"
    linear.inputs["Gamma"].default_value = 2.2
    material.node_tree.links.new(color.outputs["Color"], linear.inputs["Color"])
    # The game draws both sides of the cloth, and the inside is darker.
    side, dark = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeMix")
    dark.data_type, dark.blend_type = "RGBA", "MULTIPLY"
    dark.inputs["B"].default_value = (0.30, 0.24, 0.26, 1)
    links = material.node_tree.links
    links.new(side.outputs["Backfacing"], dark.inputs["Factor"])
    links.new(linear.outputs["Color"], dark.inputs["A"])
    links.new(dark.outputs["Result"], shader.inputs["Base Color"])
    return material


def draw(points, normals, faces, at, turn=0.0, size=1.0):
    """`faces` are (indexes, a color for each corner)."""
    mesh = bpy.data.meshes.new("Drawn")
    mesh.from_pydata([tuple(p) for p in points], [], [f[0] for f in faces])
    layer = mesh.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
    colors = [color for _, shades in faces for color in shades]
    for slot, color in zip(layer.data, colors):
        slot.color = (*(min(1.0, c) for c in color), 1.0)
    order = [i for corners, _ in faces for i in corners]
    mesh.normals_split_custom_set([tuple(normals[i]) for i in order])
    mesh.materials.append(painted())
    thing = bpy.data.objects.new("Drawn", mesh)
    thing.location, thing.rotation_euler, thing.scale = at, (0, 0, math.radians(turn)), (size,) * 3
    bpy.context.scene.collection.objects.link(thing)


def draw_person(name, at, turn=0.0, pose=None, level=0, options=None, skin=None, look=None):
    skin = skin or make(name, level)
    tone, hair, cloth, trim, usual, size = look or LOOKS[name]
    colors = {SKIN: rgb(tone), HAIR: rgb(hair), CLOTH: rgb(cloth), TRIM: rgb(trim)}
    bits = {OPTIONS[name].index(option) + 1 for option in (usual if options is None else options)} | {0}
    faces = []
    for corners, slot, color, option in skin.faces:
        if option in bits:
            base = colors.get(slot, (1, 1, 1))
            shades = [tuple(a * b * c for a, b, c in zip(base, color, skin.light[i])) for i in corners]
            faces.append((corners, shades))
    points, normals = posed(skin, pose)
    draw(points, normals, faces, at, turn, size)


def scene(wide, high, width=1500, eye_height=None, up=8.0, ground=True):
    """A flat camera that sees a wall of `wide` by `high` metres, with its lower left corner at 0."""
    s = bpy.context.scene
    s.render.engine = "BLENDER_EEVEE"
    s.eevee.taa_render_samples = 16
    s.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("Sky")
    s.world = world
    back = world.node_tree.nodes["Background"]
    back.inputs[0].default_value, back.inputs[1].default_value = (0.62, 0.66, 0.74, 1), 0.75
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.angle, sun.data.color = 3.0, math.radians(3), (1.0, 0.88, 0.72)
    sun.rotation_euler = (math.radians(48), 0, math.radians(-35))
    s.collection.objects.link(sun)
    eye = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    eye.data.type, eye.data.ortho_scale, eye.data.clip_end = "ORTHO", max(wide, high), 200
    tilt = math.radians(up)
    middle = Vector((wide / 2, 0, high / 2))
    eye.location = middle + Vector((0, -math.cos(tilt), math.sin(tilt))) * 60
    eye.rotation_euler = (math.radians(90) - tilt, 0, 0)
    s.collection.objects.link(eye)
    s.camera = eye
    s.render.resolution_x, s.render.resolution_y = width, round(width * high / wide)


def floor(x, z, wide, deep=0.9):
    mesh = bpy.data.meshes.new("Floor")
    a, b = wide / 2, deep / 2
    mesh.from_pydata([(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0)], [], [(0, 1, 2, 3)])
    layer = mesh.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
    for slot in layer.data:
        slot.color = (0.60, 0.62, 0.42, 1)
    mesh.materials.append(painted())
    thing = bpy.data.objects.new("Floor", mesh)
    thing.location = (x, 0, z - 0.002)
    bpy.context.scene.collection.objects.link(thing)


def render(file):
    CAPTURES.mkdir(exist_ok=True)
    s = bpy.context.scene
    s.render.filepath = str(CAPTURES / file)
    bpy.ops.render.render(write_still=True)


def standing():
    pose = Pose()
    pose.body(drop=0.004)
    for side, sign in (("L", 1), ("R", -1)):
        pose.foot(side, 0.10 * sign, -0.10, yaw=10 * sign)
        shoulder = pose.place("UpperArm" + side)
        pose.arm(side, shoulder + np.array((0.10 * sign, -0.07, -0.465)), elbow=(0.5 * sign, 1, 0), shrug=0.05)
        pose.curl(side, 35)
    return pose


def show_people(words, option):
    pose = standing()
    names = [n for n in words if n in OPTIONS] or list(OPTIONS)
    rows = []
    for name in names:
        heads = [o for o in OPTIONS[name] if o not in ("Beard", "LongBeard", "Hat", "Apron", "Cloak", "Shawl", "Drape", "Collar", "Tunic", "Cap", "Earrings", "Necklace")]
        extra = [o for o in OPTIONS[name] if o not in heads]
        rows.append((name, [[h] for h in heads] + [[heads[0], e] for e in extra]))
    wide, high = max(len(r) for _, r in rows) * 0.95, len(rows) * 1.95
    scene(wide, high, 1700)
    for r, (name, sets) in enumerate(rows):
        skin = make(name, 0)
        for i, options in enumerate(sets):
            z = (len(rows) - 1 - r) * 1.95 + 0.08
            draw_person(name, (0.47 + i * 0.95, 0, z), float(option.get("side", 25)), pose, options=options, skin=skin)
    render(option.get("file", "people.png"))


def show_faces(words, option):
    names = [n for n in words if n in OPTIONS] or list(OPTIONS)
    scene(len(names) * 0.5, 1.0, 1800, up=4)
    pose = standing()
    for i, name in enumerate(names):
        size = LOOKS[name][5]
        skin = make(name, 0)
        for row, turn in ((0.5, float(option.get("side", 20))), (0.0, 90 + float(option.get("side", 20)))):
            draw_person(name, (0.25 + i * 0.5, 2 * row - 1, row - 1.27 * size), turn, pose, skin=skin)
    render(option.get("file", "faces.png"))


def show_levels(words, option):
    scene(len(OPTIONS) * 0.8, 4 * 1.85, 1300)
    pose = standing()
    for i, name in enumerate(OPTIONS):
        for level in range(4):
            skin = make(name, level)
            shown = sum(len(f[0]) - 2 for f in skin.faces if f[3] == 0)
            print(f"LEVEL {name} {level}: {shown} of {skin.triangles} triangles")
            draw_person(name, (0.4 + i * 0.8, 0, (3 - level) * 1.85 + 0.05), 25, pose, skin=skin)
    render(option.get("file", "levels.png"))


def show_groups(words, option):
    """All the figures of each people, in one row for each. `--winter=1` gives them their warm clothes."""
    names = words or ["rome", *peoples.PEOPLES]
    scene(len(OPTIONS) * 0.95, len(names) * 1.95, 1500)
    pose = standing()
    for r, people in enumerate(names):
        choose(people)
        for i, name in enumerate(OPTIONS):
            options = [*(o for o in LOOKS[name][4] if o not in WARM), next(o for o in WARM if o in OPTIONS[name])] if "winter" in option else None
            draw_person(name, (0.47 + i * 0.95, 0, (len(names) - 1 - r) * 1.95 + 0.08), float(option.get("side", 25)), pose, level=int(option.get("level", 0)), options=options)
    render(option.get("file", "groups.png"))


if __name__ == "__main__":
    words = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    option = dict(w[2:].split("=") for w in words if w.startswith("--"))
    words = [w for w in words if not w.startswith("--")]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    choose(option.get("looks", "rome"))
    if words[0] in ("hands", "face"):
        import closeup

        {"hands": closeup.show_hands, "face": closeup.show_face}[words[0]](words[1:], option)
    elif words[0] == "move":
        from sheets import show_moves

        show_moves(words[1:], option)
    else:
        import soldiers

        {"people": show_people, "faces": show_faces, "levels": show_levels, "groups": show_groups, "armor": soldiers.show_armor, "weapons": soldiers.show_weapons, "armor-levels": soldiers.show_levels}[words[0]](words[1:], option)

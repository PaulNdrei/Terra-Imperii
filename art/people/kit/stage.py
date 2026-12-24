"""The stage for the pictures of people and animals: the light, the camera, the floor and the paint."""

import math
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

from .turns import turned

CAPTURES = Path(__file__).resolve().parents[3] / "captures"


def posed(skin, pose, rest):
    """The points and the normals of a body in a pose. `rest` gives the place of each bone in the rest pose."""
    places = {name: pose.place(name) for name in rest}
    points, normals = [], []
    for p, weights, n in zip(skin.points, skin.weights, skin.normals):
        point, normal = np.zeros(3), np.zeros(3)
        for bone, w in weights.items():
            turn = pose[bone]
            point += w * (places[bone] + turned(turn, p - rest[bone]))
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

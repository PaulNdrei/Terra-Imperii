"""The pictures of the armor and the weapons: `preview.py armor`."""

import numpy as np
from bodies.armor import PIECES, WEARERS, make_armor
from bodies.weapons import BRACE, DEEPER, FULL_PULL, LEFT, LOWER, TIP, WEAPONS, make_weapon
from kit.pose import Pose
from kit.turns import back, times, toward, turned
from preview import LOOKS, choose, draw, draw_person, render, scene, standing

HAIRLESS = ("Beard", "LongBeard", "Earrings", "Tunic", "Cloak")  # what a helmet leaves of the hair and the hats
WIDE = ("Apron", "Shawl", "Drape", "Collar", "Necklace", "Fold")  # what has no place over armor, as in `WearRules`
_armor, _weapons = {}, {}


def shaded(skin, bits=(0,)):
    return [(corners, [tuple(a * b for a, b in zip(color, skin.light[i])) for i in corners]) for corners, _, color, option in skin.faces if option in bits]


def draw_soldier(name, at, turn, pose, pieces, level=0, skin=None):
    """A person with armor. The same clothes go away as in the game."""
    from kit.stage import posed
    from preview import RESTS

    usual = [o for o in LOOKS[name][4] if (not pieces or o not in WIDE) and ("Helmet" not in pieces or o in HAIRLESS)]
    draw_person(name, at, turn, pose, level, options=usual, skin=skin)
    if not pieces:
        return
    armor = _armor.get((name, level)) or _armor.setdefault((name, level), make_armor(name, level))
    points, normals = posed(armor, pose or Pose(), RESTS)
    draw(points, normals, shaded(armor, [PIECES.index(p) + 1 for p in pieces]), at, turn, LOOKS[name][5])


def draw_held(name, frame, at, turn, size, stretch=(1, 1, 1)):
    skin = _weapons.get(name) or _weapons.setdefault(name, make_weapon(name))
    place, way = frame
    points = [place + turned(way, p * np.array(stretch)) for p in skin.points]
    draw(points, [turned(way, n) for n in skin.normals], shaded(skin), at, turn, size)


def draw_fighter(who, at, turn, pose, clip, share, option, skin):
    """`--left=SmallShield`, `--tool=TrainingSword` and `--armor=Mail,Helmet` change what the fighter has."""
    size, has_bow = LOOKS[who][5], clip.name.endswith("Bow")
    pieces = option.get("armor", "Leather,Quiver" if has_bow else "Mail,Helmet").split(",")
    draw_soldier(who, at, turn, pose, [p for p in pieces if p in PIECES], skin=skin)
    tool = option.get("tool", "Spear" if clip.name.endswith("Spear") else "Gladius")
    frame = pose.left_frame()
    if not has_bow:
        draw_held(tool, pose.tool_frame(), at, turn, size)
        draw_held(option.get("left", "LargeShield"), frame, at, turn, size)
        return
    if share >= clip.facts.get("arrow", 2):
        draw_held("Arrow", pose.tool_frame(), at, turn, size)
    # The game does the same: the string goes to the fingers, and the bow bends with it.
    place, way = frame
    middle = turned(back(way), pose.tool_frame()[0] - place) if share >= clip.facts.get("string", 2) else np.array((0, BRACE, 0))
    pull = min(max((np.linalg.norm(middle) - BRACE) / FULL_PULL, 0), 1)
    bend = np.array((1, 1 + DEEPER * pull, 1 - LOWER * pull))
    draw_held("Bow", frame, at, turn, size, bend)
    for sign in (1, -1):
        end = np.array((0, BRACE - 0.004, TIP * sign)) * bend
        line = end - middle
        draw_held("String", (place + turned(way, middle), times(way, toward((0, 0, 1), line))), at, turn, size, (1, 1, np.linalg.norm(line)))


def show_armor(words, option):
    """`preview.py armor --side=25`: each person in each armor, from both sides."""
    choose(option.get("looks", "rome"))
    side = float(option.get("side", 25))
    rows = [["Leather"], ["Mail"], ["Mail", "Helmet"], ["Leather", "Helmet", "Quiver"]]
    names = [w for w in words if w in WEARERS] or WEARERS
    pose = standing()
    scene(len(rows) * 2 * 0.85, len(names) * 1.95, 1800)
    for r, name in enumerate(names):
        z = (len(names) - 1 - r) * 1.95 + 0.08
        for i, pieces in enumerate(rows):
            for k, turn in enumerate((side, side + 180)):
                draw_soldier(name, (0.42 + (i * 2 + k) * 0.85, 0, z), turn, pose, pieces)
    render(option.get("file", "armor.png"))


def show_weapons(words, option):
    names = [*WEAPONS, *LEFT]
    scene(len(names) * 0.8, 2.4, 1800, up=2)
    for i, name in enumerate(names):
        turn = float(option.get("side", 70 if name in WEAPONS else -60))
        # In the hand, a shield has its upper border at +y. Here it stands.
        way = np.array((1.0, 0, 0, 0)) if name in WEAPONS or name in ("Bow", "String") else np.array((0.5, 0.5, 0.5, 0.5))
        draw_held(name, (np.array((0, 0, 1.0)), way), (0.4 + i * 0.8, 0, 0.1), turn, 1.0)
    render("weapons.png")


def show_levels(words, option):
    choose(option.get("looks", "rome"))
    pose = standing()
    scene(len(WEARERS) * 2 * 0.85, 4 * 1.95, 1300)
    for i, name in enumerate(WEARERS):
        for level in range(4):
            skin = make_armor(name, level)
            print(f"LEVEL {name} {level}: {skin.triangles} triangles")
            for k, pieces in enumerate((["Mail", "Helmet"], ["Leather", "Helmet", "Quiver"])):
                draw_soldier(name, (0.42 + (i * 2 + k) * 0.85, 0, (3 - level) * 1.95 + 0.05), 25 + 130 * k, pose, pieces, level)
    render(option.get("file", "armor-levels.png"))

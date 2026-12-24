# The Egyptian buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/egypt.md` holds the facts and their sources. The time is the New Kingdom, about 1550 to 1070 BC. `src/Play/Civilizations/Egypt.cs` says which work each model does. See them in the game with `bun run capture <file.png> --civilization=egypt --scene=town`.

- `shared/` holds the Egyptian pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models egypt/<name>` writes `src/Game/Buildings/Models/egypt/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/egypt/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` shows all of them.

## The form

- **Walls** are mud brick with plaster. `walls.enclosure` makes the outer face lean and the corners round. Windows are small, high and barred.
- **Roofs** are flat, and people live there. Put a mat, jars or a hood for the wind on the roof of each home and workshop. A temple has a bare one. All of it belongs to `Roof`, with the parapet. A stair outside belongs to `Body`.
- **Silos:** the dome is the `Roof`, so the open view shows the grain.
- **Strong colors** belong only on doors, lintels, cornices, columns, signs and cloth, and in a thin line on a painted room. The outside of a wall stays mud or lime. Only a temple shows painted pictures, signs and a line of paint there. Never put red, white and blue beside each other on one flag, because it looks like a modern one.
- **Signs** (`columns.sign`) are flat paint, 14 mm before the wall. Draw them in a frame that leans like the wall.
- **`Door`** stands 1 m before the wall or the gate, at the opening. The game hangs a lamp from it, so the lamp floats when the marker is far away.
- **Size:** `src/Sim/Civilizations/Peoples/Egypt.cs` has the sites that differ from the Roman ones. The well needs about 7 x 6 m, because the shaduf and its garden belong to it.
- **Outline:** `outline.runs` gives the line around a building as functions of the inset. Use it for each thing that follows the walls, such as a parapet or a cornice.

## A new civilization

Copy this structure: a folder with `build.py` and `shared/`, and one line in `sets` of `scripts/lib/model-sets.ts`. The tests then find the new models.

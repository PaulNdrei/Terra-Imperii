# The Greek buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/greece.md` holds the facts and their sources. The time is the classical city, 500 to 300 BC. The game does not show these models yet.

- `shared/` holds the Greek pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models greece/<name>` writes `src/Game/Buildings/Models/greece/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/greece/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` makes two pictures: the whole street, and the street from the eyes of a person.

## The form

- **Homes** look inward. The street sees bare mud brick on a base of stone, small high windows and one door. Plaster, color and life are in the court. The rooms of `porch-house` stand around a deep porch that looks south.
- **Roofs** are low, with flat tiles and angular covers (`roofs.slope`). A `Pitch` is the plane of a roof. Give the same one to the tiles and to `roofs.upper`, the wall under the tiles that leaves with the roof. Then the two always meet. `site.rafters` needs the same slope.
- **Color:** the columns and the outer walls of a temple stay plain. Blue, red and gold belong above the columns: on the frieze, the gable and the leaves of clay (`roofs.leaf`). Paint on marble belongs only to public buildings. Inside a rich home, the dining room is red and its anteroom is yellow. Only that home has a mosaic.
- **No arches and no all-white buildings.** Put a flat lintel over each opening. Only an oven and a kiln have a dome.
- **Clay** shows the land: black and orange vases (`goods.vase`), and huge jars in the floor (`goods.pithos`). Olive trees, laurels and vines are in `plants`.

## Smaller than in life

- **Temple:** 10 x 16.6 m with 6 x 9 columns, because the real one is 13.7 x 31.8 m with 6 x 13.
- **Stoa:** a piece of 20.4 m with 10 columns between two end walls, and four rooms. The real one is 80 m long, with 45 columns. The distance between the columns is about the real one.
- **Dining room** of `porch-house`: 4.1 x 3.3 m with three couches. The real one is 4.5 x 4.5 m, with couches on all sides. The raised edge under the couches is its sign, so keep it.
- **Columns inside the temple** are Ionic, and the ones outside are Doric. This is our choice. Some Greek temples mix the two.
- **Bakery, press, pottery and store:** no source gives a full plan. Their plans are our choice. Their tools come from the sources of `greece.md`.

# The Persian buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/persia.md` holds the facts and their sources. The time is 550 to 330 BC. The game does not show these models yet.

- `shared/` holds the Persian pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models persia/<name>` writes `src/Game/Buildings/Models/persia/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/persia/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` shows all of them.

## The form

- **Roofs** are flat, and they hang far over the wall (`roofs.flat`). The row of beam ends under the eave is the sign of this people. Never give a roof the hollow cornice of Egypt, a sail or red tiles.
- **Walls** are thick, upright and of mud. Large buildings have flat posts in two steps (`walls.enclosure` with `posts`) and closed niches (`walls.blind`). A niche has the color of its wall, because the treasury had no windows.
- **Columns** are slim and of wood, on a bell of gray stone (`columns.column`). Two bulls carry the beam (`rich`) and look away from it, only in the mansion and in the pavilion of the garden. Painted lozenges belong only in the treasury and in the hall of the mansion.
- **Each home and workplace has a deep porch.** People work there in the shade.
- **Water** runs in channels of stone with square basins (`ground.channel`, `ground.basin`). Nothing goes under the ground, so the curbs stand on it.
- **Trees** stand in straight rows. The cypress is the sign of a garden.
- **Battlements** in steps (`roofs.crown`) belong only to the hall of three altars.
- **Each building shows its work outside:** an oven and loaves, grain, a table with a balance, or horses. A flat roof is never empty: people sleep, dry fruit and hang cloth there.
- **Strong colors:** blue glaze with rosettes (`paint.band`) belongs over the door of a large building. Red belongs on floors, on the foot of a wall and in rugs. A poor house has color only in its cloth.
- **Never show** a statue of a god, a round arch, a pointed arch, a tower for the wind or a house for ice. The handbook says why.

## Our choices

- **The hall of three altars** is 20 m wide, and the real one 53 m. It keeps the square court, the porches, the rooms in the corners and the three altars. Its roof, its higher corners and its battlements are our choice.
- **Bulls on a house** are our choice. The known ones stood in palaces.
- **The garden** is 21 x 20 m, because no model can be wider than 22 m. Its channels follow Pasargadae: they make two plots, and not four.
- **The plans** of the house, the bakery and the post station are our choice. The handbook marks them.
- **Horses** stand only in the picture of the street. A horse in a model would never move.
- **Size:** issue #94 says which models need a larger site than their Roman equal.

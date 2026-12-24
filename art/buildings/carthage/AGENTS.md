# The Carthaginian buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/carthage.md` holds the facts and their sources. The time is 350 to 146 BC. The game does not show this set yet.

- `shared/` holds the Carthaginian pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models carthage/<name>` writes `src/Game/Buildings/Models/carthage/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/carthage/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` shows all of them at the round harbor.

## The form

- **Walls** are upright and white, 0.34 m thick. Long posts of sandstone show on the corners and between the plaster (`walls.post`). This is the "post wall" of Carthage. A foot of rough stones protects them.
- **Houses are high and narrow.** An upper floor (`walls.upper`) belongs to `Roof`, so the open view shows the rooms on the ground. It has no rooms: its windows have a dark back, and the game does not light them. The handbook proves two floors, not six.
- **Roofs** are flat (`roofs.terrace`), with a parapet. People live there under a sail. Never use red tiles or straw.
- **Floors** of homes are red mortar with small white chips (`ground.red_floor`).
- **Water is everywhere:** `line.basin` makes a cistern head, a bath or a vat. It always has round ends.
- **Columns** carry two scrolls (`signs.column`). Battlements in steps (`line.merlons`) stand only on a temple, on the mansion, at the harbor and in the market.
- **Strong colors:** blue belongs on doors, shutters and scrolls. Small things, such as rugs, stools and oars, may be blue too. Purple belongs on cloth, on bands of discs and on ships. The outside of a wall stays white.
- **The sign of Tanit** is a triangle, a bar and a disc, and on a wall it is cut in a plate of stone, in the color `CARVED`. Use it at a home, the market and the temple, and nowhere else. In a red floor it is white chips, and on the temple it is gold. Never give it a face, hands or hair.
- **The temple** shows no figure of a god and no rite. Its two free pillars follow the temple of Tyre, the mother city. They are our choice for Carthage. The set has no tophet.
- **The ship shed** brings its own piece of the harbor, between two stone arms at the front. A later harbor puts its water there, 0.1 m over the ground.
- **Size:** `house`, `temple` and `warehouse` do not fit the shared site of the building that they replace. Issue #85 has the measures. Give them a site in the list of buildings, `src/Sim/Civilizations/Peoples/Carthage.cs`, before a player can choose Carthage. `mansion`, `dye-works` and `ship-shed` have no building in the rules yet, so they get their site with it.

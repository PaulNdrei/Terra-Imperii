# The Celtic buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/celts.md` holds the facts and their sources. The time is 250 to 50 BC, in Gaul. The game does not show these models yet.

- `shared/` holds the Celtic pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models celts/<name>` writes `src/Game/Buildings/Models/celts/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/celts/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` shows all of them.

## The form

- **Roofs** make the outline: steep straw that comes down almost to a person. `thatch.Roof` knows the planes. Ask its `under` for the height of a post or a beam below the straw. Its forms are `gable`, `hip`, `half` and `gablet`.
- **Crossed boards** on a ridge belong only to the hall and the holy place. On every house they look like a village of Saxons or Vikings.
- **Plans** have four sides. Never make a round house.
- **Walls** are clay on woven branches, between oak posts (`walls.daub`). A poor wall shows the branches in one or two places (`walls.bare`).
- **Strong colors** belong on doors, shutters, the boards of a gable, shields and cloth. Only the hall of a noble and the holy place have painted walls. Another house has at most one painted band under its gable.
- **Signs** (`paint`) are the compass flower, the row of diamonds and the three arms. They lie 12 mm or more before the wall.
- **Nothing goes under the ground,** because the game stands on it. A bank of earth (`ground.bank`) shows a sunken floor or a ditch.
- **The site** (`ground.house_site`) shows holes for posts, then woven walls, then the poles and the first straw. It takes the `Roof` of the ready house.
- **Never show** skulls, bodies, menhirs or helmets with horns.

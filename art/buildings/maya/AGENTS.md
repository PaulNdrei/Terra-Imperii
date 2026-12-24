# The Maya buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/maya.md` holds the facts and their sources. The time is AD 250 to 500, on the dry limestone hills around Tikal. The game does not show these models yet.

- `shared/` holds the Maya pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models maya/<name>` writes `src/Game/Buildings/Models/maya/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/maya/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` makes two pictures: the whole city, and the city from the eyes of a person.

## The form

- **Each building stands on a white platform with a red edge** (`ground.platform`, `ground.tier`). The rain and the snakes stay below, and the city shines.
- **`outline.rounded`** draws every line. A large corner radius gives a house with round ends or a circle. All walls, platforms and roofs come from such a line. `outline.offset` moves it to the inside.
- **Homes and workshops** have steep roofs of palm leaves (`thatch.Roof`) in rows with a ragged edge. The straw must hang higher than 1.75 m over the ground where people go in.
- **Walls of a home** are clay on poles. Over the clay the poles stay bare: they are the windows.
- **Stone houses** are plastered: white for people, red for the holy place. `vault.facade` makes the upper half with its two mouldings, and `vault.vault` the pointed room inside.
- **The giant face** (`mask.face`) belongs to the temple and to the door of the palace. Half closed eyes and a heavy brow make a god of the sun. Round open eyes make a clown.
- **The woven mat** (`vault.mat`) is the sign of a ruler. No common house has it.
- **Jade green** is for small discs, feathers and cloth. A wall is never green.
- **No metal, no wheel, no animal that carries.** Tools are chert, black glass and wood. Use `home.axe` and `home.stick`, never `props.tool` of the kit: its blades are iron. People carry a `goods.pack` with a strap on the forehead.
- **Never show** a skull, a sacrifice, an Aztec god, the stairs with snakes of Chichen Itza, or bare grey stone in a ready building.

## Choices of an agent, not facts

- **Temple:** 13 x 16 m and 12 m high. It is the only building over 10 m: `towers` in `models.test.ts` holds this. Five steps, the faces beside the stair, and the crest on the roof with two rows of openings are ours. The royal tomb below it does not show.
- **Palace:** three rooms, each with a door to the terrace, the bench of the lord, and the writer.
- **Round store:** its use is uncertain. We made it a store for maize.
- **House:** the handbook says that this form may be later than 500. The bare poles over the clay, the red foot and the hive of clay are ours.
- **Cookhouse:** the whole building. Maize with lime is proven only for later years.
- **Market:** light stalls are mostly later. The white square and the goods on mats are ours.
- **Reservoir:** 14 x 13 m, much smaller than a real one. The sand lies in a box of stone on the dam, so a player sees it. The stairs, the gate and the small roof are ours.
- **Lime kiln:** an open pile, as the handbook describes it. The hole in the middle, the shed and the place of the last fire are ours.

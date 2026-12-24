# The Aksumite buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/aksum.md` holds the facts and their sources. The time is AD 270 to 500, in the highlands of Tigray and Eritrea. The game does not show these models yet.

- `shared/` holds the Aksumite pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models aksum/<name>` writes `src/Game/Buildings/Models/aksum/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/aksum/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` makes three pictures: the whole street, and two from the eyes of a person.

## The form

- **Walls** are rough stones in low layers (`walls.enclosure`). Long beams lie between the layers, and the ends of the cross beams stand out in rows (`walls.head`). This is the sign of this people.
- **Beam ends** are square on houses. They are round only where a stone copies them, as on a stela.
- **Doors and windows** have a heavy frame with a square block at each corner (`walls.frame`). Never use an arch, a niche or a round column.
- **Roofs** are flat, of beaten earth, with an edge of flat gray stones (`roofs.flat`). They are never empty: grain dries there, and cloth hangs there.
- **The better buildings** stand on a stepped foot (`walls.foot`), and their walls go in and out.
- **Mud walls** are for the poor and for workshops. They keep the stone foot and the beam ends.
- **Straw** is for the hut, for open sheds and for the camp. It lies in thick layers with a ragged edge (`roofs.lean`), and never in separate flat pieces: those look like boards. The cone is steep and has an old pot on its tip. A dome with ropes belongs to Kush.
- **Dry stone walls and small terraces** (`ground.dry_wall`, `ground.terrace`) show that this people farms on hills.
- **Standing stones** (`stones.stela`) belong only to the holy place. They are plain. The famous one that looks like a tower comes later.
- **Pots** have no wheel, so they are round and simple. Bread is flat, soft and large.
- **Strong colors** are red clay, white ivory and the stripes of mats and cloth. Walls have no paint.
- **Never show** a church cut from rock, a city wall, a cross, or an elephant that suffers. The handbook says why the first two are wrong.

## Choices of an agent, not facts

- **Hut:** the round plan, which the handbook marks as uncertain. Also the pot on the roof, the mud wall with posts, the two small windows and the two terraces.
- **Town house:** the front that goes in and out, the upper room, and the ladders through a hatch. The handbook gives only 9 x 6 m, a flat roof and a lane with attached houses. So the side walls have no windows.
- **Jar cellar:** the bank of earth and the hoist. Nothing goes under the ground in the game, so the seven jars stand in a high floor of earth.
- **Bread kitchen:** the open shed, the table at the gate and the jars that let the smoke out.
- **Holy place:** the throne beside the stones, as the handbook says. Also the tree, the canopy and its beams, and the number of stones. The signs on the texts are not letters, because we have no text to copy. The canopy is the part `Roof`, because each model needs one.
- **Reservoir:** 14 m wide with its rim, not 20 m, so that it fits into a city. The plan, the steps, the shed, the tank and the channel are ours: the handbook says that there is little evidence.
- **Ivory workshop:** the gate of two tusks, the row of high windows and the form of the lathe.
- **Tusk camp:** the form of the huts, with a round back of straw, and the lookout. It shows tusks and no dead animal.
- **Mountains with flat tops, and the trees with arms like a lamp,** stand only in the picture of the street.

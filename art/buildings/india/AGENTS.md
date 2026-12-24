# The Indian buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/maurya-india.md` holds the facts and their sources. The time is 322 to 100 BC, on the plain of the Ganges. The game does not show these models yet.

- `shared/` holds the Indian pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models india/<name>` writes `src/Game/Buildings/Models/india/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/india/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` makes two pictures: the whole street, and the street from the eyes of a person.

## The form

- **A `Hut`** (`shared/hut.py`) is one block with its frame and its roof. Give the same one to the building and to its site. Then both always agree.
- **The curved roof is the sign of this people** (`vault.barrel`). It is a half barrel of straw over bent beams, with a soft point at the top. Its gable shows the bent beam and a pointed window (`vault.gable_window`). Pots stand on its ridge.
- **Straw lies in thick rows.** Each row goes under the next one, and the edge of the gable goes under the mats. Look at a gable from below: no light may show between the straw and the beam.
- **Flat roofs** of beams and beaten lime are for the rich. People live on them, so they have a low wall, plants, a bed and a pavilion.
- **Walls** are mud with woven bamboo inside (`hut.woven`) for villages, shops and workshops. Brick with white lime is for the rich and the shrine. The storehouse shows its bricks.
- **Order of work:** the posts stand first. Then the walls grow between them, and the bent beams come before the straw.
- **Railings** (`frame.railing`) are of thick posts with round bars through them. Round flowers sit on the posts.
- **Red** is for posts, rails, doors and the frames of windows. White, blue and yellow belong to cloth.
- **Nobody has a chair.** People sit on mats and on low beds.
- **Never show** a temple tower, an onion dome, a gate of carved stone at a village, a spinning wheel, chili, tomato, potato or maize.
- **Things touch what holds them.** The middle of a store jar stays at least 0.46 of its size away from the inner face of a wall. No post goes through a shelf.
- **Nothing grows or stands through a roof.** The trees of a yard keep a clear space to the straw.

## Choices of an agent, not facts

- **Rich home:** 13 x 12 m. The handbook gives 16 x 14 m. It keeps the court, the upper room, the balcony and the flat roofs. A ladder goes up from the court. The pavilion on the roof and the pool with lotus are ours.
- **Village home:** three huts, not four, the zebu cow in the court, and the painted flowers.
- **Storehouse:** 11 x 8 m, not 14 x 10 m. The second roof with its row of openings lets the hot air out. The scale on the porch is ours.
- **Shrine:** a small hut with eight sides and a round roof of straw, about 5 m wide, with a holy tree and a railing. The altar holds no figure. The plan is ours.
- **Shop street:** the three trades and the colors of the awnings.
- **Ring well:** its small roof and the wheel for the rope.
- **Weaving house:** 10.4 x 4.6 m, not 12 x 6 m. The plan, the three small windows in the roof and the form of the looms are ours.
- **Sugar house:** nobody knows how one looked. The press, the row of pans on one long stove and the open shed come from later sheds in villages.

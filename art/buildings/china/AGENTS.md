# The Chinese buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/han-china.md` holds the facts and their sources. The time is the Eastern Han, AD 25 to 220, on the plain of the Yellow River. The game does not show these models yet.

- `shared/` holds the Chinese pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models china/<name>` writes `src/Game/Buildings/Models/china/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/china/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` makes two pictures: the whole street, and the street from the eyes of a person.

## The form

- **A `Hall`** (`shared/hall.py`) is one block with its frame and its roof. Give the same one to the building and to its site. Then both always agree.
- **Roofs** have straight slopes. No corner curls up, because that form comes centuries later. The tiles are gray (`tiles`), each row ends in a round disc, and the ends of the ridge rise a little. A farm has straw (`straw`). The paper workshop has split bamboo (`cane`).
- **Order of work:** the frame of wood stands first and carries the roof. The walls come last, and boards hold the wet earth (`hall.rammed`). So a wall is never made of bricks.
- **Walls** are beaten earth in layers (`walls.layers`) for farms and workshops, and white lime between red posts for the rich, the granary and the shrine. A free wall has a small roof of its own.
- **Brackets** (`frame.bracket`) stand on the free posts of the front. `Hall.eaves` puts arms under the eaves of a house without a veranda.
- **Windows** are holes with upright bars and no shutters.
- **Nobody has a chair.** People sit on mats and on low platforms, before low tables. High tables are only for work.
- **A gate** always has a roof. Two red posts with only beams look like a gate of Japan.
- **Red** belongs on posts, beams and doors. Blue-green is for cloth and paint. Pots are gray, and good vessels are of bronze or lacquer.
- **Never show** golden tiles, a wall of bricks, a tea house or porcelain with blue paint.

- **Nothing grows or stands through a roof or a terrace.** Two blocks near each other keep their eaves apart. The trees of the shrine stand before its wall.
- **A pot on the stove** comes from `goods.pot`, at a place that `goods.stove` returns. Then it hangs in its iron ring.

## Choices of an agent, not facts

- **Court house:** 15 x 18 m. The handbook gives 20 x 26 m. It keeps the hall, the court, the kitchen at the gate and the watchtower. The tower has three roofs and is 8 m high, not 14 m. The pond is ours.
- **Farm home:** it has one court, not two. The pigsty stands apart, because "joined" is uncertain in the handbook.
- **Granary:** two small raised roofs let the air out.
- **Shrine:** the pictures on the pillars, the plan of the yard, the painted mountain and the rocks. The burner in the form of a mountain, the bells, the ringing stones and the drum on a post are real things of the time.
- **Paper workshop and silkworm house:** the plans, the roof of bamboo, the beam that presses the paper, and the wheel that winds the silk.

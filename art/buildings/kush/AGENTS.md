# The Kushite buildings

Read `../AGENTS.md` first: the parts, the markers and the limits are the same. `docs/civilizations/kush.md` holds the facts and their sources. The time is about 100 BC to AD 150, around the capital Meroe. The game does not show these models yet.

- `shared/` holds the Kushite pieces and the palette. `build.py` writes the files, and `preview.py` makes the pictures. Each other script is one building.
- `bun run models kush/<name>` writes `src/Game/Buildings/Models/kush/<name>.glb`. A change in `build.py`, in `shared/` or in `../kit/` makes all of these files old. Then run `bun run models` with all of their names.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/kush/preview.py -- <name> outside open near inside stages`. Add `draft` for a fast picture. The view `street` shows all of them.

## The form

It must never look like a second Egypt. These things make the difference:

- **Round straw roofs** (`straw.dome` and `straw.shade`). Each site has one, except the temple and the pyramid. `bulge` makes a cone or a beehive. The straw must hang higher than 1.75 m, because people walk under it.
- **A red foot.** The wall has hematite red to the knee, then a line of ochre. A house of a family stays mud above it. A workshop, a temple and a tomb are white. The iron works is bare red brick.
- **Flat roofs** have a red edge and a small horn of mud on each corner.
- **Diamonds** come from the cotton cloth. They stand over doors, on bins and on cloth. **Stars** belong only on the foot of a temple or a tomb.
- **Blue is the color of the cotton.** Use it on cloth, mats and beds, and in small lines of paint. A wall is never blue.
- **Pictures** (`paint.py`) are flat paint, 14 mm before the wall. The queen is large and holds the sword herself. Apedemak has the head of a lion. Use no Egyptian signs of writing.
- **Animals** (`animals.py`): cattle with long horns live at the homes. Lions, elephants and frogs are of stone. The bird with a human head is the soul of a dead person, and it stands only at a tomb. Rams belong to Amun, so a temple of Apedemak has none.
- **Land:** red earth, flat acacias, dom palms with a trunk that forks, and dry grass. Date palms belong to Egypt.
- **A list of points turns left,** seen from above. A yard in the other direction looks down, and nobody sees it. A yard with a hollow corner needs two pieces.
- **Size:** a real rain basin has up to 250 m, and the handbook gives a pyramid 14 m of height. The models have 16 m and 8.6 m.
- **Choices of an agent, not facts:** the bins on stones of the granary, the horns on its gate, a workshop only for weaving, the round roofs over kitchens and workshops, the stars on a temple, and a yard of the iron works larger than the real 4 x 3 m.

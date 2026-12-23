# The maps of the real Earth

`bun run maps [name]` turns each recipe into `src/Sim/Terrain/Maps/<name>.map`. The game holds the file, so the player downloads nothing. A new place needs a recipe and no other code. On another tile of ETOPO, it also needs the hash of that tile.

- **The large sources are never in git.** The script keeps them in `~/.terra-imperii/sources` and checks the hash of each one. A new tile of ETOPO needs its hash in `sources.py`.
- **The same recipe gives the same bytes on each computer.** Use only plus, minus, times, divide and the square root. A sine, a power or packed data can differ. Do not pack the file: it is small.
- **The file has whole numbers only,** because the rules use nothing else. `RealMap.cs` reads it, and `build.py` writes it. Change both together, and raise the number of the format in both.
- **Look at the result:** `bun run capture <file.png> --map=<name> --view=768,768,900,0,80`. Compare it with `pictures/`: the coast, the river and the large hills must be easy to recognize.

## A recipe

All places are `[longitude, latitude]`. All lengths and heights of the game are metres.

| Key                              | Meaning                                                                                                        |
| -------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| `west`, `east`, `south`, `north` | The rectangle in degrees. North is up. For a square, `east - west` is `(north - south) / cos(latitude)`.       |
| `cells`                          | The cells of 2 m on each side. It must divide by 4.                                                            |
| `seed`                           | The small shapes, the forest and the first people come from it.                                                |
| `city`                           | The first village looks for flat ground near here, 40 to 120 m from the river.                                 |
| `quarry`                         | The ground with stone. Keep it 200 to 400 m from the city, on land and away from the river.                    |
| `lens`                           | Optional. It makes the ground around a place larger, `magnify` times in its middle, up to `radius`.            |
| `stretch`                        | Pairs of the real height and the height in the game. Between two pairs, it goes in a straight line.            |
| `river`                          | The course from the source, or from outside the map, into the sea. Between two places it takes the low ground. |
| `hills`                          | Hills that ETOPO is too coarse to show, or a landmark that must stand out. It is added to the ground.          |

- **A map has one river, and it must end in the sea.** The game has no lakes yet.
- **Keep the ground flat around the city.** Real hills are steep after the stretch, and a field needs a slope below about 20%.

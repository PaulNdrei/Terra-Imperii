# The animals with bones

- `HerdView` draws a herd, and `Life/Grazers.cs` says where each animal is. `Habit` in `src/Play/Life` chooses the acts, and each act is a movement of the file.
- The way over the ground moves the legs, and not the time. So a foot does not slide at any speed.
- `AnimalBody` leans the body on a slope and puts each foot on the land.
- `--animals=1` shows all movements beside the first village, and `--animals=Walk,Eat` shows some. `--animals-at=30,-12` puts them there, in metres from the first village. `--animals-kinds=Ewe,Ram,Lamb` shows other kinds, and `--animals-bare=1` cuts their wool.
- Birds, dolphins and fish have no bones: `Life/Shape.cs` builds them, and `--fliers=30,-12` shows a row of them.
- The models come from `art/animals`. Run `bun run animals` to make them again.

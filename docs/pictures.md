# Pictures of the game

Read this before you take a picture or do the motion check.

- Options of the game: `--seed=2`, `--map=latium` or `--map=naples` (a real place), `--time=19.5` (hour), `--season=0.6` (0 is spring, 0.75 is winter), `--day-length=20` (seconds), `--view=x,z,zoom,turn,tilt` (metres and degrees), `--people=1000` for people with no rules, `--quality=low` (or `medium`) for the picture, `--letters=VeryLarge` (or `Large`) for the interface, `--measure=5` for the speed, and `--fly=view;view` with `--seconds=20` for a camera trip. `play` needs `--` before them.
- For a picture of a city: `--scene=village` or `--scene=town`, `--citizens=100`, `--play-for=200` (seconds of the rules before the first frame), `--look=` as `--view=` but from the first village, `--language=es` and `--size=1280x720`. `--lead=first` or `--lead=third` starts in the body of a person.
- `bun run motion [trip]`: travels with the camera and finds things that flicker or jump. It writes a table and strips of ten pictures to `captures/motion/`. Open only the strips: the bar below turns orange after a jump, and a frame in the last picture shows the place. The trips are `wheel-town`, `wheel-forest`, `pan-far`, `pan-middle`, `pan-near`, `turn` (add `--building=hut` for one type), `walk-town` and `walk-forest`.
- For a menu or a selection, write a robot game with `shot name.png`. `src/Game/Play/Robot.cs` lists the steps.
- `bun run pr-picture <n> "<caption>" <picture> [--before=<picture>]` shows a picture in a pull request. The files go to the branch `captures`, one folder for each pull request. Never merge or delete that branch. When GitHub refuses it, commit the small pictures to your own branch in `captures-pr/`, push, link them by that commit, and delete them in the next commit.

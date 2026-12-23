# Terra Imperii

A calm city builder with the controls of a strategy game, set in the ancient world. `docs/product.md` says what the game must be and who decided each point. Read it before any decision about the game.

Use the `make-change` skill for every change. It takes a request to a published release with no human approval.

## Map

| Path             | Content                                                                                |
| ---------------- | -------------------------------------------------------------------------------------- |
| `src/Sim/`       | The rules of the game, in plain C#. No Godot. One folder for each feature.             |
| `src/Game/`      | The Godot project: it draws, plays sound and reads input. One folder for each feature. |
| `src/Play/`      | What the player does and reads, with no Godot: time, selection, orders and texts.      |
| `src/Updates/`   | The check, download and install of a new version. The game and the launcher use it.    |
| `src/Launcher/`  | The small program that starts the newest installed version.                            |
| `art/buildings/` | The scripts that make the models, for Blender.                                         |
| `art/music/`     | The synthesizer, the scores and the recipes of all music and sounds, in Python.        |
| `art/people/`    | The Blender scripts of the people, their tools and their animations.                   |
| `scripts/`       | The build tools and the checks, for Bun.                                               |
| `install/`       | The install scripts of the player.                                                     |
| `site/`          | The web page of the game, in plain HTML. It is the showcase of the large features.     |
| `test/unit/`     | The tests. The folders follow `src` and `scripts`.                                     |
| `docs/setup.md`  | How to prepare a computer or a cloud machine.                                          |

Each folder with its own rules has an `AGENTS.md`, and a `CLAUDE.md` with only the line `@AGENTS.md`. Read the one of the folder that you change. Do not load the others.

## Commands

- `bun run setup`: installs the exact versions of .NET, Godot and Blender. Add names to install only some.
- `bun run check`: every check and test. `bun run check fast` leaves out the tests.
- `bun run play`: opens the game. `bun run capture <file.png> [options]`: saves a picture of it.
- `bun run showcase [name]`: makes the pictures and videos of the web page and the README again, from `scripts/lib/showcase-list.ts`. Open `captures/showcase/sheet.jpg` and look at each one. Then `bun run showcase --publish` opens a pull request.
- `bun run site-media`: downloads the videos of the page. They are in the release `web-media`, not in git. `--upload` adds the new ones.
- `bun run benchmark` takes the fixed camera trip and prints its speed as JSON. `--movie=trip.mp4` saves the trip as a video instead. No merge needs it.
- Options of the game: `--seed=2`, `--time=19.5` (hour), `--season=0.6` (0 is spring, 0.75 is winter), `--day-length=20` (seconds), `--view=x,z,zoom,turn,tilt` (metres and degrees), `--people=1000` for people with no rules (`--parade=1` puts them in rows), `--measure=5` for the speed, and `--fly=view;view` with `--seconds=20` for a camera trip. `play` needs `--` before them.
- For a picture of a city: `--scene=village` or `--scene=town`, `--citizens=100`, `--play-for=200` (seconds of the rules before the first frame), `--look=` as `--view=` but from the first village, `--language=es` and `--size=1280x720`. `--lead=first` or `--lead=third` starts in the body of a person.
- `bun run play-test [name]`: a robot plays each game of `test/play/` with real mouse and key events. It needs a screen, so `check` leaves it out. Run it after a change of the controls or the panels.
- `bun run motion [trip]`: travels with the camera and finds things that flicker or jump. It writes a table and strips of ten pictures to `captures/motion/`. Open only the strips: the bar below turns orange after a jump, and a frame in the last picture shows the place. The trips are `wheel-town`, `wheel-forest`, `pan-far`, `pan-middle`, `pan-near`, `turn` (add `--building=hut` for one type), `walk-town` and `walk-forest`.
- `bun run models [name]`: builds the models from `art/`.
- `bun run music [name]`: builds all music and sounds, or one, from `art/music/`.
- `bun run people`: makes the people, their tools and their animations again.
- `bun run build`, then `bun run smoke-install`: export, install, update and start.

Use `bun run dotnet`, `bun run godot` and `bun run blender`. They run our own versions.

## Rules

- **Test first.** Write a test that fails, then the code that passes it. Test behavior, and keep each test fast. Do not test the same thing twice.
- **Put a rule of play in `src/Sim`,** never in `src/Game`. Then a test can prove it with no screen.
- **Everything that we make has its source here:** the scripts of the models, the scores of the music and the synthesizer. Commit the source and the result together.
- **Never open a window in front of the person.** `capture`, `motion`, `play-test` and `bun run godot` hide theirs, so never run `play` and never set `TERRA_SHOW`. Start an installed game as `<tools>/out-of-sight/OutOfSight.exe <install>/versions/<version>/TerraImperiiGame.exe`, not by its launcher: the game ends with the launcher.
- **Look at each visual change.** Take a capture and open it. A passed test does not show if a scene looks good. Then run `bun run motion`, because a flicker or a jump shows only in motion.
- **Keep the web page in `site/` true.** A large feature, or a change of something that the page shows, updates it in the same PR.
- **Name the origin of each decision** in the issue: the person or an agent.
- **Free material only:** CC0, or a license that allows a paid game. Add the credit to `docs/credits.md`.

## Writing style

Write short sentences with simple words. Use the active voice. Give one instruction in each sentence. Explain a term at its first use. Do not use em dashes. Comments say why, not what.

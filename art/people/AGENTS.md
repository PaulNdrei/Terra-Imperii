# The people

- `kit/` holds the skeleton, the poses and the skin. `bodies/` holds the six people, their clothes and their tools. `moves/` holds the animations.
- `bun run people` writes `src/Game/People/Models/people.glb` and `tools.glb`. Commit the source and the files together.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/people/preview.py -- move Chop Hoe --side=40 --who=Woman`. Other views: `people`, `faces` and `levels`. The pictures go to `captures/`.
- `preview.py move` also prints how far a foot slides and how far a hand is from its place. Keep both under 2 cm.
- **Axes:** in a script, a person looks to -y, the left hand is at +x and z is up. In Godot, the person looks to +Z.
- **A new animation:** move the body, put the feet on the ground, then let the tool lead. `hold` closes a hand around the handle. A key with `"hit"` arrives at full speed and stops at once.
- **The library:** `clips/library.npz` holds the clips that `extract.py` took from the free library. The source files stay outside of the repository.
- **A new animation, tool or option** also needs its name in `src/Game/People` (`Move`, `Tool`, `Load` or `Wear`). A test compares them.
- **Colors:** the first UV of a point holds the slot of its color (0 fixed, 1 skin, 2 hair, 3 cloth, 4 border) and the number of its option (0 for everybody).

# The people

- `kit/` holds the skeleton, the poses and the skin. `bodies/` holds the six people, their clothes and their tools. `moves/` holds the animations.
- `bun run people` writes `people.glb`, `tools.glb`, `egypt.glb`, `greece.glb` and `carthage.glb` in `src/Game/People/Models/`. Commit the source and the files together.
- **Other peoples:** `bodies/peoples/` holds the clothes of Egypt, Greece and Carthage, one file for each. Each people has its own six bodies in its own model file, because the graphics card also reads the hidden options of a mesh. `bun run people egypt` writes only that one, in some seconds. A new people is one more file there, its name in `PEOPLES`, a value of `Clothes` with its two cases in `Looks.cs`, and a `Wardrobe` in the game.
- **New clothes** follow the Roman body (`garments.outline`), so armor fits over them. Cloth over other cloth needs the same rows and the same weights, or the lower one comes through in a squat. In a robe to the ankles, the leg begins below the knee.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/people/preview.py -- move Chop Hoe --side=40 --who=Woman`. Other views: `hands`, `face`, `people`, `faces`, `levels`, `armor`, `armor-levels`, `weapons` and `groups` (all peoples together). Add `--looks=egypt` for another people. The pictures go to `captures/`.
- `preview.py move` also prints how far a foot slides and how far a hand is from its place. Keep both under 2 cm.
- **Hands and faces of near** are in `bodies/hands.py` and `bodies/face.py`. Only level 0 has them, and the other levels keep the simple forms. `preview.py hands` and `preview.py face Man Woman` show them from very near. The eyes have the slot `EYE`, so that the shader can close them when a person blinks.
- **Axes:** in a script, a person looks to -y, the left hand is at +x and z is up. In Godot, the person looks to +Z.
- **A new animation:** move the body, put the feet on the ground, then let the tool lead. `hold` closes a hand around the handle. A key with `"hit"` arrives at full speed and stops at once.
- **The ways of people:** each row of `moves/gait.py` (walk, run) and `moves/stand.py` (stand, talk, sit) is the way of one kind of person. `src/Game/People/Manners.cs` says who uses which row. A new walk is one row there and one in that table. The build makes its versions with a load and with a long tool.
- **Feet close together** make the leg come through a long dress. Look at a new walk of a woman in the clothes of each people.
- **Combat:** `moves/combat/stance.py` holds the stance. A movement gives keys only for the parts that it changes, and the others stay as in the stance. The shield, the fall and the bow are chains: each clip goes on from the one before. `test/unit/people` measures each one: feet, hands, a blade in the body or in the shield, and a bone that turns over between two poses. An elbow that points along its arm causes that last fault.
- **The times of an attack** are in `moves/combat/attacks.py`, `bow.py` and `steps.py` (the dodge), and in `src/Sim/Combat/AttackTimes.cs`. Change both.
- **Armor** is a mesh of its own (`bodies/armor.py`), because the bodies are near their limit of triangles.
- **The library:** `clips/library.npz` holds the clips that `extract.py` took from the free library. The source files stay outside of the repository.
- **A new animation, tool or option** also needs its name in `src/Game/People` (`Move`, `Tool`, `LeftHand`, `Load` or `Wear`). A test compares them.
- **Colors:** the first UV of a point holds the slot of its color (0 fixed, 1 skin, 2 hair, 3 cloth, 4 border) and the number of its option (0 for everybody).

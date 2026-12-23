# Plan: the farm, the workshops, the homes and the weather get their sound

Issue #52. The person decided that the world, the buildings and the units have sound, and that agents make it with code.

## What the code says about each row

- **All one-shot work is silent** except axe, pick and hammer. `PeopleView` plays a sound only for these three.
- **Steps are silent too.** `Sound.Footstep` has files, but no code plays it. So this work also connects it.
- The motions of the farm, the mill, the bakery and the well run on a clock of the crowd that `PeopleView` does not know. To hear the cut when it is seen, `Swing` must know their length too.

## Parts

1. **`art/music/synth/`**: `craft.py` (work and goods), `ground.py` (steps, hooves, wall, wind) and `voices.py` (fire, murmur, crowd, baby). `recipes.py` lists them.
2. **`src/Play/Hearing/`**, with no Godot, so tests prove it: the limit of voices, the moment of a sound in a motion, the ground under a step, the places of a town that sound, and the loudness from far.
3. **`src/Game/Audio`, `src/Game/Life`**: the names of the sounds, the sound of each `Deed`, and one voice for each kind of place that moves to the nearest one.

## Open points, and the choice of an agent

| Point                            | Choice                                                            | Why                                                             |
| -------------------------------- | ----------------------------------------------------------------- | --------------------------------------------------------------- |
| Do loops count in the 24 sounds? | Yes. A loop never loses its place.                                | A river that stops for a hammer is worse than a missing hammer. |
| Fast play                        | At speed N, a person plays each Nth hit.                          | The issue: fewer hits, never faster ones.                       |
| Wooden floors                    | Only the store has boards. Temple and brick house sound as stone. | The models in `art/buildings`.                                  |
| Rabbits                          | No sound.                                                         | They are too light to hear.                                     |
| Eat, sleep, wait                 | In the list of silent deeds.                                      | The murmur and the fire of the home cover them.                 |

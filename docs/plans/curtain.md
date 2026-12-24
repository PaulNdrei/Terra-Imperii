# Plan: a curtain leads from one city to another (#328)

## How it works

1. `src/Play/Loading` has the thinking, with tests: a list of small steps (`Step`), the runner that stops when the
   time of a picture is over (`StepRun`), the bar that learns and never goes back (`LoadingBar`), and the choice of a tip.
2. `src/Game/Shell/Passage` lives outside of the scene. It holds the curtain and the way: the curtain comes in, the
   world opens in a task, the old scene goes away in pieces, the new one is built in steps, it warms up, the curtain leaves.
3. `Main`, `LandView` and `GameView` give their work as `IEnumerable<WorkStep>`. A picture, a robot, a measure and a video
   run the same list at once, with no curtain. So there is one way to build a city.
4. Heavy work without the scene (rules, meshes, pictures, models) runs in tasks. The rest is cut into pieces.
5. The clock of the rules is held until the curtain opens. A shared city is not held, because the others wait for it.
6. `GameAudio` moves out of the scene. The sounds of the world fade with the curtain, and the music goes on.

## Gaps and decisions (all by an agent)

- **The old city stays until the new world is there.** Only the plain data of two cities is in the memory at one time, and a
  bad save needs no repair: the curtain opens again over the same menu.
- **The save of the old city** no longer stops the picture: the curtain waits for it.
- **The map** comes from the same drawing as the page of a new game. A map to explore stays covered.
- **The first start** has the curtain already closed, and the splash of the engine has its color.

## Measure

`--film=folder` writes the true time of each picture, also over a change of the scene.

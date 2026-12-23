# The Godot project

- This project reads the world and sends orders to it. It never changes the world in another way.
- Build scenes in C#. A `.tscn` file holds only what the engine needs, because agents merge code better than scenes.
- Physics is only visual. The rules never read it.
- **The target is 30 FPS on Intel Arc integrated graphics.** Draw many equal things with `MultiMesh`. A crowd uses animation in the shader, not one skeleton for each person.
- A vertex color needs `VertexColorIsSrgb = true`. Without it, the colors look pale.
- Godot can end with code 0 after an error. Read its output.
- `override.cfg` beside the exported program changes the settings. The install test uses it to act as another version.
- `Play/PlayState.cs` holds one method for each thing that a player can do. A key and a button call the same method.
- `Play/PeopleView.cs` gives the crowd a new place for each picture, not for each tick. `GameClock` already smooths the ticks, also the slow ones. So the crowd is never one tick late here, and a sound needs no delay.
- **A body that the player leads is before the rules.** `Terra.Play.Direct.Puppet` moves it on the screen at once and sends a `Stride` to the same place. Both use `Stride.Slide`, so a new kind of wall belongs there.
- An event of the mouse goes to the panels first. A new panel must let the mouse through where it is empty (`Style.Quiet`).
- **Roads use a shader and not `road-paved` or `road-dirt`.** The rules build a road cell by cell (2 m), in any shape and with crossings. The paved model is 4.4 m wide, so it would cover ground where a house can stand, and both models need a smooth curve.
- An empty Godot window of 2560x1600 already takes about 850 MB on Intel Arc, so compare `MEMORY` of `--measure` with that. `made=` shows the work for the memory cleaning of .NET.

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
- An event of the mouse goes to the panels first. A new panel must let the mouse through where it is empty (`Style.Quiet`).

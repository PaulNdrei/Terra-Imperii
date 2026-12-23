# The Godot project

- This project reads the world and sends orders to it. It never changes the world in another way.
- Build scenes in C#. A `.tscn` file holds only what the engine needs, because agents merge code better than scenes.
- Physics is only visual. The rules never read it.
- **The target is 30 FPS on Intel Arc integrated graphics.** Draw many equal things with `MultiMesh`. A crowd uses animation in the shader, not one skeleton for each person.
- A vertex color needs `VertexColorIsSrgb = true`. Without it, the colors look pale.
- Godot can end with code 0 after an error. Read its output.
- `override.cfg` beside the exported program changes the settings. The install test uses it to act as another version.
- **Light and seasons:** `DayLight` gives the time to all shaders as `global uniform` values. A new shader of the world includes `World/air.gdshaderinc`. It sets `FOG = air_at(...)`, which has the haze and the mist, and it adds `lamp_light(...)` for the lamps at night, or `lamp_on(...)` on a wall, a roof or a person. No lamp is a real light. `World/seasons.gdshaderinc` has `snow(...)` and `autumn()`.
- **Late materials:** a material that first shows in the middle of a game stops the picture for a moment. Show it once in the first frames (`DayLight.WarmFrames`).
- **Pictures of the light:** `--time=19.5` and `--season=0.6` stop the clock. `--life=now` brings the animals near and soon. `--moment=416,8,392` shows a moment at a place.
- **Each game is a new scene.** `Session.Go` changes from one city to another one. So a `static` field must not keep a thing of the city.
- With any option except `--language` and `--saves`, the game skips the start menu and saves nothing by itself. `--menu=1` shows the menu, `--saves=folder` uses other saves, and `--save-every=5` saves each 5 seconds.
- `Play/PlayState.cs` holds one method for each thing that a player can do. A key and a button call the same method.
- `Play/PeopleView.cs` gives the crowd a new place for each picture, not for each tick. `GameClock` already smooths the ticks, also the slow ones. So the crowd is never one tick late here, and a sound needs no delay.
- **A body that the player leads is before the rules.** `Terra.Play.Direct.Puppet` moves it on the screen at once and sends a `Stride` to the same place. Both use `Stride.Slide`, so a new kind of wall belongs there.
- An event of the mouse goes to the panels first. A new panel must let the mouse through where it is empty (`Style.Quiet`).
- **Roads use a shader and not `road-paved` or `road-dirt`.** The rules build a road cell by cell (2 m), in any shape and with crossings. The paved model is 4.4 m wide, so it would cover ground where a house can stand, and both models need a smooth curve.
- An empty Godot window of 2560x1600 already takes about 850 MB on Intel Arc, so compare `MEMORY` of `--measure` with that. `made=` shows the work for the memory cleaning of .NET.

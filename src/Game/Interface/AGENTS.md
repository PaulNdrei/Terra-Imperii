# The panels

Read `docs/look.md` first. The thinking and the texts of a panel are in `src/Play`.

- **Never choose a color, a font or a box here.** Take them from `Style.cs`.
- **`MarblePlate` is the ground of each panel:** marble with a bronze border. Large panels also have the band with the meander. `StoneButton` and `SlotButton` are the buttons. `MenuLayer.Page` (in `Saves`) makes a page of a menu.
- **Open and close a plate with `IsOpen`,** not with `Visible`. It fades for a moment, and a plate that closes takes no click. Ask `IsOpen` too. A menu has the same property. `Fade` does it for other parts.
- **Words over the world** (a message, the pause, the keys of a led body) stand on a `WordStrip`. An outline alone is hard to read over grass. `GoTo` glides out of the way of a panel, and `WordPlace` in `src/Play/Panels` finds the place.
- **Keep the ends of a plate free:** nails need a margin of 11 or more, and `MarblePlate` leaves them out below that. `PartLine` is the line between two parts.
- **Letters:** the title font in 19 or more, texts in 14 or 15 with `Ink`, less important ones with `SoftInk`, and never under 13. Green, amber and red come from `Style.Of(level)`, and only for a state.
- **Quiet first.** Show what the player needs now. Details go in a tip, which appears under the mouse. A panel never hides the middle of the screen during play.
- **Each button** has a picture, its key and a tip, and it says why it is not possible.
- **Let the mouse through** where a panel is empty (`Style.Quiet`). Else the player cannot click the world behind it.
- **Large letters leave little room:** 1066x600 units, in Spanish too. `--letters=VeryLarge` at 1600x900 shows it. The top bar and the buttons of a selection then use two rows.
- **Look at it** at 1280x720 and at a large size, in both languages, because Spanish is longer. For a menu or a selection, write a robot game with `shot name.png` (`Play/Robot.cs` lists the steps), and open the picture.
- **Nothing here may write a file of the player** in a capture or a robot game. Ask `Session.IsForPlayer`.

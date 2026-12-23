# Plan: keys, sound and letters (#88)

**Why:** a player whose hand, ears or eyes differ from ours must feel at home in the first minute too.

## Decisions

All are decisions of an agent, except the two that the issue names.

- **One table:** `src/Play/Keys/KeyActions.cs`. An action has a name, a group, the situations where it works and its default key. The buildings of the menu and the commands come into it from their own enums, so a new one cannot be forgotten.
- **Situations, not a flat list.** `R` gives work to a person, shows the workers of a building and turns a plan. Two actions collide only when both can work at the same moment.
- **A swap moves everything that must move.** When the old key of one action would collide after the swap, its partners go with it. The question names them all.
- **A key is a place on the keyboard,** with the name of Godot. The signs `+`, `-` and `.` stay signs.
- **Fixed:** Esc, the arrows and 1 to 9 for the groups. Shift, Ctrl and Alt only go with another key.
- **The file keeps only the changed keys.** A bad value, or a collision, gives the default of that action.
- **Texts name an action,** such as `[Build]`, and `Texts` puts the key there. So no text can show an old key.
- **Letters:** the scale of the whole interface. A size shows only when the window leaves enough room for all panels. This limit is measured in Spanish.
- **A page that is too high for the window becomes smaller,** so no button leaves the screen.
- **Restart in a robot game:** a line `restart` in the script. `play-test` starts the game again with the same settings file.

## Steps

1. Table, swap, file and texts, with tests.
2. All places read the table.
3. The page of the keys.
4. The page of the sound.
5. The page of the letters, and the panels at 1280x720 in Spanish.
6. The robot game, pictures, docs and the web page.

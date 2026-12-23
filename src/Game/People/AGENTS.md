# The crowd

- The crowd knows nothing about the rules. It moves each person from the last `Crowd.Show` to the newest one.
- In a game, `Play/PeopleView.cs` calls `Show` for each picture, so nothing is late. Only `PeopleDemo` without a parade calls it at each tick.
- A tool hits at each whole number of `Progress`. The other clips begin at their most clear moment.
- **A fighter:** `Gear` draws the armor and the thing in the left hand. The armor is a second mesh with the row of its person, so it costs nothing for the others. `PersonView.Tool` and `PersonView.Left` choose the arms (`CutRight` or `CutRightSpear`).
- `--people=270 --parade=fight` shows each movement of combat. `--parade=CutRight,Fall` shows only some, and `--eyes=1` shows them from the eyes of the first person. Each row has 10 people.
- The models come from `art/people`. Run `bun run people` to make them again.

# The crowd

- The crowd knows nothing about the rules. It moves each person from the last `Crowd.Show` to the newest one.
- In a game, `Play/PeopleView.cs` calls `Show` for each picture, so nothing is late. Only `PeopleDemo` calls it at each tick.
- A tool hits at each whole number of `Progress`. The other clips begin at their most clear moment.
- The models come from `art/people`. Run `bun run people` to make them again.

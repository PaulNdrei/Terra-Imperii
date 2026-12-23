# The crowd

- `Crowd.Show` gets the people at each tick of the rules. The crowd knows nothing about the rules.
- **The crowd draws one tick behind the rules.** It moves each person from the tick before to the newest one. So a sound or an effect must wait one tick (0.1 s) to be at the same moment as the picture.
- A tool hits at each whole number of `Progress`. The other clips begin at their most clear moment.
- The models come from `art/people`. Run `bun run people` to make them again.

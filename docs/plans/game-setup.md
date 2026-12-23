# Plan: a page to set up a game (#166)

1. **`GameChoices` in `src/Sim`:** one record with the land, its number, the own people and the neighbor. It is the only way to begin a game. The land keeps it as a component, so each save has it. The header of a save names the land and the people, so the list shows them without opening the world.
2. **`Terra.Play.Setup`:** the list of choices. One choice is one row: its options and how it fills the record. The settings keep the last ones.
3. **The page in `src/Game/Saves`:** the lands at the left, the large map with each start place in the middle, one row for each city at the right, "More" for the number of the land.
4. **"Play together" uses the same page.**

## Open decisions, taken by an agent

- **The number of a new land is not remembered.** The kind of land is. Else each new game would be the same land again.
- **"Surprise me" appears only when there are two or more civilizations.** The record keeps the result. The number of a new land decides it. A real place has no number, so there it is luck.
- **A real place can have a number too:** it is only the luck of the people. Zero is the luck of the place itself.
- **No choice of the color, the player, the difficulty, the season and the first goods:** no rule carries them today.
- **`GameChoices` has one neighbor.** #167 makes a list of it, with a step of the saves.

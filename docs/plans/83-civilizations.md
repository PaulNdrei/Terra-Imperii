# Plan: a city can belong to another civilization (#83)

## The wish

Ten civilizations wait. Each one must need only data, art and texts, so that many agents can make them at the same time, and a player must never meet a half finished one.

## The parts

1. **Rules** (`src/Sim/Civilizations`): the list of civilizations, a component that says whose city it is, and the size of the sites that differ.
2. **What a player sees and reads** (`src/Play/Civilizations`): one definition for each civilization. Rome moves into it first.
3. **Gaps:** a function that names what a civilization lacks. A test keeps the list. A civilization with gaps is not offered.
4. **The screen:** models, people, texts, music, horn, colors and frame come from the definition.
5. **Egypt** as the proof: houses, music and names.
6. **The checklist** in `docs/civilizations/README.md`.

## Decisions of an agent

- **The component is on the entity of the land.** An own entity would shift the number of each person, and then names and choices of Rome would change.
- **A building knows its builders by a field,** and not by a component. The size of its site depends on them, and most rules know only the building. A Roman building has the same text as before, so the hash of the state does not change.
- **A city with no component is Roman.** So old saves need only the new field.
- **A thing that is code and not data** (a frame, a horn, a set of clothes) is a name in the definition. Empty means a gap, and the screen shows the Roman one.
- **The names of buildings** can differ: a text with the end `@Egypt` wins in an Egyptian city.
- **The villa does the work of the brick house,** as this issue says. The handbook compares it with a domus, which the rules do not have.

## Gaps that stay open

- **The choice in the menu** waits for the merge of #86, as the issue says. The list of offered civilizations is ready for it.
- **The neighbor** (#10) does not exist in `main` yet.

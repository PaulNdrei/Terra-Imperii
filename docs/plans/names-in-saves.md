# A new name needs no number in the saves

Issue #152. Each new building, good or people costs a format number and two binary files, and all agents fight for the same number.

## The idea

The file has a checksum. So an unknown name in a whole file of the newest format means that a newer game wrote it. Format 9 is an empty step: it tells this to the old releases, which know only the number. After it, only a change with work takes a number.

## Gaps and decisions (all by an agent)

- **When is a name unknown?** When any kind in the file has a value that the rules do not have, also when the city does not use it. A notice keeps a piece of knowledge as a plain number, so a file that opens "almost" could stop the game later.
- **A field that is missing** also means "newer": a later game took it away without a step.
- **A file of an older format** with an unknown name is "damaged", as today. A newer game cannot have written it.
- **What finds a forgotten step?** The binary file of a format cannot grow, so it does not know the names that come later. A text file, `format-9-names.txt`, lists all names. The tests add a new name to it, and refuse a new field, a lost name or another form. Text of two branches joins well.

## Steps

1. Tests that fail: an unknown building, record and form say "newer", an old format says "damaged".
2. The check in `SavedWorld`, and the answer in `SaveFile`.
3. The list of names and its tests.
4. `src/Sim/AGENTS.md` and `docs/architecture.md`.

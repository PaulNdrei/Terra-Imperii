# Plan: the first Greek buildings (#103)

**The wish:** a second and a third civilization that nobody confuses with Rome. Greece is the hardest test, because it also has tiles and columns. So the plan of each building makes the difference: rooms around an open court, roofs that fall inward, blank walls to the street, and columns only around public buildings.

## Models

`greece/house`, `greece/porch-house`, `greece/store`, `greece/bakery`, `greece/oil-press`, `greece/pottery`, `greece/stoa`, `greece/temple`.

## Decisions

- **Roof:** broad flat tiles with narrow pointed covers, not the round Roman ones. Few triangles, and another look from far.
- **Walls:** bare mud brick over a base of limestone. Paint only inside, and on public buildings.
- **Limits:** `house` and `stoa` keep the small limit of the hut and the market stalls. The others keep the large one.
- **Upper floor** of the porch house belongs to `Roof`, so the open view shows the rooms.

## Gaps

1. Is there a source for a bakery and a potter at this time?
2. How does a stoa of 80 m fit in 22 m, and a temple of 6 x 13 columns?
3. Which places of work does a building without a Roman equal need (oil press, potter)?

## Steps

1. Shared pieces, palette, `build.py`, `preview.py`, tests that fail.
2. The eight buildings, one after the other, each with pictures.
3. Street, `AGENTS.md`, sources in the handbook, review, PR.

# Plan: the first Celtic buildings (#104)

**The wish:** civilizations that feel very different from each other. So the outline does the work: steep straw roofs that come down almost to a person, oak, woven branches and bright paint, with no straight street.

## Models

`celts/house`, `celts/hall`, `celts/granary`, `celts/smithy`, `celts/salt-works`, `celts/weaver`, `celts/well`, `celts/sanctuary`.

## Decisions (by an agent)

- **The weaver's hut stays.** Source: 36 loom weights in their place in a sunken weaving hut at Virje-Sušine, La Tène C, with a loom about 2.6 m wide (EXARC Journal 2018/2). It lies in Croatia, not in Gaul.
- **The well stays.** Source: the well of a farm at Saint-Denis, about 150 BC: oak planks, four corner posts, a stone ring on top (Gallia, halshs-02530480).
- **No model goes under the ground,** because the game stands on it. A bank of earth shows the sunken hut, the pit and the ditch.
- **Limits:** `house` and `well` keep the small limit, as in Rome. The others keep the large one.
- **Nearest Roman things for the markers:** hut, domus, store, workshop, workshop, workshop, well, temple.

## Steps

1. Shared pieces, palette, `build.py`, `preview.py`, tests that fail.
2. The eight buildings, each with pictures, improved at least twice.
3. Street, `AGENTS.md`, sources in the handbook, review, PR.

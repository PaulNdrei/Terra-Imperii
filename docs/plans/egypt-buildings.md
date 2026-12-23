# Plan: the first eight Egyptian buildings (#56)

**Why:** the person wants a world with many civilizations, each with its own look. This set proves that a second one fits into the same tools. It waits for the day when Egypt becomes playable.

## Decisions [A]

- **Names and folders:** a model of Egypt has the name `egypt/<building>`. The script is `art/buildings/egypt/<building>.py`, and the file is `src/Game/Buildings/Models/egypt/<building>.glb`. So one name works in all tools, and no name meets a Roman one.
- **A builder of its own:** `art/buildings/egypt/build.py`. A change of the Roman `build.py` or of `kit/` makes all Roman models old, and other agents work on them now.
- **The mark** of an Egyptian file covers its script, `egypt/build.py`, `egypt/shared/` and `kit/`.
- **The eight:** house, court-house, granary, bakery, well, papyrus-workshop, market, temple.
- **The form:** walls that lean, round corners, flat roofs with a life of their own, small high windows with bars, open courts, shade from mats and palm leaves.
- **The roof:** `Roof` holds the ceiling, the parapet and all things on them. The stair outside belongs to `Body`.
- **The silos:** their domes are the `Roof`, so the open view shows the grain.
- **The fire:** the two homes have a `Flame`.

## Steps

1. Teach `scripts/lib/models.ts` and the tests about a set in a folder.
2. The shared pieces and the palette.
3. The eight scripts. Render each one from all sides, and improve it at least twice.
4. The street, the review, the pull request.

# A civilization is its own files (#154)

## Why

Many agents will add peoples at the same time. Today each one changes the same files, so their pull requests collide.

## What changes

1. **Places are markers in the model.** `Bed1`, `Mat1`, `Seat1`, `Smoke`, `StockGrain_6x3x2_each3`, `SiteWood` and `Corner1`. `StockPlaces.cs`, `HomePlaces.cs` and `Fitted` in `BuildingModel.cs` keep no name of a model.
2. **The words of a people** go to `src/Play/Words/<language>/<people>.json`. `Texts.Load` joins them.
3. **The horn** is a name in the definition. Its two sounds are `<horn>-good-news` and `<horn>-warning`.

## Gaps and decisions (of an agent)

- **How does a marker say the form of a stack?** In its name. `kit/` can then stay as it is. A change there makes all 58 models old, also those that others work on now.
- **Which space?** The space of the model, as for all markers. So a place follows the model when its size changes.
- **On the land or on a floor?** A marker at height zero is on the land.
- **The height of a bed.** The marker `Bed` rises from the floor to the top of the mattress. Then no list of heights is necessary.
- **The words keep the end `@Egypt`.** A search finds the same key in each file, and a new word, such as the name of the people, needs no exception.
- **`Fitted` also lists models by name.** The issue does not name it, but a new people would change it. Two corners of the site in the model do the same work.
- **A test for each part:** all places of all models can be read, each person of a home has a bed or a mat, and each horn has its sounds.
- **No change of the picture:** a program compares each place with `main`.

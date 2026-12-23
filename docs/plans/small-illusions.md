# Issue 126: small things that break the illusion

The person wants a world where everything makes physical sense, with no jumps, also in motion. These are the faults, their causes and the plan.

1. **Animals** (`src/Game/Life/Grazers.cs`): each animal takes a random place with no look at the others or at the trees. Put the choice of a place in `src/Play/Life`, with no Godot, so a test proves it. An animal also walks around a trunk and another animal.
2. **Closed eyes** (`people.gdshaderinc`): the shader paints the whole eye brown, so it looks like a dark, open eye. The model gets a real eyelid with lashes, and only a sleeper shows it.
3. **The bowl** (`art/buildings/hut.py`): the basket stands where a head lies. A test measures the space of each sleeper in each home against the model.
4. **The stages** (`BuildingView`): the new part rises from the ground, and then the old part goes from the top down. The same for a demolition, and for a site that goes away.
5. **The builders** (`PeopleView`): the picture moves them in a straight line to their place, through the site. They must go around the walls.

## Decisions of the agent

- The change of a stage has a fixed time and does not follow the progress. A site can wait for minutes, and half of a stage would then show two piles in one place.

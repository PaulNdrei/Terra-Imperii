# What each city sees (#161)

All decisions here are of an agent, except the two choices of the person: a known map or a map to explore, and fog of war or absolute vision.

## Decisions

- **Two values of the game** (`Vision`), on the entity of the land. No component means a known map with absolute vision. So old saves, and new games until #162 and #163, stay exactly as they are, with the same state hash.
- **One grid for each viewer** (`SightMap`): squares of 8 m, in parts that copies share. The component is on the entity of the viewer: the land for the first city, the city for a neighbor, and the person for a traveller. #23 can give one to each citizen.
- **One question** (`Sights.Of`): a place or a thing, for a viewer. Land with its trees and rocks, and buildings, can be remembered. People, animals and goods are only seen.
- **A known map** shows the land, not the buildings of others. Else the fog would hide nothing that counts.
- **Eyes:** a person 64 m, in a forest 24 m, on a hill up to 128 m. A ready building 48 m, and more on a hill. Half of it at night. A road and a site have no eyes.
- **Travellers** (a person with a `Journey`) keep what they see, and the city learns it when the journey ends.
- **A messenger of another city** tells where that city lives: the land around its store.
- **Orders:** `Refusal.NotSeen` for an unknown target, unknown ground of a building, and a gift to a city that we never met. A walk into the unknown is allowed.
- **Turns:** each viewer looks once in a second, each city in another tick.

## Not here

The picture (#162), the mind of the neighbor (#163), citizens who search (#23) and the page of the choices (#166).

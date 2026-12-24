# What the player sees (#162)

The wish: the world has places to discover, and the player never knows more than the people of the city. It must feel calm and beautiful, like an old map that somebody draws while the people walk.

## The way

**One gate, and not many questions.** All views, panels, sounds and the pointer read one world: `GameClock.Shown`. `Play/Sight/Veil` takes everything out of that copy that the city does not see. So no view can forget to ask. The rules, the saves and the network keep the whole world (`GameClock.Truth`).

- **People, goods and work of others:** only while somebody looks.
- **Buildings of others:** as they were at the last look (`Sights.Remembered`), with their field.
- **Trees and paths:** as they were at the last look, as long as the game is open. A save does not keep this memory, so an opened game begins with the trees of now.
- **With absolute vision, the gate does nothing.** The picture and its cost stay the same.

**One picture for all shaders.** `Play/Sight/SightPicture` paints the map of the city in two channels: how well a place is seen, and how well it is known. `Game/Land/SightView` gives it to `air.gdshaderinc`. It goes softly from one look to the next, as the paths do.

- **Remembered:** pale and quiet. Nothing alive.
- **Unknown:** paper under a soft mist. No tree, no water and no hill shows.

## Gaps

1. **The first choice of the page.** The person wants a known map with fog of war. They also said: a new game has absolute vision until the picture and the computer players (#163) follow the fog.
2. **The texts** for a neighbor that nobody met, and for old news.
3. **Things that go out of sight:** at once, or with a short fade.
4. **The menu, the benchmark and the pictures of the page.** Do they have fog?

## Steps

1. The gate and its tests.
2. The picture and the shaders.
3. The interface: the page of a new game, the pointer, "See their city", the notices.
4. The person who is led, and the shared city.
5. Pictures, a robot game, the documents and the web page.

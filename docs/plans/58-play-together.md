# Plan: play together in one city (#58)

## Why

The person wants to share the calm city with somebody in the same house. So it must be easy to find a game, nobody may lose the city because of another computer, and the design must allow internet play later.

## Shape

- `Sim/Orders/ITurns.cs`: what a clock asks before each tick. `GameClock` gets an optional one. With it, a pause and another speed do nothing.
- `src/Net` (knows only `Sim`): `Wire` (the way of the bytes: TCP, and memory for tests), `Messages` (the fixed format), `Host`, `Guest`, `Finder` (UDP).
- `src/Game/Net`: the pages of the menu, the names in play, and the link that lives longer than a scene.

## Rules of the lockstep

- When the host runs tick N, it closes the orders of tick N + 2 (200 ms) and sends them. Each computer gives them to the world directly before the tick.
- Each guest tells the last tick that it ran. The host waits when a guest is 1 second behind.
- A guest that loads the city does not stop the others. It runs faster until it is near.
- A hash of each tenth tick. The host keeps the last copies. After a difference, the guest gets the city of that tick again, writes both states to files, and goes on.

## Gaps and decisions (all by an agent, nobody could answer)

| Gap                                                     | Decision                                                                         |
| ------------------------------------------------------- | -------------------------------------------------------------------------------- |
| Two players lead one body                               | The first one wins. The host drops steps of another player for a led body.       |
| A guest leaves while leading                            | The host gives the body back.                                                    |
| A refused order                                         | Only the player who gave it hears the reason.                                    |
| Which city to host                                      | The last one, or a new one. An older one: load it first, then host the last one. |
| The host leaves                                         | The guest goes to the start menu, and a message says why.                        |
| The name of a player                                    | A Roman name that the player can change. Never the name of the computer account. |
| Another language or another game while playing together | Not possible until the player leaves.                                            |

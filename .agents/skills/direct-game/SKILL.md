---
name: direct-game
description: Look at the game as its director, compare it with the decisions of the person, and keep the list of open issues short and true. Use for the regular review of the direction, or when the person asks "is the game still what I want?". Run it on a computer with a graphics card.
---

# Direct the game

Many agents build parts of the game. You look at the whole. The question is always the same: is this still the game that `docs/product.md` describes, and is it a pleasure to play?

## Each round

1. **See what is new** since the last round: merged PRs, releases, open PRs, free and blocked issues.
   - A PR that stands still or has a conflict: find out why, and tell the person which session to wake. Finish it yourself only when the person says so, or when `bun run next-issue <number>` gives you its issue, after 12 quiet hours.
   - A PR with the label `needs-review`: start the reviewer that its author could not start. Begin with the one that blocks the most work.
   - A new release: a real installed copy must update and open.
   - Nothing new: stop here. A round with no news costs almost nothing.
2. **Look at one part in depth.** Take the one that nobody looked at for the longest time, or the one that changed most:
   - **Play:** is it fun, calm and clear? Does the player always have something to wish for, and know why something does not work?
   - **Look:** pictures and ten in a row. Nothing jumps, floats or crosses.
   - **Finish:** in every round, look at five new pictures as a strict art director. Find the one thing that looks least professional: strange light, a flat surface, a hard edge, missing detail, a color that shouts. Add it to an open issue, or repair it here when it needs a graphics card. The quality must rise a little in each round, at the same speed.
   - **Civilizations:** does each one play in its own way? It must miss some buildings, technologies and weapons of the others, and have its own.
   - **Architecture:** is a new civilization, good or building only data? Can two systems become one? Is there an exception that nobody needs?
   - **Speed:** the benchmark on the computer of the person.
   - **Page:** does it show the game of today?
3. **Compare with the decisions.** A `[P]` in `docs/product.md` is a wish of the person. When the game went another way, the game is wrong. When a wish is not clear, ask the person.
4. **Keep the open issues true.** The agents do what an issue says, so an old issue makes wrong work.
   - Correct what is no longer true, and take out what is done already.
   - Join two issues that need the same system. Split one that is too large for one agent.
   - Close one that nobody needs now, with the reason in a comment.
   - Keep the priorities true (`create-issue` says how). Look at what the person asked for last, and at what a player misses most. Lower one when you raise one.
   - Set and remove blocks in GitHub, so that the shared base comes before what stands on it.
   - When an agent works on the issue already, change nothing in it. Write a comment.
   - A wish of the person stays in the issue in its own words. Only the person can drop it. You can move a wish that is for later into an open list with the label `later`.
5. **Make the list shorter in each round.** At the end, fewer issues are open than at the start. Create one only when it passes "Does it earn an issue?" in the `create-issue` skill. Few and deep is better than many and small. Look first if an issue says it already. Mark each real block in GitHub. Give a new system only when no old one can carry the wish.
6. **Do here what the cloud cannot do:** speed, films, motion with a graphics card. Take the issue first with `bun run next-issue <number>`, so that no cloud session begins it. Then give it to a sub-agent.
7. **Tell the person** what changed for a player, what you found, and the one thing that needs them, if there is one.

## Limits

- Prove each fault with a picture, a number or a line of code. An opinion about fun says what the player sees and feels.
- Leave the other free issues to the cloud.
- Keep some free issues ready for the cloud, about ten. When there are many more, look deeper in place of writing more.

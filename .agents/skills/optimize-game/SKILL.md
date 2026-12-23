---
name: optimize-game
description: Make the game faster on this computer with the built-in benchmark, with no change to features or play. Use when the person asks to optimize or speed up the game. Run it only on a real computer with a graphics card.
---

# Optimize the game

The goal is 30 FPS on Intel Arc integrated graphics, and never under 15 FPS in the heaviest scene. The game must look and play the same.

1. **Check the machine.** Stop when it has no real graphics card, such as a cloud machine. Ask the person to close heavy programs and to connect the charger.
2. **Measure the start point.** Run the benchmark of the newest `main` three times, and use the middle result. Stop and say so when the benchmark does not exist yet.
3. **Find the largest cost** with numbers: drawing, rules, memory or loading. Do not guess.
4. **Change one thing.** Measure again in the same way. Keep the change only when the gain is larger than the difference between equal runs.
5. **Prove that nothing changed.** The tests pass, the state hash is the same, and the captures look the same.
6. **Repeat** until the goal is reached, or until two ideas in a row bring nothing.
7. **Publish** each gain that you kept with the `make-change` skill and a `perf:` commit. Give the numbers before and after, and the machine, in the PR.

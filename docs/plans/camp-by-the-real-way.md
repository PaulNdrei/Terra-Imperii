# Plan: a neighbor builds its wood camp where its people can carry the logs home

Issue #236. In 8 cities that a trace followed for 5 years, each pile older than two days came from a camp with a long way home. The way cost 1,000 to 2,000, and the straight line about 300. Each of these cities also had a forest with a way under 500.

1. `MayorSystem.Camp` counts the real way from the trees to the nearest store.
2. The place of the camp itself can still be on the other bank, so it needs the same look.
3. Measure 20 and 60 seeds. Then decide if `TaskBoard` must count the real way too.

## Gaps

- **What if the only forest is far?** A city without wood dies, so the first camp has no limit. Decide with the measurement if a second camp needs one.
- **Does `TaskBoard` need the real way?** It costs time in each tick. Decide with the measurement.

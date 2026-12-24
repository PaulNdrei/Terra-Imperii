# The words about the wood camps are true (#240)

The player trusts the advice. So each camp speaks about itself, and the camp and the notice agree.

## Gaps, and the answers of an agent

- **How does the screen know that one camp has no trees?** The search needs the ways of the rules, so it is too slow for a panel. `NoticeSystem` already does it each 10 seconds. It writes the answer on the camp, as a component with no fields. A list of ids in the notice would need a new form in the saves, and it can name a camp that is gone.
- **When does the game advise another camp?** Not while a camp with trees has free jobs. Then the notice says only that the first camp has no trees.
- **What does a full shelf do in summer?** The camps go on until the homes and the sites have their logs. In spring the full shelf still stops them: nobody asks for the logs of the winter yet, and fewer logs lie outside.
- **Trees that somebody cuts now count as logs for the camps.** So the notice about missing logs is quiet while they are enough.

## Steps

1. Tests for each case, then the marker of the camp and format 18 of the saves.
2. Tests for the full shelf, then `Supply.OfWood` and the notice.
3. 20 seeds for 5 years, on `main` and here.

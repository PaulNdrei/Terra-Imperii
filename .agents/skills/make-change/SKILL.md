---
name: make-change
description: Make any change to this repository, from a chat request or a GitHub issue - issue, branch, red-green TDD, sub-agent review and a merged PR, sized to the change. Use for every request to add, fix, change or remove code, docs or config, however small. With no input, pick the oldest open issue. Not for questions.
---

# Make a change

## Scope

Follow this skill for every change to this repository: code, tests, docs or config. This includes a request in the chat and a change of one word. Only the person can tell you to skip it.

## Size the work

- **A small change** touches one module and has no open decision, such as a text fix or a small bug. Skip steps 2 to 4. In step 6, start 1 review sub-agent. Skip step 7.
- **Any other change** follows every step.

Every change, small or not, gets an issue, its own branch, a failing test first when code changes, a commit, a PR and auto-merge.

## Push each step

A machine can stop at any moment: a limit, a crash, a closed session. **Only what you pushed is safe.**

- **Red, push, green, push.** Write one failing test, see it fail, commit and push. Write the code that passes it, commit and push. Then clean up, commit and push. When a step has no test, such as a model, a text or a picture, push it when it is a step that somebody can continue from.
- **Your branch may be red. `main` never is.** A push checks only the titles of the commits, so it takes a second. A draft PR runs only the search for secrets on GitHub.
- **Open the draft PR with your first push.** It must say what is done and what comes next. Correct this list when it changes, so that another agent can continue with no question.
- **Never keep more than about 20 minutes of work only on your machine.** Before a long command, before you start a sub-agent and before you wait, push first.
- **A sub-agent pushes too,** on the branch of the PR or on its own. Tell it.
- **Built files wait.** Push the script of a model, a sound or a picture at each step. Push the built file only when it is good, because each version stays in the repository for ever.
- **Never push a secret,** also not for one commit.

## Spend well

The person wants very good results more than a small bill. So save only where the result stays the same.

- **Opus decides, Sonnet writes.** Before you write a piece yourself, ask: could I say in some lines what is right, and does a test or a command prove it? Then start a sub-agent with Sonnet 5.6 for it. It is faster, and it keeps your own context for the hard parts.
  - **Sonnet:** code after a clear plan and a failing test, more tests of a known kind, a new row of data, texts in both languages, a rename, a move or a split of a file, a simple merge conflict, docs, pictures and long checks.
  - **Opus:** the plan, the rules of play, the architecture, saves and network, everything that somebody must judge with the eyes, a fault with no known cause, a conflict where two wishes meet, and the last review.
  - **Give it all that it needs:** the files, the result, the pattern to follow, the command that proves it, and what it must not touch. Then read its diff yourself.
  - **When its result is wrong two times,** do the piece with Opus. Never accept a weaker result because it was cheap.
  - **Do a very small piece yourself.** A brief that is longer than the change saves nothing.
- **Work in parallel only on pieces that touch different files.** When the pieces need each other, do them in order.
- **Give each parallel writer its own copy of the repository.** Use a fresh clone in a temporary folder. Remove it after the merge.
- **When you cannot start sub-agents,** do each review yourself as a separate step: read only the issue and the diff, as if another agent wrote it. For a change with rules, saves or a new look, this is not enough: add the label `needs-review` to the PR, and leave auto-merge off until another session answers.
- **A sub-agent has the permissions of its session.** It cannot ask the person. Give it no step that needs an approval.
- **Watch the plan usage** before each new agent, when the harness shows it. At 90%, start no new agent, finish and push the open work, and continue after the reset. Never use paid extra usage.

## Pick the issue

Take the issue before all other work, so that no other agent begins it too:

- **An issue number or link:** `bun run next-issue <number>`.
- **"The next issue", or no input:** `bun run next-issue`. It takes the most important free issue (the labels `priority: high`, `medium` and `low`), and it leaves out those that another agent has, that wait for another issue, or that the person wants later.
- **A request in the chat:** that request is the task. Find or create its issue with the `create-issue` skill. Then take it by its number.

The command needs only Bun and `gh`. It adds the label `auto-developing`, which means "an agent works on this now". Assign the person, and do both for the PR when you open it.

- **When it says no,** do not begin. Take the next one, or tell the person when none is free.
- **When you stop before the end** and nobody continues, run `bun run next-issue <number> --release`.
- `bun run next-issue --list` shows which issues are free, taken and blocked. An issue has no need of a look by the person before you take it.

## Join the work of others

Many agents work at the same time. Your change is ready only when it works together with theirs.

- **Merge `origin/main` into your branch often:** each few hours, before the review and when the PR has a conflict. Never rebase, and never force a push.
- **Before you solve a conflict, learn what the other side wanted.** Find its commit with `git log origin/main -- <file>`, and read its issue and PR. The result must do what both changes wanted.
- **Never take one side of a whole file,** and never delete a feature, a test or a sentence only to make a conflict or a red check go away. When the two wishes cannot both be true, `docs/product.md` decides. When it does not, keep what `main` does, and write the open point in the PR.
- **Do not solve these files by hand.** Make them again from the joined sources: models, sounds, `site/media.json` and lock files. A step of the saves gets the next free number.
- **Look for what git cannot see.** A merge with no conflict can still break: two features use the same key, two panels the same place, or a new list lacks the other new entry. Run the whole `bun run check` again, and try your feature and the one that you joined.
- **After a large conflict,** a sub-agent compares the result with both sides and looks for lost work.
- **Never lower the quality to merge:** no skipped test, no higher limit, no smaller feature. When you cannot finish well, leave the PR as a draft and write what is missing.

## Steps

0. **Create the issue branch.** Name it `<issue-number>-<short-name>`, such as `42-fix-login`. Create it from the default branch, and switch to it. When the session may push only to one named branch, use that branch.
1. **Understand the motivation.** Read `docs/product.md` and `AGENTS.md`. Find why the change is wanted and where it fits.
2. **Write a plan** in `docs/plans/<name>.md`. List each gap: a missing fact or an open decision. Push it as the first commit of the draft PR.
3. **Fill the gaps.** For each gap, start 2 sub-agents: 1 mid-tier and 1 top-tier. Each looks for an obvious answer: a rule in `AGENTS.md`, a decision in `docs/product.md`, a pattern in the code, or how the reference games of the product brief solve it. Write the decisions in the plan.
4. **Stop and ask the person** when a gap that changes what they get has no clear answer. Write the answer in the plan. When nobody can answer, such as in a cloud session, choose the most likely wish of the person, make it easy to change, and name it in the PR as a decision of an agent.
5. **Implement** with red-green TDD, and push each step. Follow the `write-commit` skill. Run the tests of your part after each step, and `bun run check` before the review. Run `bun run build` and `bun run smoke-install` when the export, the install or the updates changed.
6. **Review the work.** Start 3 sub-agents (2 mid-tier, 1 top-tier). Give them the diff and the issue, not your conclusions. Each looks for real errors, or for a clear mismatch with the issue, `docs/product.md`, the architecture or the rules. One of them judges the change as a player would meet it, and for a visual change it also does the motion check of step 9. Fix each finding that is valid.
   - **Physical sense:** the reviewer of a visual change also looks for things that float, sink into something or cross.
7. **Review again.** Start 2 new sub-agents (1 mid-tier, 1 top-tier). Give them the findings that you rejected, with your reasons. They raise a rejected finding again only with new evidence. Fix each finding that is valid.
8. **Prepare the PR.** Delete the plan file, if you wrote one. Write what changed, why, and the effects, with `Closes #N`. Run the whole `bun run check`: it must pass now. Add the `waiting-for-human-check` label. It only means that the person has not looked at it yet, so nothing waits for it. Mark the PR as ready for review. Only then GitHub runs all checks. After that, run `bun run check` before each push.
   - **Keep the web page true.** The page in `site/` is the showcase of the game. In the same PR, update it in two cases: the change is a large feature that a player would want to know about, or it changes something that the page shows (a text, a picture, the trailer). Give a large feature its own picture or short video, in English and Spanish. Delete `data-soon` when the feature is ready. Check the README too. After a change of the look of the game, and when the change is merged, run `bun run showcase` in a new copy of `main`, open `captures/showcase/sheet.jpg`, look at each picture, and run `bun run showcase --publish`. For a new feature, run `bun run showcase <name>` and `bun run site-media --upload` in its PR. Small changes stay out: say "no change of the page" in the PR.
9. **Show the change in the PR.** The person follows the game with these pictures, and a list of changes can use them later. Each PR that a player can see has them: a new thing, a changed look, a panel, a model.
   - **Take them:** `docs/pictures.md` says how. For a change, take the same view on `main` and on your branch. Open both and judge them: the result must look better, not only different.
   - **Put them in the PR:** `bun run pr-picture <n> "<caption>" <new picture> --before=<old picture>`. A new thing has no `--before`. Call it once for each picture. It writes the gallery into the description. Use 2 to 6 pictures: the whole thing first, then a detail, and the panel when there is one. The caption says what to look at.
   - **When the change is a movement,** give a short video in place of a picture. It becomes a moving picture of 6 seconds.
   - **Say why there are none** when nothing looks different.
   - **Save the best ones for the person too:** `bun run save-progress <file> <what it shows>`. Do the same with each new song.
   - **Check the motion too.** A single picture does not show a flicker or a jump. Run `bun run motion <trip>` with the trips that fit the change, and open the strips that it writes. Fix what the change caused. For the rest, `create-issue` says what earns an issue.
   - **Look at a moving thing in 10 pictures in a row:** an animation, a fade or water. The trips cannot judge these, because their world stands still.
10. **Turn on auto-merge** with a merge commit. Run `gh pr merge <n> --auto --merge`. Update a branch that is behind `main` once before that. Never bypass the merge ruleset. A cloud session uses another command: read "Cloud machine" in `docs/setup.md`.
11. **Watch the PR until it merges or closes.** Do not end your work while the PR is open and has a problem that you can fix. A conflict or a red check is your problem. Follow "Join the work of others", and repeat until the PR merges.
    - **A red check:** find the cause in the log and fix it. Treat a flaky test as a bug. Run a job again only when it stopped before its steps ran.
    - **A merge conflict:** merge the default branch into the PR branch, resolve, push.
    - **A review comment:** fix it and push. Ask the person first when the comment changes the scope.
12. **Clean up.** Remove the `auto-developing` label from the issue and the PR. Tell the person what merged and which version it will release.

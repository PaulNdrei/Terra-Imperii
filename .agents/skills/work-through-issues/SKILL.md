---
name: work-through-issues
description: Take one free issue after another and bring each to a merged PR, each in its own sub-agent. Use when the person says "work through the issues", "do the next issue and then another one", or starts a cloud session with no other task.
---

# Work through the issues

You coordinate. Sub-agents do the work, so that nothing of one issue stays in your context for the next one. Do not read code, diffs or long logs yourself.

## The loop

0. **Review first, when a pull request waits for it.** `gh api "repos/{owner}/{repo}/issues?labels=needs-review&state=open" --jq '.[]|"\(.number) \(.title)"'` lists the finished ones whose author could not start a second agent. Take the one whose issue has the highest priority, then the oldest, that you did not write and that has no fresh claim. Write the comment `<!-- review-claim -->`, and read "Review the work" in the skill `make-change`. Write your findings in the pull request, most serious first, or say that it is clean. Then take the label off. The author corrects the findings, joins `main` and turns on auto-merge. Do one review for each issue that you take, not more.
1. **Take an issue:** `bun run next-issue`. It gives you the most important one. Do not choose another because it is easier. Note its number. Take one issue at a time.
2. **Start from the newest `main`.** When the session may push only to one named branch, use that branch again: `git fetch origin && git checkout -B <branch> origin/main`. Do this only when its last PR merged.
3. **Start one new sub-agent for the issue** (Opus). Tell it only this: the number, "the issue is already taken for you", the branch, and "follow the skill `make-change` until the PR merges, and push each step, also a failing test, so that nothing is lost when you stop, and give clear pieces to Sonnet as the skill says". Do not repeat the text of the issue.
   - **Start it in the foreground, and wait for it.** A sub-agent in the background can lose the shell and the file tools, and a cloud machine goes to sleep when its session is idle.
4. **No merge without a review by another agent.** The sub-agent starts its own reviewers. Tell it: "when you cannot start one, stop before step 10 of `make-change`, and report". Then start a reviewer yourself with the issue and the PR, and send its findings to the author, who finishes. **When you cannot start one either,** add the label `needs-review` to the PR. Another session gives the review, and you give one to another PR in return. Look at your PR again after your next issue.
5. **Check the end yourself** with short commands: the PR merged, the issue is closed, and the label `auto-developing` is gone.
   - **The PR did not merge:** send the sub-agent back once with the exact reason. When that does not help, write in the PR what is missing. Leave the issue taken, because its work is in that PR.
   - **With only one branch for the session,** an open PR holds that branch. Do not put another issue on it: stop.
6. **Go on with step 1.** Keep one line for each issue: number, PR, result.

## Never wait for the person

Nobody watches this session. A question or a request for approval stops everything.

- **Use only what needs no approval:** the shell, files, `git`, and `gh api`. Do not start other sessions, do not change settings, and do not use tools of other services.
- **When a tool is refused,** do not look for a way around it. Leave that step out, write in the PR what is missing, and continue.
- **When a decision is open,** decide as step 4 of `make-change` says.

## Stop

- No issue is free.
- The plan usage is at 90%, or the limit is reached. Push the open work first, and keep the issue: do not release it. After the reset, continue it before you take a new one.
- Two issues in a row did not reach a merge. Something is wrong that the next issue meets too.

When you stop for good, give back only an issue that has no open PR: write in a comment what is done and what is left, and run `bun run next-issue <number> --release`. Then tell the person the list of step 6.

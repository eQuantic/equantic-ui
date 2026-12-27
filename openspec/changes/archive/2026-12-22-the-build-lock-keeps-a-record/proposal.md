# Proposal

Closes #2616, a Task under the pipelines' epic.

## Why

The host's build lock runs one command at a time for every session of the machine, and said nothing about it
afterwards. Whether the time goes on waiting, and on waiting for what, was an estimate read out of the sessions' own
transcripts: from 1974 runs since 2026-12-08, 73 to 82% of the hours spent on the lock. A run started in the background
leaves nothing that says when it had the lock, so the estimate cannot be closed that way, and no change to the lock can
be judged by what it did.

## What Changes

- **Every run leaves a line in a record** beside the lock (`<lock>.runs`): the command, the folder, when it was asked
  for, when it had the lock, when it ended, its exit code and how many waited before it. The holder writes it, because it
  is there when the command ends even if the wrapper was killed. Only its owner can read the record, and past 4 MB it
  starts again and keeps the one before.
- **`--summary [hours]` reads it**: how long the lock was held and waited for, the median, one in ten and the longest,
  and what the waits were spent behind. A wait is shared among the runs that held the lock while it lasted, so nothing is
  estimated, and what was behind a run the record does not hold is said as that.
- **The record costs a run nothing.** One that cannot be written says so and the command's exit code stands. A
  wrapper that waited while its worktree moved to another version of the script still starts its holder, in both
  directions.
- **Arrival order and one build at a time do not change.**

## Left out, and why

- **A light run beside another.** Two light runs finish no sooner together than one after the other. Measured on
  2026-12-22 on this host, with the other sessions' work going on around them (a load average of 23 to 64 over 14 cores):

  | Two runs | One after the other | Together |
  |---|---|---|
  | A build and a filtered test run, first time | 14.1 s | 12.7 s |
  | The same, second time | 12.7 s | 13.2 s |
  | Two builds | 21.2 s | 19.0 s |

  A tenth at best, and nothing once, for a second lane that could starve the first. What a light run waits for is the
  long run ahead of it: in the three hours recorded from outside, nine runs of three minutes or more held the lock for
  86 of the 133 minutes it was held, while the median run held it for 50 seconds and waited 35 minutes.
- **Joining a command already waiting for the same worktree.** Five of the 1974 runs repeated another within ten minutes.

## Impact

- `scripts/one-build-at-a-time.py` and its `--self-test` (CI's `ci` job runs it).
- `.claude/skills/pipeline/SKILL.md`'s paragraph on the lock.
- `openspec/specs/session-pipelines`.

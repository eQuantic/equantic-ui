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

## Impact

- `scripts/one-build-at-a-time.py` and its `--self-test` (CI's `ci` job runs it).
- `.claude/skills/pipeline/SKILL.md`'s paragraph on the lock.
- `openspec/specs/session-pipelines`.

# Proposal

Closes #1990, a Bug under #1587.

## Why

`scripts/one-build-at-a-time.py` took the host's build lock with a non-blocking `flock` retried every second, so nothing ordered the waiters: when the holder let go, the lock went to whichever waiter tried next, and the first to arrive could lose every round. On 2026-11-28 at 16:45Z seven wrappers were waiting, one of them, the build of #1556, for 2h21m, while later arrivals took their turns. A hold is long (a Conformance suite alone is about 22 minutes), so a waiter could go hours without its turn, and the session behind it sat idle.

## What Changes

- **Waiters take the lock in the order they arrived.** Each one leaves a ticket in a queue beside the lock (`<lock>.queue/`, named by its arrival time and pid) and holds a lock on its own ticket while it waits. Only the oldest live ticket tries the build lock.
- **A dead waiter blocks nobody.** A ticket whose wrapper is gone is unlocked, since the system lets go of a dead process's locks, so it is skipped and removed. A pid that was reused cannot keep it alive.
- **The holder does not change.** The command still inherits the locked file, so the lock outlives a killed wrapper as before. The ticket goes as soon as the lock is taken, or when the wrapper gives up waiting.
- A waiter tries every quarter of a second instead of every second, and says how many are ahead of it.

## Impact

- `scripts/one-build-at-a-time.py`, its `--self-test` (CI's `ci` job runs it).
- `.claude/skills/pipeline/SKILL.md`'s sentence on the lock.
- `openspec/specs/session-pipelines`.

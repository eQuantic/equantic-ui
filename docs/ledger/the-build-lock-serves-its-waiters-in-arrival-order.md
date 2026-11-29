- **2026-11-28 · The build lock serves its waiters in the order they arrived**: `scripts/one-build-at-a-time.py`
  retried a non-blocking `flock` every second, so the lock went to whichever waiter tried next, and on 2026-11-28 the
  build of #1556 waited 2h21m while later arrivals took their turns. Each waiter now leaves a ticket beside the lock,
  named by its arrival and locked while it waits, and only the oldest live ticket tries the lock; a dead waiter's
  ticket is unlocked, so it is skipped and blocks nobody. The holder still inherits the lock. The self-test runs five
  arrivals in order, which the old loop never did in four runs, and proves a killed waiter blocks no one
  ([#1990](https://github.com/eQuantic/equantic-ui/issues/1990)). Proposed and archived through OpenSpec
  (`openspec/specs/session-pipelines`).

# Proposal

Closes #2715, a sub-issue of #2498.

## Why

The sweep that cancels the runs of discarded merge groups tells one by its ref, which the queue deletes. On 2026-12-22 #2644
was merged by hand at 14:25:09Z while it was in the queue. The queue made a group for it at 14:25:19Z, and that group's ref
was never deleted. With the queue empty its run went on and held a macOS runner, and the sweep left it as a live group.

## What Changes

- A merge group whose ref exists is live only while its pull request is open. When the pull request is closed and the group's
  commit is not on main, the group is discarded and its run is cancelled.
- A lookup of the pull request that fails cancels nothing and fails the sweep, as the other two lookups do.
- The `discarded-merge-groups` job may read pull requests.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `working-agreement`: "A merge group the queue discarded does not keep its run" names the second sign of a discarded group.

## Impact

`scripts/cancel-discarded-merge-groups.sh` and its self-test, and the job's permissions in `.github/workflows/ci.yml`. No
required check changes and nothing an app sees moves.

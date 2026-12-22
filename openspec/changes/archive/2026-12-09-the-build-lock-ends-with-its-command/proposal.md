# Proposal

Closes #1570, a Bug under #160.

## Why

`scripts/one-build-at-a-time.py` handed the locked file to the command it ran (`pass_fds`), so that a wrapper killed outright would not free the lock while its build ran. But a build starts processes that outlive it: the compiler server and the MSBuild nodes kept for reuse. They inherited the locked file too, so the lock stayed held after the build had ended, under a process with parent 1, until someone killed it. It stalled six to eight builds of the sessions on 2026-12-02, 2026-12-05 and 2026-12-07, each time behind an idle build server, and the sessions' answer was a convention every caller had to remember (`MSBUILDDISABLENODEREUSE=1`, `-p:UseSharedCompilation=false`).

Measured on this host with a real `dotnet build` and neither flag, each build with a node handshake salt of its own: with main's wrapper, once the wrapper had returned, `lsof` named an MSBuild node (`/nodeReuse:true`, parent 1) holding the lock. With this change, the build left its own node running as well, and nothing held the lock.

## What Changes

- **A holder keeps the lock for exactly the command's run.** The wrapper starts this same script with `--hold`, handing it the locked file, and the holder starts the command with every other descriptor closed and waits for it. A wrapper killed outright leaves the holder holding the lock until the command ends, as before. The command and what it starts never get the file, so the lock ends with the command.
- **No convention for the callers.** A wrapped build no longer has to turn node reuse or the compiler server off to leave the lock free.
- **The self-test** gains a case whose command leaves a detached process running and exits: the lock is free once the command has ended. It fails on main's wrapper.
- SIGTERM and SIGHUP still reach the command, now through the holder, and SIGINT still goes to the whole group.

## Capabilities

### Modified Capabilities

- `session-pipelines`: the build lock ends with the command it was taken for.

## Impact

- `scripts/one-build-at-a-time.py` and its `--self-test`, which CI's `ci` job runs.
- `.claude/skills/pipeline/SKILL.md`'s paragraph on the lock.
- Nothing a developer using the SDK writes or meets changes.

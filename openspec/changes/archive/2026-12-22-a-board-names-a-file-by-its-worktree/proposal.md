## Why

Closes #2657.

The pipeline's board shows a file by its whole path when the repository is opened through a symbolic link, where it should
show the path inside the worktree. On macOS its own self-test failed for that reason, since the temporary folder is reached
through one, and CI runs it on Linux alone. `doing` compared the two paths as text: git lists a worktree by its real path,
and the path a tool was given goes through the link, so one never starts with the other.

## What Changes

- Each folder above the file is compared with the worktree as a folder. A file in the worktree is shown by its path there,
  whichever of the two paths names it, and one outside keeps its whole path.
- Nothing beneath the worktree is resolved, so a link in it, a file or a folder, keeps the name it has there.
- The self-test reaches its whole fixture through a link of its own, so Linux sees what a Mac does.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `session-pipelines`: how the board names the file an agent is working on.

## Impact

- **`.claude/skills/pipeline/board/board.py`** and its self-test. Nothing an app gets changes.

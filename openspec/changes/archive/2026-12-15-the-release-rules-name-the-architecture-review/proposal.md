# Proposal

Closes #2404, which carries the review round of #2393 under the 1.0 architecture review's feature #2353.

## Why

#2393 added the requirement that a stable major release is preceded by the architecture review, and
put it in the working-agreement spec alone. A releasing session reads the Workflow section of
`CLAUDE.md` and `AGENTS.md` and `CLAUDE.md`'s Version Management, not the spec, and neither said it. A
gate no rule a session reads names is held by memory.

## What Changes

- Workflow step 5, alike in `CLAUDE.md` and `AGENTS.md`, and `CLAUDE.md`'s Version Management say that a
  release that opens a stable major line (1.0.0, then each major after it) is preceded by the
  architecture review, run from `.claude/skills/architecture-review` once the release's coordinator says
  the surface has settled, and that its tag waits while a contract finding of the review is open.
- The requirement is phrased as the other working-agreement requirements on the agreement's text are:
  on what the Workflow section says.

Nothing an app writes changes: the SDK's public surface and its developer surface are untouched. The
change reaches the Workflow section of `CLAUDE.md` and `AGENTS.md`, `CLAUDE.md`'s Version Management,
and the working-agreement spec.

## Capabilities

### New Capabilities

### Modified Capabilities
- `working-agreement`: the requirement that a stable major release is preceded by the architecture
  review now names the text a releasing session reads.

## Impact

`CLAUDE.md`, `AGENTS.md`, `openspec/specs/working-agreement/spec.md`.

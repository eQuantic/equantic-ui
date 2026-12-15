# Proposal

Closes #2355, a task of the 1.0 architecture review's feature #2353.

## Why

At 1.0 the preview rule inverts (#323): a contract member leaves only in a major, after a deprecation
window. A rough edge left in the developer surface on the day of the tag is then a break paid for
later, or a shape kept for years. The 1.0 review (#2354) reviews that surface before the tag, and #2355
writes its procedure down as a project skill, so the same review runs again before each major.

Nothing in the working agreement says a stable release waits for that review. A release is Edgar's
call (the Workflow section of `CLAUDE.md` and `AGENTS.md`), and a releasing session reads that section
and `CLAUDE.md`'s Version Management, not the skill. A procedure that no rule a session reads asks for
runs when someone remembers it.

## What Changes

- The Workflow section of `CLAUDE.md` and `AGENTS.md`, and `CLAUDE.md`'s Version Management, say that a
  release that starts a stable major line (1.0.0, then 2.0.0 and each major after it) is preceded by
  the architecture review, run from `.claude/skills/architecture-review` once the release's coordinator
  says the deliveries that shape a contract are on `main`.
- Every finding of that review that changes a contract is filed as an issue under the review's feature,
  in the release's milestone, before the tag, and the tag waits while one of them is open.
- A trial round, run earlier at the maintainer's request, files nothing, and does not stand in for the
  review.
- The review keeps the readings of its two instruments, `scripts/surface-inventory.cs` and
  `scripts/registration-probe.cs`, beside its report, so the next review diffs them.

Nothing an app writes changes: the SDK's public surface and its developer surface are untouched. The
change reaches the Workflow section of `CLAUDE.md` and `AGENTS.md`, `CLAUDE.md`'s Version Management, a
Claude Code skill, two scripts and the library they share, CI, `docs/PRIOR-ART.md`, the ledger, and the
working-agreement spec.

## Capabilities

### New Capabilities

### Modified Capabilities
- `working-agreement`: a stable major release is preceded by the architecture review, with its contract
  findings filed before the tag.

## Impact

`CLAUDE.md`, `AGENTS.md`, `.claude/skills/architecture-review/SKILL.md`, `scripts/surface-inventory.cs`,
`scripts/registration-probe.cs`, `scripts/instruments/`, `.github/workflows/ci.yml`, `docs/PRIOR-ART.md`,
`docs/README.md`, `docs/ledger/`.

# Spec Delta

## MODIFIED Requirements

### Requirement: A stable major release is preceded by the architecture review

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, that a release that
opens a stable major line (1.0.0, then each major after it) is preceded by the architecture review, run
from `.claude/skills/architecture-review` once the release's coordinator says every delivery that shapes
a contract is on `main`, and that its tag waits while an issue the review filed for a contract finding is
open. `CLAUDE.md`'s Version Management section SHALL say the same where it says what a release is, and
that a minor of a stable line does not wait for the review. The skill SHALL have the review file every
contract finding as an issue under the review's feature, in the release's milestone, and commit the
readings of `scripts/surface-inventory.cs` and `scripts/registration-probe.cs` beside its report, under
`docs/architecture-review/<version>/`.

#### Scenario: A session prepares the tag of 1.0.0

- **WHEN** a session reads the Workflow section or the Version Management section to tag 1.0.0
- **THEN** it reads that the architecture review runs from its skill first, once the coordinator says
  the surface has settled, and that the tag waits while a contract finding of the review is open

#### Scenario: The surface has settled before 1.0

- **WHEN** the coordinator of 1.0 says every delivery that shapes a contract is on `main`
- **THEN** the architecture review runs from its skill, writes `docs/ARCHITECTURE-REVIEW-1.0.md` with
  the two readings beside it, and files each contract finding under the review's feature in the 1.0.0
  milestone

#### Scenario: A contract finding is still open

- **WHEN** the version is ready to lose its prerelease label, and an issue the review filed for a
  contract finding is open
- **THEN** the release is not tagged

#### Scenario: A trial round ran early

- **WHEN** the maintainer asked for a trial round while lanes still changed the surface
- **THEN** its report says it is a trial, marks each finding against the lane it waits for, files
  nothing, and the review still runs once the surface has settled

#### Scenario: A minor release of a stable line

- **WHEN** the release is 1.1.0
- **THEN** it does not wait for an architecture review

# Spec Delta

## ADDED Requirements

### Requirement: A stable major release is preceded by the architecture review

A release that starts a stable major line (1.0.0, then each major after it) SHALL be preceded by the
architecture review, run from `.claude/skills/architecture-review` over the whole developer surface,
once the release's coordinator says every delivery that shapes a contract is on `main`. Every finding
of that review that changes a contract SHALL be filed as an issue under the review's feature, in the
release's milestone, before the tag, and the tag SHALL wait while one of those issues is open. The
review SHALL commit the readings of `scripts/surface-inventory.cs` and `scripts/registration-probe.cs`
beside its report, under `docs/architecture-review/<version>/`.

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

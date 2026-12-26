# working-agreement

## ADDED Requirements

### Requirement: A stable major release goes out with no known defect on what it promises

A release that opens a stable major line (1.0.0, then each major after it) SHALL NOT be published while an open issue of
type Bug holds it. Every open Bug SHALL hold it, whatever its milestone, unless it carries one of three labels: `native`,
for a bug only the native track meets, `tooling`, for one no app meets, and `known limitation`, for one the owner accepted
in words of their own on the issue. No session SHALL put the label `known limitation` on its own judgment, and the
release's notes SHALL name every limitation it stands for. `scripts/check-known-defects.sh <version>` SHALL name each bug
that holds the release and fail while there is one, and SHALL fail too when the bugs cannot be read or when none is found,
open or closed. An issue labelled `bug` with no type SHALL count as a Bug. The jobs of `ci.yml` that publish, to GitHub
Packages and to nuget.org, SHALL wait for it, and `publish-release.yml` SHALL run it before it logs in to nuget.org. A
preview, a minor and a patch SHALL pass without a question to GitHub. The Workflow section of `CLAUDE.md` and `AGENTS.md`
SHALL say the rule in both copies alike, and `CLAUDE.md`'s Version Management section SHALL say how it is checked before
the tag.

#### Scenario: A bug nobody placed is open on the day of the tag

- **WHEN** the version is 1.0.0 and an issue of type Bug is open with no milestone and none of the three labels
- **THEN** the script names it and fails, and no package is pushed, to nuget.org or to GitHub Packages

#### Scenario: The owner accepts a limitation

- **WHEN** the owner writes on a bug's issue that the release goes out with it, and the issue is labelled
  `known limitation`
- **THEN** the script lists it as accepted, it does not hold the release, and the release's notes name it

#### Scenario: A bug of the native track is open

- **WHEN** the version is 1.0.0 and the only open bugs are labelled `native` or `tooling`
- **THEN** the script passes and says how many there are of each

#### Scenario: A preview is published

- **WHEN** the version is 0.3.0-preview.3, 1.1.0 or 1.0.1
- **THEN** the script passes at once and reads no issue

#### Scenario: GitHub does not answer

- **WHEN** the open bugs of a stable major cannot be read
- **THEN** the script fails, and nothing is published

#### Scenario: A release that stopped halfway is finished

- **WHEN** `publish-release.yml` publishes what is left of 1.0.0, the check had passed in the tag's own run, and a bug was
  filed since
- **THEN** the answer of the tag's own run stands, and the remaining packages are published

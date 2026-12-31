## MODIFIED Requirements

### Requirement: Each system's tests run as parallel groups

CI SHALL run each system's test projects as parallel jobs, one per group: the Conformance project, the
Web project, and every other project found under `tests/`. The projects SHALL be found and never
listed, so a new project lands in a group without an edit to the workflow. A group that finds no
project SHALL fail, and a job SHALL name every red project of its group at its end.
A project whose every target framework is a phone's (`-android`, `-ios`) is an app that a script runs on an
emulator, and SHALL be in no group.

#### Scenario: A new test project

- **WHEN** a project is added under `tests/` and nothing else changes
- **THEN** it runs in the `rest` group on every system

#### Scenario: An app that builds for a phone alone

- **WHEN** a project under `tests/` targets `net10.0-android` and nothing else
- **THEN** no group holds it, and one that targets `net10.0` beside it is in its group as before

#### Scenario: A named project renamed away

- **WHEN** the Conformance project is renamed and the grouping is not
- **THEN** the `conformance` group finds no project and its job fails, saying so

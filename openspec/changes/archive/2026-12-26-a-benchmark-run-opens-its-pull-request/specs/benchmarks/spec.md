## ADDED Requirements

### Requirement: A full run publishes itself through a pull request

The benchmark's workflow SHALL open one pull request when a full run ends with its parity held, and SHALL open none for a
quick run, a run whose parity failed or a run that stopped before its report. The pull request SHALL hold the run's folder
without the servers' logs, and `REPORT.md`, `REPORT.json` and the README's section written by the harness's report writer
from the latest run, and nothing else, on a branch named after the run. Its body SHALL carry the README's own table and the
link of the Actions run. It SHALL go into the branch that was measured, or into `main` when a tag was, and nothing SHALL
reach `main` before a person merges it. Only the job that opens it SHALL hold write permissions, and that job SHALL build
nothing.

#### Scenario: A full run ends

- **WHEN** the workflow's full run ends with parity holding
- **THEN** a pull request is open with the run's files and the report written from them, and the run's artifact also holds
  the servers' logs and `REPORT.json`

#### Scenario: A quick run

- **WHEN** the workflow runs with its quick input
- **THEN** the run's artifact is uploaded and no pull request opens

#### Scenario: A run that started before the latest published one

- **WHEN** a run of an older start is published after a newer one was
- **THEN** its folder joins the history, the report and the README's section stay the newer run's, and the pull request says so

#### Scenario: Its checks

- **WHEN** the pull request goes into `main`
- **THEN** its body says that its checks start once a person with write access approves the workflows on its page

## MODIFIED Requirements

### Requirement: The benchmark is not part of the main build

The benchmark SHALL have its own solution and its own workflow, SHALL not be listed by the repository's solution, and the
workflow SHALL run only by hand and on a release tag and SHALL commit nothing to the branch it measured.

#### Scenario: The workflow's triggers

- **WHEN** a pull request is opened
- **THEN** the benchmark workflow does not run, and its job uploads the run's results as an artifact

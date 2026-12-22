## MODIFIED Requirements

### Requirement: A pull request merges on its own CI, against the current main

The repository's ruleset SHALL require the CI's jobs to pass: `test-runtime`, the three `test` jobs of
Ubuntu and the three of Windows (`conformance`, `web` and `rest`), `test (macos-latest)`, `samples`, the
three `build-platform-runtimes`, `build-packages`, `commit-messages`, `openspec`, `session-start`,
`wiki-checkout` and `package-extension`, so a pull request merges only on a CI run that saw the main it
lands on: on its own head kept up to date with main, or, once the ruleset merges through GitHub's merge
queue, on the queue's run of it together with every pull request ahead of it. The CI SHALL run every
one of those jobs on a merge group, and no job that publishes. Every job in a dependency chain SHALL be
required, since GitHub counts a job skipped for a failed dependency as passed. The four jobs that run on
macOS (`test (macos-latest)`, `samples`, `build-packages` and the macOS `build-platform-runtimes`) SHALL
run on a merge group, a push to main and a run by hand, and SHALL be skipped by their own condition on a
pull request's run, where each reports as skipped under the name its required check names. On a tag,
`build-packages` and the macOS `build-platform-runtimes` SHALL run on macOS, while `test (macos-latest)`
and `samples` SHALL run on Linux under the same names and pass only on the proof of their commit's run on
main or in the merge queue, as the `release-publishing` spec says.

#### Scenario: main moved after the CI ran

- **WHEN** a pull request passed CI, and another pull request merged into main after it
- **THEN** it reaches main only through a run that includes the new main: the queue's run of its
  group, or, without the queue, CI again after main is merged into it

#### Scenario: A merge group

- **WHEN** the merge queue starts a run for a group
- **THEN** every required job runs and reports on it, and no job publishes a package or a release

#### Scenario: A workflow that never ran

- **WHEN** a workflow fails before it creates a job
- **THEN** the required checks never report, and the pull request stays blocked

#### Scenario: A red fact only a Mac answers

- **WHEN** a pull request turns a `[MacFact]` red
- **THEN** `test (macos-latest)` fails in the merge queue's run and the pull request does not merge

#### Scenario: A pull request's own run

- **WHEN** a push to a pull request runs the CI
- **THEN** the four macOS jobs report as skipped under their check names, the required checks are
  satisfied, and no macOS runner is taken

#### Scenario: A red test in one group

- **WHEN** a pull request turns a Conformance case red on Windows
- **THEN** `test (windows-latest, conformance)` fails and the pull request cannot merge

#### Scenario: A tag's run

- **WHEN** a `v*` tag runs the CI
- **THEN** `test (macos-latest)` and `samples` run on Linux under their check names and read their
  commit's proof, and of the four macOS jobs only `build-packages` and the macOS `build-platform-runtimes`
  take a macOS runner

### Requirement: A hung samples job ends within its limit

The `samples` job SHALL stop at 60 minutes wherever it builds the samples, and its edit-to-view step at 15,
so a measurement that hangs on the macOS runner fails the merge group within a known time rather than holding
the runner, and the queue behind it, until the runner dies. On a tag, where it builds nothing and reads its
commit's proof on Linux, it SHALL stop at the proof reader's 240 minutes.

#### Scenario: The edit-to-view step hangs

- **WHEN** the edit-to-view step does not end
- **THEN** it is stopped 15 minutes after it started, and the job fails with the step's log

#### Scenario: The runner cannot end its own step

- **WHEN** the runner is too starved to stop the step at its limit
- **THEN** GitHub's service stops the job 60 minutes after it started

#### Scenario: A tag's samples waits for its commit's run

- **WHEN** a tag's `samples` reads a run of its commit that does not end
- **THEN** the reader fails at its own deadline, and GitHub's service stops the job 240 minutes after it
  started at the latest

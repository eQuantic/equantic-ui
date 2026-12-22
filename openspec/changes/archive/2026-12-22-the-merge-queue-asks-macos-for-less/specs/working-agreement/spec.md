# working-agreement delta

## MODIFIED Requirements

### Requirement: A pull request merges on its own CI, against the current main

The repository's ruleset SHALL require the CI's jobs to pass: `test-runtime`, the three `test` jobs of
Ubuntu and the three of Windows (`conformance`, `web` and `rest`), `test (macos-latest)`, `samples`, the
three `build-platform-runtimes`, `build-packages`, `commit-messages`, `openspec`, `session-start`,
`wiki-checkout` and `package-extension`, so a pull request merges only on a CI run that saw the main it
lands on: on its own head kept up to date with main, or, once the ruleset merges through GitHub's merge
queue, on the queue's run of it together with every pull request ahead of it. The CI SHALL run every
one of those jobs on a merge group, and no job that publishes. Every job in a dependency chain SHALL be
required, since GitHub counts a job skipped for a failed dependency as passed. The three jobs that run on
macOS (`test (macos-latest)`, `samples` and `build-packages`) SHALL run on a merge group, a push to main and
a run by hand, and SHALL be skipped by their own condition on a pull request's run, where each reports as
skipped under the name its required check names. No other required job SHALL take a macOS runner: GitHub's
pool sometimes gives a job none, and one job without a runner fails the whole group. The macOS
`build-platform-runtimes`, which packs a committed zip, SHALL run on Linux under its check's name. On a tag,
`build-packages` SHALL run on macOS, while `test (macos-latest)` and `samples` SHALL run on Linux under the
same names and pass only on the proof of their commit's run on main or in the merge queue, as the
`release-publishing` spec says.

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
- **THEN** the three macOS jobs report as skipped under their check names, the required checks are
  satisfied, and no macOS runner is taken

#### Scenario: A red test in one group

- **WHEN** a pull request turns a Conformance case red on Windows
- **THEN** `test (windows-latest, conformance)` fails and the pull request cannot merge

#### Scenario: A tag's run

- **WHEN** a `v*` tag runs the CI
- **THEN** `test (macos-latest)` and `samples` run on Linux under their check names and read their
  commit's proof, and of the three macOS jobs only `build-packages` takes a macOS runner

#### Scenario: The macOS runtimes are packed

- **WHEN** a merge group's run packs `eQuantic.UI.Runtime.Osx64` and `.OsxArm64`
- **THEN** `build-platform-runtimes (macos-latest, Osx64, OsxArm64)` reports from a Linux runner, and each package
  holds the committed bun zip byte for byte

### Requirement: A hung samples job ends within its limit

The `samples` job SHALL stop at 60 minutes wherever it builds the samples and its edit-to-view step at 15, so a
measurement that hangs on the macOS runner fails the merge group within a known time rather than holding the runner,
and the queue behind it, until the runner dies. On a tag, where it builds nothing and reads its commit's proof on Linux,
it SHALL stop at the proof reader's 240 minutes. The cross-target goldens step, which runs in
`test (ubuntu-latest, rest)`, SHALL stop at 10 minutes. The edit-to-view step SHALL bound every wait it makes on Chrome,
and SHALL fail naming the one that ran out.

#### Scenario: The edit-to-view step hangs

- **WHEN** the edit-to-view step does not end
- **THEN** it is stopped 15 minutes after it started, and the job fails with the step's log

#### Scenario: Chrome stops answering the edit-to-view step

- **WHEN** Chrome accepts the connection and never completes the socket's handshake, or never answers a command
- **THEN** the step fails within 30 seconds of that wait, saying what Chrome did not do

#### Scenario: The cross-target goldens step hangs

- **WHEN** the cross-target goldens step does not end
- **THEN** it is stopped 10 minutes after it started, the job fails with the step's log, and the step after it keeps
  every picture the browser had drawn

#### Scenario: The runner cannot end its own step

- **WHEN** the runner is too starved to stop the step at its limit
- **THEN** GitHub's service stops the job 60 minutes after it started

#### Scenario: A tag's samples waits for its commit's run

- **WHEN** a tag's `samples` reads a run of its commit that does not end
- **THEN** the reader fails at its own deadline, and GitHub's service stops the job 240 minutes after it
  started at the latest

### Requirement: The cross-target goldens check bounds every wait on the browser

`scripts/check-cross-target-goldens.cs` SHALL bound every wait it makes on Chrome and on the dashboard, and SHALL fail
naming the wait that ran out and the time it was given. Its run SHALL have a limit of its own, under the step's, that
bounds the waits together. A DevTools socket that closes SHALL fail every command still waiting on it at once, by name.
Every picture the browser draws SHALL be written the moment it is taken, so a run cut short leaves what was drawn.
CI SHALL run it on Linux, in `test (ubuntu-latest, rest)`, wherever the change touches code, a pull request's own run
included, and never on a macOS runner, where the browser took the machine with it. Its step
SHALL run after a red test project too.

The check SHALL state to Chrome what the machine would otherwise decide, a fine pointer and rasterization on the GPU's
path, over SwiftShader, so the scenes are drawn alike on a machine with a mouse and a GPU and on one with neither. It SHALL
ask Chrome whether it took them, and fail naming the one it did not before it compares a scene. No bound SHALL be widened for a machine.

#### Scenario: The machine has no mouse and no GPU

- **WHEN** the check runs on a CI runner, which has neither
- **THEN** the page is drawn at a mouse's density and on the GPU's path, where the bounds were measured, as on a Mac

#### Scenario: Chrome does not take what it was told

- **WHEN** Chrome reports no fine pointer, or rasterizes or composites in software
- **THEN** the run fails saying which, and what Chrome draws with, rather than reporting scenes that moved

#### Scenario: Chrome stops answering

- **WHEN** Chrome does not complete the socket's handshake, or does not answer a navigation, a capture or a script
- **THEN** the run fails at that wait's bound with `Gave up waiting <time> for <the wait>`, and stops the browser

#### Scenario: Every wait is slow

- **WHEN** each answer comes just inside its own bound, so the run as a whole outlasts its limit
- **THEN** the run fails at its limit, naming the wait it was in

#### Scenario: A run is cut short

- **WHEN** a wait runs out, or the step's limit stops the run, after some scenes were photographed
- **THEN** those pictures are in the output folder, and the step after it keeps them

#### Scenario: The check of the waits fails itself

- **WHEN** the self-check every run makes first holds a wait on work that never ends
- **THEN** the wait fails at its bound and at the run's limit, by name, and a wait that held instead fails the
  self-check within 5 seconds rather than hanging it

#### Scenario: A pull request changes what the browser draws

- **WHEN** a pull request moves a scene past its golden's bounds in the browser alone
- **THEN** `test (ubuntu-latest, rest)` fails on the pull request's own run, before it enters the merge queue

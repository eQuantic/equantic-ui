# working-agreement Specification Delta

## MODIFIED Requirements

### Requirement: A pull request merges on its own CI, against the current main

The repository's ruleset SHALL require the CI's jobs to pass: `test-runtime`, the three `test` jobs of
Ubuntu and the three of Windows (`conformance`, `web` and `rest`), `test (macos-latest)`, `samples`, the
three `build-platform-runtimes`, `build-packages`, `commit-messages`, `openspec`, `session-start`,
`wiki-checkout` and `package-extension`, so a pull request merges only on a CI run that saw the main it
lands on: on its own head kept up to date with main, or, once the ruleset merges through GitHub's merge
queue, on the queue's run of it together with every pull request ahead of it. The CI SHALL run every
one of those jobs on a merge group, and no job that publishes. Every job in a dependency chain SHALL be
required, since GitHub counts a job skipped for a failed dependency as passed, except one whose required job runs whatever
it ended in and fails unless it passed: an ask for a Mac, and the Windows job that builds the packages. `test (macos-latest)`,
`samples` and `build-packages` SHALL run on a merge group, a run by hand and
a push to main the merge queue did not prove, and SHALL be skipped by their own condition on a pull request's run, where each reports as
skipped under the name its required check names. Only the work of the first two SHALL take a macOS runner, since GitHub's
pool often gives a job none, and each SHALL ask for it again as "A Mac no runner gave is asked for again" says. The macOS
`build-platform-runtimes`, which packs a committed zip, SHALL run on Linux under its check's name. The packages SHALL be
built on Windows, where the workloads of the iOS and Android shells install, and `build-packages` SHALL check them on Linux
and only then hand them to the jobs that publish. On a tag,
`test (macos-latest)` and `samples` SHALL pass only on the proof of their commit's run in the merge queue, on main or by
hand, as the `release-publishing` spec says.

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
- **THEN** `test (macos-latest)`, `samples` and `build-packages` report as skipped under their check names, the
  required checks are satisfied, and no macOS runner is taken

#### Scenario: A red test in one group

- **WHEN** a pull request turns a Conformance case red on Windows
- **THEN** `test (windows-latest, conformance)` fails and the pull request cannot merge

#### Scenario: A tag's run

- **WHEN** a `v*` tag runs the CI
- **THEN** `test (macos-latest)` and `samples` run on Linux under their check names and read their
  commit's proof, and no job of the three takes a macOS runner

#### Scenario: The packages did not build

- **WHEN** a merge group's change stops a package from building on Windows
- **THEN** `build-packages` fails, and is never skipped for it, and no artifact named `nupkgs` exists

#### Scenario: A package that fails its check

- **WHEN** the packages build and one of them carries an assembly with no surface class
- **THEN** `build-packages` fails, and no artifact named `nupkgs` exists for a release to publish

#### Scenario: The macOS runtimes are packed

- **WHEN** a merge group's run packs `eQuantic.UI.Runtime.Osx64` and `.OsxArm64`
- **THEN** `build-platform-runtimes (macos-latest, Osx64, OsxArm64)` reports from a Linux runner, and each package
  holds the committed bun zip byte for byte

### Requirement: A hung samples job ends within its limit

Each ask of `samples` SHALL stop at 60 minutes and its edit-to-view step at 15, so a
measurement that hangs on the macOS runner fails the merge group within a known time rather than holding the runner,
and the queue behind it, until the runner dies. The job of the check's name, which reads what the asks answered, and on
a tag its commit's proof, SHALL stop at the proof reader's 240 minutes. The cross-target goldens step, which runs in
`test (ubuntu-latest, rest)`, SHALL stop at 10 minutes. The edit-to-view step SHALL bound every wait it makes on Chrome,
and SHALL fail naming the one that ran out.

#### Scenario: The edit-to-view step hangs

- **WHEN** the edit-to-view step does not end
- **THEN** it is stopped 15 minutes after it started, the job fails with the step's log, and no Mac is asked for again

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

## ADDED Requirements

### Requirement: A Mac no runner gave is asked for again

The CI SHALL ask for a macOS runner for the work of `test (macos-latest)`, and for that of `samples`, up to five times in one
run. An ask after the first SHALL be made only when no runner took the one before it, which is when GitHub calls it
`abandoned`. A test that failed, a job out of time and a job whose Mac was lost halfway, where a test may have failed before,
SHALL be answers, and nothing SHALL ask for them again. An ask SHALL fail when a step of it fails, and SHALL NOT be allowed to
fail and read as passed. Every ask of a job SHALL run the same steps. A run that was cancelled SHALL ask for nothing more.

The job of each required name SHALL run on Linux once its asks have ended, SHALL pass only when one of them passed,
and SHALL never be skipped for one that did not. When it fails it SHALL say which: the ask that did not pass, or that no
runner took any of them, and only then in the words of GitHub's own annotation, since those have a run asked for again by
itself. An ask SHALL NOT be a check the ruleset requires, so one that no runner took holds nothing back when a later one
passes.

A job whose chain holds an ask SHALL name the result of each job it needs, since GitHub skips a job for any skipped job of
its chain, and an ask that was not made is one.

What every end of an ask answers, and that each ask of the workflow is the same job made on the same condition, SHALL be
exercised on every pull request, against the workflow as written and against broken copies of it, in a job the ruleset
requires.

#### Scenario: The second ask gets a Mac

- **WHEN** no runner takes a merge group's first ask for `samples`, and one takes the second, which passes
- **THEN** the check `samples` passes, and the group merges without leaving the queue

#### Scenario: main's run whose second ask got the Mac

- **WHEN** no runner takes the first ask of main's push run, and the second passes
- **THEN** both checks pass and what waits for them runs, and nothing runs again, though GitHub calls the run failed

#### Scenario: A red test

- **WHEN** a Mac takes the first ask of `test (macos-latest)` and a test fails
- **THEN** no other Mac is asked for, the check fails naming the ask whose log holds the test, and the run is red

#### Scenario: A job out of time

- **WHEN** a Mac takes an ask of `samples` and it reaches its 60 minutes, so GitHub ends it as cancelled
- **THEN** no other Mac is asked for, and the check fails

#### Scenario: A Mac lost halfway

- **WHEN** a runner takes an ask of `test (macos-latest)`, a test fails, and the runner is lost before the job ends
- **THEN** no other Mac is asked for, and the check fails naming that ask, in no words that have the run asked for again

#### Scenario: GitHub has another word for a job no runner took

- **WHEN** no runner takes an ask, and its result reads neither `abandoned` nor any word known here
- **THEN** no other Mac is asked for, and the check fails saying the word

#### Scenario: A tag, where no Mac is asked for

- **WHEN** a release's tag runs, and its two Mac checks pass on their commit's proof
- **THEN** the template gate, the push to nuget.org and the release page run, and a gate that did not pass stops all of them

#### Scenario: The run is cancelled

- **WHEN** the queue discards a group whose ask still waits, and the sweep cancels its run
- **THEN** the waiting ask ends and no other is made

#### Scenario: No ask gets a Mac

- **WHEN** no runner takes any of the five asks
- **THEN** the check fails and says that no test failed and that GitHub gave it no Mac

#### Scenario: An ask that differs from the first

- **WHEN** a change edits one ask of the workflow, its condition or its steps, and leaves the others
- **THEN** the pull request's own run fails naming that ask

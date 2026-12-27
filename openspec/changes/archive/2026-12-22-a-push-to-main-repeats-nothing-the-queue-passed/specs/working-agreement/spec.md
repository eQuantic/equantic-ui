# working-agreement delta

## ADDED Requirements

### Requirement: A push to main repeats nothing the merge queue passed

A push to main SHALL build and test nothing when the merge queue proved its commit, and SHALL take no macOS runner for
it. A commit is proved when a merge group's run of the CI at that very commit ended each check main's rules require in
success or skipped, which is what the queue merges on. A run that skipped one rests on the commit before it, which SHALL be
proved as well: by a run of its own, on a merge group or on a push to main, that passed every required check, or by one that
rests in its turn on the commit before. The run and its checks SHALL be read from GitHub, by commit and by
name, and SHALL never be assumed. When there is no such run, when a check of it did not pass, or when a read fails, main
SHALL run everything.

Main SHALL also run everything when no whole run of main has ended at the packages the repository declares and at the CI's
own files as the commit holds them. A whole run that passes SHALL leave a mark that names both.

The guards that read a commit's messages, specs and scripts, and the sweep of the merge groups the queue discarded, SHALL
run on every push to main. The reader SHALL be exercised on every pull request against a stub of the API.

#### Scenario: A pull request merges through the queue

- **WHEN** the queue merges a pull request that changes neither a package's version nor the CI
- **THEN** main's run reads the queue's run of the commit, and starts no build, no test and no macOS job

#### Scenario: A commit that did not come through the queue

- **WHEN** main gets a commit no merge group ran, as three did on 2026-12-20
- **THEN** its run is whole

#### Scenario: A change of documents behind a commit nothing proved

- **WHEN** a commit is merged past the queue, a newer push replaces its run, and that push is a change of documents whose run in the queue skipped the macOS jobs
- **THEN** nothing is proved, and main's run is whole

#### Scenario: A change of documents behind a commit the queue proved

- **WHEN** the queue merges a change of documents, and the commit before it passed every required check in the queue
- **THEN** main's run starts no build, no test and no macOS job

#### Scenario: The proof cannot be read

- **WHEN** GitHub answers 502 to the read of the queue's run
- **THEN** main's run is whole, and its `changes` job says what could not be read

#### Scenario: A check the queue's run did not pass

- **WHEN** the queue's run of the commit holds `samples` cancelled, or no `samples` at all
- **THEN** nothing is proved, and main's run is whole

#### Scenario: The pipeline changes

- **WHEN** a pull request that changes `.github/workflows/ci.yml` merges through the queue
- **THEN** main's run is whole once, and the pushes after it repeat nothing again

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
macOS (`test (macos-latest)`, `samples` and `build-packages`) SHALL run on a merge group, a run by hand and
a push to main the merge queue did not prove, and SHALL be skipped by their own condition on a pull request's run, where each reports as
skipped under the name its required check names. No other required job SHALL take a macOS runner: GitHub's
pool sometimes gives a job none, and one job without a runner fails the whole group. The macOS
`build-platform-runtimes`, which packs a committed zip, SHALL run on Linux under its check's name. On a tag,
`build-packages` SHALL run on macOS, while `test (macos-latest)` and `samples` SHALL run on Linux under the
same names and pass only on the proof of their commit's run in the merge queue, on main or by hand, as the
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

### Requirement: A new push to a pull request cancels the run it replaces

CI SHALL cancel a pull request's run in progress when the same pull request starts a new one, and
SHALL never cancel, nor queue behind another, a run on a tag, on a merge group or started by hand. Main's
runs SHALL go one at a time: a push SHALL wait for the run in progress, which SHALL NOT be cancelled, and SHALL
take the place of any other that waits.

#### Scenario: Two pushes to a pull request

- **WHEN** a pull request gets a second push while the run of the first is still going
- **THEN** the first run is cancelled and the second one runs

#### Scenario: A push to main while pull requests run

- **WHEN** main gets a push while a pull request's runs come and go
- **THEN** main's run goes to the end

### Requirement: The pipeline runs what a change can affect

CI SHALL classify a pull request's or a merge group's change by the paths it touches, with
`scripts/ci-changes.sh`, whose self-test it runs first. A change whose every path is a document, or is under
`benchmarks/`, which has a solution and a workflow of its own and which the repository's build compiles none of, SHALL
run the test groups that read documents and the guards every change runs, and skip the build, the
conformance suite, the runtime's tests, the Mac jobs, the samples and the extension; a change whose
every path is the VS Code extension's SHALL build the extension and run no .NET test; any other change,
and any change the classifier cannot read, SHALL run everything. A change that touches `benchmarks/`, the root README.md, `global.json` or the CI workflow, and any
change the classifier cannot read, SHALL also run the benchmark harness's tests, which hold the committed
`benchmarks/REPORT.md` and the README's benchmark section to the report writer's output; that job SHALL NOT be a
required check. A tag, a manual run and a push to main the merge queue did not prove SHALL
run everything. The required checks SHALL report under their names whatever runs.

#### Scenario: A pull request that changes only documents

- **WHEN** a pull request changes only Markdown outside the packed and compiled folders, docs/ or openspec/
- **THEN** its run tests the `web` and `rest` groups on both systems, skips the build, conformance, the
  Mac jobs and the samples, and every required check reports success

#### Scenario: A pull request that changes only the benchmark

- **WHEN** a pull request changes only paths under benchmarks/
- **THEN** its run is that of a change of documents, and it also runs the benchmark harness's tests

#### Scenario: A pull request that changes the root README

- **WHEN** a pull request changes the root README.md, which carries the benchmark's section
- **THEN** its run is the whole pipeline and the benchmark harness's tests, and a hand edit to the section fails them

#### Scenario: A pull request that changes code

- **WHEN** a pull request changes any path the classifier does not know as a document, as the benchmark's or as the
  extension's
- **THEN** its run is the whole pipeline, as before

#### Scenario: Two merges land in a row

- **WHEN** a second push reaches main while the run of the first is still going
- **THEN** the first run ends, and the second waits for it and then runs, in place of any other push that waited

### Requirement: A restore reads its packages from a cache keyed on their versions

The jobs that restore .NET packages SHALL restore them from a cache keyed on the runner's system, the
job, and a hash of every line that declares a package or a version (the package items and `...Version`
properties of the project, props and targets files, `global.json` and the `packages.lock.json` files),
with no fallback to another key's cache. An edit that declares no package SHALL keep the key, and one commit SHALL have one
key on one system, whatever order a machine's disk gives its files in. The repository's own packages (`equantic.*`) SHALL never be kept in the cache. A pull request reads the caches main's own
run saved and never a merge group's, so main SHALL run everything, whatever the merge queue proved, until a whole run
has ended at the packages the repository declares.

#### Scenario: A version changes

- **WHEN** a pull request changes the version of a referenced package
- **THEN** its jobs miss the cache and restore from nuget.org

#### Scenario: A version change reaches main

- **WHEN** a pull request that changed the version of a referenced package merges through the queue
- **THEN** main's run is whole and saves the caches of the new key, and the pushes after it repeat nothing again

#### Scenario: A project edit that declares no package

- **WHEN** a pull request adds a property or a `<Compile Remove>` to a project file
- **THEN** its jobs restore from the same cache as before

#### Scenario: Two machines read one commit

- **WHEN** two Linux runners key the same commit, and their disks list its files in different orders
- **THEN** both name the same cache, and the mark a whole run of main left is found by the next push

#### Scenario: A package this repository built

- **WHEN** a job restores an `equantic.*` package it packed
- **THEN** that package is not in the cache the next run restores

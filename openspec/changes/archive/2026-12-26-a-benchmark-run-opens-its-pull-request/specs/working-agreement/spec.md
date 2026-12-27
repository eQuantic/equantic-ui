## MODIFIED Requirements

### Requirement: The pipeline runs what a change can affect

CI SHALL classify a pull request's or a merge group's change by the paths it touches, with
`scripts/ci-changes.sh`, whose self-test it runs first. A change whose every path is a document, or is under
`benchmarks/`, which has a solution and a workflow of its own and which the repository's build compiles none of, SHALL
run the test groups that read documents and the guards every change runs, and skip the build, the
conformance suite, the runtime's tests, the Mac jobs, the samples and the extension; a change whose
every path is the VS Code extension's SHALL build the extension and run no .NET test; any other change,
and any change the classifier cannot read, SHALL run everything. A change that touches `benchmarks/`, the root README.md, `global.json`, the benchmark's workflow
or the CI workflow, and any change the classifier cannot read, SHALL also run the benchmark harness's tests, which hold the committed
`benchmarks/REPORT.md` and the README's benchmark section to the report writer's output, and the self-test of the
script that publishes a run; that job SHALL NOT be a required check. A tag, a manual run and a push to main the merge queue did not prove SHALL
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

#### Scenario: A pull request that changes only the benchmark's workflow

- **WHEN** a pull request changes `.github/workflows/benchmarks.yml`
- **THEN** its run also runs the benchmark harness's tests and the self-test of the script that workflow calls

# The code editor is measured beside Monaco and CodeMirror 6

Closes #3081, under #419, the code editor's epic.

## Why

`docs/CODE-EDITOR-PLAN.md` compares what the editors can do, in a table. Nothing says how they feel: how long a key takes
to show, whether a long file scrolls without a hole, what a page weighs before it takes a key. The repository's benchmark
measures BenchBoard, an app with no code editor in it.

An app that picks an editor asks those questions first, and the two editors a .NET developer would otherwise put on a
page are Monaco and CodeMirror 6. The numbers should come from a harness anyone can rerun, with the rules written before
the first of them.

## What Changes

- `benchmarks/editors/` holds one page per editor: a `CodeEditor` in C#, Monaco and CodeMirror 6, each at a pinned
  version and each showing the same document, at the same size, in the same type.
- The harness gains a command, `editors`, which drives the three with the keyboard and the wheel of a real browser,
  refuses to measure pages that do not hold the same text after a gesture, and writes a report of its own.
- `./benchmarks/run.sh --editors` runs it on a machine, and the Benchmarks workflow runs it on a GitHub-hosted runner.
- `benchmarks/editors/README.md` states the rules, committed before any number.
- A first run is published, with its raw data, its versions and its date. A figure where eQuantic.UI loses becomes an
  issue of its own.

Nothing changes for a developer using the SDK: no package, no public member and no setting moves.

## Capabilities

### New Capabilities

- `editor-benchmark`: what is compared, how the three are held to the same behaviour, what is measured and how a figure
  is published.

### Modified Capabilities

None. `benchmarks` stays the comparison of the frameworks, and its report and its runs are untouched.

## Impact

- `benchmarks/` only: a second set of pages, the harness, `run.sh`, `publish-run.sh` and the workflow. The repository's
  solution lists none of it, and an app restores none of it.
- Two npm packages and a bundler enter the repository as development dependencies of the benchmark, pinned by a lockfile.
  They are never shipped.
- Parts reached: none of eqc, the runtime, the web realizer, the Photon shells, the SDKs or the templates. The public
  surface and the developer surface do not move.
- `docs/PRINCIPLES.md`: §9's bar for an instrument, which fails and does not warn, decides the parity check. No rule is bent.

# Proposal

Closes #2241, a sub-issue of the feature #2194. The fairness rules it measures by are already committed, before any
number, in `benchmarks/README.md`; this change is the code that enforces them.

## Why

The question everyone asks about eQuantic.UI is what its model buys against Blazor, and a claim without numbers anyone
can rerun is a pitch. The benchmark lives inside this repository so that a post links to the project people can star,
the report is regenerated with each release instead of aging, and a pull request that finds the Blazor side unfair
lands where the code is. Its rules (the same app three times, the total page and never one framework's runtime, one
HTTP/2 proxy, a shuffled order, raw data kept) are only worth what enforces them: a rule that lives in a README is a
promise, and one that lives in the harness fails the run.

## What Changes

- **`benchmarks/apps/`**: BenchBoard three times, with the same routes, data and element ids. `equantic-ui` is built
  from this tree through the SDK, as the samples are; `blazor-server` and `blazor-webassembly` are the .NET Blazor Web
  App template of the pinned SDK with prerendering on, as it ships; `shared-data` is the deterministic generator with
  its seed that all three read.
- **`benchmarks/infra/`**: one YARP reverse proxy in front of the three, over TLS and HTTP/2 with a certificate it makes
  in memory, and no compression of its own.
- **`benchmarks/harness/`**: C# with Playwright and the Chrome DevTools Protocol. It checks parity first and fails the
  run on a difference; then measures the bytes on the wire with each response's `Content-Encoding`, the time to the
  first working click with FCP and LCP, the click latencies, the browser's heap and the server's memory per session,
  with the framework order shuffled every round, and writes raw JSON per round, failures kept, and an `ENVIRONMENT.md`.
  Its report writer is the only author of a published number.
- **`benchmarks/run.sh`**: one command that builds, serves, measures and writes the report; `--quick` is a smoke run
  that is never published. **`benchmarks/benchmarks.sln`** and **`.github/workflows/benchmarks.yml`**: a solution and a
  workflow of their own, run by hand and on a release tag on a GitHub-hosted runner, committing nothing.
- **`REPORT.md` and the root README's benchmark section hold the placeholder** `‹pending›` in every value, written by the
  report writer for no run, and a test fails if the committed files are not that writer's output. The first published
  run, after #2196 and measured with #2240, replaces every placeholder with one command.
- **The CI classifier** (`scripts/ci-changes.sh`) treats `benchmarks/` as it treats a document: the repository's build
  compiles nothing of it, so a pull request that changes only the benchmark does not pay for the build, the conformance
  suite, the Mac jobs or the samples, as `benchmarks/README.md` promises.
- Nothing changes for a developer using the SDK, and no public or developer surface moves.

## Capabilities

### New Capabilities

- `benchmarks`: the parity check, the total-page bytes with their encoding, the shuffled order, the raw data, the one
  HTTP/2 proxy, the generated report and the benchmark's separation from the main build.

### Modified Capabilities

- `working-agreement`: "The pipeline runs what a change can affect" counts a change that touches only `benchmarks/` as
  a change of documents.

## Impact

- **New, outside the main build**: `benchmarks/` (the apps, the proxy, the harness and its tests, `run.sh`,
  `benchmarks.sln`), `.github/workflows/benchmarks.yml`.
- **eqc, the runtime, the web realizer, the Photon shells, the SDKs, the templates**: unchanged. The eQuantic.UI app is a
  consumer of the SDK from the tree, like a sample.
- **Public surface and developer surface**: unchanged.
- **Repository files**: `README.md` gains its benchmark section between markers; `.gitignore` ignores the published apps
  and the smoke output; `scripts/ci-changes.sh` and its self-test; the `working-agreement` spec.
- **Documentation**: `benchmarks/README.md` and `benchmarks/apps/CONTRACT.md` (what the three implement), a ledger entry
  under `docs/ledger/` citing #2241.

## Principles

Follows: the measurement is the bar before the claim (a number nobody can reproduce is not published), an instrument
that fails beats one that warns (parity and HTTP/2 stop the run), and the vocabulary speaks no target's language (the
eQuantic.UI app is written in factories and typed styles, with `[ServerAction]` for the form's submit). Bends: the three
selectors are element `id`s and not `data-testid`, because the vocabulary has no test attribute (see the design), and the
benchmark's own projects do not take the repository's warnings-as-errors, which would fail the Blazor template as it ships.

## Delivery

This pull request carries this change and archives it before it merges (`openspec archive a-benchmark-anyone-can-rerun
--yes`), so `openspec/specs` on `main` matches the code on `main`.

# Design

## 1. How Flutter solves the same problem

Flutter keeps its performance suites beside the framework (`dev/benchmarks`) and runs them on fixed hardware, in the
open, writing numbers to a dashboard rather than into prose. The same two ideas decide this design: the suites live in
the repository they measure, so a release measures itself, and a number has one author, the harness, never a person
typing into a README.

## 2. The harness refuses before it measures

A run is a sequence of gates: the browser reaches every app over HTTP/2 (every response's protocol is read from the
network layer and must be `h2`), the three apps leave the same DOM at every step of the same gestures (parity), and
only then are the rounds run. Both are exceptions that stop the run, not warnings in a log, because a table of timings
of two apps that do different things, or on a protocol nobody ships with, compares nothing.

Parity reads the DOM by element id, in document order, as lines (`id=text`, `id=value`, `id=checked`): a field is its
input's value, a container of other ids is skipped, and an id of a framework (`eq-*`, `blazor-*`) is not part of the
contract. Agreement between the three is not correctness, so two oracles stand beside it: the list's first item is the
generator's, and the form's reference is the one the shared record computes.

## 3. Selectors are element ids

The issue says `data-testid`. The vocabulary has no test attribute, and it must not grow one (it speaks no target's
language): `Bookmark` is the neutral, existing way to name a node, and the web realizer writes it as the element's
`id`. The three apps therefore expose the same ids (`item-5-toggle`, `f-email`, `select-3`), and a field's id is on
the element that holds its `<input>`, as the eQuantic.UI text input lowers it; the Blazor apps wrap theirs the same way.
Factories cannot set a `Bookmark` (they mirror constructor parameters), so the eQuantic.UI app writes `new Text(...) {
Bookmark = "count" }` where it needs one. That is a gap of the SDK, reported and not worked around: the ids are what a
test needs, and the factories are what an app writes.

## 4. Bytes are the total page, counted on the wire

The bytes of a load are what the browser's network layer reports as the encoded size of every response (headers
included) until the first working click, plus the frames of every WebSocket, which is where Blazor Server's circuit
lives. Each response is stored with its `Content-Encoding`, so a table never compares a compressed runtime with an
uncompressed one without saying so. The proxy compresses nothing: each stack delivers what it would in production.

## 5. The first working click

A script installed before the page's own scripts clicks the route's probe control every 25 ms and notes the first
moment its read-out differs from what the server rendered: a click that lands before the framework wired its handlers
does nothing and is tried again. The same script reads FCP and LCP from the browser's observers. The harness then stops
the byte count.

## 6. Latencies run inside the page

A gesture is a name that answers an action and a test; the time is from just before the action to the paint after the
DOM first satisfies the test (the next frame's paint), measured by `performance.now()` in the page, so no protocol round
trip is in the number. The CDP's network emulation shapes HTTP; whether it shapes a WebSocket is checked in the run, and
the report states what it measured, never what it assumed.

## 7. Order, rounds and raw data

Every round shuffles the frameworks from the run's seed and the round, records the order in `run.json`, and writes one
JSON file per framework and round as it ends. A failed measurement keeps its error in the file and is counted as a
failure in the report. The first round is the warm-up: kept, never counted. The main matrix is 16 rounds (15 counted);
the click latencies, the heap and the per-session memory are measured in the three rounds after the warm-up, because a
30-repetition latency under a weak 4G in every round would not finish in the 30 minutes a rerun is meant to take.

## 8. The report is generated

`REPORT.md` and the README's section are written by `ReportWriter` and `ReadmeSummary` from a `RunSummary`. A summary of
no run gives the placeholder in every cell; a summary of a run gives its figures, and a missing figure is written as such
(`no data`), never as the placeholder, so a reader can tell a value not measured yet from one that failed. A test writes
a sample run's raw JSON to a folder, publishes it, and asserts that no placeholder is left; another asserts that the
committed files are the writer's output for the latest published run or for none.

## 9. Not part of the main build

`benchmarks/` has its own `Directory.Build.props` and `Directory.Build.targets` that chain to nothing above, so the
repository's version, warnings-as-errors bar and API analyzers never reach an app being measured (the Blazor template
ships with a package the audit flags, and a benchmark must run the template as it ships). The eQuantic.UI app alone
imports the repository's props, as a sample does, because it is built from the tree. The root solution does not list the
projects, the workflows do not run the harness's measurement on a pull request, and `scripts/ci-changes.sh` classifies a
change to `benchmarks/` like a document. The harness's own tests are the exception, found by the review: they are the
guard that holds `REPORT.md` and the README's section to the writer, so CI's `benchmark-harness` job runs them whenever
`benchmarks/` or the README changes, through the classifier's `benchmarks` switch, and no required check names it. The repository's guards that read source (one type per file reads `src/`, the repeated
code measure reads the runtime and the components) do not scan it, and should not: it is not the SDK, and it follows the
one-type-per-file rule on its own.

## 10. Decisions taken autonomously

- The data is generated where each app runs (the Blazor components call the shared generator; eQuantic.UI's page prefetches
  it on the server, the SDK's idiom), because the benchmark measures the model, not a data API.
- The form's submit is a `[ServerAction]` in eQuantic.UI, the in-process call in Blazor Server (its model) and a POST to a
  minimal endpoint in Blazor WebAssembly (its model); all three answer with the same record.
- The Blazor apps are `dotnet new blazor --interactivity <mode> --all-interactive --empty`, with prerendering on, no HTTPS
  of their own (the proxy terminates TLS) and no launch settings; `--empty` drops the sample pages and Bootstrap, so no CSS
  framework is in the page.

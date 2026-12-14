# Proposal

Closes #2274, a User Story under the feature #2194. The site's benchmark page, in `eQuantic/equantic-ui-web`, is built
from what this change writes.

## Why

The benchmark (#2241) publishes its figures in `benchmarks/REPORT.md` and in the root README's section, both written by
the harness's report writer. The site wants the same figures on a page of its own, and a site that copied them from a
Markdown table, or had them typed in, would hold numbers nobody wrote from a run. One writer has to author them for a
program too, with the same rule the Markdown keeps: a value that is not measured says why, and is never a number.

## What Changes

- **`benchmarks/REPORT.json`**: the report writer writes the figures of `REPORT.md` as JSON, through `System.Text.Json`
  with a stable shape: the run (id, date, commit, release, the machine and where its raw data is), the main profile,
  the frameworks and routes, and every table the report has (the headline, parity, the bytes per route and cache with
  their encodings and protocols, the first working click with FCP and LCP, the latency per profile and gesture, the
  memory and the context). Each number carries its raw value, its unit and its state: `pending`, `missing`, `failed`
  with the count of failed loads, or `measured`, the four things the Markdown's cells say.
- It is written wherever `REPORT.md` is: into a run's own folder, into `benchmarks/` when a run is published, and as the
  pending file before any run is. The pending file is committed now, and a test fails when the committed file is not
  the writer's output, as it already fails for `REPORT.md` and the README's section.
- `benchmarks/README.md` documents the file and its shape.
- Nothing changes for a developer using the SDK. eqc, the runtime, the web realizer, the Photon shells, the SDKs and the
  templates are untouched, and neither the public surface nor the developer surface moves: the harness is outside the
  main build and ships nothing.

## Capabilities

### Modified Capabilities

- `benchmarks`: the report writer also writes `REPORT.json`, held to its output by a test.

## Impact

- `benchmarks/harness`: the JSON writer and its records, the publisher's three paths, the run folder's file; the tests.
- `benchmarks/REPORT.json`, the pending file; `benchmarks/README.md`; a ledger entry under `docs/ledger/` citing #2274.

## Principles

Follows: one writer for every published number (the JSON asks the run summary the questions the Markdown asks, and is
never written by hand), an instrument that fails beats one that warns (the committed file is compared, not trusted),
and sets are derived (the gestures come from the harness's own catalogue, the routes and frameworks from theirs).

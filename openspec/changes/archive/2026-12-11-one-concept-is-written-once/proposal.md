# Proposal

Closes #2198, a Task under #208, in its first pull request: the instrument, and the runtime's three repeated pairs.
The components' C# pairs are the second pull request.

## Why

Measured on `main` with a copy-paste detector (windows of six consecutive lines of code, blank lines, comments and
imports left out), 3.2% of the runtime's hand-written TypeScript sits in a repeated window, and the C# the transpiled
twins are written from repeats too. Literal repetition is low. What the measure finds is where ONE concept is written
twice, so a change to it has to find both copies:

- the runtime's public entry (`index.ts`) and its internal aggregator (`shared/runtime-exports.ts`) list the same
  vocabulary exports in two files, and a name added to one has to be found and added to the other;
- the wire shape of a node (`shared/nodes.ts`) and the class that builds it (`shared/vocabulary.ts`) declare the same
  fields, the class's configuration type copying the interface's members one by one;
- the sortable list and the drop zone (`dom/sortable.ts`, `dom/drop-zone.ts`) carry the same pointer carry, the same
  keyboard carry and the same install and reset, written twice and edited twice.

Nothing holds the rule: a copy written tomorrow joins them unnoticed. The repository holds its other rules with an
instrument that FAILS against a baseline that may only shrink (`one-type-per-file.baseline.txt`), and this one had none.

## What Changes

- `tests/eQuantic.UI.Web.Tests/Coverage/Repetition/`: `NoRepeatedCodeTests` reads every hand-written `.ts` of the
  runtime (no spec, fixture, `*.generated.ts` or transpiled twin) and the C# the twins come from, finds the windows that
  appear in two places and compares the pairs of files with `repeated-code.baseline.txt`. A pair that is not in the
  baseline, or shares more windows than it records, fails naming both places by file and line; a pair that shrank fails
  until the baseline is regenerated (`EQ_UPDATE_REPEATED_CODE_BASELINE=1`, which refuses a copy and writes only a
  removal). `RepeatedWindowsTests` plants a copied block, a renamed local and the rest, and holds the detector to what it
  says.
- `index.ts` takes the vocabulary and the shared library from `shared/runtime-exports.ts` and lists only what the
  aggregator does not hold.
- A node's configuration type in `vocabulary.ts` is derived from the node's interface in `nodes.ts`.
- The pointer carry and the keyboard carry of `dom/sortable.ts` and `dom/drop-zone.ts` are one implementation in
  `dom/carry.ts`; each controller supplies what it means to land.
- Nothing a developer using the SDK writes changes, and no public C# surface moves.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `working-agreement`: one concept is written once, and the instrument that holds it.

## Impact

- **Tests**: a new guard and its proof in `Web.Tests`, which every CI leg runs whole; a baseline beside it.
- **Served runtime**: 2,173 bytes gzipped smaller, recorded as the change's delta (`ServedRuntimeBudgetTests`).
- **Runtime**: `index.ts`, `shared/nodes.ts`, `shared/vocabulary.ts`, `dom/sortable.ts`, `dom/drop-zone.ts` and the new
  `dom/carry.ts`. Behaviour is unchanged: the runtime's whole suite passes and `component-parity.spec.ts` passes with its
  fixture unregenerated.
- **Public surface**: none.

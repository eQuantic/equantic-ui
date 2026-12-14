# Tasks

## 1. The instrument

- [x] 1.1 `NoRepeatedCodeTests` reads the runtime's hand-written TypeScript and the C# the twins come from, and compares the pairs of files that share windows with `repeated-code.baseline.txt`. Verify: the baseline as written passes
- [x] 1.2 A TypeScript lexer (strings, templates with holes, regular expressions, comments) and Roslyn for C#, so a `//` inside a string or a quote inside a regex never ends a line of code. Verify: `RepeatedWindowsTests` reads each as one token, and an unterminated string stops the lexer naming the file and line
- [x] 1.3 The regenerator writes a removal and refuses a copy. Verify: `RepeatedWindowsTests` regenerates a smaller pair and is refused a new one
- [x] 1.4 Proof both ways. Verify: a planted six-line copy fails naming both places; five lines do not; a renamed local does not hide it; the baseline as written passes

## 2. The runtime's three pairs

- [x] 2.1 `index.ts` and `shared/runtime-exports.ts`: the entry takes the aggregator's names from it. Verify: the runtime's whole suite and `tsc` pass, a bundle of the entry exports the same 581 values, and the baseline loses the pair
- [x] 2.2 `shared/nodes.ts` and `shared/vocabulary.ts`: a node's configuration type is derived from its interface. Verify: `tsc` and the runtime's suite pass, `component-parity.spec.ts` with its fixture unregenerated, and the baseline loses the pair
- [x] 2.3 `dom/drop-zone.ts` and `dom/sortable.ts`: the pointer carry, the keyboard carry and the controller's lifecycle are `dom/carry.ts`. Verify: the sortable and drop-zone specs pass unchanged (but for `keepDimmed`'s import), and the baseline loses the pair
- [x] 2.4 The served runtime weighs 2,173 bytes gzipped less, which `ServedRuntimeBudgetTests` asks a delta of its own for. Verify: `EQ_UPDATE_RUNTIME_BUDGET=1` records it, and the budget's 13 cases pass

## 3. Documentation

- [x] 3.1 `CLAUDE.md` names the guard beside the one-type-per-file rule, and the runtime's review instructions say what to flag
- [x] 3.2 One ledger entry under `docs/ledger/` citing #2198

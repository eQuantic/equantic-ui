## Why

The third of four changes toward #2196 (under #2194 and the 1.0 epic #898); its pull request is part
of #2196. The design and the before numbers are in the first change's design: `openspec/changes/sdk-components-1-a-stateless-static-class-crosses-as-functions/design.md` (under `openspec/changes/archive/` once the first change has shipped).

After the second change, the mechanism works and only the code family has left the core. The rest of
the library still rides in `runtime.js`. That includes 219,938 bytes of the code family itself,
which `Markdown` and the sheet engine still reach through the barrel.

## What Changes

- **BREAKING (internal shape, no developer line):** the generated barrel
  `shared/components/index.ts` goes, and `index.ts` and `runtime-exports.ts` stop re-exporting the
  library. Every component, engine and deferred owner module the core does not import becomes a module
  of the set.
- The core is what the boot reaches. Two guards hold it: every twin in the core is imported by a
  hand-written core module, and no module is in two outputs.
- The served-runtime budget measures the core's closure and comes down to it. It was about 200 KB gzip
  in the scratch measurement, against 426,283 today.
- `docs/FLUTTER-PARITY.md`'s lowering row records the outcome.

## Capabilities

### New Capabilities

(none; `served-runtime` is created by the second change)

### Modified Capabilities

- `served-runtime`: the served runtime is the core the boot reaches, and an SDK component reaches a
  page as a module of its own.

## Impact

- **The runtime**: `index.ts`, `runtime-exports.ts` and `export-parity.spec.ts`.
- **The Server**: the budget, and the core guards in `tests/eQuantic.UI.Server.Tests`.
- **Docs**: `CLAUDE.md`'s Bundle Strategy, the wiki, the parity row, the ledger.
- **Photon**: nothing. **Public surface**: none. **Developer surface**: none.
- **Principles followed**: 9 (the guards fail), 10 (no list of core types), 13 (the barrel goes, with
  nothing kept beside it). None is bent.

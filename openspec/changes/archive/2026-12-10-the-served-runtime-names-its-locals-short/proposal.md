# Proposal

Closes #2195, a Task under #2194.

## Why

Every page downloads the served runtime before its own module, and it weighs 425,490 bytes gzipped, 336,820 with
brotli (#2194). The Server's `BundleRuntime` minifies the bundle's syntax and whitespace, not its identifiers, so every
local variable, parameter and private function keeps the long name it has in the TypeScript. Built with
`--minify-identifiers --keep-names` from the same sources, the bundle is 363,956 bytes gzipped (14.5% less) and 292,761
with brotli (13.1% less).

`--keep-names` matters: a component's identity and the hydration registry read a class's `name`, and a stack trace a
developer reads names the runtime's functions. With it, every class and function keeps its name and only what nothing
reads by name is renamed.

## What Changes

- `src/eQuantic.UI.Server/eQuantic.UI.Server.csproj`: `BundleRuntime` passes `--minify-identifiers` and
  `--keep-names` to both bundles, `runtime.js` and `runtime.dev.js`.
- The served runtime's budget records the drop as this change's delta.
- Nothing a developer using the SDK writes or meets changes. The runtime's source map still leads to its TypeScript and
  on to the C#.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: the bundle's bytes change and its behaviour does not, so no requirement moves. The proof is that the suites
that run the served bundle pass unchanged.)

## Impact

- `src/eQuantic.UI.Server/eQuantic.UI.Server.csproj`
- `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/` (the change's delta)
- `docs/ledger/`

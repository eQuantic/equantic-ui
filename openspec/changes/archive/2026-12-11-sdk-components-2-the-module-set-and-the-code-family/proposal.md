## Why

The second of four changes toward #2196 (under #2194 and the 1.0 epic #898); its pull request is part
of #2196. The design, the before numbers and the order are in the first change's design: `openspec/changes/sdk-components-1-a-stateless-static-class-crosses-as-functions/design.md` (under `openspec/changes/archive/` once the first change has shipped).

Once a factory call reaches its own function alone (the first change), the SDK's components can leave
`runtime.js`. This change builds the mechanism and moves the first family, the code editor's: the
`eQuantic.UI.Code` engine (88 twins, 230,515 bytes of today's runtime), the components built on it,
and the code surface's owner module.

## What Changes

- The Server's `BundleRuntime` builds the core and the module set in one bun build with splitting. Its
  entries are `boot.ts`, `boot.dev.ts`, one per component type out of the core, one per engine
  assembly, and one per deferred owner module. It writes `runtime.modules.json`, which maps each
  exported name to its entry and records the set's hash.
- eqc imports a runtime-provided name from `@equantic/runtime` when the core exports it, and from
  `@equantic/runtime/<Entry>.js` when an entry does. A name the manifest lacks is an `EQ` build error.
- The server serves the set under `/_equantic/runtime/<set hash>/`, and names it in the import map
  with one prefix. The dev runtime shares the core's chunks.
- The SDK copies the set beside the app's modules, the Server package ships it, and the VS Code
  extension's preview follows the import-map prefix to it.
- A hot reload imports every SDK module under its one URL, and `registerLowering` stays strict.
- The barrel keeps exporting everything outside the code family until the third change.

## Capabilities

### New Capabilities

- `served-runtime`: the runtime's set is served under one URL per module, and the dev runtime
  shares the core with the component modules.

### Modified Capabilities

- `module-imports`: a module imports a library type from the module that exports it.
- `hot-reload`: a hot reload imports every SDK module under its one URL.

## Impact

- **eqc**: the import routing reads the manifest (`--runtime-modules`), plus a new `EQ` diagnostic.
- **The runtime**: twins import their siblings from their own files, the code family leaves the
  barrel, and `modules.generated.json` is written by `SharedComponentTranspilationTests`.
- **The Server**: `BundleRuntime`, the embedded set, its route and the import map. `?v=<BuildId>` on
  the runtime goes.
- **The SDK**: `CopyEQuanticRuntime`, and the response file. **The VS Code extension**
  (`extensions/vscode`): its preview maps the prefix.
- **Photon**: nothing. **Public surface**: none expected (RS0016 and RS0017 would name a move).
  **Developer surface**: none.
- **Principles followed**: 1, 4 (the shipped modules are the pinned, executed twins), 9 (the hot-reload
  instrument keeps failing), 10 (the manifest is written from the bundler's graph). None is bent.

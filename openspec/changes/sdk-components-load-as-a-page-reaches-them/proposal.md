## Why

Closes #2196, a sub-issue of #2194 ("A page downloads only the components it reaches, and the served
runtime is its core"), under the 1.0 epic #898.

Every page of an app downloads the whole SDK before its own module loads. The transpiled library
(the components, the charts, the spreadsheet, and the code, sheet and mask engines) ships inside
`runtime.js`, because `index.ts` and `runtime-exports.ts` re-export it whole. Measured on the dashboard
sample built in Release from this tree: `runtime.js` is 1,324,662 bytes raw, 536,853 served gzip and
441,921 served Brotli, and 54.5% of its bytes are transpiled twins. A page that shows one button
downloads the code editor's engine. An app's own components already follow the rule this change
brings to the SDK's: a component, and what only it uses, is a module the page's graph imports where it
reaches it.

## What Changes

- **The served runtime is the core.** `runtime.js` carries the reconciler, the router, the vocabulary,
  the lowering, the .NET compatibility helpers, and the transpiled modules the core itself imports
  (the element engine, the gesture arena, form validation). The core is what `boot.ts` reaches
  through static imports, read from bun's metafile, never a hand-kept list. Measured with the barrel cut
  in a scratch tree: 643,299 bytes raw, 198,166 gzip -9, against 1,324,616 and the budget's 426,283.
- **Every other transpiled type is a module of its own.** The Server's `BundleRuntime` builds the
  core and the component modules in one bun build with splitting. There is one entry per type of the
  component libraries, and one per engine assembly (`eQuantic.UI.Code`, `.Sheet`, `.Masking`). The
  build writes a manifest that maps each exported name to the module that exports it.
- **eqc imports a library type from its module.** A name the core exports is imported from
  `@equantic/runtime`, as today. Any other library name is imported from `@equantic/runtime/<Module>`,
  and the manifest says which module. A name the manifest does not hold is a build error.
- **A factory call imports only the factory it calls.** Today the `UI` factory class is one twin that
  imports 93 modules and 272,693 bytes of the library. Every page that writes `Column(…)` reaches
  all of them. In the sample, 21 pages and the app chunk every page loads import `UI`, so all 32
  pages reach it. eqc writes a static class that holds no state as a
  set of functions, one per method. A call imports the function it calls, so a page that calls
  `Button(…)` reaches `Button` and nothing more. The same rule applies to the generated `AppUI`.
- **The server serves the module set and names it.** The module set is served under
  `/_equantic/runtime/<set hash>/`, with one prefix entry in the import map. The document preloads
  the modules its page and layout reach (`modulepreload`), from the graph the app's build wrote, so a
  first load fetches them at once rather than one import level at a time.
- **The dev runtime shares the core.** `boot.dev.ts` becomes an entry of the same split build, so a
  development page and its component modules hold one copy of the core. Measured: the dev loop adds
  30,308 bytes, and the production closure holds no module of `src/dev`.
- **BREAKING (internal shape, no developer line):** the generated barrel
  `src/eQuantic.UI.Runtime/src/shared/components/index.ts` goes, and so does `@equantic/runtime`'s
  re-export of the library. The VS Code extension's preview (`extensions/vscode`), which reads
  `wwwroot/_equantic/runtime.js`, resolves the set through the same import-map prefix. No app writes
  either import: eqc writes them.

What a developer sees: nothing to write, the same C#, and a page whose first load and navigation
download only the components it uses. Projected on the sample: the home page goes from 1,362,548
bytes raw to about 725,000, and navigating to a page without the code editor downloads no byte of its
engine.

## Capabilities

### New Capabilities

- `served-runtime`: what the served runtime is (the core, decided by what the boot reaches),
  how the SDK's transpiled types reach a page as modules of their own, how the server serves and names
  them, and how a page's document preloads the modules it reaches.

### Modified Capabilities

- `module-imports`: a module imports a library type from the module that exports it, and a call to
  a member of a stateless static class imports that member alone.
- `hot-reload`: a hot reload imports each SDK module under the one URL its runtime set gives it, and a
  page that shows a code surface reloads without a second lowering registration.

## Impact

- **eqc** (`src/eQuantic.UI.Compiler`): the import routing (`TypeScriptEmitter`, around the
  `RuntimeProvidedTypes` branch, and `RuntimeProvidedTypeScanner`) reads the runtime's manifest.
  A stateless static class is emitted as functions. The bundle worker writes each entry's static
  graph for the server.
- **The runtime** (`src/eQuantic.UI.Runtime`): `index.ts` and `shared/runtime-exports.ts` lose
  `export * from './shared/components'`. Core modules that need a transpiled type import it from its
  file, which is already the case for `dom/sortable.ts` and `shared/element-roots.ts`.
  `SharedComponentTranspilationTests` writes each embedded twin's sibling imports from the sibling's
  file rather than the barrel, and writes the module manifest instead of `index.ts`.
- **The Server** (`src/eQuantic.UI.Server`): `BundleRuntime` gains the entries and the metafile. The
  set is embedded and served under its hash. The import map gains one prefix, and the shell gains
  the preload links. The served-runtime budget measures the core's closure.
- **The SDK** (`src/eQuantic.UI.Sdk`): `CopyEQuanticRuntime` copies the module set beside
  `runtime.js`, and the SDK hands eqc the manifest.
- **The VS Code extension** (`extensions/vscode`): its preview maps `@equantic/runtime/` to the set.
- **Photon**: nothing. The native track runs the C# components as .NET and never loads `runtime.js`.
- **Public surface**: no `PublicAPI.Unshipped.txt` is expected to move. The routing, the serving and
  the shell are internal. If an engineer finds a public member of the Server changing, RS0016 or RS0017
  names it, and it goes into the notes. **Developer surface**: `developer-surface.baseline.txt` does not
  move, because the change adds no property, setting or template parameter.
- **Principles followed**: 1 (the developer writes nothing), 2 (the gap is the SDK's, not one app's),
  4 (nothing authored twice: the shipped modules are the pinned, conformance-executed twins), 9 (the
  core is decided by the bundler's own graph, and the guards fail rather than warn), 10 (a module
  comes from the manifest and the semantic model, never from a list of names), 13 (the barrel goes,
  with nothing kept beside it). None is bent.

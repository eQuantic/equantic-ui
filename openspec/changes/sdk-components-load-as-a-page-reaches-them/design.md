## Context

Today a page loads `@equantic/runtime` through the shell's import map
(`/_equantic/runtime.js?v=<BuildId>`). The boot then imports the page's module and the layout's
(`/_equantic/<Page>.js?v=<version>`) and hydrates. eqc writes the page's import of every type the
runtime provides as `import { … } from "@equantic/runtime"` (`TypeScriptEmitter`, the
`RuntimeProvidedTypes` branch, decided by `RuntimeProvidedTypeScanner`). The runtime has every such
name because:

- `src/eQuantic.UI.Runtime/src/index.ts` ends in `export * from './shared/components'`, and
- `shared/runtime-exports.ts`, which every embedded twin imports from, does the same.

`shared/components/` holds 286 transpiled twins. `SharedComponentTranspilationTests` writes them as
eqc's output with the import source rewritten from `@equantic/runtime` to `../runtime-exports`, and
writes the barrel `index.ts`. The Server's `BundleRuntime` bundles `boot.ts` into `runtime.js` and
`boot.dev.ts` into `runtime.dev.js`, two whole bundles with no splitting.

An app's own modules are bundled by eqc's bun worker with `--splitting` and `external:
["@equantic/runtime"]`. A page's module imports app modules and the chunks they share.

The declarative surface is the `UI` static class (`src/eQuantic.UI.Components/UI.cs`, 119 factories).
Its twin `shared/components/UI.ts` is one class whose module imports 210 names, the library included.
An app's generated `AppUI` has the same shape for the app's own components.

### Measured before (this tree, 147d61f9a, Release, `ASPNETCORE_ENVIRONMENT=Production`)

`scripts/measure-page-downloads.py http://127.0.0.1:<port> --modules` against
`samples/DefaultUIDashboard`. It follows the static import graph the browser follows and fetches each
module once per encoding, so the sizes are the bytes the server answers. All 32 routes:

| route | first load raw | gzip | br | modules | navigation from `/` raw | gzip | br | modules |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `/` (PaymentsPage) | 1,362,548 | 551,102 | 454,790 | 4 | 0 | 0 | 0 | 0 |
| `/code` (CodeScreen) | 1,356,450 | 549,662 | 453,370 | 4 | 22,324 | 8,787 | 8,025 | 1 |
| `/sheet` (SheetScreen) | 1,336,543 | 542,112 | 446,401 | 4 | 2,417 | 1,237 | 1,056 | 1 |
| `/declarative` | 1,335,065 | 541,489 | 445,892 | 4 | 939 | 614 | 547 | 1 |
| `/markdown` | 1,338,641 | 543,571 | 447,567 | 4 | 4,515 | 2,696 | 2,222 | 1 |
| `/azulejo` (largest) | 1,357,038 | 548,063 | 451,772 | 6 | 22,912 | 7,188 | 6,427 | 3 |
| `/404` (smallest) | 1,335,000 | 541,467 | 445,850 | 4 | 874 | 592 | 505 | 1 |

Every page's first load is 1,335,000 to 1,362,548 bytes raw. 1,324,662 of them, 97% to 99%, are
`runtime.js`: 536,853 served gzip and 441,921 served Brotli. Navigation adds 0.9 to 23 KB, because
the library was already downloaded at the first load.

`runtime.js` broken down by its metafile (`bun build boot.ts --metafile`, with the Server's own
arguments), by bytes in the output:

| source | bytes | share |
|---|---:|---:|
| transpiled twins (`shared/components`) | 716,164 | 54.5% |
| — `eQuantic.UI.Components` (119 modules) | 306,110 | 23.1% |
| — `eQuantic.UI.Code` (88) | 230,515 | 17.4% |
| — `eQuantic.UI.Sheet` (20) | 69,177 | 5.2% |
| — `eQuantic.UI.Primitives`, transpiled (26) | 44,413 | 3.4% |
| — `eQuantic.UI.Masking` (6) | 24,811 | 1.9% |
| — `eQuantic.UI.Spreadsheets` (8) | 24,575 | 1.9% |
| — `eQuantic.UI.Charts` (10) | 16,563 | 1.3% |
| `utils` | 231,731 | 17.6% |
| hand-written vocabulary (`shared`) | 180,909 | 13.8% |
| `shared/lowering` | 89,954 | 6.8% |
| `dom`, `core`, `router`, `boot.ts`, `eq.ts` | 94,491 | 7.2% |

### Measured experiments (scratch tree, the embedded bun 1.4.3, the Server's minify arguments)

The scratch tree copied the runtime's source and made four edits. It rewrote each twin's
`import { … } from "../runtime-exports"` so a sibling twin comes from `./<Sibling>`. It removed both
`export *` of the library. It pointed `runtime-exports.ts`'s two barrel imports (the element engine,
the validation refusal) at their files. It then built three ways:

| build | files | core closure raw | core gzip -9 |
|---|---:|---:|---:|
| `boot.ts` alone (the core) | 1 | 643,299 | 198,166 |
| split, one entry per twin (286) | 515 (228 chunks) | 647,643 | 200,479 |
| split, one entry per component type, one per engine assembly (142) | 265 (123 chunks) | 647,143 | 200,922 |

What stays in the core with the barrel gone: 21 transpiled modules, 40,781 bytes. They are the
element engine (`BuildOwner`, `NodeElement`, `ComponentElement`, `Element`, `ChildSlots`, `NodeSlots`,
`InheritedElement`, `ElementIds`), the gesture arena (`GestureRouter`, `GestureArena*`,
`GestureRecognizer*`), sort placement (`SortPlacement`, `ZonePlacement`, `SortWords`), the validation
refusal (`FieldError`, `ServerValidationException`) and `CodeLanguageRules`. Hand-written core modules
import each of them.

What a type adds beyond the core, in the two split builds:

| entry | per twin: files, raw, gzip | per family: files, raw, gzip |
|---|---|---|
| `CodeEditor` | 78, 289,357, 73,014 | 17, 279,145, 68,823 |
| `CodeDiff` | 79, 274,477, 70,250 | 13, 263,517, 64,306 |
| `Markdown` | 47, 103,207, 28,226 | 33, 100,950, 26,574 |
| `BarChart` | 15, 44,557, 11,566 | 15, 44,337, 11,440 |
| `DataTable` | 6, 24,326, 6,081 | 6, 24,106, 6,030 |
| `Button` | 3, 4,005, 1,434 | 3, 3,785, 1,367 |
| `Card` | 2, 1,260, 598 | 2, 1,040, 542 |
| **`UI` (the factory class)** | 107, 275,022, 75,244 | 93, 272,693, 72,845 |

The dev entry in the same split build shares the core's chunks. It adds 30,308 bytes, and the
production closure holds no module of `src/dev` (read from the metafile).

Projected per page, after all slices (per-family build, with `UI` split into functions). Each page
reaches the library modules it imports and the factories it calls. This is a projection from the
metafile and the sample's intermediate TypeScript, not a served measurement: the after numbers are
taken with the same script once the slices land.

| page | library beyond core: files, raw, gzip | navigation from `/`: files, raw, gzip |
|---|---|---|
| `/` PaymentsPage | 55, 78,028, 19,382 | (home) |
| `/code` | 38, 325,072, 80,247 | 18, 296,062, 73,580 |
| `/sheet` | 37, 338,454, 84,148 | 17, 309,444, 77,009 |
| `/declarative` | 22, 31,537, 7,820 | 0 |
| `/markdown` | 53, 117,454, 31,113 | 29, 84,796, 23,390 |
| `/charts` | 35, 61,680, 15,804 | 9, 18,085, 5,240 |

So the home page would load about 647,143 + 78,028 = 725,171 bytes of runtime and library, against
1,324,662 today. The code editor's engine arrives only with a page that builds one.

### Measured: the app already transpiles the library, differently

eqc writes TypeScript twins of the SDK's components into every app's intermediate folder
(`samples/DefaultUIDashboard/obj/eQuantic/ts/Button.ts`, …, 76 files beside the app's own). No module
imports them. They are not the bytes the runtime embeds. With imports set aside, `Switch.ts` differs
from the pinned `shared/components/Switch.ts`: the app's copy writes
`width - knob - Math.fround(inset * 2)` where the pinned one writes
`Math.fround(Math.fround(width - knob) - Math.fround(inset * 2))`. `NavigationRail`, `Spreadsheet`,
`StatusBar` and `TreeView` differ too. That copy comes from a compilation that sees less, and Decision 1
rests on it.

## Goals / Non-Goals

**Goals:**

- A page downloads, on first load and on navigation, the core and the modules its graph reaches.
- The core is decided by what the boot reaches, held by tests that fail.
- No page loses a component in a first load, a navigation, a hydration or a hot reload.
- The developer writes nothing, and the shipped modules are the pinned, executed twins.

**Non-Goals:**

- Shrinking the core further (`utils`, the vocabulary, the core lowering). The budget comes down to
  the core measured here, and later work lowers it.
- A deferred import a developer writes (Flutter's `deferred as`). The static graph already says what a
  page reaches.
- Photon. Nothing changes there (Decision 5).

## Flutter's answer, and which tree

This is a question about none of Flutter's three trees (`Widget`, `Element`, `RenderObject`). It is
about how the CODE of the classes behind them reaches the device. Flutter on the web (dart2js) writes
one `main.dart.js`, and splits it only where the developer writes a deferred import
(`import 'x.dart' deferred as x;` and `await x.loadLibrary()`): a library is split by hand, and the
call is asynchronous. `docs/FLUTTER-PARITY.md`'s lowering row (#2197) already records the outcome
Flutter gets for render objects, "the lowering of a node arrives with the module of the node's class".
It says that outcome waits on this issue.

We do better than Flutter's answer, and without its cost. ES modules already give a static graph, so
the split falls where the page's code reaches a type. The developer writes no deferred import and no
`await`. The parity row moves from "until then the runtime's barrel imports them all" to the outcome,
in the same pull request as Slice 3.

## Decisions

### 1. A component module is one per component type, and one per engine assembly, built once by the Server

The module set is built ONCE, in the Server's `BundleRuntime`, as one bun build with `--splitting`.
Its entries are:

- `boot.ts`, which writes `runtime.js`, the core;
- `boot.dev.ts`, which writes `runtime.dev.js`;
- one entry per twin of the component libraries (`eQuantic.UI.Components`, `.Charts`, `.Spreadsheets`);
- one entry per engine assembly (`eQuantic.UI.Code`, `.Sheet`, `.Masking`), a generated module that
  re-exports that assembly's twins;
- one entry per owner module the lowering table declares deferred (`deferredTo(owner)` in
  `shared/lowering/strategies.ts`), such as the code surface's node class. This is what the parity row
  expects to leave the core.

The families come from the C# the twins come from, never from a list. An engine is a vocabulary
namespace other than `eQuantic.UI.Primitives` (`RuntimeProvidedTypeScanner.VocabularyNamespaces`).
The test that writes the twins knows each one's assembly, and it writes the entry list
(`shared/components/modules.generated.json`) where it writes the barrel today. The barrel goes.

Each entry's file is named by the type or the family (`CodeEditor.js`, `eQuantic.UI.Code.js`). Each
shared chunk is `chunks/<name>-<hash>.js`, bun's own naming.

**Per twin, rejected.** It reaches the same bytes as per family (CodeEditor: 289,357 against
279,145), and costs 78 files against 17 for one page that shows a code editor. The engine's 88 twins
are reached together by every component that uses the engine.

**Per family for everything, rejected.** A page that shows a `Button` would download the 306,110
bytes of `eQuantic.UI.Components`.

**Bundled per app, rejected.** The app's bun would bundle the library with the pages, so the chunks
would follow the app's pages rather than the library's entries, which means fewer files. Rejected for
four reasons, all measured or read in this tree:

1. The library twins an app's build writes are another translation (the `Switch.ts` measurement
   above). Bundling them would ship bytes no conformance suite has executed. Bundling the PINNED twins
   per app instead means shipping them as loose modules, with every hand-written module they import
   exported from the core as public runtime surface.
2. bun would then work through about 300 more modules on every build and every save of the served
   eqc. Measured: bun bundled the sample's 22 entry points in 30 to 44 ms (`ModuleBundler`'s
   remarks). The core alone is 248 modules in 17 ms, so this cost is small but paid on every save.
3. A chunk an app's build renames on a save carries an owner module under a new URL, which is exactly
   #2197's hazard (Decision 4). The Server's set never changes while an app runs.
4. The Server's set is the same file for every app on the same SDK, served immutable under its hash.

**Cost accepted:** the set's chunks follow the library's entries, not an app's pages: 123 chunks in
the set. A page downloads only the ones its graph reaches (38 files for the code page in the
projection), and Decision 3 fetches them in parallel.

**How eqc writes the import.** `BundleRuntime` writes `runtime.modules.json` from bun's metafile:
each name an entry exports, mapped to that entry, plus the core's exports. The Server package ships it
at `tools/runtime/`, and a source-tree build finds it in the Server's `wwwroot/`, as `runtime.js` is
found today. eqc reads it where it decides a runtime-provided import today:

- a name the core exports is imported from `@equantic/runtime`;
- any other is imported from `@equantic/runtime/<Entry>`;
- a runtime-provided name the manifest does not hold is a build error (an `EQ` diagnostic), never a
  guessed specifier.

Specifiers are web-only plumbing that no developer reads or writes, so "would this word exist if the
web did not" does not apply to them. They name no vocabulary.

**How the set is served.** The import map gains one prefix entry:
`"@equantic/runtime/": "/_equantic/runtime/<set hash>/"`. `<set hash>` is a hash of the set's files,
written into the manifest by `BundleRuntime`. The core entry stays
`"@equantic/runtime": "/_equantic/runtime/<set hash>/runtime.js"` (or `runtime.dev.js` where the dev
loop is served), so the core and its chunks share one folder and one URL each. The Server embeds the
set and answers `/_equantic/runtime/<set hash>/**` immutable, compressed as `served-assets` requires.
`?v=<BuildId>` on the runtime goes, because the folder carries the identity.

### 2. The core is what the boot reaches, held by tests that fail

The rule: **the core is the static import closure of `boot.ts`**, read from the metafile of the build
that writes it. No list says what is core. The structural cut is that `index.ts` and
`runtime-exports.ts` stop re-exporting the library, and that a twin imports a sibling from the
sibling's file. A core module that needs a twin imports it from its file, as `dom/sortable.ts` and
`shared/element-roots.ts` already do. What is left in the core is then there because a hand-written
module of the core imports it.

Three guards in `tests/eQuantic.UI.Server.Tests`, reading the metafile `BundleRuntime` keeps beside
the bundle:

- **`ServedRuntimeCoreTests.EveryTwinInTheCoreIsImportedByTheCore`**: every transpiled twin in the
  core's closure is imported by a hand-written module of the core. The failure names the twin and its
  importers.
- **`ServedRuntimeCoreTests.NoModuleIsInTwoOutputs`**: no input of the build lands in two output
  files, so a module has one copy and one state.
- **The served-runtime budget** (`Budgets/served-runtime.json`) measures the core's closure (the
  entry and its static chunks) rather than one file. It comes down to the core measured when Slice 3
  lands, about 200 KB gzip at `SmallestSize` against 426,283 today, and it only comes down.

Rejected: a hand-kept list of core types. It is the same failure as the roster in
`runtime-exports.ts` that fell thirteen components behind (its own comment says so).

### 3. Hydration finds a component because the page's graph imports it, and the document preloads that graph

Measured in the runtime: no core module finds a class by name. `$typeId` is the identity a
component instance carries (`core/component-identity.ts`), compared and never looked up. Hydration
builds the page's tree from the page's class, and every class that tree builds is a static import of
the page's module graph. The boot awaits the page's and the layout's module before it hydrates
(`loadPageModule`). So a page cannot hydrate before its component modules have loaded, and hydration
needs no new lookup.

What does change is the waterfall: HTML, then `runtime.js`, then the page's module, then its
component modules, then their chunks. So the document preloads the page's graph:

- eqc's bundle worker already gets each output's static imports from bun. eqc writes
  `wwwroot/_equantic/modules.graph.json` with, for each page and layout module, the closure of its
  static imports, in the app's set and in the runtime's set (through the manifest).
- The server writes one `<link rel="modulepreload" href="…" nonce="…">` per module of the page's and
  the layout's closure, and per chunk of the core, before the boot script.

Rejected: SSR naming the components it rendered in the markup, and the boot importing them before
hydrating. That is a second, dynamic record of what the static graph already holds. It could
disagree with the graph, and it would add an `await` per component.

### 4. One URL per owner module, and a second registration still throws

#2197's note: an owner module evaluated again under a new URL builds a new strategy object, and
`registerLowering` throws for it. **Choice: an owner module is always imported under one URL.** Every
module of the runtime's set, owner modules included, is served under the set's hash. That hash is
fixed by the SDK's build and never by the app's, so no app rebuild, hot reload or navigation can name
an owner module under a second URL within a document. A hot reload reloads the document
(`location.reload`), which starts a fresh module map anyway.

`registerLowering` keeps throwing for a different strategy of the same kind. Rejected: "a registration
from the same owner replaces the earlier one". It would hide two copies of a module, and two copies
are two of its state (`ModuleBundler`'s remarks give the same reason for splitting), such as a code
surface's clipboard or its watched modifiers. The instrument that fails stays.

The test (Slice 1): an end-to-end test hot-reloads the sample's `/code` page. It edits `CodeScreen`'s
C#, waits for the reload, and asserts four things: the edit is on screen; the page hydrated
(`__EQ_HYDRATION__.hydrated`); no error was thrown (no "already has a lowering"); and the code
surface's module was fetched under the same URL before and after (the resource timing entries).

### 5. Photon: nothing changes

The native track runs the C# components as .NET in the shells, and never loads `runtime.js` or a
twin. The factory change (Decision 6) is a change to eqc's JavaScript and leaves the C# `UI` class as
it is. No shell, no native test and no native sample is touched.

### 6. A static class that holds no state crosses as functions, and a call imports the one it calls

The `UI` twin is one class whose module imports 93 library modules. A page that calls any factory
reaches all of them. In the sample, 21 page modules and 3 app chunks import `UI`, and one of those
chunks (`AzulejoScreen-m7vswwtq.js`) is in every page's first load, so all 32 pages reach it. Without
this decision the split saves the sample almost nothing.

**Rule (in eqc, decided by the semantic model):** a static class with no static field, no static
property with a backing store and no static constructor holds no state. Its twin is one module per
method, each exporting a function named `<Class>$<method>`, as a nested type is named
`<Owner>$<Nested>`. A call to such a method imports that function from its module. eqc places each
function in the module set beside the module of the type the method returns. `UI.Button`'s function
rides in `Button`'s entry, and a factory returning a core type (`Column`, `Text`) rides in the core.
For an app, the same rule makes `AppUI`'s functions modules of the app's bundle, which bun splits by
page as it splits any module.

Rejected:

- **Inlining a factory's body at the call.** It is general inlining, with argument order, defaults and
  single evaluation to own, and two factories (`Gap`, `DotBadge`) return another type's static call.
- **Lowering a factory to the constructor it mirrors.** Nine of the 119 factories are not a bare
  `new`: the containers add `children`, `TableViewport` and `RawGestureDetector` set an init tail,
  `Gap` and `DotBadge` forward. It would also need a marker for which classes are factory surfaces.
- **Keeping `UI` whole.** Measured above: 272,693 bytes for every page that writes `Column(…)`.

### 7. Packaging: the developer writes nothing

The Server package ships the set under `tools/runtime/` (the folder, `runtime.js`, `runtime.dev.js`,
the chunks and `runtime.modules.json`) and embeds the same files for serving. The SDK's
`CopyEQuanticRuntime` copies the set's folder beside the app's modules, as it copies `runtime.js`
today, for the tools that load them outside a server. No `PackageReference`, property, setting or
template parameter is added, so `developer-surface.baseline.txt` does not move. `eqc` takes the
manifest's path in its response file (`--runtime-modules`), and the SDK writes that argument, not the
developer.

### 8. Slices

| slice | what | points | proof |
|---|---|---:|---|
| 1 | The module set, the manifest, the serving, the dev runtime in one build, eqc's routing, and the code family out of the core (`eQuantic.UI.Code`, the components built on it, the code surface's owner module) | 8 | the sample's `/code` and `/diff` first load and navigation in a browser; the hot reload of `/code`; the Conformance suite; the measuring script |
| 2 | Stateless static classes cross as functions (`UI`, `ChartsUI`, `AppUI`) | 5 | the component pins and the Conformance suite on both sides; every sample page served |
| 3 | The rest of the library and the other deferred owner modules out of the core; the core guards; the budget lowered; the parity row | 5 | every sample's pages, first load, navigation and hydration (`__EQ_HYDRATION__`); the budget |
| 4 | The document preloads the page's graph | 3 | the measuring script before and after; a browser's resource timing shows the page's modules fetched in one round; CSP holds |

Slice 1 keeps the barrel for everything but the code family. The core then still reaches the code
family's modules that the rest reaches (Markdown builds a `CodeBlock`), and bun keeps those in a chunk
of the core. Measured: 219,938 of the family's 301,270 bytes are still reached by the rest of the library:
`Markdown` imports `CodeBlock`, and the sheet engine (`SheetController`, `SheetNameBox`) and
`EntryLines` import `CodeEditorController`. Slice 1 proves the mechanism, and Slice 3 takes the bytes.
The sheet engine reaching the code editor's controller is also why the `/sheet` page's projection
carries most of the code engine.

## Risks / Trade-offs

- **More requests.** A first load goes from 4 modules to about 40 to 60 (projection). HTTP/2
  multiplexes them, and Slice 4 fetches them in one round. The measuring script reports the count, so
  a regression shows.
- **A twin in two outputs.** If the cut misses a barrel import, a twin can land both in the core and
  in a component chunk, which means two states. `NoModuleIsInTwoOutputs` fails on it.
- **A runtime-provided name missing from the manifest** fails the app's build. The manifest is written
  from the same metafile as the bundle, so they cannot disagree, and the error names the type.
- **Tools outside the server.** The VS Code extension's preview (`extensions/vscode/src/project.ts`
  and `extension.ts`) reads `wwwroot/_equantic/runtime.js`, the copy the SDK writes, or the Server's
  `wwwroot/runtime.js`, or its own bundled `runtime/runtime.js`. It must resolve `@equantic/runtime/…`
  through the same prefix to the set's folder. Slice 1 changes it in the same pull request.
- **CSP.** A `modulepreload` link is fetched under `script-src`. The links carry the page's nonce.
  (Not measured: Slice 4 proves it against the strict policy the sample serves.)
- **Hot reload with a changed SDK**: a framework developer who edits the runtime gets a new set hash,
  and the next reload gets a new document. A page is never handed two sets.

## Migration Plan

Each slice is its own pull request, in order. Before Slice 3, an app built against Slice 1's SDK
works, because the barrel still exports what has not moved. There is no developer migration line: no
app writes these imports. Rollback is a revert of the slice, since nothing persists.

## Open Questions

- **The archive across four pull requests.** The working agreement archives a change in the pull
  request that makes it true. Recommended: when Slice 1 starts, the engineer splits this change into
  one change per slice, moving the requirements each slice makes true, and archives each with its slice. Slice 1 makes
  true `served-runtime`'s "served under one URL per module" and "dev runtime shares the core",
  `module-imports`' first requirement and `hot-reload`'s. Slice 2 makes true `module-imports`' second.
  Slice 3 makes true "the served runtime is the core" and "a module of its own". Slice 4 makes true
  "the document preloads".
- **The exact stateless-static-class rule.** Does a `const` field, which C# bakes in, count as state?
  (It should not.) And does the rule reach a static class of the app that is not a factory surface?
  The recommendation is yes, by the same rule, proved by the Conformance suite, since bun then drops
  what a page does not call. The engineer measures the pin churn on the samples before choosing to
  restrict it.
- **The extension's bundled runtime** (`extensions/vscode/runtime/runtime.js`): whether the extension
  packs the whole set or reads the app's copy alone. The engineer decides this when packing the
  extension. Either way it must hold the set's folder, not one file.

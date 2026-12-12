## Why

Closes #2197, a sub-issue of #2194 (the served runtime carries every component a page might use).

The browser's half of the web realizer, `src/eQuantic.UI.Runtime/src/shared/lowering.ts`, lowers
every one of the vocabulary's 64 node kinds to the DOM in one module: 7,095 lines, 224 functions, a
`switch (node.nodeKind)` of 64 case labels ending in `assertNever`, and a second switch on the kind
(`settleParts`) for the naming walk. It is the largest input of the served runtime, 126,396 of the
1,736,798 bytes bun writes (measured on f9230c684 with the embedded bun 1.4.3 and the Server's own
bundle arguments).

That shape has two costs:

- **Every node kind added edits the same switch.** The module is open to no extension, and every
  pull request that adds a node meets every other one there.
- **No page can carry less than all of it.** When #2196 makes each SDK component a module a page
  imports where it reaches it, the lowering of a node the page never shows would still ship in the
  core, because the switch names every kind. Measured: the lowering of the sixteen kinds that only
  some components or an app's own call produce is 74,038 bytes of the bundle (17,770 gzipped), and
  none of it can leave while one switch holds it.

The compiler settled this shape for itself: a strategy per construct, and a coverage suite that
enumerates and fails. The realizer is held to the same bar.

## What Changes

- **A strategy per node kind.** Each kind is lowered by a strategy registered under its kind (a
  `lower` and, where the naming walk needs one, a `settle`), in a module of its family. The core
  families mirror the C# `WebLoweringVisitor` partial files one to one (Containers, Graphics,
  Interaction, Semantics, Text, and the visitor's own file for `component` and `inherited`), so a
  reader goes from `WebLoweringVisitor.Text.cs` to `lowering/text.ts`.
- **One exhaustive table, two kinds of entry.** The walk dispatches through one table typed over
  the generated `NodeKind` union: every kind has an entry, or `tsc` fails, as `assertNever` made it
  fail. An entry is either the strategy itself (a core kind) or a declaration that the kind is
  DEFERRED to an owner module, which registers the strategy when it loads.
- **A deferred kind's lowering rides the module of its node's class.** The first deferred set is
  sixteen kinds (code surface, sheet surface, table viewport and cell, sortable and item, drop zone
  and drag item, canvas, web frame, camera preview, listener, raw gesture detector, layout builder,
  custom single- and multi-child layout). Their classes leave `vocabulary.ts` for modules of their
  own, and each of those imports its lowering. No core module imports either. A node of such a kind
  can only exist once its class's module has run, so its lowering is registered before any walk,
  hydration's included, can meet it.
- **A loud failure, never a silent element.** A deferred kind lowered before its owner loaded throws,
  naming the kind and the module that registers it.
- **A suite that enumerates.** `node-kinds.generated.ts` also writes the kinds as a list
  (`NODE_KINDS`); a vitest suite walks it and fails on a kind with no core strategy and no owner, on
  an owner that does not register its kind, and on a core module that imports a deferred one.
- `lowering.ts` goes. `shared/lowering/index.ts` is the module every `./lowering` import already
  names, so no importer changes. No DOM changes: SSR, hydration and every pin hold byte for byte.

For a developer using the SDK nothing changes: the C# they write, the settings and the DOM the
browser holds are the same. Once #2196 lands, a page that shows none of the deferred nodes stops
downloading their lowering.

## Capabilities

### New Capabilities

- `web-lowering`: how the browser's half of the web realizer reaches the lowering of every node kind
  the vocabulary declares: none missing, a deferred one loaded with the code that builds its node,
  and a loud failure when one is lowered before its lowering has loaded.

### Modified Capabilities

None.

## Impact

- **The runtime** (`src/eQuantic.UI.Runtime/src/shared/`): `lowering.ts` becomes the folder
  `lowering/`; sixteen node classes leave `vocabulary.ts` for modules of their own;
  `runtime-exports.ts` re-exports them from there under the same names.
- **The generator** `NodeKindTsGenerator` (`src/eQuantic.UI.Web.Build`) writes `NODE_KINDS` beside
  the union, and its pin (`NodeKindTsGeneratorTests`) is regenerated with `EQ_UPDATE_NODE_KINDS_TS=1`.
- **Tests that read a runtime file by path** follow the code: `WrapperLayoutTransparencyTests`,
  `FloatSeamsTests`, `VocabularyConfigShapeTests`, `VocabularyMirrorShapeTests`,
  `RuntimeSourceMapTests`; and the docs whose citations name `lowering.ts` (the citation guards in
  `DocsIndexTests` fail until each is re-pointed).
- **Not reached:** the C# `WebRealizer` and `WebLoweringVisitor` (left as they are, see design.md),
  eqc, the Server, the SDKs, the templates, Photon.
- **Surface:** no `PublicAPI.Unshipped.txt` moves (the runtime is TypeScript and declares none) and
  `developer-surface.baseline.txt` does not move. Nothing breaks, so there is no migration line.
- **The served runtime's size** moves by the registry's few hundred bytes at most in this change;
  every byte of the deferred lowering is still inside `runtime.js` until #2196 takes the components
  out of it.

Principles followed (docs/PRINCIPLES.md): 2 (the general capability, a node kind's lowering, never
one component's), 6 (Flutter's answer: a `RenderObjectWidget` brings its own `createRenderObject`,
and the tree-shaker drops what no code constructs), 9 (the structural fix, the instrument that fails,
the transpiler's strategy per construct as the bar), 10 (the suite enumerates the generated kinds,
never a hand list), 13 (`lowering.ts` goes whole, nothing kept beside it). None is bent: the deferred
owners are a declaration the compiler checks for completeness, not a skip-list.

## Context

The web realizer has two halves that must write the same DOM, because hydration adopts the server's
markup by comparing it with what the browser lowers:

- the C# `WebRealizer` (`src/eQuantic.UI.Web`), which renders on the server through
  `WebLoweringVisitor`, a visitor over `IVisualNodeVisitor<TState, TResult>` split into partial
  files by family (`.Containers.cs` 1,634 lines, `.Interaction.cs` 1,211, `.Text.cs` 584,
  `.Graphics.cs` 569, `.Table.cs` 283, `.Semantics.cs` 135, `.Zones.cs` 72, and the visitor's own file
  556). A node added to the vocabulary is a compile error there until it has its `Visit`.
- its TypeScript twin, `src/eQuantic.UI.Runtime/src/shared/lowering.ts`: one module of 7,095 lines
  and 224 functions. `lowerNodeKind` switches on `node.nodeKind` (64 case labels, one per kind of the
  generated `NodeKind` union) and ends in `assertNever`, which makes a missing kind a `tsc` error.
  `settleParts` switches on the kind a second time for the naming walk. Five more switches ask
  layout questions about a child's kind (`layerCore`, `cappedByTheStack`, `fixedSize`, `capsAt`,
  `fills`).

`docs/VOCABULARY-DISPATCH-PLAN.md` is the plan that gave every dispatch over the vocabulary a door
the compiler checks; it says why the browser cannot have a visitor (class names do not survive
bundling) and settled for the generated union and `assertNever`. This change keeps that guarantee
and changes the dispatch's shape.

**Which tree.** In Flutter's three trees, the question is the step from the first tree (our
`VisualNode`, Flutter's `Widget`) to the target's render tree (the DOM, which plays the part of
Flutter's third tree, `RenderObject`). It is not about the element tree (`Element`, our element
engine), whose children's slots already have their own exhaustive arms (`element-tree` spec).

**Flutter's answer.** A `RenderObjectWidget` brings its own `createRenderObject` and
`updateRenderObject`: the lowering of a widget is a member of the widget's class, so the dispatch is
a virtual call, and Dart's AOT tree-shaker drops the render object of every widget no code
constructs. `docs/FLUTTER-PARITY.md` has no row for this yet (rows 55 and 69 are the nearest: the
node shapes, and "the vocabulary is the extension point"). We cannot copy it as it is: the vocabulary
is target-neutral (Primitives has no DOM, and the C# side keeps the DOM out of the node by the
visitor). We can copy its outcome: the lowering of a node arrives with the module of the node's
class, so a page that constructs no such node never loads it.

## Goals / Non-Goals

**Goals:**

- Each node kind is lowered by a strategy of its own, registered under its kind, in a module of its
  family (single responsibility; a new kind adds a strategy and edits no switch).
- A missing kind still fails the build: no loss of the `assertNever` guarantee.
- A kind that only some pages show has its lowering outside every core module, so #2196 can leave
  it out of `runtime.js`.
- The DOM does not move by a byte, on the server or in the browser.

**Non-Goals:**

- Taking anything out of `runtime.js`. That is #2196: until the components are modules a page
  imports, every owner module is still reached from the runtime's barrel.
- Reshaping the C# `WebLoweringVisitor` (see Decision 6).
- The five layout questions about a child's kind (`fills` and its siblings). They stay where the
  containers family reads them (Open Question 2).
- `--minify-identifiers` (#2194's second finding), which is its own change.

## Decisions

### 1. One exhaustive table, whose entry is a strategy or a declared owner (chosen)

The walk dispatches through one table typed over every `NodeKind`:

```ts
// lowering/registry.ts (a leaf: it imports types only)
export interface LoweringStrategy<K extends NodeKind> {
  lower(node: NodeOfKind<K>, walk: Walk): HtmlNode | null;
  settle?(node: NodeOfKind<K>, lowered: HtmlNode, mark: PartsMark, path: string): void;
}
export interface DeferredLowering { readonly owner: string } // the module that registers it

// lowering/strategies.ts: every kind, or tsc fails, exactly as assertNever failed
export const STRATEGIES = {
  box: boxStrategy,
  row: flexStrategy, column: flexStrategy,
  codeSurface: deferredTo('shared/code-surface-node'),
  /* ...every NodeKind... */
} satisfies { [K in NodeKind]: LoweringStrategy<K> | DeferredLowering };
```

`NodeOfKind<K>` is a map from each kind to its `nodes.ts` interface, declared beside the table and
checked complete against `NodeKind` the same way; it removes the `as unknown as` casts the switch
carries today. `DeferredKind` is derived from the table (the keys whose entry is a
`DeferredLowering`), so `registerLowering<K extends DeferredKind>(kind, strategy)` cannot register a
core kind, and a kind cannot be both.

The guarantee, kind by kind: a kind the vocabulary gains is a key the table lacks, which is a type
error until it has a strategy or an owner (compile time, as today). An owner that does not register
its kind, or a core module that imports a deferred lowering, is a suite failure (Decision 4). A
deferred kind lowered before its owner ran throws (Decision 3).

**Alternatives weighed.**

- **B. Every deferred entry a dynamic `import()`, preloaded before the walk.** The table keeps
  `codeSurface: () => import('./code-surface')`, and bun's `--splitting` makes each a chunk. Its
  strength is that the table alone holds every kind, with no owner. Its cost: lowering is
  synchronous, and a render cannot wait for a chunk. Hydration would need the server to write the
  deferred kinds a page holds into the payload (a C# change, a new field in the hydration contract)
  and the boot to await them. A client render that brings a new node in (a state change that opens a
  code editor) would have to draw nothing, then draw again. That breaks the byte-for-byte promise,
  or else it needs a suspension mechanism the reconciler does not have. Rejected: it adds a moving
  part to hydration to solve what the static import graph already solves.
- **C. The owner is the component that produces the node.** `CodeEditor.ts` would import the code
  surface's lowering. But the components are transpiled from C# and are never edited by hand, and an
  app may build a `CodeSurface` itself (it is vocabulary, with `ICodeSurfaceModel`). That app's page
  would import no component and meet the loud failure. Rejected: the node's class is the one place
  every producer passes through.
- **D. Keep the switch and send the deferred arms to a lookup.** It keeps the check and gives a hook,
  but it fails goal 1: every kind still edits one function. Rejected.
- **The brief's candidate, a core table over `Exclude<NodeKind, DeferredKind>` and a separate owner
  record**, holds the same guarantee with two declarations that must agree. Decision 1 is the same
  idea with one declaration: a kind moves from core to deferred by changing its own entry.

### 2. A deferred kind's owner is its node's class module

A node of a deferred kind exists only once something has called `new CodeSurface(...)`, and that
needs the class's module to have run. So that module carries the lowering:

```ts
// shared/code-surface-node.ts
import { VisualNode } from './vocabulary';
import './lowering/code-surface'; // registers the code surface's strategy
export class CodeSurface extends VisualNode { /* moved unchanged from vocabulary.ts */ }
```

`vocabulary.ts` keeps every other class and imports none of the deferred class modules.
`runtime-exports.ts` re-exports them under the same names, so no transpiled component and no pin
changes. The production code builds these nodes only through their classes. `nodes.ts` holds
interfaces, and the 7 specs that build a deferred node as a plain object import its owner module,
which is the guarantee working as designed.

**How a served page hydrates a deferred node.** The boot awaits `loadAndMountPage`, which imports the
page's module before it mounts or hydrates (`boot.ts`, the `await loadAndMountPage(root, pageName,
config)` before `settleDensity`). The page's module statically imports everything it builds through,
so every class module it can construct has run before the walk starts, and with it every lowering
those classes own. Navigation is the same: the router awaits the page's module first. Hot reload
re-imports the app's modules, never the runtime's, so a registration is never repeated. A second
registration of a kind with another strategy throws anyway, and the same one is accepted. Nothing
needs to know ahead of time which kinds a page holds, and the server writes nothing new.

### 3. The walk, the registry and the loud failure

- `lowering/walk.ts` keeps what belongs to the walk and to no kind: `lowerVisualNode`,
  `relowerBuilt`, the funnel (`lowerNode`, `decorate`, the records of `lowered-records.ts`), the
  mixing seam for a foreign node with no `nodeKind`, and the default settle (`otherLowered`).
- **The walk's ambient state stops being module `let`s.** `placing`, `simulatedState`,
  `inDisabledControl`, `inControl`, `inEnabledControl` and `enclosingGates` are assigned by the
  strategies of several families today. An ES module binding cannot be assigned from another module,
  so they become fields of one walk-state object owned by `walk.ts` (`WalkAmbients` already names
  five of them). State that only one family uses moves with it: `resting` and `watchingModifiers`
  go to the code surface, `gradientDefs` and `knownGradients` to Graphics.
- The pending placement rule that the switch reads ahead of dispatch (`placing`, for an
  `AdaptiveNode` a container placed) is handed to the adaptive strategy on the walk, so the walk does
  not import a family.
- The lookup is a `Map` filled once from `STRATEGIES` and by `registerLowering`. A miss on a
  `DeferredLowering` entry throws:
  `The node kind 'codeSurface' was lowered before its lowering loaded: shared/code-surface-node
  registers it, and no module this page loaded has imported it.`
  A kind outside the union still throws through `assertNever`, with today's message.
- `settleParts` dissolves into the optional `settle` of the nine strategies it names (`labelPart`,
  `descriptionPart`, `group`, `liveRegion`, `overlay`, `textEntry`, `pressable`, `adjustable`,
  `anchored`).

### 4. The suite that enumerates, and why the generator writes a list

The union is erased at run time, so `NodeKindTsGenerator` also writes
`export const NODE_KINDS = [...] as const` and derives `NodeKind` from it. Then
`lowering-strategies.spec.ts`:

1. walks `NODE_KINDS` and fails on a kind with no entry (redundant with `tsc`, and it catches an
   `as any`);
2. for each `DeferredLowering` entry, imports the owner module in a fresh module graph
   (`vi.resetModules()`) and fails unless the kind is then registered;
3. reads the import graph of the runtime's source (the specs already read files with `node:fs`) and
   fails if a module reached from `lowering/index.ts` without crossing an owner module is a deferred
   lowering, or if a deferred lowering is imported by anything but its owner;
4. lowers a code surface node with its owner not loaded and expects the error of Decision 3.

`NODE_KINDS` is imported only by the suite, so the bundle drops it.

### 5. The modules, mirroring the C# partial files

| C# file | `shared/lowering/` module | kinds |
|---|---|---|
| `WebLoweringVisitor.cs` | `walk.ts`, `tree.ts` | `component`, `inherited` |
| `.Containers.cs` | `containers.ts` | box, row, column, stack, grid, adaptive, pinned, safeArea, anchored, scrollView, overlay, positioned, flexible, spacer, layoutId |
| `.Graphics.cs` | `graphics.ts` | icon, vector, image, spinner, drawing |
| `.Interaction.cs` | `interaction.ts` | pressable, link, hoverable, dropTarget, contextTarget, adjustable, progress, liveRegion, group, navigable, shortcut, draggable, dragDismiss, presence, loopMotion, inView, inFlow, simulated, opacityMask |
| `.Semantics.cs` | `semantics.ts` | mergeSemantics, excludeSemantics, labelPart, descriptionPart, semantics |
| `.Text.cs` | `text.ts` | text, textEntry |
| deferred | `code-surface.ts`, `sheet-surface.ts`, `text-door.ts` (helpers the two share) | codeSurface, sheetSurface |
| `.Table.cs` (deferred) | `table.ts` | tableViewport, tableViewCell |
| `.Zones.cs` (deferred) | `zones.ts` | dropZone, dragItem |
| deferred | `sortable.ts`, `canvas.ts`, `web-frame.ts`, `camera-preview.ts`, `listener.ts`, `raw-gesture-detector.ts`, `layout-builder.ts`, `custom-layout.ts` | one family each |

Shared helpers that many families use (`element`, `atomicAttrs`, `px`, borders, shadows,
backgrounds, transitions, the style diff) go to `lowering/styles.ts`, a module that imports no family.
`index.ts` re-exports what importers use today (`lowerVisualNode`, `relowerBuilt`,
`renderContainedFailure`, `LoweringContext`, `px`, `num`, `tokenValue`, `gradientId`) and imports
`strategies.ts`. Every `from './lowering'` already resolves to it (`moduleResolution: bundler`).
Owner modules for the deferred classes are flat in `shared/`, as the folder's convention is:
`code-surface-node.ts`, `sheet-surface-node.ts`, `table-nodes.ts`, `sortable-nodes.ts`,
`zone-nodes.ts`, `canvas-node.ts`, `web-frame-node.ts`, `camera-preview-node.ts`, `listener-node.ts`,
`raw-gesture-detector-node.ts`, `layout-builder-node.ts`, `custom-layout-nodes.ts`. Kinds that are
always built together share one owner (a cell lives in a viewport, an item in its list or zone).

### 6. The C# side stays as it is

The C# visitor already has what this change gives the TypeScript side: a door per kind that the
compiler checks (`IVisualNodeVisitor`), and family files. It runs on the server, where there is no
bundle to split. Reshaping it would move no byte, and it would put the SSR pins at risk for no
reader's gain. The mirror goes the other way: the TypeScript modules take the C# file names, and
each strategy's doc comment names its C# twin (`C# twin: WebLoweringVisitor.Table.cs LowerTableViewport`),
as the code does today.

### 7. The first deferred set, measured

The method: on f9230c684, the embedded bun 1.4.3 and the Server's arguments
(`bun build boot.ts --entry-naming 'runtime.[ext]' --minify-syntax --minify-whitespace`, with
`--metafile`). The base bundle is 1,736,798 bytes (gzip -9: 425,490; brotli -11: 336,820), and
`lowering.ts` is 126,396 bytes of it. For each kind, its arms were removed from the switch in a
scratch copy, the copy was bundled again, and the two metafiles were compared. Bun's tree-shaking
drops the functions, and the modules, that only that arm reached. This measures the LOWERING side
only: the components that produce the node are #2196's measurement.

| kinds | bundle bytes their lowering costs | where, beyond `lowering.ts` |
|---|---:|---|
| codeSurface + sheetSurface | 19,868 (8,764 and 5,456 alone; the rest is the text door they share) | code-surface-clipboard |
| rawGestureDetector + listener | 15,147 (8,671 and 3,519 alone) | gesture-arena 7,936, pointer-listener 4,875, listener-hits 816 |
| sortable + sortableItem | 9,795 | dom/sortable 7,665 |
| dropZone + dragItem | 8,383 | dom/drop-zone 6,094 |
| tableViewport (+ cell) | 6,346 | table-viewports 603 |
| customMulti/SingleChildLayout | 3,899 | custom-layouts 2,853 |
| webFrame | 3,846 | frame-channels 1,378 |
| canvas | 2,429 | canvas-surface 686 |
| layoutBuilder | 1,998 | layout-builders 2,344 |
| cameraPreview | 652 | |
| **the sixteen together** | **74,038 raw, 17,770 gzip, 13,960 brotli** | `lowering.ts` loses 37,544 (29.7%) |
| the same set without listener, raw gesture detector and the three builders (eleven kinds) | 52,195 raw, 12,075 gzip, 9,175 brotli | `lowering.ts` loses 34,567 |

Which producers each one has (the transpiled library, `new X(` in `shared/components/`): codeSurface,
CodeEditor, CodeDiff, FormulaBar, NameBox; sheetSurface, Spreadsheet; tableViewport, TableView;
tableViewCell, TableView and Spreadsheet; sortable and sortableItem, DataTable and TreeView; canvas,
BarChart. For webFrame, cameraPreview, dropZone, dragItem, listener, rawGestureDetector, layoutBuilder
and the custom layouts, none: only the factory surface, so only an app's own call.

The heaviest core kinds, for a later round once #2196 can measure pages: stack 5,538, pressable
4,228, anchored 4,193, mergeSemantics 3,929, drawing 3,777, text 3,740, contextTarget 3,157,
navigable 3,107, textEntry 2,784, scrollView 2,736, dropTarget 2,416. Each is produced by a dozen
components, or by every page. Markdown and Mermaid produce no node kind of their own (grid, text,
link), so their weight is the component's, which is #2196's.

### 8. How parity is proved

The refactor moves code and no rule, so the nets that compare the two halves have to hold without a
regeneration:

- `component-parity.spec.ts` against `component-parity.fixture.json`, which the C#
  `ComponentParityFixtureTests` writes (both halves, class for class);
- the runtime's whole vitest suite (`dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`), whose
  lowering specs pin the DOM of every kind;
- `tests/eQuantic.UI.Web.Tests` (the realizer, the web frame fixtures, the naming parts, the
  wrapper-transparency reading of `fills`);
- `tests/eQuantic.UI.Conformance.Tests`, which runs every case on the served `runtime.js`;
- `tests/eQuantic.UI.Server.Tests` (served pages, `ServedRuntimeBudgetTests`) and the e2e
  `ssr-hydration.spec.ts` on `tests/HydrationSite`, where a page that draws over its markup fails;
- the transpiled pins (`EQ_UPDATE_TRANSPILED`), which must not move: no component changes.

No `EQ_UPDATE_*` variable is set in this change except `EQ_UPDATE_NODE_KINDS_TS=1`, for the list the
generator gains.

## Risks / Trade-offs

- **A cycle through the lowering** has broken this runtime three times ("Class extends value
  undefined", `css-values.ts` says so). Mitigation: `registry.ts` and `styles.ts` import no family;
  no family calls into `walk.ts` while its module is being evaluated; no core module imports a
  deferred class module, which the suite holds (Decision 4.3). A deferred class module imports
  `vocabulary.ts`, never the reverse.
- **A table lookup instead of a switch** on every node. Not measured. The perf specs
  (`spreadsheet-perf.spec.ts`, `table-viewport-perf.spec.ts`) run before and after the slice that
  introduces the table, and the numbers go in the pull request.
- **The bundle may grow** by the table and the strategy objects. Measure it at the end of slice 2.
  If `ServedRuntimeBudgetTests` refuses it, regenerate with `EQ_UPDATE_RUNTIME_BUDGET=1` and an
  `EQ_RUNTIME_BOUGHT` sentence: "a strategy per node kind (#2197)".
- **Citations of `lowering.ts`** in the docs (40 in `HANDOFF-FIDELITY-AUDIT.md`, 8 in
  `ARCHITECTURE-AUDIT.md`, and the plans and the wiki's Architecture page in five languages). The
  citation guards of `DocsIndexTests` fail until each one names the module that now holds its line.
  That is work, and it is what makes the move visible.
- **Source maps**: `RuntimeSourceMapTests` expects `shared/lowering.ts` among the sources. It names a
  module of the folder instead. `dev/frame-owner.ts` maps a runtime path to a short name, and its
  example and spec name the new path.

## Migration Plan

None for an app: no surface moves, and no DOM changes. The slices in `tasks.md` each leave every
suite green, so the work can stop after any of them.

## Open Questions

1. **The factory surface pins the classes in the core.** App code calls `UI.codeSurface(...)`
   (`FactoryAuthoringTests`: `using static eQuantic.UI.Components.UI` emits `UI.column(…)`), and
   `UI.ts` imports every vocabulary class. As long as `UI` is one module in the core, every owner
   module is too. #2196 has to split it, or have eqc write a factory call as its constructor. That is
   #2196's decision, and this design is unaffected by which way it goes: the owner stays the class.
2. **The five layout questions about a child's kind** (`fills`, `layerCore`, `capsAt`,
   `cappedByTheStack`, `fixedSize`) could become optional members of the strategy, so a new kind
   answers them where it is lowered. They hold no heavy code and mention deferred kinds only by
   their strings. The `layout` spec pins `fills` ("a case for its node kind, or a test fails"), and
   `WrapperLayoutTransparencyTests` reads them from source. Left in `containers.ts` here. Are they
   worth a slice of their own?
3. **Whether navigable and drawing join the deferred set.** Each is about 3 KB, and each has
   producers that many pages load (Calendar and TreeView; CodeBlock and an app's artwork). Decide
   from #2196's per-page measurement, not from here.
4. **Did #2197 mean component owners?** Its text says the strategy "can split with the component
   that uses it". Decision 2 picks the node's class instead, which every such component imports, and
   which also covers an app that builds the node itself. The owner of #2196 should confirm that this
   is the reading they want.

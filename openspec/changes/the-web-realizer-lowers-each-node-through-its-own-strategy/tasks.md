Every build and suite below runs through the host's lock, kept exactly so:
`python3 scripts/one-build-at-a-time.py -- <command>`. `TestRuntime` means
`dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`. Each group leaves every suite green, so the
work can stop safely after any of them. No group sets an `EQ_UPDATE_*` variable except the ones it
names. A pin that moves anywhere else is a defect of the group, not a regeneration.

## 1. The walk's state becomes one object (in place, in `lowering.ts`)

- [x] 1.1 Record the baseline before any edit: the perf specs (`spreadsheet-perf.spec.ts`,
      `table-viewport-perf.spec.ts`) and the bundle bytes with a metafile, using the Server's own
      bun arguments (design.md, Decision 7).
- [x] 1.2 Gather `placing`, `simulatedState`, `inDisabledControl`, `inControl`, `inEnabledControl` and
      `enclosingGates` into one walk-state object read and written through the walk.
      `walkAmbients`/`setWalkAmbients` read and write that object. Move `resting` and
      `watchingModifiers` next to the code surface's functions, and `gradientDefs` and
      `knownGradients` next to the graphics functions. No logic changes.
- [x] 1.3 Check: `TestRuntime` green, `dotnet test tests/eQuantic.UI.Web.Tests` green, and
      `component-parity.spec.ts` passing with its fixture unregenerated.

## 2. The table (still one file)

- [x] 2.1 `NodeOfKind<K>`: map each kind to its `nodes.ts` interface, and check it complete against
      `NodeKind` at compile time.
- [x] 2.2 `LoweringStrategy<K>` (`lower`, optional `settle`) and `STRATEGIES`, typed
      `satisfies { [K in NodeKind]: LoweringStrategy<K> }`. Each entry calls the function its case
      called, with the same arguments, and the `as unknown as` casts go.
- [x] 2.3 `lowerNodeKind` dispatches through the table. The mixing seam (no `nodeKind`) and the
      pending placement rule stay ahead of the dispatch, and the rule is handed to the adaptive
      strategy on the walk. A kind outside the union still reaches `assertNever`.
- [x] 2.4 `settleParts` dissolves into the `settle` of its nine kinds, and the walk's default is
      `otherLowered`.
- [x] 2.5 Prove the compile-time door. Remove one entry and `tsc` fails naming the kind; put it back.
      Do the same with a plausible wrong one, an entry typed with another kind's interface.
- [x] 2.6 Check: `TestRuntime`, `tests/eQuantic.UI.Web.Tests`, `tests/eQuantic.UI.Conformance.Tests`,
      and `tests/eQuantic.UI.Server.Tests` (`ServedRuntimeBudgetTests` included) all green. Run the
      perf specs again and write the numbers against 1.1 in the pull request. If the budget refuses
      the growth, regenerate it with `EQ_UPDATE_RUNTIME_BUDGET=1` and `EQ_RUNTIME_BOUGHT="a strategy
      per node kind (#2197)"`.

## 3. The folder: `lowering.ts` becomes `shared/lowering/`

- [x] 3.1 Split the file into `lowering/index.ts` (today's exports, and it imports `strategies.ts`),
      `walk.ts`, `registry.ts` (a leaf that imports types only), `styles.ts` (the helpers many
      families share, importing no family) and `strategies.ts`. The families stay together for now
      in one `families.ts`. `lowering.ts` is deleted, and every `./lowering` import resolves to the
      folder unchanged.
- [x] 3.2 Point the C# tests that read the file by path at the module that holds their lines now:
      `WrapperLayoutTransparencyTests` (`fills`, `layerCore`), `FloatSeamsTests` (the folder, not one
      file) and `RuntimeSourceMapTests` (a source under `shared/lowering/`). Do the same for
      `dev/frame-owner.ts`'s example and `dev/error-overlay.spec.ts`.
- [x] 3.3 Re-point every docs citation of `lowering.ts` to the module that holds its line:
      `docs/HANDOFF-FIDELITY-AUDIT.md`, `docs/ARCHITECTURE-AUDIT.md`, `docs/VOCABULARY-DISPATCH-PLAN.md`,
      `docs/SHARED-COMPONENTS-PLAN.md`, `docs/CODE-EDITOR-PLAN.md`, `docs/ELEMENT-TREE-PLAN.md`,
      `docs/NATIVE-GPU-ENGINE-PLAN.md`, and the C# doc comments that name it
      (`TextDirectionBindingTests`, `WebFrameRealizerTests`, `NavigableKeyTableTests`,
      `StyleAtomizerTests`).
- [x] 3.4 Check: the suites of 2.6 and `DocsIndexTests` (its citation guards), run against the wiki
      branch through `EQ_WIKI_DIR`. Then run a served page of `samples/DefaultUIDashboard` in a
      browser, and the e2e `ssr-hydration.spec.ts` on `tests/HydrationSite`: both hydrate without
      drawing over.

## 4. Family by family, one commit each

- [x] 4.1 `semantics.ts` (`WebLoweringVisitor.Semantics.cs`): mergeSemantics, excludeSemantics,
      labelPart, descriptionPart, semantics, with the helpers only they use.
- [x] 4.2 `graphics.ts` (`.Graphics.cs`): icon, vector, image, spinner, drawing, and the gradient
      registry.
- [x] 4.3 `text.ts` (`.Text.cs`): text, textEntry.
- [x] 4.4 `interaction.ts` (`.Interaction.cs`): pressable, link, hoverable, dropTarget,
      contextTarget, adjustable, progress, liveRegion, group, navigable, shortcut, draggable,
      dragDismiss, presence, loopMotion, inView, inFlow, simulated, opacityMask.
- [x] 4.5 `containers.ts` (`.Containers.cs`): box, row, column, stack, grid, adaptive, pinned,
      safeArea, anchored, scrollView, overlay, positioned, flexible, spacer, layoutId, and the
      layout questions (`fills`, `layerCore`, `capsAt`, `cappedByTheStack`, `fixedSize`).
      `WrapperLayoutTransparencyTests` reads them here.
- [x] 4.6 `tree.ts` (`WebLoweringVisitor.cs`): component, inherited.
- [x] 4.7 For now, the kinds that group 6 defers go to their own modules, still imported by
      `strategies.ts`: `code-surface.ts`, `sheet-surface.ts`, `text-door.ts`, `table.ts`, `zones.ts`,
      `sortable.ts`, `canvas.ts`, `web-frame.ts`, `camera-preview.ts`, `listener.ts`,
      `raw-gesture-detector.ts`, `layout-builder.ts`, `custom-layout.ts`. `families.ts` is empty and
      deleted.
- [x] 4.8 Each strategy's doc comment names its C# twin. Each moved function's citations in the docs
      follow it.
- [x] 4.9 Check, after each commit: `TestRuntime`, `tests/eQuantic.UI.Web.Tests` and `DocsIndexTests`.
      After the last one, the suites of 2.6 and the served page and e2e hydration of 3.4.

## 5. The list of kinds and the suite that enumerates

- [ ] 5.1 `NodeKindTsGenerator` writes `export const NODE_KINDS = [...] as const` and derives `NodeKind`
      from it. Regenerate the pin with `EQ_UPDATE_NODE_KINDS_TS=1` on `NodeKindTsGeneratorTests`.
      Read the diff: only the list is new.
- [ ] 5.2 `lowering-strategies.spec.ts` walks `NODE_KINDS` and fails on a kind with no entry.
      `node-kinds.spec.ts` keeps its seam and unknown-kind cases.
- [ ] 5.3 Prove it fails: on an entry removed behind an `as any`, and on a kind added to the
      generated list with no entry.
- [ ] 5.4 Check: `TestRuntime` and `tests/eQuantic.UI.Web.Tests` green.

## 6. The deferred kinds

- [ ] 6.1 `DeferredLowering`, `deferredTo(owner)`, `DeferredKind` derived from `STRATEGIES`, and
      `registerLowering<K extends DeferredKind>`. A second registration of a kind with another
      strategy throws; the same strategy is accepted.
- [ ] 6.2 The loud failure: a `DeferredLowering` entry with nothing registered throws the error of
      design.md, Decision 3. Scenario test: a code surface lowered with its owner not loaded throws,
      naming `codeSurface` and its owner (`web-lowering`).
- [ ] 6.3 Move the sixteen classes out of `vocabulary.ts`, unchanged, into their owner modules
      (`code-surface-node.ts`, `sheet-surface-node.ts`, `table-nodes.ts`, `sortable-nodes.ts`,
      `zone-nodes.ts`, `canvas-node.ts`, `web-frame-node.ts`, `camera-preview-node.ts`,
      `listener-node.ts`, `raw-gesture-detector-node.ts`, `layout-builder-node.ts`,
      `custom-layout-nodes.ts`). Each imports `VisualNode` from `vocabulary.ts` and its lowering for
      the registration. `runtime-exports.ts` re-exports them under the same names. `vocabulary.ts`
      imports none of them.
- [ ] 6.4 Switch the sixteen entries in `STRATEGIES` to `deferredTo(<owner>)`, and have
      `strategies.ts` stop importing their modules.
- [ ] 6.5 Point `VocabularyMirrorShapeTests` and `VocabularyConfigShapeTests` at the owner modules
      beside `vocabulary.ts`. The 7 specs that build a deferred node as a plain object import its
      owner.
- [ ] 6.6 Complete the suite (design.md, Decision 4): each owner, imported alone after
      `vi.resetModules()`, registers its kind. The import graph from `lowering/index.ts` reaches no
      deferred lowering, and each deferred lowering has exactly its owner as importer. Prove each
      check fails: remove an owner's import, import `code-surface.ts` from `containers.ts`, and
      register the wrong kind in an owner.
- [ ] 6.7 Measure the core's loss the way design.md, Decision 7 does, now on the real modules. Bundle
      an entry that imports only `lowering/index.ts` and `vocabulary.ts`, and compare it with one
      that also imports the owners. Write the bytes in the pull request against the 74,038 of the
      design.
- [ ] 6.8 Check against the real thing: the suites of 2.6. Then the e2e `ssr-hydration.spec.ts`. Then
      `samples/DefaultUIDashboard`'s pages that show a code editor, a spreadsheet, a table view, a
      sortable data table and a chart, served and hydrated in a browser, each adopting its markup
      without drawing over. Last, the Conformance suite on the served `runtime.js`.

## 7. Documentation, ledger, archive

- [ ] 7.1 `docs/VOCABULARY-DISPATCH-PLAN.md`: a dated edit of "The TypeScript side" and of the row
      of the per-dispatch table. The browser's door is now a table typed over `NodeKind`, whose entry
      is a strategy or a declared owner.
- [ ] 7.2 `docs/FLUTTER-PARITY.md`: a row for `RenderObjectWidget.createRenderObject`, which is a
      strategy per node kind, the deferred lowering riding its node's class (PARTIAL: the vocabulary
      stays target-neutral, so the strategy is not a member of the class).
- [ ] 7.3 `docs/ARCHITECTURE-AUDIT.md`: the row of the dispatch table.
- [ ] 7.4 The wiki's Architecture page, in all five languages (English, pt-BR, es, fr, de), on a wiki
      branch named like this change's branch: where it says `lowering.ts`, the folder and its
      strategies.
- [ ] 7.5 One ledger entry, as a file of its own under `docs/ledger/`, citing #2197.
- [ ] 7.6 `./scripts/check-openspec.sh`, then `openspec archive
      the-web-realizer-lowers-each-node-through-its-own-strategy --yes` before the merge.

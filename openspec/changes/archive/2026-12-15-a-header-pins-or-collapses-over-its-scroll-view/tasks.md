## 1. The vocabulary

- [x] 1.1 `Pinned.CollapseExtent` (dp, default 0, negative refused where it is written) and its doc: pinned at `Offset - CollapseExtent`, the fraction published to the boxes in it
- [x] 1.2 `BoxStyle.Collapsed` (`StyleDiff?`), refusing at its `init` a diff that sets `Gradient` or `BorderWidth` (a collapse cannot interpolate a gradient, and a border width moves layout); its doc states the order (resting, `Scrolled`, `Collapsed`, then the control's states) and that it blends from the RESTING value of each member it names
- [x] 1.3 `CollapseMode { Parallax, Pin, None }` appended as a new enum; `enum-values.baseline.txt` regenerated with `EQ_UPDATE_ENUM_VALUES=1` (or the variable `EnumValueAbiTests` names) and read
- [x] 1.4 `PublicAPI.Unshipped.txt` of Primitives through `./scripts/public-api.sh update`, the diff read

## 2. Photon pins as the web does (each defect shown by a failing test before its fix)

- [x] 2.1 A failing Photon layout test for each, written before the fix: a pinned header in a group 300 tall is pushed off at the group's end (today it stays at the top forever); a pinned header nested in a pinned header pins inside it (today the walk stops at the outer one); a header whose `Offset` is below its place in flow sits at its `Offset` at scroll offset 0 (today the pin waits for the first scroll)
- [x] 2.2 `PinSticky` (`MeasureVisitor.Containers.cs`): `shown = min(max(flow, Offset - CollapseExtent), parentContentEnd - extent)` with the parent's content end net of its padding and border, applied at every offset, descending into a moved header with its new position; nested scroll views still own their own pass
- [x] 2.3 The paint order is NOT this slice's: rows scrolled under a pinned header painted over it and took its presses on Photon, a defect of shipped behaviour filed as #2160 and fixed by #2171, merged into this branch; its `APinnedHeaderIsAboveItsContentTests` passes with this change's `PinSticky`
- [x] 2.4 The stale words go: `Pinned`'s doc ("in flow until engine scrolling lands", "the Photon pinning joins the native scroll compositor"), `MeasureVisitor.Visit(Pinned)`'s comment, `PinSticky`'s "no end-of-container release" fence, and the web's `PinnedLayer` comment that says Photon "needs none of this" because child order is paint order. `Pinned.Float`'s Photon fence is NOT touched here: it is #2161's (a Bug), and the member's rename is #2158's. #2171 fixed the paint order without the `PinnedLayer` comment, so this change corrects it, in C# and in its twin: Photon draws the same planes by paint order
- [x] 2.5 Check: the A/B of 2.1 against the most plausible wrong release (the parent's outer bounds, padding included, instead of its content box: the padded-group case must tell them apart), and the Photon suites (the filtered pin, sticky and header tests; the full Native suite is task 9.4's)

## 3. The protocol and the slivers (Components, transpiled)

- [x] 3.1 `SliverConstraints` widens with `Overlap`; `SliverGeometry` widens with `MaxScrollObstructionExtent` and `Inner`; no second constructor. Every construction site updated
- [x] 3.2 The layout loop leaves `CustomScrollView` for an internal type both it and the group run (one type per file); it accumulates the overlap from each sliver's obstruction; `CustomScrollView`'s "same ranges" compares `Inner` recursively (record equality compares the list by reference, measured: design, "What was measured")
- [x] 3.3 `SliverPersistentHeader(child, maxExtent, minExtent, pinned)`: `Layout` as the design's table; `Build` writes `Pinned(Box(maxExtent, child), offset: Overlap) { CollapseExtent = max - min }`, inside a box of exactly `maxExtent` when not pinned; argument checks where they are written (`minExtent > maxExtent`, negatives)
- [x] 3.4 `SliverMainAxisGroup(slivers)`: its children laid out by the shared loop from the group's start, its obstruction not reported past its end, nothing built when it is past or before the cache
- [x] 3.5 The internal `NavigationToolbar`, extracted from `AppBar` (one type per file), and `AppBar` built on it; `AppBar.Scrolled` removed and the bar's box declaring its scrolled look as `BoxStyle.Scrolled` from its `NavigationTheme` slot; every call site fixed
- [x] 3.5a `SliverContext(IAppTheme Theme)`, handed beside the constraints to every `Layout` and `Build` (design, open questions, 7): `Sliver`, `SliverList`, `SliverPersistentHeader`, `SliverMainAxisGroup`, the shared loop and `CustomScrollView` (which keeps its last `Build`'s context for `OnScrolled`); every construction site and the twins follow
- [x] 3.6 `FlexibleSpaceBar(background, collapseMode, expandedTitleScale)` and `SliverAppBar(title, leading, actions, flexibleSpace, expandedHeight, pinned, style)`: the tree of the design's "SliverAppBar's tree", one title, the toolbar a pinned header nested in the bar's
- [x] 3.7 `PublicAPI.Unshipped.txt` of Components (`*REMOVED*` lines for `AppBar.Scrolled`), the transpiled pins regenerated (`EQ_UPDATE_TRANSPILED=1`) and read: a layout change is whitespace-only, so any other diff in an existing pin is a finding
- [x] 3.8 Check: the C# tests of the arithmetic (the spec's scenarios: windows, overlap, a group past the cache builds nothing, the header's geometry at offsets 0, 100, 144 and 2000) run AND the same scenarios through the transpiled twins in the runtime's vitest, so the two sides are compared executed, not read

## 4. The web realizer: the geometry (C# `WebLoweringVisitor` with its twin `lowering.ts`, in the same commit)

- [x] 4.1 `LowerPinned` / `lowerPinned`: `top: Offset - CollapseExtent`, and `data-eq-collapse="<extent>"` on a header that collapses; the parity fixture (`component-parity.fixture.json`) and `MarkerParityTests` follow
- [x] 4.2 `sticky-offset.ts`: a collapsing header covers its collapsed extent (`height - collapse`), not its full height; its spec fails today on a header at rest
- [x] 4.3 Check, in a browser (`tests/e2e`, chromium and firefox): on `/field-guide`, scrolled 0, 72, 144 and 2000 points, the bar's rectangle, the toolbar's rectangle (at the top at every offset), a section header pinned under the toolbar, and pushed off by the next one at its section's end; this is where the CSS claims the design marks UNMEASURED (a negative sticky top; sticky nested in sticky) are measured, and a failure there reopens the design

## 5. The look (BoxStyle.Collapsed on both targets)

- [x] 5.1 Runtime: `scrolled-pinned.ts`'s per-frame pass writes `--eq-collapse` (0 to 1, written only when it changed) on each `[data-eq-collapse]` header from its rectangle against its surface; a vitest spec drives a real `scroll` event with the element's rectangle and proves the value, the coalescing to one write per frame, and that a re-render of the page keeps the value (the reconciler must not take away a property it never wrote)
- [x] 5.2 C# `WebLoweringVisitor` with its twin: the `collapsed` family of atomic declarations, weight (0,1,2), each member interpolated on `var(--eq-collapse, 0)` (`calc` for numbers and lengths, `color-mix(in srgb, …)` for colours, a shadow list padded as CSS pads it), and the members it names left out of the box's `transition-property`; the style atomizer's twin hash follows
- [x] 5.3 Photon: the header's layout node carries its fraction from `PinSticky`; `Visit(Pinned)` hands it to its subtree unless the header collapses nothing (the nearest COLLAPSING header decides); `EffectiveStyle` lays the interpolated diff after `Scrolled` and before the hover; colours interpolate premultiplied in sRGB, as `color-mix(in srgb)` does; the transition engine does not animate a member `Collapsed` names
- [x] 5.4 Tests that fail without the fix and with the plausible wrong one: on the web, a box whose `Collapsed` opacity is 0 under a header at fraction 0.5 computes 0.5 and a hover on another member still wins; the wrong ones are the keyframe scrub (the hover loses to the animation origin) and interpolating from the scrolled value instead of the resting one; on Photon, the same box at the same fraction paints at alpha 0.5, the frame after a scroll, with no build of the `CustomScrollView` (count its builds)
- [x] 5.5 A test per `CollapseMode` on both targets, fully collapsed: the background's drawn top against the viewport's start matches Flutter's `_getCollapsePadding` (`pin` moved up with the bar by the whole collapse, `none` still at the viewport's start, `parallax` up by a quarter of it); the plausible wrong mapping, `pin` and `none` swapped, fails it
- [x] 5.6 Check: the e2e of 4.3 reads the title's computed transform and the background's computed opacity at the four offsets, and the same screen on Photon (Studio) is read at the same offsets in a Photon test over the shared file, comparing the two sets of numbers

## 6. The sample, on both targets

- [x] 6.1 `samples/DefaultUIDashboard/Screens/FieldGuide.cs`, written once: a `SliverAppBar` that collapses into a pinned toolbar over a cover, and families as `SliverMainAxisGroup`s, each a pinned `SliverPersistentHeader` and a `SliverList`; the dashboard's page `/field-guide`, and `samples/PhotonDesktop` compiling the same file (`<Compile Include … Link>`, as `Azulejo.cs` is) with a gallery entry in the Studio
- [ ] 6.2 Check: the dashboard in a browser and the Studio in its window, scrolled by hand to the end and back, the toolbar's buttons pressed at every stage; screenshots of both at rest and collapsed attached to the pull request. Done on the web by hand (at rest, collapsed and back, the toolbar's buttons pressed at each stage), where it showed #2337. The Studio was measured by `TheFieldGuideCollapseTableTests` and a headless still, and was not scrolled by hand in its window, so the box stays open and the pull request says so

## 7. Semantics and accessibility

- [x] 7.1 Tests on both targets: the bar's title is ONE level-1 heading at every fraction (the plausible wrong tree draws a toolbar title and a flexible title and has two); the reading order is the bar, then each section's header before its rows; a header pushed off stays in the tree on the web and on Photon reports the bounds it is drawn at
- [ ] 7.2 Check: VoiceOver on the Studio and on the dashboard in Safari, through the collapsed bar and two sections, noted in the pull request. Not done: it needs a person at the machine, and the pull request says so. The trees it would read are pinned by 7.1

## 8. The catalog's guards

- [x] 8.1 `CatalogCustomizationTests` reads the public non-abstract `Sliver` types beside the components (the set derived, as it derives the components); `SliverAppBar` joins the navigation family's `# owns:`, `SliverList`, `SliverMainAxisGroup` and `SliverPersistentHeader` get `kept:` entries (no look of their own) in lists-and-tables; a test proves the guard now fails on a sliver that takes its title as a `string`
- [x] 8.2 `AdoptConfigCoverageTests`, `DerivedPropertyReadersTests` and the variant matrix pins run; any baseline they move is read and only shrinks or gains what this change names
- [x] 8.3 `WikiClaimsCompile` gains the wiki's new snippets (the developer's code in this proposal, the collapsed look, the migration line)

## 9. Documentation

- [x] 9.1 `docs/FLUTTER-PARITY.md`: rows for `SliverPersistentHeader` and `SliverPersistentHeaderDelegate` (DIFFERENT: no builder of the shrink offset; the look is declared), `SliverAppBar` and `FlexibleSpaceBar` (PARTIAL until the floating slice: `floating` and `snap` named as missing), `SliverMainAxisGroup` (SAME); `FlutterParityPinTests` gets a probe for each and its row count follows
- [x] 9.2 The wiki, on the branch named like this one, in English, Portuguese, Spanish, French and German: Components (the three slivers and the app bar), Styling (`BoxStyle.Collapsed` beside `Scrolled`), Upgrading (`AppBar.Scrolled` goes, with its migration line)
- [x] 9.3 A ledger entry citing #1558 as a file of its own under `docs/ledger/`
- [x] 9.4 The full local suites (Compiler, Web, Server, Native, Conformance, `TestRuntime`) under the build lock, `./scripts/check-openspec.sh`, then `openspec archive a-header-pins-or-collapses-over-its-scroll-view --yes` before the merge

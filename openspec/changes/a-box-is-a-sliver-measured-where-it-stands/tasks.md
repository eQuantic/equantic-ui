Every build and suite goes through the build lock. In each group the failing test comes first, and its A/B (the wrong
implementations named) is run and recorded in the pull request.

## 0. Before the code

- [ ] 0.1 Rebase on main after PR #2617 (#2066) merges. Then measure in chromium and firefox, on a plain page: a `ResizeObserver` callback that queues a microtask which writes the DOM and `scrollTop`; whether any frame is painted between the resize and the write (a per-frame reading of the content's position, and a screenshot of the frame); and what the computed `height` reads for a box 100.5 pixels tall, under a scaling transform, and inside a part not displayed (design, decisions 1 and 6). Measured on 2026-12-21 and written in `design.md`: no frame is painted. What is left here is the rebase
- [ ] 0.2 Measure in both browsers what a `scrollTop` moved by 200 and by 0.4 does during a wheel scroll and a touch fling: whether it goes on, and what offset is read back (decision 5). Measured on 2026-12-21 and written in `design.md`, but for the wheel, which headless browsers do not animate: that half is looked at by hand in 6.4

## 1. The vocabulary: `Measured` and the correction (Primitives, with the TypeScript twins in the same commit)

- [ ] 1.1 Failing tests: `Measured` around a box of 200 by 100 made 260 tall reports twice and then stays silent (Photon, a new `MeasuredTests`; vitest, a new `measured.spec.ts` with a stubbed observer and computed style); a correction of 200 moves a view at 1000 once, and a first value moves nothing (both targets). A/B: (a) silent for the first size, as Flutter's notifier; (b) a report on every pass; (c) the size read with `offsetHeight`, on 100.5; (d) a box not displayed reported as 0 by 0; (e) a correction recorded as asked and not as taken, on ten steps of 0.4, which a browser holding whole pixels drops one by one
- [ ] 1.2 `Measured(child, onChanged)`, its `IVisualNodeVisitor.Visit`, its slot in `ChildSlots` and the generated node kinds. It is layout-transparent by default (`LayoutTransparency`), and says so in `WrapperLayoutTransparencyTests` and `LayoutTransparencyTests`
- [ ] 1.3 `ScrollView.OffsetCorrection`, its documentation naming Flutter's `scrollOffsetCorrection` and saying it is a running total
- [ ] 1.4 The TypeScript shapes in `nodes.ts`, `vocabulary.ts` and `runtime-exports.ts`, the primitives' types fixture, and the float seams' spec (a `Size` is two singles)
- [ ] 1.5 `PublicAPI.Unshipped.feat-a-box-is-a-sliver-measured-where-it-stands.txt` of Primitives through `./scripts/public-api.sh update`, the diff read: additions only
- [ ] 1.6 Check: the Primitives and node-kind guards green, and every C# visitor the compiler named implemented in groups 2 and 3

## 2. The web

- [ ] 2.1 `LowerMeasured` in `WebLoweringVisitor.Interaction.cs` and `lowerMeasured` in `lowering/interaction.ts`: a `div` that passes the child's fill and cap through as `Hoverable`'s does, with no pointer target; the marker `data-eq-measured` is the client's alone. The lists that look through a wrapper (`Fills`, `CapsAt`, `containers.ts`) name it
- [ ] 2.2 `measured.ts` beside `in-view.ts`: a node state on the position, declared by the lowering, committed after the write with the read `scroll-viewports.ts` does, then a `ResizeObserver` of its own; released when its element leaves the document. It reads the computed size and reports nothing when that is no number
- [ ] 2.3 `scroll-viewports.ts` applies the correction after the write, before a `Request`, keeping the total applied; an element newly adopted takes the total as its start and moves nothing
- [ ] 2.4 Check: 1.1's specs in vitest, hydration of a served `Measured` as an attribute change only, and the parity spec of the two lowerings

## 3. Photon

- [ ] 3.1 `MeasureVisitor` lays it out as a wrapper, the intrinsics look through it, the semantics walk passes it by, and the emit walk reports when the size differs from the one the position kept, in a tree that is drawn again. A test puts it above the offset of a scroll view and resizes it, which proves it is walked there. A/B: the report made from the measure pass, on a box measured twice in a frame
- [ ] 3.2 `MeasureScrollView` applies the change of the correction to the offset AND to a glide's target, once, and before a `Request`. Failing test first: a glide from 1000 toward 400 with a correction of 80 on the way rests at 480. A/B: the correction made with a `Request`, which stops the glide
- [ ] 3.3 The email walk refuses `Measured`, as it refuses `InView`, with its test
- [ ] 3.4 Check: the native suite, `MeasuredTests` and the frame count at rest (`NeedsRender` false after the second frame)

## 4. The sliver (Components, transpiled; the C# and its regenerated twins in the same commit)

- [ ] 4.1 Failing tests, the spec's scenarios on Photon (a new `SliverToBoxAdapterTests` beside `SliverGridTests`) and through the transpiled twins in vitest (`sliver-to-box-adapter.spec.ts`): the box between two lists at 0 and at 1000, the geometry, the overlap, the slivers rebuilt by the app, the keyed box whose neighbour leaves, the group that leaves the build, the app's group that forgets `At`, the growth above and in view, the section met from below, the field that keeps its text, the view at rest; a group an app wrote holding two keyed boxes, one inserted before the other, whose numbers follow the keys; on Photon, consecutive frames after a box above the offset resizes, exactly one displaced and the next right, and a box that ANIMATES there, displaced by its own step on each frame and right in the one after the last. A/B, each run and recorded: (a) the extent kept on the adapter, which fails the rebuilt slivers; (b) the box still counted as 0, which builds 12 to 57 at 1000; (c) the place by index alone, which hands 300 instead of 100; (d) no correction, which builds 0 to 32; (e) a correction for any box that starts above the offset, which fails the disclosure; (f) one place for every box of every group; (g) `At` that ignores the sliver's key, which hands the app group's boxes each other's number
- [ ] 4.2 `SliverExtents`, internal: the last extent and the last constraints by place, places not laid out in a build dropped at its end, a place measured twice in one build refused with a message that names `SliverContext.At`
- [ ] 4.3 `SliverContext`: `MeasuredExtent(constraints)` (0 when never measured, or with no view around it), `Measure(child)`, `At(index, sliver)`, which reads the key from the sliver through an internal member the adapter answers; the documentation of `MeasuredExtent` says that it records where the box stood and is asked on every `Layout`, and the class's says what is the same for every sliver and what is the sliver's own. `SliverSequence` hands each sliver its own
- [ ] 4.4 `SliverToBoxAdapter(child)`: `Layout` from the measured extent, always a built range of its one child; `Build` a `Measured` around a full-width column of the child, carrying the child's `Key`. One type per file
- [ ] 4.5 `CustomScrollView`: on a report, store, correct, lay out again, and build when a range moved or half a point of correction is undelivered; hands the total to `ScrollView.OffsetCorrection`
- [ ] 4.6 The twins regenerated (`EQ_UPDATE_TRANSPILED=1`) and read. The conformance suite gets the adapter's geometry, the places and the correction rule, executed on both sides, extents that are not exact as singles among them (100.1, 33.3)
- [ ] 4.7 The factory `UI.Measured(child, onChanged)`, and `offsetCorrection` last on `UI.ScrollView` (`UiFactoryConformanceTests` asks for every knob), with the trailing `key` if #2598 merged first. `PublicAPI` of Components, additions only
- [ ] 4.8 Check: 4.1 green on both targets with the A/B recorded, the conformance cases equal, and the list, grid, header and group suites unchanged

## 5. The guards

- [ ] 5.1 `CatalogCustomizationTests`: `SliverToBoxAdapter` gets a `kept:` entry in lists and tables (it draws the box it is given)
- [ ] 5.2 `FlutterParityPinTests`: probes for `SliverToBoxAdapter`, `SizeChangedLayoutNotifier` (answered by `Measured`) and `scrollOffsetCorrection` (answered by `ScrollView.OffsetCorrection`)
- [ ] 5.3 Check: the Web and Components suites; no baseline grows but by what this change names

## 6. The sample, on both targets

- [ ] 6.1 A page of its own under `samples/DefaultUIDashboard/Screens/`: a list, a note that opens and closes inside a `SliverToBoxAdapter`, a second list long enough to scroll; linked into the Studio with an entry in the gallery, as `SpecimenWall.cs` is. The note is made of rows of a fixed height, so both targets measure the same number although nothing states it to the sliver
- [ ] 6.2 One table under `tests/e2e/fixtures/`, read by a Photon test over the shared file and by an e2e in chromium and firefox: at the offsets it names, closed and open, the note's extent, the second list's first and last item and the content's extent. The table changed by hand fails both sides
- [ ] 6.3 The e2e also opens the note while it is above the offset and reads, on every frame, that the item at the view's top does not move; loads an image into a box above the offset; and types into a field in the box, scrolls away and back. And, in chromium with a scrollbar of 15 pixels (the browser of its own that `sliver-grid.spec.ts` starts), a box of wrapped text above a grid of the maximum-extent delegate, in a view of the height where the content overflows without the bar and fits with it, scrolled past the box: once it settles the page writes nothing in a second, and the offset is where it was, within a pixel. A/B: the settling of `reportViewport` taken out, which never stops. A Server test finds the note and the second list's first window in the served page
- [ ] 6.4 Check by hand: the dashboard in a browser with the wheel and a trackpad, the Studio in its window, opening the note from above and from below the offset, and whether Photon's displaced frame can be seen (decided question 1). Screenshots in the pull request; what was not done stays unticked
- [ ] 6.5 The gallery pictures of the README taken again if the Studio's sidebar shows the new entry (`ReadmeCapturesTests` says so)

## 7. Budgets

- [ ] 7.1 The served runtime grows by the node's lowering and `measured.ts`: recorded in its own file under `Budgets/served-runtime/` with the reason and the bytes
- [ ] 7.2 The documents: the new page recorded, and the navigation entry's bytes on the others read and explained

## 8. Documentation

- [ ] 8.1 `docs/FLUTTER-PARITY.md`: `SliverToBoxAdapter` (SAME for the box and its placing, run in the build; the text says a group out of reach does not build its box, a stated width stands, and a box resizing above the offset is corrected where Flutter's jumps), `SizeChangedLayoutNotifier` (DIFFERENT: `Measured` hands over the size, the first included), `scrollOffsetCorrection` (DIFFERENT: a running total on the scroll view), and the `RenderSliver` row naming the measurement
- [ ] 8.2 The wiki, on a branch named `feat/a-box-is-a-sliver-measured-where-it-stands`, in English, Portuguese, Spanish, French and German: the Components page (the adapter beside `SliverList`, when to prefer a list, the key), the Layout page (`Measured`, with Flutter's warning about building from a size). Upgrading in English and pt-BR: what a group of the app's own writes. Each section under the version mark of its release, and `WikiClaimsCompile` gains the snippets
- [ ] 8.3 One ledger entry citing #2067, a file of its own under `docs/ledger/`. The company site (`../equantic-web`) searched for what this changes, with its own pull request where a sentence no longer holds
- [ ] 8.4 Photon's displaced frame filed as an issue if 6.4 saw it. The key on `Sliver` is #2622 (decided question 2)
- [ ] 8.5 Check: the full local suites (Compiler, Web, Server, Native, Conformance, `TestRuntime`), `./scripts/check-openspec.sh`, then `openspec archive a-box-is-a-sliver-measured-where-it-stands --yes` before the merge

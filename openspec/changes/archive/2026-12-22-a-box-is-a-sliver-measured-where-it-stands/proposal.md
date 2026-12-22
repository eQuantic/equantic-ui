## Why

Closes #2067, the C slice of #1557 (a scroll view is composed of slivers, and a list and a grid inside it build only
what is visible), under #191 (the layout protocol), in the 1.0.0 milestone. It builds on the grid slice (#2066, PR
#2617), whose branch this one is cut from.

The capability is general: **any box stands in a scroll view of slivers, and what comes after it is windowed from the
extent the box really has**. Every sliver of today states its extent before anything is laid out (a list's item extent,
a grid's delegate, a header's `maxExtent`). A banner of wrapped text, a form or a card has no such number to give, so an
app must invent one, and a wrong number leaves the list after it with rows missing at one edge.

Under it is a second gap: a component cannot learn the size its own content was laid out at. A scroll view reports its
viewport and a custom layout's delegate is handed its child's size, but no node reports the size of an ordinary child.

## What Changes

- **`SliverToBoxAdapter(child)`**, Flutter's name: a box in a `CustomScrollView` or a `SliverMainAxisGroup`, across the
  whole width of the view and as tall as its content. It is measured where it stands and the slivers after it are
  windowed from the measurement, again whenever the box resizes. Nothing is estimated and no number is asked for.
- **`Measured(child, onChanged)`**, a new node of the vocabulary: reports its child's `Size` once it is laid out and
  again whenever it changes, on the web and on Photon. It takes no space and draws nothing. The adapter is built on it,
  and an app uses it the same way.
- **`ScrollView.OffsetCorrection`**, Flutter's `scrollOffsetCorrection` as data: how much the content before the view's
  offset has grown. The view moves by each change of it, so what the person is reading stays where it is. The adapter's
  view uses it when a box above the offset changes size.
- **`SliverContext` carries a sliver's measurement**: `MeasuredExtent(constraints)` answers what the box measured,
  `Measure(child)` writes the node that measures it, and `At(index, sliver)` is the context a group of the app's own hands each
  sliver it holds.
- **`docs/FLUTTER-PARITY.md`** gains the rows for `SliverToBoxAdapter`, `SizeChangedLayoutNotifier` and
  `scrollOffsetCorrection`.

What a developer writes:

```csharp
CustomScrollView(
[
    new SliverList(recent.Count, i => RecentRow(recent[i]), itemExtent: 56),
    new SliverToBoxAdapter(Text(theme.Introduction)),
    new SliverList(all.Count, i => Row(all[i]), itemExtent: 40),
], height: SizeValue.Fill)
```

**No break in what an app writes.** Every member is new, and the one signature that changes, `UI.ScrollView`, gains a last
parameter with a default. `SliverContext` keeps its constructor. An app that wrote a
group of its own keeps compiling. It writes `context.At(i, sliver)` where it handed on `context` once it holds more than one
box, and the view refuses two boxes at one place naming that call.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `scrolling`: a box is a sliver measured where it stands, a node reports its child's size, a scroll view takes a
  correction of its offset, and the view builds again when a measurement moves a built range.

## Impact

- **Primitives (the vocabulary)**: `Measured` (a `SingleChildNode`, `NodeKind` "measured"), its
  `IVisualNodeVisitor.Visit`, its slot in `ChildSlots`, `ScrollView.OffsetCorrection`. `PublicAPI` moves, additions only.
- **Components (write-once, transpiled)**: `SliverToBoxAdapter`, `SliverContext`, an internal `SliverExtents` (what the
  view remembers), `SliverSequence`, `CustomScrollView`, and the `UI.Measured` factory. `PublicAPI` moves, additions only.
- **The web realizer and the runtime**: the lowering of `Measured` in C# and in TypeScript, a new `measured.ts` beside
  `scroll-viewports.ts`, the correction in `scroll-viewports.ts`, the twins regenerated. The served runtime grows, and
  its budget records why.
- **Photon**: `Measured` measured as a wrapper and reported from the realized frame, the correction in
  `MeasureScrollView`, a pass-through in the semantics walk.
- **Email**: refused, as `InView` is: a message reports nothing.
- **Sample**: a page of its own, a list, a note that opens and a second list, written once for the dashboard and for the
  Studio. The specimen wall and its table (#2066) are left as they are.
- **Not touched**: eqc, the SDKs, the templates, `developer-surface.baseline.txt`.

## Principles

- **1, no platform artifact**: no app writes an observer, a script or a height in CSS.
- **4, written once**: the windows are computed in one C# class on both targets; a realizer only says how large a box is.
- **5 and 6, Flutter first and no target's language**: `SliverToBoxAdapter` and the correction are Flutter's names.
  `Measured` is ours, since Flutter's notifier carries no size (design, decision 1), and it would exist without the web.
- **9, the instrument that fails**: two boxes measured at one place are refused rather than sharing one number.
- **15, composed from the base**: the adapter knows nothing an app cannot use.
- **Bent, and said**: a box in a group out of reach is not built, where Flutter lays it out (design, decision 4). It
  keeps the promise a group already makes, and its last measurement stands for it.

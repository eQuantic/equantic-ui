## Context

#2293 named two costs of the benchmark's `/grid` (1,000 rows by 6 columns, `benchmarks/apps/equantic-ui/Pages/GridPage.cs`)
that #2283 left. This change takes the table's cells. The payload, which carries what the client computes, is #2357.

`Table.Build` (`src/eQuantic.UI.Components/Table.cs`) builds the cells and headings as follows:

- For a `cellBuilder`, it adds to each row's `Grid`
  `new Box(new BoxStyle { Content = new ContentStyle { Role = BodyM, MaxLines = 1 } }, cell(r, c))`.
- For a `headerBuilder`, it adds to the header's `Grid` a `Box` with `Foreground = headerColor` and
  `Content = { Role = Label, MaxLines = 1 }`.
- The strings' own path (no builder) adds a `Text` that names its role, colour and line limit, with no box.

Each row's grid already sits in a `Box` (width, minimum height, padding, hover), and so does the header's (width,
padding).

The look a box states reaches everything under it, through a `Grid` too, on all three producers. Each producer keeps
the look in the walk rather than on a node:

- the server's lowering, in `_content` (`WebLoweringVisitor.LowerUnderItsLook`);
- the browser's lowering, in the lowering context (`shared/lowering/containers.ts`, `ContentStyle.merge` around a box's
  child);
- Photon, in `MeasureVisitor._content` (`MeasureVisitor.Intrinsics.cs`, `MeasureVisitor.Containers.cs`).

A box that holds nothing but `Content` still lowers to `<div class="eq-box">` on the web, because `LowerBox` writes the
layout class on every box. On Photon it still becomes a `LayoutNode`.

## Prior art

**Flutter.** Source: `packages/flutter/lib/src/widgets/text.dart`. FLUTTER-PARITY.md's `WidgetStateProperty` row
records that `DefaultTextStyle` and `IconTheme` correspond to our `BoxStyle.Foreground` and `BoxStyle.Content`.

- `DefaultTextStyle extends InheritedTheme`. It is a widget with no `RenderObject`, so wrapping a subtree in it costs an
  element and nothing in layout or paint. That is the difference with us. Our `Box` is a layout node. The idea, stating
  the look once above the content, is right. The place, one wrapper per cell, is what costs.
- Flutter's own `DataTable` (`material/data_table.dart`, `_buildDataCell`) wraps EVERY cell in a `Container` (padding,
  row height constraints, alignment) that holds a `DefaultTextStyle`. Its wrapper does layout work. Ours does not: our
  padding and height are on the row's box.
- Flutter's answer to the column question is in `rendering/table.dart`. `FlexColumnWidth.minIntrinsicWidth` returns 0,
  so a flex column takes its share of the width whatever its cells measure. Photon's grid does the same
  (`MeasureVisitor.MeasureGrid`): a flex track takes `leftover * weight / total`, with no content minimum, and each child
  is measured at its cell's width.

**Blazor.** Source: `src/Components/QuickGrid/.../QuickGrid.razor`. A cell is `<td class="@ColumnClass(col)">`, with the
column's `CellContent` written straight into it and no wrapper. The look comes from a stylesheet that the app or the
grid ships. This SDK has no stylesheet: the look is typed C#.

**.NET MAUI.**

- A look is inherited through implicit styles, with no wrapper view. A `Style` with a `TargetType`, placed in a resource
  dictionary, applies to every `Label` in scope. It is the same "state it once above" idea, carried by resources
  rather than by the tree.
- Its `Grid` (`src/Core/src/Layouts/GridLayoutManager.cs`) gives a star column a minimum taken from its cells
  (`DetermineMinimumStarSizesInSpan`). CSS's `1fr`, which means `minmax(auto, 1fr)`, does the same. This is the opposite
  of Flutter's flex column.

**What this design does differently.** The look is stated on the boxes the table already has, so a builder's content
is the grid's item with no node added. For a cell's single line, the column follows Flutter and Photon: it has no
content minimum. On the web this falls out of removing the wrapper.

## Goals / Non-Goals

**Goals:** the modified requirement of `catalog-customization` holds on the server, in the browser and on Photon, and
`/grid` is measured again.

**Non-Goals:**

- The payload's computed members. That is #2357.
- `DataTable`'s heading box. There is one per column, not per cell. It sits inside a `Row` with the sort chevron and
  carries the sorted colour for its column. A `Row` has no style to state it on, so the box stays.
- The general grid parity. Some `Grid` items are not a single line, such as a `Row` of text and an icon, or a
  `Checkbox`. On the web, CSS's `1fr` still gives them a content minimum, where Photon gives none. They also still
  stretch to the row's height, where Photon keeps their own. This is measured below and left to a follow-up issue
  (decision 2).

## Decisions

### 1. The look is stated on the boxes the table already has

- The row's `Box` gains `Content = new ContentStyle { Role = BodyM, MaxLines = 1 }`.
- The header's `Box` gains `Foreground = headerColor` and `Content = new ContentStyle { Role = Label, MaxLines = 1 }`.
- A builder's node is added to the grid as it is.

The strings' path is unchanged. Its `Text` names its own role, colour and line limit, and those win over the box's
(`content-defaults`). The look reaches the content through the `Grid` on all three producers (Context).

Two alternatives were rejected:

- A look carried by the `Grid` itself (a `Content` member on `Grid`). That is a second place to state the same thing, for
  a box that is already there.
- Keeping the wrapper only when the content is not a `Text`. The look reaches any node the same way, so this branch
  would be a rule with no reason.

`Table.ts` is transpiled from the C#, so the browser's table changes in the same step. The parity fixture
`table-with-builders` pins both lowerings.

### 2. On the web a builder's cell stays in its column, as on Photon (measured)

The old shape was measured in Chromium (headless shell 1255), on the markup the lowering writes:

- the grid is `grid-template-columns: 1fr 1fr 1fr; gap: 12px; width: 400px`;
- each cell is a `span` with `display: block; white-space: pre; overflow: hidden; text-overflow: ellipsis` (a `Text`
  with one line);
- the first cell's text is longer than the table.

| shape | column widths | grid's scroll width |
|---|---|---|
| old: each `span` inside a `div` (the wrapper) | 513.6, 7.8, 7.0 | 552 (overflows the 400) |
| new: each `span` is the grid's item | 125.3, 125.3, 125.3 | 400 |
| the strings' path (today, no builder) | 125.3, 125.3, 125.3 | 400 |

With a text that fits in 400 but not in a third of it, the old shape gave 310.5, 32.7, 32.8.

The reason is a CSS rule. A grid item's automatic minimum size is its content's minimum, unless the item's `overflow` is
something other than `visible`. The wrapper `div` has `overflow: visible`, so the text's whole width became the column's
minimum. The text itself has `overflow: hidden`, so as the grid's item it has no minimum. Each row is its own `Grid`, so
the old shape also let each row's columns line up differently from the header's.

Photon draws the new shape. Its flex tracks share the width with no content minimum (`MeasureGrid`), as Flutter's
`FlexColumnWidth` does. So this change makes the web match Photon and the table's own strings, and that is the
behaviour the spec states. An app can see the change: a long builder cell used to widen its column. Preview allows
this, and the migration line is in the proposal.

One more case was measured and is left as it is. A builder's cell that is a flex `Row` holding a shrinkable text still
widens its column on the web (284.8, 45.6, 45.6 in the same grid), before and after this change alike. The `Row`'s
minimum is its content's minimum. The structural fix belongs to the grid: lower a flex track as `minmax(0, Nfr)`, which
is Photon's and Flutter's rule, for every `Grid` of every app. That fix moves every grid's pins and goldens, so it is a
follow-up issue and not part of this one.

## Risks / Trade-offs

- **A long builder cell now ends in an ellipsis where it used to widen its column.** This is the behaviour Photon and
  the strings already had. The migration line says how to give the cell room or let it wrap.
- **Grid items now stretch to the row's height on the web, where the wrapper used to stretch instead.** For a text, the
  block grows with nothing visible. For a control, the outer element stretches where Photon keeps its height. `/grid`
  has this case: a `Checkbox` beside the taller quantity editor. The parity fixture shows the elements but not their
  geometry, so task 1.5 measures the row in a browser. If a control's visible box moves, the fix is the grid's
  `align-items: start`, in the same follow-up as decision 2, and this change waits for it.

## Migration Plan

An app changes nothing. The Upgrading page gets the line from the proposal's Impact.

## Open Questions

None for the cells. Whether a control's visible box stretches on `/grid` is measured by task 1.5 before the change
merges.

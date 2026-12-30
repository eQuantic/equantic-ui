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
- Flutter's answer to how wide a column is, is in `rendering/table.dart`. `FlexColumnWidth.minIntrinsicWidth` returns 0,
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
is the grid's item with no node added.

## Goals / Non-Goals

**Goals:** the modified requirement of `catalog-customization` holds on the server, in the browser and on Photon, and
`/grid` is measured again.

**Non-Goals:**

- The payload's computed members. That is #2357.
- `DataTable`'s heading box. There is one per column, not per cell. It sits inside a `Row` with the sort chevron and
  carries the sorted colour for its column. A `Row` has no style to state it on, so the box stays.
- How a grid lays its items. A flex track has had no content minimum on the web since #2554, as on Photon, and whether an
  item fills its cell on Photon as it does on the web is #2829. A table's controls keep their size on both either way.

## Decisions

### 1. The look is stated on the boxes the table already has

- The row's `Box` gains `Content = new ContentStyle { Role = BodyM, MaxLines = 1 }`.
- The header's `Box` gains `Foreground = headerColor` and `Content = new ContentStyle { Role = Label, MaxLines = 1 }`.
- A text a builder returns is added to the grid as it is, unless it is cut to two or more lines or filled with a
  gradient. Those two and anything else are added in a box that states nothing.

The strings' path is unchanged. Its `Text` names its own role, colour and line limit, and those win over the box's
(`content-defaults`). The look reaches the content through the `Grid` on all three producers (Context).

A grid stretches its item on both axes in a browser: across the column, and down to the tallest cell of the row. A text
draws the same stretched. A control does not. A first version of this design added every node as it is and marked that
as its risk, and the measurement of task 1.5 met it: on `/grid`, the checkbox's button became as wide as its column
(192.7 where it had been 20), and with the quantity editor open the box it draws sat 8.5 lower, in the middle of a row
whose words stayed at the top. So the box stays where it is what the grid stretches in the control's place, and it
carries no look, which the row's box states.

The review met the same stretch in two texts. A browser's `-webkit-line-clamp` hides nothing in an element taller than its
lines, so a text cut to two lines showed the third in a row another cell made tall (measured in Chromium 145 and Firefox
146: 120 tall where it had been 40). A gradient is the background of the text's element, so in a tall row the words took
its first colours only. Both keep the box.

Three alternatives were rejected:

- A look carried by the `Grid` itself (a `Content` member on `Grid`). That is a second place to state the same thing, for
  a box that is already there.
- The grid's items held at the row's top (`align-items: start`), with no box at all. It keeps the control in place and
  not in size, and a grid whose items are held at the column's start would no longer cut a long line there, nor align a
  number to its end.
- The box around every node, as before. It is what #2293 is about: a text is what most cells hold, and its box does
  nothing.

`Table.ts` is transpiled from the C#, so the browser's table changes in the same step. The parity fixture
`table-with-builders` pins both lowerings.

### 2. No column moves

Until #2554 the web lowered a flex track as `Nfr`, which CSS reads as `minmax(auto, Nfr)`: a grid item's automatic
minimum is its content's, unless its `overflow` is something other than `visible`. The wrapper's was `visible`, so a long
line became its column's minimum, and each row, a grid of its own, could line up differently from the header. A first
version of this design counted that as a defect the change would fix. The track is `minmax(0, Nfr)` now, so a column
takes its share whatever its cells hold, with the wrapper and without it. The measurement of task 1.5 reads both
shapes in a browser, and they have to be the same.

## Risks / Trade-offs

- **A text is what stretches to the row's height on the web, where the wrapper was.** The block grows with nothing to
  see, once the two texts whose drawing follows their box keep the wrapper (decision 1). `/grid` has the case, words beside the taller quantity editor, and the parity fixture holds elements and not
  their geometry, so task 1.5 measures the row in a browser with the editor open.

## Migration Plan

An app changes nothing.

## Open Questions

None.

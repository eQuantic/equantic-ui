# Design

## Prior art

**Flutter**, read in its stable branch on 2026-12-23, answers in two places.

- `DataTable` (`material/data_table.dart`) sizes its columns by their content: `IntrinsicColumnWidth()`, and `IntrinsicColumnWidth(flex: 1.0)` for the one column that is not a number. `RenderTable._computeColumnWidths` grows the flexible columns to the table's width, shrinks them down to their least intrinsic width when the room is less, and stops there. A table still wider than its room overflows it, and its page sends large tables to `PaginatedDataTable` or `TableView`.
- `PaginatedDataTable` (`material/paginated_data_table.dart`) holds the answer to this issue: `SingleChildScrollView(scrollDirection: Axis.horizontal, child: ConstrainedBox(constraints: BoxConstraints(minWidth: constraints.minWidth), child: DataTable(...)))`. The table is never narrower than its room, and past it the whole table scrolls, headings with rows, since they are one child. The selection column scrolls with the rest.
- `TableView` (`two_dimensional_scrollables`) scrolls on two axes, builds only the cells in view, and pins the first `pinnedColumnCount` columns. Its columns have extents the app gives.

What it costs a Flutter developer: `DataTable` alone overflows, and learning that means meeting the overflow. The scroll comes with a card, a footer and pages, or is written by hand, with a `LayoutBuilder` when the table should also fill a wide room.

**Blazor**'s `QuickGrid` is an HTML `table`. Its style sheet and its documentation say nothing of a grid wider than its container, so an app wraps it in an element with `overflow-x: auto` of its own.

**.NET MAUI** has no data table. Its `Grid` resolves star columns against the width it is given (`GridLayoutManager`), and an app puts the grid in a horizontal `ScrollView`.

**What this design does better:** the table does it itself. An app writes the columns, with the least width of each when 64 is not it, and every column is reached in every room.

## Decisions

### D1. The table scrolls with a horizontal `ScrollView`, not with a `TableViewport`

Flutter's own choice for the same table, and for the same reasons.

| | `ScrollView`, horizontal | `TableViewport` |
|---|---|---|
| height | the rows' | its room's, which a table in a page does not have |
| cells | all built, as today | the ones in view, from extents the app gives |
| row press, hover, sortable headings, resize handles | as today | written again for its cells |
| headings over their columns | one child, so they cannot come apart | two bands kept together by the scroll's model |

The scroll is around the header and the rows together, so no code keeps them aligned.

### D2. The least width is a sum the table knows, handed down as a minimum

`Box(Fill)` > `ScrollView(Horizontal, Fill, FillViewport)` > `Box(Fill, MinWidth: least)` > the column of rows.

- `least` is the sum of the fixed tracks, the selection column, the table's border on both sides, and the `MinWidth` of each other column. It needs no measuring, so the server writes the table right with no script.
- `FillViewport` (#1143) is Flutter's `ConstrainedBox(minWidth:)`, decided in the layout pass that sizes the view.
- What a table shows when it has no rows stands under the view and not in it. Centred in 610 of a room of 314, half of it would be out of sight, and it has no column to stand under.
- A `LayoutBuilder` that adds the scroll only when it is needed was refused. The server writes a `LayoutBuilder` empty, so a page would arrive with no table in it.

### D3. A box stands around the scroll view

A `ScrollView` that states no height is as tall as its parent on the web (#2697). Measured in Chromium with ten rows of 52, a table that fits its width:

| The column around it | Scroll view alone | In a box |
|---|---|---|
| hugs | 520 | 520 |
| fixed at 700, with 100 of other content | **600**, the footer pushed to the bottom | 520 |
| fixed at 300, with 100 of other content | **200**, and 320 of rows out of reach | 520 |
| stretched to 900 by its neighbour | **800** | 520 |
| stretched, itself the tallest | 520 | 520 |

So a table with room to spare would have changed in three layouts of five. In a box that hugs, the scroll view's `100%` has nothing to be a part of, and it is as tall as the rows. The box stays right whatever #2697 settles.

Photon gave the view in that box another height, in two cases, both measured with ten rows:

| | The view | The rows |
|---|---|---|
| 980 wide, in a column 900 tall | 700 | 560 |
| 980 wide, in a column 200 tall | 200 | 560 |

In the first the names wrapped at the table's least width, where its content is measured first, and the view kept that height once the content had the room's width. In the second a view that states no height was capped at its room, as one that scrolls down must be, and this one cannot scroll to the 360 it cut. So Photon takes the height again after the content filled the view, and leaves the cap out for a sideways view in a parent that takes its height from its content. That is the web's answer in the same place. A view in a parent whose height is stated keeps the cap, and #2697 decides that case.

### D4. `DataColumn.MinWidth` is the least width of a flexible column

It reads so already, and #2681 left it to this change because a floor with no scroll pushes the last column out of reach. A least width per column needs a least width per track: with one sum for the table, two flexible columns of the same weight and minimums of 64 and 200 would each take 132. So `GridTrack.Flex` gains `min`, as CSS has `minmax(200px, 1fr)` and Flutter `MaxColumnWidth(FixedColumnWidth(200), FlexColumnWidth())`, and Photon's grid solves it as CSS does: a column whose share is under its minimum takes the minimum, and the rest is shared again.

Weights under 1 needed one thing more. CSS counts weights that add up to less than 1 as 1, and `0.5`, `0.3` and `0.2` add up to 0.8 once the last column is held at its minimum: in 300, Chrome drew 118, 70.8 and 64, with 47 empty, where Photon draws 147.5, 88.5 and 64. So the web writes them in proportion, the least as `1fr` (`2.5fr`, `1.5fr`, `1fr`), and weights of 1 and more as they are.

`GridTrack.Flex()` keeps shrinking to nothing in any other grid, as #2554 settled.

An `Auto` column is as wide as its content in each row, so the table counts its `MinWidth` and no more. A wider one still overflows the row, inside the view, where it is reached.

### D5. The selection column scrolls with the rest

- It is what Flutter's `PaginatedDataTable` does.
- 44 of 314 is a seventh of a phone's table, for a checkbox.
- A pinned column over scrolled ones needs a surface of its own under each state a row has (hovered, selected, pressed) and a line where the others pass under it. The vocabulary pins on the vertical axis only. That is a feature, not a detail of this one.

An app that needs pinned columns has `TableView`.

### D6. What a scroll view cuts

A scroll view cuts what it holds at its edges, a table that fits included.

- **Panels.** A menu, a list or a tooltip opened in a cell is cut by its cell first, so #2681 already takes it out of both, and on Photon a panel is a layer that nothing cuts.
- **Focus rings.** A ring is drawn 4 outside its control. A row's ring spans the table, so its two ends fall outside the view, as in every list a scroll view holds, and its top and bottom show. A control inside a cell has the cell's inset around it.
- **The heading's checkbox.** Its touch target is 48 tall in a heading of 40, so 4 of it stood above the table and 4 below the heading. The 4 above are cut, and 44 are left. That is what Apple asks of a target, and what WCAG 2.5.5 does. A taller heading would move every table by 8 to give them back.

### D7. An app that already scrolls the table

`ScrollView(DataTable, Horizontal)` leaves its content's width open. On Photon the table is then its least width, and the app's view scrolls it. On the web the table is as wide as the app's view, and its own view scrolls. One of the two has something to scroll on each target, so there is one scroll and every column is reached.

### D8. The view measures the table once

Photon lays the whole page out in every frame it draws, a scroll included. A view that fills its viewport measured its content with no bound and, where that came out narrower than the room, again at the room's width. With this change every table with room to spare took that second measure.

It was measured on a Mac with CoreText measuring the texts, in a Release build, as the shortest of 60 frames. In each cell the first number is the same rows with no view around them, in the same run, and the second is the table.

| Rows and room | Two measures, ms a frame | One measure, ms a frame |
|---|---|---|
| 20 rows, 314 wide, scrolls | 0.88 and 0.89 | 0.75 and 0.77 to 0.79 |
| 20 rows, 980 wide, fits | 0.84 and 1.57 | 0.76 and 0.77 to 0.79 |
| 200 rows, 314 wide, scrolls | 8.3 to 8.8 and 8.3 to 8.7 | 7.4 to 7.6 and 7.5 |
| 200 rows, 980 wide, fits | 8.4 to 9.4 and 16.4 to 16.8 | 7.7 to 7.9 and 7.6 |

A frame twice as long is not a price for a table that has nothing to scroll, so `MeasureScrollView` measures such content once. A box that fills the view and states a `MinWidth` has said both its widths: it is as wide as the wider of the viewport and that minimum, as `width: 100%` and `min-width` are on the web, and both are known before anything is measured.

What ends past that width, such as an automatic column whose content is wider than the column stated, is reached by scrolling further: the range runs to the furthest end of what the box holds, as a browser's scroll area takes in what overflows its content. The box keeps its width. The first version measured everything again with no bound there, and one item past the edge, a badge 4 over it even, put every text beside it on one line and told a `LayoutBuilder` two rooms in every frame, so its component lost what it held. Content of any other shape, and a view that scrolls down, are measured as before.

The rule is the view's and not the table's, so an app's own `Box` in a sideways `ScrollView` has it too.

What is left of the frame is the rows' own, and a row lower than its least height is measured twice there, with a view or without one. #2860 is about that and about every text being measured again in every frame.

Flutter answers the same question the same way: its horizontal `SingleChildScrollView` lays its child out with no bound, and an app that wants a table to fill puts a `ConstrainedBox(minWidth:)` from a `LayoutBuilder` around it, so the width is known before the one layout.

## What the table needs from Photon

A table that scrolls sideways stands inside a page that scrolls down, on a phone above all. In `PhotonHost`, a view that scrolled sideways took three things from the page around it, for a code block or a diagram as for the table, and the web does none of them. All three are fixed: the wheel is the page's again since #2761, the focus moves both since #2782, and the finger moves the view that goes its way since #2809.

| What a person does over the view | On Photon | In a browser and in Flutter |
|---|---|---|
| swipes up with a finger | nothing moved, until #2809: `PressDown` armed the innermost view alone | the page scrolls |
| turns the wheel down | the view went sideways to its end first, until #2761 | the page scrolls |
| walks with Tab to a control further down | the view was moved sideways and the page was not (#2810), until #2782: `ScrollIntoView` moved the innermost view alone | both are moved, `Scrollable.ensureVisible` walking every view outward |

Shipped before them, this change would have made a page hard to scroll on a phone wherever a table fills it. They held for every such view, so each was fixed as itself and not in the table, and this change enters after them, with a test of each over a table.

## Risks

- **An automatic column wider than it stated runs past the table's own width.** The last column is reached, and the rows' background ends where the table does, on Photon as in a browser. An app states a `MinWidth` for such a column to have both.
- **A table in a room under its least width looks different from today.** That is the change. The rows are wider than the room, so what an app measured there moves.

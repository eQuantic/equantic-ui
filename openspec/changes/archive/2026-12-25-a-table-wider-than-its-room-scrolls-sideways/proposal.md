# Proposal

Closes #2722, a User Story under #190. It stands on #2681's fix (#2768), which cuts a cell at its column's edge and lets a panel leave the box that cuts it.

## Why

A `DataTable` whose columns need more width than it has keeps the width it was given, so the columns past its edge cannot be reached. The dashboard sample's payments table has 500 of fixed columns, 44 of selection and 2 of border before its flexible one. In a window of 390 its row has 314: the last two columns are out of sight, the customer's has no width at all, and nothing scrolls to them. `DataColumn.MinWidth`, 64 by default, reads as the least width of a column and holds only while a person resizes one.

## What Changes

- **A table wider than its room scrolls sideways,** its headings and its rows together, on the web and on Photon. Its least width is what its fixed columns, its selection column and its border take, and the `MinWidth` of every other column. The app writes nothing: the same `DataTable` does it.
- **A table that fits is as it was:** the same widths, no bar and nothing to scroll.
- **A flexible column is never narrower than its `MinWidth`.** A table that left one 40 now gives it 64, and scrolls when that no longer fits.
- **`GridTrack.Flex` takes a minimum,** `GridTrack.Flex(weight, min)`, for any `Grid`: the column shares what is left and is never narrower than `min`. Without one, a flexible column still shrinks to nothing (#2554).
- **The dashboard sample** states the least width of its customer's column, so a name is read whole on a phone.

## What an app meets

- A table in a narrow room scrolls where it used to squeeze its flexible columns. An app that wants the squeeze states `MinWidth: 0`.
- A table that holds nothing to focus becomes a Tab stop, as every scroll view that holds nothing to focus is (#2433), so a person without a pointer can scroll it.
- An app that already puts the table in a horizontal `ScrollView` keeps one scroll, never two: the two targets differ in which of the two views moves, and every column is reached on both.

## Reach

The vocabulary (`GridTrack`), its twin in the runtime, both web lowerings, Photon's grid and the component. eqc, the server, the shells, the SDKs and the templates do not change. The public surface moves by one signature, `GridTrack.Flex(float weight = 1)`, which gains `float min = 0`. The developer surface does not move.

Principles (`docs/PRINCIPLES.md`): the developer states a column's least width in C# and learns no overflow rule of any target, and the old signature goes with no shim beside it.

## Out of scope

- A selection column, or any other, that stays in place while the rest scrolls. The design says why.
- Columns sized by their content across rows. Each row of a `DataTable` is a grid of its own, so an `Auto` column is as wide as each row's own cell. That is how it was, and such a column counts for its `MinWidth` here.
- What Photon does with a finger, a wheel and the focus over a view that scrolls sideways inside a page. The table needs those answers and they hold for every such view, so they are bugs of their own. The design lists them.

## Capabilities

### Modified Capabilities

- `data-table`: a table wider than its room scrolls sideways, and a flexible column has a least width.
- `layout`: a flexible grid column may have a least width.
- `scrolling`: a view that scrolls sideways is as tall as its content where its parent hugs it, on Photon as on the web.

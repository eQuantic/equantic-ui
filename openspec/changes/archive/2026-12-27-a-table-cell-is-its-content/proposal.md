## Why

Closes #2293, a Bug under #2328 (a page reaches its first working click with fewer bytes and sooner than Blazor
Server's). #2293 named two costs of the benchmark's `/grid`. This change takes the first one, the table's cells. The
second, a payload that carries what the client computes, is its own issue, #2357, with its own change.

`Table` wraps every cell a `cellBuilder` draws, and every heading a `headerBuilder` draws, in a `Box`. That box exists
only to hand the content an inherited look (`BoxStyle.Content`, the `DefaultTextStyle` of #1577). On `/grid` that means
6,000 `div`s the document carries, the browser lowers and Photon lays out. The layout needs the ones that hold a control,
and none of the 4,000 that hold a text.

The wrapper once did harm too: on the web it gave its column a content minimum, so a long line widened the column. #2554
ended that for every grid (a flex track is `minmax(0, Nfr)`), so what is left of the wrapper is its cost.

## What Changes

- `Table` states the cells' look (`BodyM`, one line) once, on the row's `Box`. It states the headings' look (`Label`,
  one line, the heading's colour) once, on the header's `Box`. Both boxes already exist. A text a builder returns
  becomes the row's grid item itself, and anything else keeps a box, which states nothing. This holds on the server, in the browser (the twin `Table.ts` is transpiled from the same
  C#) and on Photon.
- The `/grid` document and its first working click are measured again.

For a developer there is nothing to write. A `Table` with a `cellBuilder` draws the same cells with fewer elements.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `catalog-customization`: the requirement "A table's headings and cells take builders" now says how the table hands
  its look to a builder's content.

## Impact

- **Components**: `src/eQuantic.UI.Components/Table.cs` changes. Its twin
  `src/eQuantic.UI.Runtime/src/shared/components/Table.ts` is regenerated (`EQ_UPDATE_TRANSPILED=1`). `DataTable` is
  untouched, for two reasons. Its heading box is one per column, not one per cell. That box carries the sorted colour
  beside an icon in a `Row`, which has no style to carry it. And `DataTable`'s cells are not wrapped.
- **Web realizer and the runtime's lowering**: no code change. The content inheritance already crosses a `Grid`
  (`WebLoweringVisitor.LowerUnderItsLook`, and its TypeScript twin in `shared/lowering/containers.ts`). The parity
  fixture `table-with-builders` changes.
- **Photon**: no code change. The grid lays the content in the same cell it laid the box in.
- **eqc, the server, the SDKs, the templates, the Photon shells**: untouched.
- **Public surface**: no `PublicAPI.Unshipped.txt` moves, because `Table`'s signature is unchanged.
  `developer-surface.baseline.txt` does not move.
- **What an app sees**: the same table, drawn and pressed where it was. A stylesheet or a script of an app's own that
  counted on the `div` around a cell's text meets the text itself. No member goes.
- **Budgets and pins**: the parity fixture and the transpiled pin of `Table` move. The served runtime's budget may move
  by the few bytes of `Table.ts`. No dashboard route uses `Table` (`/table` is a `TableView`), so no document budget is
  expected to move. The benchmark's `/grid` is the page that is measured.

Principles followed (docs/PRINCIPLES.md):

- 4, written once: one C# source draws the cells on every target and on both web producers.
- 6, prior art: see design.md.
- 9, the structural fix: the look is stated on the box that already exists, and no node is added.
- 13: the wrapper goes, with no switch that keeps it.
- 15: `Table` still takes the developer's content and builders, and the capability is the box around them.

None is bent.

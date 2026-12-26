## Why

Closes #1444, a Bug of the spreadsheet's epic (#981). A spreadsheet announced its moves through a different thing on each
target. Photon makes the sheet's field the live region, with the announcement as its value. The web gave the field the
same value and also wrote the words into a visually hidden `role="status"` beside it, which kept them: a reader who walked
the page met the last move as a line of its own, after the grid. The same was true of a sortable list's and a drop zone's
steps, whose region stands at the end of the page.

## What Changes

- On the web a move is written into the status when it happens and taken out half a second later. The status is drawn empty
  by the server and by the browser, so the words are on the page once, in the sheet's field.
- The steps of a keyboard's carry (`Sortable`, `DropZone`, and what is built on them: a tree's moves, a table's columns)
  are said through the same `speak`, and leave nothing behind either.
- The sheet's field comes before its grid on the web, as Photon already announced them: a reader meets the field that says
  where the sheet is and takes its keys before its cells.
- On Photon a sheet that has just appeared says nothing until it moves, as on the web. It was announced as a banner is.
- `ComponentTester.Semantics` does not count the region a surface speaks through while it is empty.

Nothing an app writes changes, and the public surface does not move.

## Capabilities

### Modified Capabilities

- `spreadsheet`: "The grid announces each move and each growing range" says where the words are and when nothing is said.
- `screen-reader-parity`: what a page says once is not left on it.
- `component-testing`: the region a surface speaks through is no stop while it holds nothing.

## Impact

- `src/eQuantic.UI.Runtime`: `dom/spoken.ts`, which the sheet's lowering and `dom/carry.ts` speak through.
- `src/eQuantic.UI.Web`: `LowerSheetSurface`, the server's twin.
- `src/eQuantic.UI.Native.Components`: `LiveRegionMark` and the announcer.
- `src/eQuantic.UI.Testing`: `AnnouncedTree`.
- The four differences `SemanticsParityTests` kept for this issue leave its baseline.

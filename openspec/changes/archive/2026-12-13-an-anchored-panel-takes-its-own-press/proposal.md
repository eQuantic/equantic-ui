# Proposal

## Why

Two defects merged with #2320 (7d of #989), found by its review's second round after the merge (#2322). Round 1 made a
press on an open anchored panel's text or padding the panel's on Photon, and counted only a pressable as the panel's
own, so a panel's field, link, code surface and sheet took neither press nor pointer. And the formula bar kept its
argument hint on every blur, where only a press that points should keep it.

## What Changes

- On Photon an open `Anchored` panel's own regions, its pressables, fields, links, code surfaces and sheets, take their
  press and their pointer, with or without a dismiss scrim, a nested panel included; what the panel stands over takes
  neither, and a press on the panel's padding is the panel's, as on the web, where the panel is an element above its
  scrim.
- On the web a press on a panel's padding or a hint's text moves no keyboard, as on Photon, so the bar keeps its caret and
  its hint.
- The formula bar's hint closes on every blur of its field, and only a press on the grid that took the keyboard from the
  bar and points into the call brings it back, on both targets: the host tells the sheet a press begins before it moves
  the keyboard.
- On the web the dashes of a pointed range follow the window when the grid is resized.
- One member joins `ISheetSurfaceModel`: `PressBegins`.

## Capabilities

### New Capabilities

### Modified Capabilities

- `anchored-panels`: an open panel takes the press and the pointer over what lies under it, and what it holds takes its
  own.
- `spreadsheet-formulas`: the formula bar's hint survives only a press that points.

## Impact

`src/eQuantic.UI.Native.Components` (`PhotonHost`, `AnchoredPanelLayer`, `InputSink`, a new `RegionMark`),
`src/eQuantic.UI.Primitives` (`ISheetSurfaceModel`), `src/eQuantic.UI.Sheet` (`SheetController`, `SheetFormulaBar`) and its
transpiled twins, `src/eQuantic.UI.Spreadsheets` (`Spreadsheet`), `src/eQuantic.UI.Web` and the runtime's lowering
(`BuildAnchorPanel`, `lowerAnchored`, the sheet surface). Tests: `AnchoredPanelPressTests` (40 cases), the engine's formula editing tests, the Photon host's and
the browser's. Gestures, pointer listeners, canvases and hover under a panel still reach what lies under it on Photon, as they did under a
scrim before (#2321).

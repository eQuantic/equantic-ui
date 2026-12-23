# Tasks

## 1. The shells

- [x] 1.1 `TypeStyle.ScaledTracking`, declared in the public API. Verify: the approximate measurer reads it
- [x] 1.2 CoreText's tracking attribute. Verify: a tracked run is ten trackings wider, measured and drawn, a ligature is
  drawn apart and the kerning is kept
- [x] 1.3 DirectWrite's character spacing through `IDWriteTextLayout1`, and a tracked run's font features. Verify: the
  same and the contextual alternates kept, on the Windows runner, with each part taken away in turn
- [x] 1.4 Android's paint letter spacing in ems, and a tracked paint's ligatures off and its text linear. Verify: the
  shell's own service measures and draws it on Android 9 and Android 16, beside the service as it was

- [x] 1.5 The ink past the text's right edge, on the three shells. Verify: the last letter's ink is whole at a tracking
  of -2, and with the ink no longer held, or no longer said, the case fails

## 2. Proof

- [x] 2.1 `ATypeStylesTrackingIsDrawnTests`. Verify: CoreText and the approximate measurer fail with their handling
  taken away, and pass with it
- [x] 2.2 A text laid out in the width it measured is the same line at four trackings, and a field's caret does not move
  with the ink past its text. Verify: a caret read from the raster's whole width fails it, at the end and in the middle
- [x] 2.3 The ledger entry under `docs/ledger/`, citing #2584

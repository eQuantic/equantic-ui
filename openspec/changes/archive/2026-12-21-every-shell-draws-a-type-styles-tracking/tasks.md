# Tasks

## 1. The shells

- [x] 1.1 `TypeStyle.ScaledTracking`, the type curve's (#2780), is what each shell reads. Verify: the approximate
  measurer reads it too
- [x] 1.2 CoreText's tracking attribute. Verify: a tracked run is ten trackings wider, measured and drawn, a ligature is
  drawn apart and the kerning is kept
- [x] 1.3 DirectWrite's character spacing through `IDWriteTextLayout1`, and a tracked run's font features. Verify: the
  same and the contextual alternates kept, on the Windows runner, with each part taken away in turn
- [x] 1.4 Android's paint letter spacing in ems, and a tracked paint's ligatures off and its text linear. Verify: the
  shell's own service measures and draws it on Android 9 and Android 16, beside the service as it was

- [x] 1.5 The ink past the text's right edge, on the three shells. Verify: the last letter's ink is whole at a tracking
  of -2, in a box and in a field being edited, a cut line holds none of what it cut, and with the ink no longer held, or
  no longer said, the case fails, on CoreText and on DirectWrite. On Android the emulators draw the service as it was
  beside the service as it is

## 2. Proof

- [x] 2.1 `ATypeStylesTrackingIsDrawnTests`. Verify: CoreText and the approximate measurer fail with their handling
  taken away, and pass with it
- [x] 2.2 A text laid out in the width it measured is the same line at four trackings, and neither a field's caret, nor
  the caret the platform's candidate window is told, nor a gradient's axis moves with the ink past the text. Verify: each
  one read from the raster's whole width fails its case
- [x] 2.3 The ledger entry under `docs/ledger/`, citing #2584

# Tasks

## 1. The shells

- [x] 1.1 `TypeStyle.ScaledTracking`, declared in the public API. Verify: the approximate measurer reads it
- [x] 1.2 CoreText's tracking attribute. Verify: a tracked run is ten trackings wider, measured and drawn, and a ligature is drawn apart
- [x] 1.3 DirectWrite's character spacing through `IDWriteTextLayout1`. Verify: the same, on the Windows runner
- [x] 1.4 Android's paint letter spacing in ems. Verify: the shell builds

## 2. Proof

- [x] 2.1 `ATypeStylesTrackingIsDrawnTests`. Verify: CoreText and the approximate measurer fail with their handling taken away, and pass with it
- [x] 2.2 The ledger entry under `docs/ledger/`, citing #2584

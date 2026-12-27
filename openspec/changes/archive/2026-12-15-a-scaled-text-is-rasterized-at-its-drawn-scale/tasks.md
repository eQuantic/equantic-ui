# Tasks

## 1. Measured on main

- [x] 1.1 Words scaled 1.5 against the same words set at the scaled size, on Reference and Metal: a mean difference of
      about 20.5 of 255, and half again as many partly covered pixels

## 2. The fix

- [x] 2.1 A text and a rich text's runs are rasterized at the scale they are drawn at, snapped to a 32nd and capped at
      four times the device scale, and drawn at their size in dp

## 3. Held

- [x] 3.1 `AScaledTextIsRasterizedAtItsDrawnScaleTests`: the two pictures are the same, 0.00 of 255 apart on both
      backends with the fix, and the case fails with main's emitter

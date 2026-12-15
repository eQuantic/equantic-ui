# Tasks

## 1. Measured on main

- [x] 1.1 One case per kind through `PhotonHost`, under a filled panel and a clear one, each with the same gesture below
      the panel reaching the page: 14 of the 20 fail on main

## 2. The fix

- [x] 2.1 The panel's layer counts every region kind a pointer is asked about (`RegionMark`)
- [x] 2.2 `Covers`, the listeners' and detectors' hit test, the tap and the shape hover ask whether a panel stands over
      the point
- [x] 2.3 The web's panel element answers the pointer over its whole box

## 3. Held

- [x] 3.1 `AnchoredPanelGesturesTests`: 20 of 20 with the fix, the 14 failing with main's host
- [x] 3.2 `pointer-listener.spec.ts`: a listener under a clear panel hears nothing, and fails with main's rule

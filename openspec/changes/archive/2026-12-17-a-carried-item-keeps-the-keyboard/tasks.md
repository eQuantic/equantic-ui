# Tasks

## 1. Measured on main

- [x] 1.1 The e2e case on the dashboard's week: after Space the carried item does not hold the focus
- [x] 1.2 On Photon, a week that draws where the item would land, before the items: after Space the focus is on nothing,
      and Tab during the carry does not move on from the item

## 2. The fix

- [x] 2.1 The web follows the carried item after the write of each report and of the cancel, when the focus fell to the
      page, and the dropped one after the write of the drop
- [x] 2.2 Photon gives the focus back to the carried item in the frame after each key when it is not inside it, and moves
      Tab on from the item once the cancel's frame is built

## 3. Held

- [x] 3.1 `focus.spec.ts`: the carried item keeps the keyboard after Space and an arrow, and Tab goes on to the stop after
      it; it failed at Space on main
- [x] 3.2 `DropZoneHostTests`: the carried event keeps the keyboard through Space, the arrows and Escape, and Tab goes on
      from it; each fails with its half of the Photon fix taken out

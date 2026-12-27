# Tasks

## 1. Photon

- [x] 1.1 `LentControl` holds the rule both walks read, and the wrapper's hit region records the control it lent itself to. Verify: the #2487 tests still pass
- [x] 1.2 The host runs the control's press and then the wrapper's at every press site. Verify: Enter on the focused trigger runs the icon button's press and opens the menu, and so does a tap
- [x] 1.2.1 A pointer runs the presses from what it lands on out. Verify: a card's padding runs the card's press and not the control's, by a tap and by a press and its release
- [x] 1.2.2 A click leaves the focus on the pair's stop, and a wrapper with no press of its own is the stop of a control that has one. Verify: Tab after a click goes on to the next button, and Enter on such a wrapper runs the control's press
- [x] 1.3 Nested pressables run every press and are named by the outermost. Verify: three presses by key, by activation and by tap, and `Outer` on both targets

## 2. Proof

- [x] 2.1 `APressableThatLentItselfIsOneStopTests`: one stop on Photon and on the web, focused on the named node; activation and tap run both presses. Verify: on main the key ran no button press and the tap opened no menu
- [x] 2.2 The ledger entry under `docs/ledger/`, citing #2494

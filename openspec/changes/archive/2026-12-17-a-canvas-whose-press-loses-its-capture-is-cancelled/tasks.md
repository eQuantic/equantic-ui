# Tasks

## 1. The web's canvas

- [x] 1.1 The press recorded by pointer at `pointerdown`, ended at its up, its cancel or its capture lost. Verify: a capture lost before the up gives one cancel and no up
- [x] 1.2 The document's `lostpointercapture` ends the press of an element that left the page. Verify: the canvas hears its cancel
- [x] 1.3 An up only for the press the canvas took. Verify: a neighbour canvas hears no up of another's press

## 2. Proof

- [x] 2.1 `canvas-capture.spec.ts`: both orders, and the cases that fail without the change
- [x] 2.2 The wiki's Photon page in all five languages, on the branch named like this one
- [x] 2.3 The ledger entry under `docs/ledger/`, citing #2515

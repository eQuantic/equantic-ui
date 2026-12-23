# Tasks

## 1. Photon

- [x] 1.1 One end for what a press armed, called by a shell's cancel and by a new press. Verify: an item of a list, an item of a zone and a dragged surface go back when another press goes down
- [x] 1.2 The same when the second press lands on a canvas. Verify: the three cases above, over a canvas
- [x] 1.3 A selection being dragged in a field, in code and in a sheet stops. Verify: the pointer moving afterwards selects nothing
- [x] 1.4 A control the first press held is drawn at rest. Verify: a frame is asked for when the second press lands on nothing
- [x] 1.5 A pan draws the control it takes the press from at rest, and ends that press's selection (#2752). Verify: a row pulled down at its list's top is drawn at rest, and a
  field and code in a table's cell select nothing afterwards

## 2. The build

- [x] 2.1 `RunProgram` starts a busy program again, for a bounded time. Verify: on Linux, a program held open for writing starts once it is let go

## 3. Proof

- [x] 3.1 Each case fails without its change
- [x] 3.2 The ledger entry under `docs/ledger/`, citing #2504, #2680 and #2752

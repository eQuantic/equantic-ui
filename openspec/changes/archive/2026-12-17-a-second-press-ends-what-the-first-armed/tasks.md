# Tasks

## 1. Measured on main

- [x] 1.1 A canvas press then a press outside it, a table press then another press, and a canvas press a shell cancels
      then a move: each fails on main. A canvas press then a press on another canvas already holds there

## 2. The fix

- [x] 2.1 `EndArmedPress` lets the followed canvas go and cancels the followed table's scroll, on a new press and on a
      shell's cancel

## 3. Held

- [x] 3.1 `ASecondPressEndsWhatTheFirstArmedTests`: the four cases pass with the fix, the three that fail first among them

# Tasks

## 1. The shell

- [x] 1.1 `FingerAndPen` decides which pointer owns the window and what the host hears of it. Verify: `FingerAndPenTests`, over a real host: a second finger, a finger left over from another's press, the mouse's button held, a pointer taken away by its lift, by another window and by the system, an owner whose lift was lost, a pen's hover, a pen over a drag of the mouse's, and its barrel button. A mutant of each fails one.
- [x] 1.2 `PhotonWindow` reads the four messages, and the mouse's are not heard while a finger or a pen owns the window. Verify: `FingerAndPenWindowTests` on a real window with a synthetic finger and pen (`EQ_DRIVE_THE_POINTER=1`): a press while it touches, a list panned, a tap, a long press, a hover, a line, the barrel button, the window brought to the front, and the mouse moved under a finger.

## 2. The documentation

- [x] 2.1 The wiki's Photon page in its five languages, under the mark of 0.3.0-preview.4, and the ledger's entry.

# Proposal

Closes #2447, a Bug under #2069, found by #2446's review.

## Why

Photon follows one press at a time. #2427 made a press that goes down while another is still followed end that one's
listeners with a cancel, and left what the followed press armed in the host itself as it was. A canvas that took the
press (`_pressedCanvas`) stayed its owner: when the next press went down outside every canvas, its moves were the
canvas's drag and its up was the canvas's, so the control it landed on was never pressed. A table's scroll that took the
press (`_tablePress`) was dropped without the cancel a shell's own cancel gives it. And a shell's cancel itself never
let the canvas go, so a mouse moving over it after the cancel still dragged it.

A followed press is left that way by a press whose up never arrived, or by a caller that drives `PressDown` itself.

## What Changes

- When a press goes down while another is followed, and when a shell cancels a press, the host ends what that press
  armed. Its canvas hears nothing more of it, as the web's canvas hears nothing of a pointer the browser cancels. Its
  table's scroll is told the press was cancelled, as a shell's cancel already tells it.
- A press that goes down on another canvas was already that canvas's alone, and stays so.

For a developer: nothing to write. A canvas has no cancel of its own on either target, which is #2491.

## Parts reached

- The native track: `PhotonHost.cs`. No public or developer surface moves.

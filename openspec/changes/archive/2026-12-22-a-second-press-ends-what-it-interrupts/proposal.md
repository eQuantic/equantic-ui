# Proposal

Closes #2504, #2680 and #2752, three Bugs that were met while other changes were written.

## Why

**On Photon, a press that went down while another was still followed forgot what the first had begun.** #2447 made the
second press end the canvas and the table's scroll of the first. A sortable list's item, a drop zone's item and a
dragged surface were set to nothing instead: the item stayed dimmed with its copy over the frame, the surface stayed
where the pointer had it, and the list or the zone was never told the item left. When the second press landed on a
canvas, which takes a press before any other gesture is armed, even the forgetting was skipped, so the first press's
drag went on following the second's moves. A shell's cancel ended all of them correctly, in a list of its own.

**On Linux, a program the build has just written could fail to start.** Linux refuses to execute a file open for
writing, and a process forked at that moment holds it until it execs. `RunProgram` reported MSB6003, "Text file busy",
and the build failed.

## Prior art

- **Flutter** gives every pointer its own recognizers and ends each through one path: `GestureBinding` routes a
  `PointerCancelEvent` to all of them, and `MultiDragGestureRecognizer` keeps one state per pointer, whose `Drag`
  hears `cancel`. A gesture has one ending when its pointer is lost, whoever lost it.
- **Blazor** leaves it to the browser, which fires `pointercancel` and `lostpointercapture` per pointer.
- **.NET MAUI** reports `GestureStatus.Canceled` from each platform's own recognizer.

Photon's host follows one press at a time, so the same rule is one method: what a press armed is ended in one place,
by a shell's cancel and by another press alike.

## What Changes

- `PhotonHost.EndArmedPress` ends everything a press armed, and both a shell's cancel and a new press call it. The item
  goes back, the surface glides back to its owner's place, a selection stops where it is and a sheet's fill pours
  nothing. The shell's cancel keeps no list of its own.
- A pan that takes the press under it draws the control that press held at rest, and ends the selection it was drawing in the
  field or the code of a table's cell (#2752).
- `RunProgram` starts a program again while Linux answers that it is busy, for ten seconds at most.

## Capabilities

### Modified Capabilities

- `raw-pointer`: a press that ends without its up ends every gesture it began.
- `build-programs`: a program just written starts once nothing holds it open for writing.

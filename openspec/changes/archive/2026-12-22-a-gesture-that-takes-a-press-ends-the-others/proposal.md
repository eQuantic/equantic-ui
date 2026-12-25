# Proposal

Closes #2755, a Bug under #2736, found while the fix of #2752 was read.

## Why

One press on Photon arms several of the host's gestures at once: a table's pan, a scroll's, a drag surface, an item to
carry, a menu's hold, and the control under it. Whichever takes the press has to end the others, and each did so with a
list of its own that left some out. Measured on 0.3.0-preview.2, with a finger on a table:

- a table that pans left the item under the finger waiting for its hold, so the item was picked up in the middle of the
  pan, and the table then heard no up and went on panning under a mouse that moved with no button down;
- a surface dragged around a table stayed armed under the table's pan, and followed that mouse too;
- an item picked up in a table's cell, and a menu asked for there, left the table hearing the finger's moves, so the item
  was never carried and the table panned under the menu.

A release had the same hole: one that a sheet took for its fill left the pan of the scroll view around it armed.

## What Changes

- The end of a press, `PhotonHost.EndArmedPress` (#2504), takes the one gesture that goes on, and `TakePress` is the one
  way a gesture takes the press: it ends the others there and asks the arena for the pointer. The table's pan, the
  scroll's pan, a drag, an item picked up and a menu's hold all go through it.
- A release ends whatever is left armed, wherever it went.

For a developer: nothing to write.

## Prior art

- **Flutter** resolves it in one place: every recognizer under the pointer is a member of the gesture arena, and the one
  that wins has the arena reject each of the others (`GestureArenaManager._resolveInFavorOf`), which drop what they had
  begun. Photon's arena does that between an app's recognizers and the host's gestures. Among the host's own, the rule was
  each gesture's list, and is now one method, which is the same idea.
- **.NET MAUI** leaves it to each platform's recognizers, which a developer relates by hand
  (`shouldRecognizeSimultaneously` on iOS). **Blazor** has no gesture layer.

## Parts reached

- The native track: `PhotonHost.cs`, `PhotonHost.Sorting.cs` and `PhotonHost.Context.cs`. No public or developer surface
  moves. The browser is not touched: its gestures each follow their pointer by themselves.

## Out of scope

A link whose press an app's recognizer won is still followed (#2756).

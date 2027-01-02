# Proposal

Closes #2923, a Bug.

## Why

On Photon a press on what is drawn over a button ran the button. A word, a row with a background, a box with a fill or a border and a
canvas that follows nothing, each drawn over a control in a `Stack`, gave the control the press, the hover and the cursor, while a
listener behind the same things heard nothing: the page had two answers to what is in front.

A panel is where it hurts. A `BottomSheet`, a `Dialog` and a `Drawer` that a press outside dismisses draw their card over a scrim that
answers the press, so a press on the card's own title, on its padding or between two of its rows was the scrim's, and the panel closed
under the person's finger. So did VoiceOver's and TalkBack's double tap on the title, which the system turns into a tap there.

## Prior art

- **Flutter** has one hit test for everything a pointer does. Each render object answers for its children and then for itself:
  `RenderParagraph` and `RenderImage` answer yes wherever they are laid out (`hitTestSelf`), `RenderDecoratedBox` where its decoration
  is, and a flex or a stack never for itself. A `GestureDetector`, a `Listener`, a `MouseRegion` and a wheel all read the same result.
  Its `ModalBarrier` stands behind the sheet in a `Stack`, and the sheet's `Material` answers for itself, which is why a press on the
  sheet never reaches the barrier. The avatar of a `Draggable` finds its `DragTarget` by the same hit test.
- **Blazor** leaves it to the browser, whose hit test is one too: the topmost element whose box is under the pointer, whatever it is for.
- **.NET MAUI** leaves it to the hit test of each platform's own views, and gives every element `InputTransparent` for an app to say by
  hand that what it draws lets the input through.

Photon already had Flutter's rule, from `Listener` on: a node that paints or answers is a solid (#1562). Only the listeners and the
gesture detectors asked it.

## What Changes

- **A press, a hover, the cursor, a wheel and a gesture stop at what draws under the pointer on Photon**, as on the web: words, an icon,
  a picture, a box with a fill, a border or a shadow, a canvas. An empty box, the gap of a row and a layer that is leaving let them
  through as before.
- **A panel's own ground keeps it open**: `BottomSheet`, `Dialog` and `Drawer` close at a press beside them and at Escape, and stay at
  one on their title, on their padding or between two rows, by a mouse, by a finger and by a reader's double tap.
- **One hit test answers all of them**, and with them the listeners, the gesture detectors, an item that is carried and files that are
  dropped: what takes an item is what a press there would reach.
- **A modal `Overlay` takes the pointer over the whole window**, whatever it holds, and one that is not modal, a toast's, stops it at its
  controls and at the boxes it paints. The specification said so, and the web did.
- **BREAKING**: what is painted over a `Canvas`, a field or a control and was pressed through is pressed itself now. An app that wants
  the press of what is behind puts it in the control, or hears both from a `Listener` or a `RawGestureDetector` around the two.

## What it does not do

- On the web an item that is carried still finds its drop zone through whatever stands over it, and both targets still count the
  places of a zone's edge as they did: #2834 and #2832.
- The vocabulary has no node that draws and lets the pointer through, Flutter's `IgnorePointer`.

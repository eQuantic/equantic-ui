# The browser's own drag waits for a gesture

## Why

On the web, a card of a sortable list that a person grabs with the mouse by a picture or a link inside it is not carried
(#2757). Every browser makes the two draggable by default. Chrome starts that drag about 4 px from the press, before the SDK's
own 12, and cancels the pointer, so the page never hears the rest. It is the same for whatever follows a mouse: a `Sortable`, a
`DragItem`, a `Draggable`, a `DragDismiss`, and an app's own recognizer. On Photon there is no such drag, and the same card is
carried.

## Prior art

- **Flutter** draws a page of its own, so no element under its `Draggable` or `ReorderableListView` is the browser's to drag.
- **.NET MAUI** has no web target. Its `DragGestureRecognizer` is the platform's drag, asked for by the app.
- **Blazor** leaves the page to the app: a picture is dragged by the browser until its markup says `draggable="false"`.
- **dnd-kit**, whose sensors follow a pointer as the SDK's gesture core does, prevents `dragstart` for as long as one follows.

What the last does fits: the drag is held for one press, and the picture is left as it is for every other.

## What Changes

- While a gesture of the SDK's follows a press, the browser's drag of what is under it is prevented, from the press on, since it
  starts before any slop.
- While an app's recognizer competes for a pointer, the gesture arena prevents it in the same way.
- An element whose markup says `draggable="true"` asked for that drag, and keeps it. Only hand-written markup says so.
- A field keeps it as well: a browser moves a field's selected text by that drag, and a sheet that a drag dismisses follows a
  press on the fields inside it.

A gesture of one axis holds the browser's drag for the whole press, since the browser starts it before the direction is known.
So a link inside a sheet or a swiped row is not dragged out to the bookmarks. A click opens it as before.

## What was not chosen

- **`draggable="false"` on every picture and link the realizer writes.** It takes the browser's drag from the ones no gesture
  holds, such as a link a person drags to the bookmarks, and it does not reach selected text.
- **A shorter slop.** The browser's own distance differs by engine and by element.

## Impact

`dom/pointer-gesture.ts` and `dom/gesture-arena.ts`. No public name moves.

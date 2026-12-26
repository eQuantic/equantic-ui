# A finger moves the scroll view that goes its way

## Why

On Photon a finger that started on a view scrolling sideways and swiped up moved nothing (#2809). In a window of 300 by 200, on
a page holding a strip 900 wide, a finger going from (150, 150) to (150, 50) left both the page and the strip where they were.
`PhotonHost` armed the topmost scroll view under the finger and stopped there, whatever its axis. A code block with a long line,
a row of cards and a table wider than its room are all such strips, and on a phone one as wide as the page leaves nowhere beside
it to swipe from.

A row that swipes sideways, a horizontal `Draggable`, did the same to the list it is in: any drag surface under the finger kept
every scroll view from being armed, on both axes. Twenty rows that open to the left, in a list, and the list did not scroll.

The keyboard half (#2810), Tab to a control that several scroll views hide, already works since #2782. Nothing walked there with
Tab in nested views, so the tests of this change do, and the spec says it.

## Prior art

- **Flutter**: every `Scrollable` has a drag recognizer of its own axis, and so has a `Dismissible` or a horizontal
  `GestureDetector`. All of them enter the pointer's arena, each accepts when the finger has gone past the slop along its own
  axis, and the first one takes the pointer to the end.
- **A browser** pans the nearest scroller that can move the way the finger goes, chosen when the pan starts.
- **.NET MAUI** leaves it to the platform's own views, which do the same on iOS and Android. **Blazor** is the browser.

Photon hears a finger in moves that can pass the slop on both axes at once, where Flutter gives it to the innermost. There the
axis the finger went further along decides, as a hand means it. The table viewport already armed one scroller on each axis
around it (#1007), and this is that pair used everywhere.

## What Changes

- A press arms the nearest scroll view under the finger and the nearest one around it on the other axis.
- The finger takes the one it has gone further along once it is past the slop, and keeps it until it lifts. The other lets go.
- A drag surface keeps its own axis, and leaves the other one to a scroll view around it or inside it. A table inside such a
  surface hands on to those views what it cannot follow, as it does with no surface around it.
- That is for a finger and a pen. A mouse that pressed a slider keeps it, however crookedly it starts: it has a wheel for the page.
- The page behind a dialog stays where it is under a strip or a row of the dialog. Over the rest of the dialog a press still
  reaches it, as it did, which is #2818's.
- On the axis of the drag surface itself nothing changes. A list inside a sheet that is dragged down is #349's. Nor does anything
  for a drag surface in a table's cell: the table lets go of that press (#1007), and nothing around the table takes it.

## Impact

`PhotonHost.Arm`, `PhotonHost.PointerMove` and the pair of pans they share. No public name moves, and the web is as it was.

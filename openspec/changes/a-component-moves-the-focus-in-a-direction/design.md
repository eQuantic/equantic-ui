## Prior art

**Flutter** decides a move by direction in `DirectionalFocusTraversalPolicyMixin` (`focus_traversal.dart`), which
every default policy mixes in, and `FocusNode.focusInDirection` asks it (`focus_manager.dart`). From the focused
node's `rect`, in global coordinates:

- the candidates are the scope's `traversalDescendants` whose centre lies past the focused node's edge in that
  direction (below its bottom going down), sorted along the axis with a stable merge sort;
- among them, the ones that overlap the focused node's band (its column going up or down, its row going left or
  right) win, nearest first by the centres' distance along the axis, then across it;
- when none overlaps the band, the one whose nearer edge is closest across the axis wins, then the nearest along it;
- with no focused child, the first stop that way enters (the topmost going down, the rightmost going left);
- past the last stop, `FocusScopeNode.directionalTraversalEdgeBehavior` decides: `stop` (the default) keeps the
  focus, `closedLoop` runs the same search the other way and takes the farthest, `parentScope` searches the
  enclosing scope and falls back to a closed loop where there is none, and `leaveFlutterView` drops the focus;
- a history per scope (`_DirectionalPolicyData`) makes a move undone take the same path back: going down three
  times and up three times retraces the stops, and a change of axis clears it;
- the search keeps to the focused node's `Scrollable` when a candidate shares it, so a list's Down stays in the list.

Its desktop shortcuts bind the arrows to `DirectionalFocusIntent`; its web shortcuts bind them to scrolling.

What it costs: the history is never cleared when the focus moves some other way. Down twice, a click on another
control, then Up sends the focus back to where the second Down started, wherever the click put it. A wrap past the
edge keeps the history too, so Up right after a closed loop's wrap retraces a path the focus is no longer on.

**Blazor** has `ElementReference.FocusAsync()` and `FocusOnNavigate`, and leaves every move to the browser, which has
no spatial navigation (the CSS Spatial Navigation draft never shipped outside flags). An app that wants arrows to move
between cards writes JavaScript, or measures every card from C# through interop.

**.NET MAUI** offers `VisualElement.Focus()` and leaves direction to each platform: WinUI's XY focus
(`XYFocusKeyboardNavigation`, with strategies such as projection and rectilinear distance) and Android's
`FocusFinder` (`View.focusSearch`, `nextFocusDown`) decide differently, so the same page moves differently on each.
Both platform algorithms are beam searches like Flutter's, which is the idea this design takes.

**This design** takes Flutter's search as it is, written once in C# and run by both targets, and does two things
differently, both to its history: the history holds only while the keyboard stays where the last move by direction put
it, and a move past a scope's edge starts it again. `docs/FLUTTER-PARITY.md` §5 (`FocusNode`, `FocusScope`,
`FocusManager`) is the row this changes.

## Context

Slice 1 (#1897) made one `FocusManager` decide Tab, Shift+Tab, `NextFocus`, `PreviousFocus` and every request from
the stops a realizer hands it, in the realizer's tree order and with no geometry, as Flutter's
`WidgetOrderTraversalPolicy`. Its design named this slice's input: "the geometry a directional move needs is read from
the `LayoutNode` on Photon and the element's box on the web (third tree), in slice 2."

## Goals / Non-Goals

**Goals:** `FocusNode.FocusInDirection(TraversalDirection)`; the scope's directional edge, as a property of
`FocusScopeNode` and a knob of the `FocusScope` node; the search, its entry, its edges and its history, decided by
the one manager on both targets; a sample that moves the focus by direction on the web and on Photon.

**Non-goals:**

- **Binding the arrows by default.** On every target the arrows already belong to what has the keyboard (a list's
  rows, a slider, a field's caret, a sheet's cells) and on the web to the page's scroll, and Flutter itself binds
  them only on the desktop. An app binds them where its layout is two-dimensional, with a `Shortcut` that calls
  `FocusInDirection`, as the sample does.
- **Keeping to the focused stop's scroller.** A stop carries no scroller in this slice. Without it a move can leave
  a list for a stop beside it when that stop is nearer in the direction; Flutter's lazy lists build no stop out of
  view, where both targets here hand every stop of the frame. Recorded as a difference in the parity row.

## Decisions

### The manager measures a stop when it decides, through a function the realizer gives it

`new FocusManager(leavesViewAtRoot, boundsOf)`: `boundsOf(position)` answers the box the stop at that position is
drawn in, in the window's coordinates. The manager calls it only while it decides a move by direction, once per
stop of the scope.

- **Photon** keeps each stop's box on its `FocusPlace` when it attaches the frame (`FocusStop.Bounds`, which the
  input sink already places through the transforms and scrolls above the stop), and answers from it.
- **The web** answers `element.getBoundingClientRect()`. The driver's snapshot reads no geometry on purpose: a box
  read after a write forces a layout, and Tab and every focus report take a snapshot (`dom/focusables.ts`). A
  function keeps that true, and the boxes are read when an arrow asks, after the write that the request waits for. A
  code surface and a sheet answer their own box, not that of the textarea a pixel wide at the caret, which is the
  element the browser focuses, so both targets measure the same thing.

Rejected: a `Rect` on `TraversalStop`. Photon would pay nothing, and the web would measure every stop on every Tab
and every focus change to serve a move most pages never make.

### Flutter's search, stop by stop

The candidates are the traversable stops under the scope of the focused stop (the modal scope when the focus is
outside it), as Tab's are, without the focused stop and any stop drawn in exactly its box (Flutter's `rect !=
target`), and without a stop drawn in no box: a control the page hides answers an empty one at the window's corner. Their order, band and distances are Flutter's, compared on single-precision values on both sides, and every
sort is a stable insertion sort written in the manager, so equal distances keep the frame's order on both targets.

A nested scope is not a candidate of its own: its stops are, as they are for Tab. Flutter offers a nested scope's
node and its descendants alike, and focusing the scope node gives the focus to its remembered child; here the nearest
stop inside it takes the keyboard.

### Entering, and the edges

With no stop focused (or the focus outside the modal scope), the first traversable stop that way enters: the topmost
going down, the bottom-most going up, the leftmost going right, the rightmost going left.

Past the last stop, the scope's `DirectionalTraversalEdgeBehavior`:

- `Stop` (default): no move, and `FocusInDirection` answers false.
- `ClosedLoop`: the farthest stop the other way, in the band first, as Flutter's search with `forward: false`.
- `ParentScope`: the search goes on among the stops of the enclosing scope; when it finds none there, that scope's own
  directional edge decides. The page is the enclosing scope of an outermost scope, as a route's scope is in Flutter,
  and its edge is `Stop`.

A modal scope is the end of the walk: `ParentScope` on it falls back to `ClosedLoop`, as Flutter's falls back where
there is no parent. The root's edge is `Stop` on both targets: Flutter's `leaveFlutterView` is not a value
(slice 1's `TraversalEdgeBehavior` says why), and leaving the page by an arrow is the browser's scroll, not a focus move.

### The history

The manager keeps one history: the stops a move by direction left, each with its direction. A move in the opposite
direction on the same axis returns to the last of them and removes it; a move on the other axis clears it; a move
that finds a stop adds the one it left. Two rules are this design's own:

- **It ends as soon as anything else moves the keyboard** (a press, Tab, a request, a field), so Up after a click goes
  up from the click, and coming back to where the last move landed does not bring it back.
- **A move past a scope's edge starts it again**, so a wrap is not undone by retracing a path the focus left.

A stop the history names that the frame no longer holds, that may no longer take the focus, or that is drawn on the
other side now (a list that sorted) clears it, and the search decides, as Flutter's does for a node that left the tree.

### Asked from code, applied after the write

`FocusInDirection` asks as `NextFocus` does: the move is decided once when asked, for its answer, and again after the
write that follows, for the move a realizer lands. A move asked while an earlier ask has not landed goes on from where
that one lands, with the history it would leave, so four arrows before one write move four stops.

## Risks / Trade-offs

- [A stop out of view is a candidate] → It is on both targets, so the two agree; the landing brings it into view, as a
  walk does (`FocusMove.Reveals`).
- [The web measures every stop of the scope for one arrow] → `getBoundingClientRect` reads a layout the write just
  settled; one read per stop per arrow, measured on the dashboard's Focus screen.
- [The manager's constructor widens] → No release has shipped the manager yet (#1897's declaration is unshipped), so
  the one-argument form goes with no break: every caller in the tree moves.

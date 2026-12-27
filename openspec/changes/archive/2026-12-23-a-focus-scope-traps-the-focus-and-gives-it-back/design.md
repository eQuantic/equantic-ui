## Prior art

**Flutter** (`widgets/focus_manager.dart`, `focus_scope.dart`, `routes.dart`, `navigator.dart`). A route holds a
`FocusScopeNode`. `ModalRoute.didPush` calls `setFirstFocus(scope)` on the navigator's enclosing scope, and only the
current route's scope is traversed (`skipTraversal = !route.isCurrent`). The control a route starts on is a child with
`autofocus: true`, which the scope honours only while it has no focused child (`_Autofocus.applyIfValid`), and there is
no `initialFocus` flag anywhere. With no autofocus, the scope itself has the focus and the first Tab enters it. A route
that leaves makes the one beneath current, whose scope gives the focus to the last of its focused children that can
still take it, and to itself when none can.

**Blazor** (`Web/FocusOnNavigate.cs`, `Web.JS/src/DomWrapper.ts`). `FocusOnNavigate` focuses a selector after a
navigation, and `ElementReference.FocusAsync` focuses one element. No scope, no trap and no return: a dialog's focus is
each component library's own JavaScript.

**.NET MAUI** (`ModalNavigationManager.cs` and its Android and Windows parts). A modal page is the platform's. The
Android part disables the focusability of what is behind and restores it, the Windows part says nothing about the focus,
and neither records or gives back a control, so what happens is each platform's.

**What we take and what we do differently.** Flutter's shape: the layer is a scope, the start is its `autofocus` child,
and one manager decides. Two answers differ on purpose, because WAI-ARIA's dialog pattern asks for them: with no
autofocus the first stop takes the focus, not the scope, and an opener that is gone gives its PLACE among the stops
(#1811), where Flutter falls back to an earlier focused child or to no control.

## Goals / Non-Goals

**Goals:** one decision for the focus into a layer, the record, the return and the opener that left, run by both
targets. The start of a layer said with `Focus`. No decision left in the browser's driver or on `PhotonHost`, and
`dom/focus-trap.ts` gone.

**Non-Goals:** the autofocus and the focus requests of text fields and of the code and sheet surfaces, which are #1900.
The routes' focus on a client navigation. An app's own trap around a subtree that is not an overlay.

## Decisions

### The manager is told every layer, and compares

`Attach(stops, layers)` takes the modal, open layers bottom to top, each a `ModalLayer(Scope, Position, OnScreen)`.
The modal scope is the last one on screen. A layer the manager did not know has opened, and one it knew that is not
handed over has closed. A layer in an arm the window hides is still open: it keeps its record and holds nothing (#1185).
Alternative: the realizers keep comparing and call `Opened` and `Closed`. Rejected: the comparison and its order (several
at once, one over another) is part of the decision, and it is what the two copies wrote twice.

### The opener is where the first report after a layer appears finds the focus

Both drivers already attach, then report where the focus is, then take the request. The record is made at that report,
when the position is outside the layer, with its place: how many stops Tab reaches beneath the layer come before it. A
realizer whose own field takes the focus on appearing (Photon's text fields until #1900) reports before it lets it.
Alternative: the manager's last known position at `Attach`. Rejected: a page with no `Focus` is not watched between
passes on purpose (every arrow in a sheet would pay a snapshot), so in the browser that position is stale.

### Into a layer

In order: the node under the layer an ask of the app names, the first `autofocus` node of the layer that may take the
focus, the scope's focused child, the first stop, and the layer's own position (Photon has none and clears the focus).
Nothing moves when the focus is inside already. The answer says that it enters a layer that has just opened, because the
browser lands on it in the next frame: a dialog opened by a key would otherwise have its first button pressed by the
same key, and a layer coming out of `visibility: hidden` refuses `focus()`. The driver asks again in that frame, and
leaves out a stop the browser refuses, as a Tab does. A focus that escapes behind the layer is brought back by the same
question.

A text field that asks for the keyboard as it appears takes it before the layer's own start is applied (Photon) or before
the frame in which it would land (the browser), and keeps it on both: an `autofocus` asks only while its scope has no
focus, which is asked again when it lands. A dialog that holds a field to type in and a safe action starts in the field.

A layer kept mounted while it is closed is `inert` in the browser, so its controls are no stops and its nodes are not
shown until it opens. Photon draws no closed layer. Its `autofocus` is therefore asked at each opening on both targets,
and a closed layer takes no `autofocus` of the page's.

### The return, and who wins

Of the layers that closed, the lowest whose opener is still a stop gives the focus back, and the lowest of all when none
is. It goes to the opener, or to the stop now at its place among those of the layer it stood in, or of the page. A place
counted among the stops of another layer is whichever control stands there, the destructive one as well as any, so when
the layer on top is not the opener's the focus goes into that layer, where it starts. A focus outside every closed
layer stays. The opener that got the focus back is watched until the focus moves: when it leaves in a later frame, its
place takes it. An ask of the app that lands wins over a layer's move in the same frame, and one that lands nowhere
leaves the layer's move standing.

A layer that takes the place of another in the same pass (the next step of a wizard), and one left open over a layer
that closed, take over the opener of the one that went: it stood beneath both. The opener is followed down through every
layer that closed until it stands in one still open or on the page. When several open in its place the
lowest takes it over, and the ones above it give the focus back into it. A layer opened again is a new layer, so
it does not start where it was left. With nothing to give back, a layer that opened with nothing focused, the focus goes
into the layer still open beneath, and nowhere when there is none.

The browser's stops are what Tab reaches, and an opener may be a control Tab does not reach (a cell of a roving grid), so
the manager says which openers it keeps and the driver adds them, as it adds the element that has the focus. What may be
added is the browser's to say, since it focuses elements whose markup does not tell (a scroller, a custom element that
delegates its focus): the driver leaves out a disabled control and one off screen, and asks again without the opener when
the browser refused it.

A control may lose the focus it can take while its layer is open: a Send disabled by its own press, the most common
opener there is. The manager keeps the chain and the place of the focused position a frame dropped, so the layer that
opens in that frame still records it, and Photon keeps the position's object while a layer gives the focus back to it.

### A layer that opens beneath another

`Autofocus` is asked once, as the position is shown, and nothing behind the modal scope takes the focus, so the ask of a
dialog that opens under another would be spent unheard. The layer keeps it, the first of its asks, until the focus has
been inside it while it was the one on top. A layer the focus has been in asks for nothing, as a scope with a focused
child asks for nothing.

### `Focus(autofocus: true)` in the place of `InitialFocus`

`Focus` stands around any child, and `Autofocus` is asked of the nearest scope, which in a layer is the layer's. A flag on
`Pressable` is a second way to say it that only a button has. `FocusMove` carries the opener a return was made for, which
is how Photon shows the ring as it showed when the layer opened. A `Dialog` drawn in the flow has no layer, so it asks
for nothing: its safe action would take the focus of the page that shows it.

### The overlay's lowering brings the driver

`lowerOverlay` moves out of `lowering/containers.ts`, which the core holds, into an owner of its own that imports the
driver. The pages that build an overlay preload it, and the core keeps the light reading of the markers. Markup no
lowering of ours wrote still asks for the driver when its first layer opens. Until it arrives, the light module keeps the
element that had the focus and hands it over, or gives it the focus back itself when the layer closes first.

## Risks / Trade-offs

- [The served runtime grows or moves between modules] → the budget's delta says the bytes, and the core is measured apart.
- [A page with an overlay and no `Focus` starts taking a snapshot per pass] → only while a layer is open or a returned
  opener is watched.
- [Two behaviours change on Photon and one in the browser] → each has a scenario in `modal-focus` that fails before.

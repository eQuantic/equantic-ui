# Design

## Prior art

**Flutter** names the node by its context, which a `GlobalKey` gives (`key.currentContext`), and `Scrollable.ensureVisible` walks from
there: every `Scrollable` around it moves, the innermost first, each asked for the offset that puts the object at `alignment`, a fraction
of the room from its start (0) to its end (1), and an outer one is asked for the part of the first object the inner one shows
(`scrollable.dart`). An `alignmentPolicy` other than the explicit one moves only when an edge is cut. `RenderObject.showOnScreen` is the
other half, what the framework calls for a field that takes the keyboard: the least move, and none when the object is whole
(`showInViewport`, `viewport.dart`). The offset leaves out what is pinned before the object (`maxScrollObstructionExtentBefore`). Both
jump unless the call gives a duration, and answer a `Future` when it is over.

**Blazor** has no call that scrolls. `ElementReference.FocusAsync(preventScroll)` moves the page as a side effect of the focus, and
anything else is the app's JavaScript. What it settles is the name: `@ref` hands the component a reference it keeps in a field.

**.NET MAUI** asks the view: `ScrollView.ScrollToAsync(element, ScrollToPosition, animated)`. The element is the object. The positions are
`MakeVisible`, `Start`, `Center` and `End`, and `MakeVisible` moves nothing when the element is whole. It moves that one `ScrollView`, and
throws for an element that is not in it.

What is taken: the object as the name, from all three. The walk through every scroller, from Flutter. The four positions and `animated`,
from MAUI.

## What names the node

**A `GlobalKey`.** It is the identity a component already keeps in a field and hands to any node (#797), and Flutter's answer to this
question. The method is the key's, as `RequestFocus` is the `FocusNode`'s: a handle a component holds is asked directly.

- **Not a `Bookmark`.** It is an address, a string the page's visitors see, and one per page. A component of a library that scrolled to
  its own part would need a name no other instance uses, and Photon has no address for it to be.
- **Not a `Key`.** It tells siblings apart, and two lists of one page have the same ones.
- **Not a controller on the `ScrollView`.** The page itself scrolls in the browser and is no node, and a strip inside a page is two
  scrollers for one ask.
- **Not a new node around the child**, as `Focus` is around what takes the focus. It would hold nothing: the key is on every node
  already, and a second handle that names a node would be the same concept twice.

## Where it lands

- **One alignment for each axis.** Flutter gives its one alignment to every scroller around the object, so a tab asked to the middle of
  its strip takes the page with it, until the strip is in the middle of the window. Here `vertical` and `horizontal` are two answers, and
  the one the call leaves out moves the least.
- **`Nearest` is the default.** The method's name promises a node in view, and one that is in view has nothing to be moved for.
  Flutter's default puts it at the start whatever it showed.
- **An enum and not a fraction.** The three places have names on every target, and a fraction between them is a number nobody reads.
- **Every view around the node moves, the innermost first**, and each one finds the node where the ones inside it left it. The outer ones
  are asked for the part the inner one shows, since a node taller than its own view is not taller there.
- **What is pinned covers nothing of it.** The room starts after the headers pinned over the node: the ones before it whose section it is
  in, each covering its offset plus what it keeps of its extent once it has collapsed. The bar that floats over the window counts for the
  outermost view that moves down, which is the page's own scroller or a `ScrollView` that fills the window as an app shell's does. A side
  bar pinned in the same row as the node stands before it in its section and over none of its columns, so it covers nothing
  (`ScrollReveal.StandsOver`, which the room above a bookmark asks too).
- **A view moves only the way a person can scroll it.** One that cuts its content across keeps it cut, since nobody could scroll it back.
- **A table is a view like the others.** It scrolls a grid through its own model (`ITableScrollModel`), so the walk asks the model where it
  stands (`Offset`), how far it goes (`Reach`) and to go there (`GoTo`), on both targets. Its pinned rows and columns are what is pinned
  over a cell, and a cell of one of them moves its table on the other axis alone.
- **A node in a pinned header moves until the header is pinned.** From there on the header stands at its line however far the view goes,
  until the end of its section takes it along, and the node with it (`ScrollReveal.HeaderTop`, `UntilPinned`). What stands in a header that
  floats is fixed to the window, so no view under the header moves for it: only the views inside the header do.
- **Everything is compared in the view's own space.** A view drawn at another scale scrolls by its own points, so the box on screen, and
  the end of the floating bar, are taken into its space first.
- **The room ends above the on-screen keyboard.** Photon lays the page out above it. A browser leaves the page's box as it was and moves
  the visual viewport, so the page's room is cut to the part of the window the keyboard leaves, while the page is not zoomed.
- **A node larger than the room**: `Start` shows its start and `End` its end. `Nearest` moves only while there is room left empty.
- **Start is the reading start**, so it is the right edge of a strip in an Arabic page.

`ScrollReveal`, a type of the vocabulary written once and run by both targets, answers the distance for one view on one axis: from the
node's edges, the room's, and the alignment. The realizers measure, move, and carry the node's box out to the next view.

- **Not the browser's `scrollIntoView`.** It takes one `scroll-margin` for every scroller it moves, so the page's header would be left as
  room inside a panel too, and a header pinned inside the panel would cover the node. It is what a `Bookmark` still uses, where the
  move is the browser's own.

## When

- **After the next write**, as a `FocusNode`'s ask (#1897). A handler changes the state and asks, in either order, and the node of the new
  state is what it means. With no render on its way there is nothing to wait for, and it goes in the turn that asked.
- **The asks of one turn are worked out together.** Each starts from where the ones before it leave the views, on paper, and each view sets
  off once, at the end. Sent one by one, the second would measure a page the first has only begun to move, and end its glide: a form that
  asks for its step and then for the tab of the step's header would show the tab and never the step.
- **A later ask ends the glide of an earlier one**, though its node is in view: left to glide, the view would carry it away.
- **An ask made before the node is in the tree waits for it.** The handler that adds a step asks for a node that no frame has shown.
- **The later of two asks of one key stands.** Asks of different keys are all answered, in the order they were made. A page can hold more
  than one tree, and each keeps its own asks, so an ask carries its place among all of them (`RevealRequest.Order`).
- **A key two trees hold is told to both**, and the first that writes answers. One that lets the key go leaves it with the other.
- **It follows the focus.** A dialog that closes in the same write gives the focus back first, and a field that takes the keyboard shows its
  caret: the ask comes last, so the call decides where the page stands.
- **A key at several places** in the browser, where a page is served with every arm of its layout, is shown at the one that is on screen.
- **Nothing on the server.** An ask made while it renders is dropped with the request's tree.

## The motion

- The browser glides with its own (`behavior: 'smooth'`), which the wheel and the finger interrupt. The runtime reads
  the person's setting and asks for a jump under it, rather than leave that to each browser.
- **A correction does not end it.** A box above the offset that changes its size moves the view (`OffsetCorrection`), and any move of a
  view ends the browser's own glide: the page stopped short of the node. The runtime sends that glide on, to where the node is by then,
  as Photon's clock already did. It lets go of it once the view arrived, or a person or the app took it elsewhere (`glide.ts`). Flutter's
  goes on too, to the offset it was sent to, so there the node is missed by what grew.
- Photon glides as its wheel does, on the same clock (`ScrollClock`), which jumps under Reduce Motion already. The notches of a wheel add
  up to one target, and an ask's target is not one of them: the first notch after it takes the view where it stands, as in the browser.
  A table's own scroll follows the same rule on both targets.
- **It answers nothing.** Flutter and MAUI hand back a task that ends with the motion. What an app does after an ask does not wait for it:
  focus goes by its own ask, and the state is set. A task can be added the day something needs the end.

## What stays

`ScrollView.Request` and `TableScrollRequest` stay the way a component moves a view it owns to an offset or a cell it has not built. A row
a windowed list has not built has no node, so its key shows nothing until it does.

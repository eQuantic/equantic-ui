# Design

## Prior art

Read in each project's source. Only the ideas are taken, never their code.

### Flutter

- `RawAutocomplete` draws its options with `OverlayPortal.overlayChildLayoutBuilder` (`autocomplete.dart`,
  `_buildOptionsView`): the options are built where the field stands in the tree, laid out and painted in the nearest
  `Overlay`, and the builder runs **during layout**, with the field's size, the transform that takes the field to the
  overlay, and the overlay's size (`OverlayChildLayoutInfo`, `overlay.dart`).
- It takes the overlay's rectangle back into the **field's** coordinates, less what the system covers
  (`MediaQuery.paddingOf`, `viewInsetsOf`), and reads the room above and below from there. `mostSpace` opens on the larger
  side, and the options are never given less than `kMinInteractiveDimension` of height.
- A field that nothing shows (a transform with no determinant) draws no options. The selection's handles and toolbar show
  only while the end they belong to is in the viewport (`selectionStartInViewport`, `text_selection.dart`).
- The arrow keys belong to the options only while they show (`_AutocompleteCallbackAction.isEnabledCallback`).

The first frame is right, because the room is known inside layout. The cost is the app's: the list's height is whatever
constraint it was given, so rows are cut and never counted.

### VS Code

- A content widget with `allowEditorOverflow` is a child of `overflowingContentWidgets`, outside the editor's clip, and is
  measured against the window (`contentWidgets.ts`, `_layoutBoxInPage`): above when it fits above, below when it fits below,
  and its first preference when it fits on neither. The suggest list, the hover and the parameter hints all set it.
- The suggest list caps its height to the room on each side and turns to the larger one (`suggestWidget.ts`, `_layout`).
- A widget whose line is not rendered is hidden (`offViewport`) and stays open.
- An element around the editor with a clip or a transform still cuts it. `fixedOverflowWidgets` is the app's way out, a
  setting a person finds after meeting the defect. Its keys follow whether the widget is open, not whether it is drawn.

### Blazor

There is no overlay. QuickGrid's column options are an absolutely placed `div`, moved sideways by a script after the render
so that it stays over the grid, since what is past the grid's sides may be off the screen or cut by a scroller around it
(`checkColumnOptionsPosition`, `QuickGrid.razor.js`), and then scrolled into view. The page moves under the person.

### .NET MAUI

`SearchHandler`, its field with suggestions, hands them to each platform: `AppCompatAutoCompleteTextView`'s own drop-down
window on Android (`ShellSearchView.cs`), a table over the page on iOS (`ShellSearchResultsRenderer`). Nothing of the page
cuts them, and an app that draws its own list gets none of it.

### What this does

It takes Flutter's order: built in place, drawn on top, measured in the field's own coordinates. It takes VS Code's rule
that a note leaves with its line. It does better than both on two points: the list counts the rows its room has, so no row
is ever cut and PageDown steps by what shows, and a key belongs to a note only while the note is drawn. No setting asks for
any of it.

## Decisions

### The surface says how much room it has, in its own coordinates

`CodeSurface` and `SheetSurface` gain `OnRoomChanged`, told a `SurfaceRoom` of two rectangles in the surface's coordinates,
the ones the model's rectangles are in:

- `Window`: the window around the surface, less the inset an anchored panel keeps from its edges
  (`Anchored.ViewportInset`), so a menu and a list keep the same distance.
- `Shown`: the part of the surface that is in sight, inside every scroller and every box that clips around it.

It is how a component already hears what only layout knows (`ScrollView.OnViewportChanged`), and it keeps the placement in
one place, `CodeOffers`, written once. The on-screen keyboard needs nothing of its own on Photon, where the window a tree is
laid out in ends above it.

A surface with no room told yet (a page the server wrote, the first build) is placed in the editor's own view, as today, and
refuses nothing.

Rejected:

- **Letting an uncapped editor grow while a note shows.** It moves what is under the editor on every keystroke that opens or
  closes a list.
- **An `Anchored` around each note.** Its rule turns a panel and cuts it to its room, and then scrolls it. The list has to
  know its room before it is built: how many rows, how many lines of documentation, on which side the documentation goes.
- **A builder the realizer calls with the room**, which is what `overlayChildLayoutBuilder` and our `LayoutBuilder` are. The
  room would be exact in the first frame on Photon. But what it answers is more than a drawing: the door names the list and
  points at its highlighted row (`aria-activedescendant`), Photon's semantics announce the rows after the field, and the
  engine pages by the rows that fit. All of them are read before or outside the layer's layout. The report reaches them all,
  and the next decision takes away what it costs.

### The room is known before a note opens

A report arrives after the build it is for, which would draw a list on the wrong side for one frame.

- **On Photon** the surface is told in every frame that draws it, whether or not something shows, so a note that opens is
  built for the room of the frame before. The component keeps the number and asks for no build while nothing shows, as it
  does with how far the code has slid. What it costs is one comparison a frame.
- **On the web** the surface is measured once the pass is written. A change asks for a build, which runs at the end of the
  same task (`render-scheduler.ts`), before the browser paints. So the frame a person sees is right even for the first note
  of an editor.

While something shows, both targets go on telling: a page that scrolls under an open list changes the room and nothing else.
The web measures in every frame then. While nothing shows it measures after a scroll and after a resize, once a frame: a
list whose line left the view shows nothing, and only the scroll that brings the line back can say so. A room told while
nothing is offered asks for no build.

### A press is read in the size the surface is laid out at

A surface drawn scaled is told its room in its own size, and in a browser it read the pointer in the screen's: the press on
the word a note explains fell on another line, and no card opened in an editor drawn at half its size (#2924). The two
surfaces take a point through the one function every model of the runtime does (`pointIn`, `dom/point-in.ts`), which now
divides by the scale `scaleOf` reads, as the room and the notes do. A table's viewport and a context menu's target take it
too, so the sheet's cells and scrollbars, a finger's pan of any table, the cell a focus brings in and the place a menu opens
at are read in the same size. What a pan leaves to the page is given back in the screen's, which is what the page moves by.
Photon takes the point back through the whole transform since #658. A turned surface stays Photon's alone: a browser's box
does not say the angle.

### The list and the notes are drawn in the window's layer, and stay where they are in the tree

- **Photon** lays them out as it does today, children of the surface at their own places, and emits them in the overlay pass
  and not in the surface's own walk: with no clip, over the page, under a layer opened later. An editor inside a dialog
  queues them while the dialog's layer is walked, so they stand over the dialog. The semantics walk does not change, and a
  reader still finds the options after the field. A note outside the editor can now stand over a field, a link or another
  editor of the page, so its box is recorded as an anchored panel's is, in one list for both (`PanelLayer`), and a press or a
  pointer there is the note's. While a phone's keyboard lifts the page, the window the room is read from starts where the
  lift ends, so what is placed in it is in sight.
- **The web** raises the wrappers with `raisePanel` (#2806, #3060), at the place of the window the surface's box and the
  note's origin give, as strongly as what holds the surface is drawn. The order over the page is the document's, so a dialog
  opened over the editor stays over a note that comes back with its line. They stay in the document where they are, so `aria-controls`, `aria-activedescendant`, the listeners that keep
  the pointer and the live regions hold. The loop that follows an open panel follows them too. In a browser with no top layer
  they stay in the surface, placed in the editor's own view, as today.

A transform around the editor reaches them on Photon: they are drawn at the exact place the surface was, scaled and turned
with the code they explain, as they were before, and the room is taken back through that transform, so a list at half the
size still ends inside the window. The web takes the scale of the surface's box on the page, and turns nothing.

### A note leaves with its line

`CodeOffers` draws nothing for a line outside `Shown`. One rule covers the editor's own scrolling and that of whatever is
around the editor. The session stays open, so the note is back when the line is. Sideways a note does not leave: its left
edge is kept inside the editor's view first and inside the window after, so it stays beside the code it belongs to. Code
slid until the word is past the view's right leaves the note ending at that edge, and never over what stands beside the
editor. An editor that a scroller around it moves out of sight sideways is out of sight whole, and its notes with it.

### A key belongs to what is drawn

The list and the panel each hold whether they are drawn, which `CodeOffers` tells them as it places them, and the commands
that belong to them ask it. Until told otherwise they count as drawn, so the engine alone behaves as it does.

The panel is drawn whole or not at all: one that fits on neither side of its line is not drawn, and ↑ and ↓ are the caret's.
The list always has a row to show while its line is in sight. The card is the exception, on purpose: one taller than both
sides is drawn on the larger, cut at the window's inset. It takes one key, Escape, and a person who sees a card has to be
able to close it.

## Limits

- The formula bar keeps its two `Anchored` panels, whose placement #2806 settles.
- The light bulb, the rename's field, the go-to field and the find bar are drawn over the editor's view and stay inside it.
- On a phone's browser the on-screen keyboard shrinks the visual viewport and not the window, and the room reads the window,
  as an anchored panel's does (#2806).
- An editor in a page the server wrote shows no note until the runtime runs, as today.
- On Photon a wheel over a list or a note, and a `Listener` or a `ContextTarget` around the editor, hear nothing of the
  pointer there, as over an anchored panel: what is under it is covered.

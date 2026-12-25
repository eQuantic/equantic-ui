## Prior art

Read in each project's source, as `docs/PRIOR-ART.md` lists them for overlays. Only the ideas are taken, never their code.

### Flutter

- `MenuAnchor` lays its menu out with `_MenuLayout`, a delegate that knows the anchor's rectangle and the overlay's size
  (`menu_anchor.dart`). A menu that would pass the bottom goes over its anchor when it fits there, and stands against
  the edge, over the anchor, when it fits on neither side. The menu keeps a padding of 8 from the edges.
- The panel is a `SingleChildScrollView` inside its own `Material`, bounded by the overlay's constraints, so the surface
  keeps its shape and what it holds scrolls.
- `DropdownMenu` scrolls its highlighted entry into view after the frame that highlighted it (`scrollToHighlight`,
  `dropdown_menu.dart`), since the keyboard stays in the field.

- `OverlayPortal`, under both and under `RawTooltip`, builds its child where the anchor stands, so themes and inherited
  values reach it, and lays it out and paints it in the nearest `Overlay`, above everything of the route. What a reader
  hears of it stays under the portal. The last one shown paints on top (`overlay.dart`).
- A root menu closes when an ancestor scrolls or the view changes size (`_handleScroll`, `raw_menu_anchor.dart`).

The choice is made in the layout phase, so the first frame a menu shows in is already right. The cost is on the app's
side: a menu that fits on neither side covers the field it was opened from, and a person who is typing no longer sees
what they type.

### Blazor

Blazor has no panel of its own. QuickGrid's column options are a `div` the component's script moves after it renders
(`checkColumnOptionsPosition` in `QuickGrid.razor.js`): it measures the box, moves it with `translateX` to keep it inside
the grid, and asks the browser to scroll it into view. It has no rule for the height, so the page moves instead. It is
`position: absolute` inside the header's cell, so a scroller around the grid cuts it: this issue's defect.

### .NET MAUI

`Picker` hands the list to each platform: an alert dialog on Android, a `ComboBox` on Windows and a `UIPickerView` in an
alert controller on iOS (`PickerHandler`). Each places its own, so three platforms give three behaviours, and an app that
draws its own list gets none of them. A menu is the platform's flyout, which nothing of the page cuts.

### What this does

It takes Flutter's order, the named side, then the other, and its scrolling inside the panel's own surface. It differs
in the last case: a panel that fits on neither side is cut to the side with more room, and the anchor stays in sight. It
stands over its anchor only where the anchor takes more of the window than that side leaves, since the cut would press it
into a strip. As in QuickGrid, the browser measures after the write. Unlike it, the page never moves.

It takes `OverlayPortal` whole: built in place, drawn on top, read in place. The browser has that, its top layer. It
differs in the scroll: Flutter closes the menu, and here the panel follows its anchor, as it did, and is still open when
the anchor comes back.

## Decisions

### One rule, two realizers

`PanelPlacement` is arithmetic over boxes: `Across`, `Edges` and `Down`. It stands in the vocabulary, in a folder the
runtime transpiles, so the browser runs its twin and Photon runs the C# itself. What each realizer does alone is what it
alone can: read the boxes, move the panel, and scroll what it holds. A copy in TypeScript, which `anchor-inset.ts` was,
could drift from it with nothing failing.

Anchor positioning in CSS (`position-try-fallbacks`) was considered. It flips a panel, but it does not cut one to the
room it has at a point of its anchor, Photon would still need the rule in C#, and the two would then be two rules.

### The panel is drawn in the browser's top layer, and stays where it is in the document

`popover="manual"` and `showPopover()` draw an element over the whole page and outside every box around it. It is the same
element at the same place of the document, so its listeners, its styles, its place in the order of Tab, what a reader hears
around it and the rules that find a panel by its host are what they were. Measured in Chromium and in Firefox before the
choice: showing one moves no focus, and `manual` leaves Escape and a press outside to the SDK, which already tells the app.

Rejected: moving the panel's element to the end of the page, which is a portal by hand. The reconciler finds an element by
its place, a hint is revealed by a rule on its host, and Tab would go to the panel after the whole page. Rejected too:
`position: fixed`, which #2681 used for a table's cell. A transform, a blur or a filter around a fixed box places it and cuts
it, and a raised box that comes later is over it.

What a browser's own sheet gives a popover, a frame, a fill and the middle of the window, is taken back by one rule at no
weight, so every class the panel has still says what it said.

The top layer takes an element on top alone, and the order in it is the order things were shown in. The order the page wants is
the tree's: its own panels, then each open dialog with what is in it, the later one on top. It is what the page has with no
panel open, how Photon draws two dialogs, and what the keyboard follows: the last dialog of the tree holds the focus and hears Escape
first. So the order is worked out anew from the document whenever something opens, closes or is written again, and what is out
of its place is shown again, from the lowest of them up. A dialog or a toast stands in the page while nothing open is under
it, as it did.

Rejected: raising each thing as it opens, which is what this was first. The runtime does not see things open, it sees elements
arrive, and a keyless element is written again in place: a row above an open popover gave it another element, which was raised over
the dialog the popover had opened, with the scrim that took every press meant for the dialog. A message and a dialog that opened in
one render, a scrim that came and went and an arm of an `AdaptiveNode` were the same defect. Every one of them had a rule of its own
to write, and the tree says all of them.

What the tree does not say is kept: among the panels and the toasts of the page, or of one dialog, the last one opened is on
top. A panel that leaves with its anchor keeps its place among them. A toast is known by what it announces, since the next
one takes its element, and a layer that is no layer any more is let go of before anything is raised or placed.

Shown again, an element keeps the focus, its scroll and its animations, measured in Chromium and in Firefox: it is hidden and shown
before the browser lays anything out, and laid out by a rule of ours in between.

An element of the top layer takes no opacity from the boxes around it, so a panel is drawn in each frame as strongly as the layer
or the panel around it is. The strength is read and not the clock, so it holds for a dialog on its way out and for an `Overlay`
that fades by its own `Motion`. It is written as a `filter`, since a panel that glides and a hint move `opacity` themselves.

In the pass that opens what glides, everything in it is hidden still, a message that is always open included. A panel is closed
only when nothing that hides it is on its way to be shown, which the transition of `visibility` says. Any other animation says
nothing: a loop runs in a closed layer too.

The scrim that takes the press outside is raised under its panel, since a box that clips would cut it as well. One that is
painted stays in the page: it dims the page and not its own anchor, and raised it would cover it. A carried copy and the dev
loop's error card are kept over every panel.

### It is placed in the page's coordinates, and looked at in every frame

The place is written inline: `left` and `top` of the page for an anchor that scrolls with it, so the browser moves both in
the same frame, and of the window for one that is pinned. What was written is put back before the panel is measured again,
and only where the value still reads as it was written, so a value a render wrote since is kept.

While a panel is open its anchor's box and its own size are read in every frame. A scroll moves the anchor, and so do an
image that arrives above it and a font, with no pass and no event that says so. Nothing is written while it stands, a render
of the page included: to place a panel again is to measure it uncut, and a list uncut for a moment loses the wheel that is
moving it, in Firefox. The read is of the open panels that hold something, and stops when the last one closes. One that is
open and empty, as a field's message is until there is one, is looked at by a `ResizeObserver` alone.

A panel leaves with its anchor: while a scroller around it, or a table's view, shows no part of the anchor, the panel is put
back in the page, where that scroller has it. It stays open, and it is raised again as the anchor comes back.

### A closed panel takes no room

A hint is in the page at rest, hidden, and a hidden box still counts in what a scroller around it scrolls. On `main` a list
ended in the height of its last row's hint. With the hint raised as it shows, the scroller loses that height at that moment,
moves back and takes the control away from the pointer, which hides the hint. So a hint at rest is scaled to nothing, and a
panel that glides is while it is closed. `display: none` was not taken: an element that is laid out nowhere starts its
transitions over, and the hint would not fade.

### The cut is at the box that draws the panel

Cut at the panel's own element, a menu's border and corners would scroll away with its rows. Both realizers go from the
panel down through what is alone and its own size to the first element that draws, and cut there. A panel with no such box
is cut whole.

### An open list follows the keyboard, not the pointer

The keyboard stays in the anchor and names its option (`aria-activedescendant`, `Anchored.ActiveIndex`), so no browser
scrolls to it. The option is brought into view when it is another one than the list last showed. A person who scrolls the
list with the wheel is therefore not taken back by the next render.

### Nothing is asked of the box that cuts

#2681 looked for the box that would cut a panel and fixed the panel to the window when there was one. Every open panel is
raised now, so nothing looks for one, and that rule and its measures are gone. What is still asked of the boxes around the
anchor is whether they show it.

### A panel is measured out of the page

Raised, a panel is `position: fixed` until it is placed. Hung from its anchor in the page's coordinates it could end past the foot
of a page no taller than the window, which gave the window a scrollbar for as long as it was measured, and the anchor was read with
that much less room.

### A carried copy holds the panels as they were made

The copy of a carried item is a clone, so the open panels in it brought the place they had in the window, and read it against the
copy. What placed them is taken off the clone's, which hang from their own anchors, and no pass places them.

## Limits

- A phone's on-screen keyboard shrinks the visual viewport and not the window, and the rule reads the window.
- A panel that turned to its other side keeps the open and close glide of the side its placement names.
- Two panels hung from the same field, a formula's hint and its list, are placed on their own and may overlap at the foot
  of a short window.
- Until the runtime runs, a panel the server wrote open stands where its placement puts it, no taller than the window.
- A panel wider than it may be, 420 for a popover, scrolls across at its own element, which cuts its box's shadow there.
- A cut list whose rows get narrower while it is open keeps the width it opened with, where a scrollbar takes room.
- An ancestor's scale and opacity do not reach an open panel on the web, as on Photon, where it is a layer of the window: it
  is drawn at its own size, and is as wide as its anchor is drawn where it asks to match it.
- A page that sets the CSS `zoom` property on its root has its open panels beside their anchors, since the browser reads boxes
  zoomed and lengths unzoomed. Nothing in the SDK writes it, and the zoom of the browser itself changes nothing.
- In a browser with no `showPopover` the panel stays in the page, inside the window's start and end edges, and what cuts its
  anchor cuts it. Chrome has it since 114, Safari since 17 and Firefox since 125, where the theme's `light-dark()` already
  asks for 123, 17.5 and 120.

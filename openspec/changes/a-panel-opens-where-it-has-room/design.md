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

The choice is made in the layout phase, so the first frame a menu shows in is already right. The cost is on the app's
side: a menu that fits on neither side covers the field it was opened from, and a person who is typing no longer sees
what they type.

### Blazor

Blazor has no panel of its own. QuickGrid's column options are a `div` the component's script moves after it renders
(`checkColumnOptionsPosition` in `QuickGrid.razor.js`): it measures the box, moves it with `translateX` to keep it inside
the grid, and asks the browser to scroll it into view. It has no rule for the height, so the page moves instead.

### .NET MAUI

`Picker` hands the list to each platform: an alert dialog on Android, a `ComboBox` on Windows and a `UIPickerView` in an
alert controller on iOS (`PickerHandler`). Each places its own, so three platforms give three behaviours, and an app that
draws its own list gets none of them.

### What this does

It takes Flutter's order, the named side, then the other, and its scrolling inside the panel's own surface. It differs
in the last case: a panel that fits on neither side is cut to the side with more room, and the anchor stays in sight. It
stands over its anchor only where the anchor takes more of the window than that side leaves, since the cut would press it
into a strip. As in QuickGrid, the browser measures after the write. Unlike it, the page never moves.

## Decisions

### One rule, two realizers

`PanelPlacement` is arithmetic over boxes: `Across`, `Edges` and `Down`. It stands in the vocabulary, in a folder the
runtime transpiles, so the browser runs its twin and Photon runs the C# itself. What each realizer does alone is what it
alone can: read the boxes, move the panel, and scroll what it holds. A copy in TypeScript, which `anchor-inset.ts` was,
could drift from it with nothing failing.

Anchor positioning in CSS (`position-try-fallbacks`) was considered. It flips a panel, but it does not cut one to the
room it has at a point of its anchor, Photon would still need the rule in C#, and the two would then be two rules.

### The browser writes inline, and takes it back

The panel is an absolute box in its anchor's host, and CSS puts it where its placement names. After each pass is written
the runtime measures the panels the page holds open, and moves one with `translate`, a property beside the `transform` a
centred placement and an open or close glide use. What it wrote is put back before the panel is measured again, and only
where the value still reads as it was written, so a value a render wrote since is kept.

### The cut is at the box that draws the panel

Cut at the panel's own element, a menu's border and corners would scroll away with its rows. Both realizers go from the
panel down through what is alone and its own size to the first element that draws, and cut there. A panel with no such box
is cut whole.

### An open list follows the keyboard, not the pointer

The keyboard stays in the anchor and names its option (`aria-activedescendant`, `Anchored.ActiveIndex`), so no browser
scrolls to it. The option is brought into view when it is another one than the list last showed. A person who scrolls the
list with the wheel is therefore not taken back by the next render.

### A panel in a box that cuts it leaves the box in the same pass

#2681 takes a panel out of a box that only cuts, a table's cell, and fixes it to the window. The two moves are one
placing: the side and the height are settled first, from where the placement puts the panel, and the panel is then fixed
where that left it when a box would cut it there. What fixes it is written as the rest is, so the next placing puts it
back before it measures. A panel out of its box no longer moves with its anchor, so it is placed again on each scroll that
moves the anchor, by the listener that already followed the open ones.

## Limits

- A phone's on-screen keyboard shrinks the visual viewport and not the window, and the rule reads the window.
- A panel that turned to its other side keeps the open and close glide of the side its placement names.
- Two panels hung from the same field, a formula's hint and its list, are placed on their own and may overlap at the foot
  of a short window.
- Until the runtime runs, a panel the server wrote open stands where its placement puts it, no taller than the window.

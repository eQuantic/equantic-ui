# Design

## Context

`pointer-events: none` is inherited, and that is what makes both halves one question. An element that draws nothing must not be hit,
and all it holds must still be: so whatever gives the pointer up needs everything drawn in it to take it back, by name.

## Decisions

### What draws takes the pointer, in the theme's sheet

The words of every role have a class that names the role, `eq-type-…`, and the rest of what draws has one now, `eq-ink`: an icon, a
drawing, a picture, a canvas nothing listens to, a spinner and a camera's preview. One rule gives the pointer to both. A box that
paints has had it from `.eq-box` already, and a control, a field, a scroll view and an opaque listener write it for themselves.

Each of them could have said it in an atomic class of its own, which is a class more on every text of every page. One rule in the
theme's sheet is written once a page, or once an app that links the sheet.

### In a control they are the control's

A press on a button's label is the button's, and the browser gives it to the button since the label is in it, past the button's edge
too. So words and pictures take the pointer in a control as anywhere else. What they do not take is what a control has given up: one
that is off inside another takes no press, and its label inherits that, so the press goes to the card around. A layer the page is used
through (`eq-overlay-passthrough`), a toast's, has given it up too, and its words inherit, but for those of a control in it.

The first version had every word of a control inherit. In a layer of a stack inside the control that is the layer's `none`: a word past
the control's edge ran what is behind it, and one over a button in a card ran that button.

### What is in the page's way says so

`.eq-overlay` takes the pointer by itself. It is as wide as the window whatever it holds, and in a layer, or in a row that paints
nothing, it had given up what a modal layer is for. A `Pinned` header's scrolled look adds the pointer when it paints a fill, a border
or a shadow, in the variant that paints it, so the page is in reach under the header until then. The panel of an `Anchored` takes it
over all of it by the sheet's rule, where it took it before only as long as what holds its anchor did: between its words a press is
the panel's, which leaves the keyboard in the field behind it, and its scrollbar is held.

### What is around what draws

Three things had been answered by the element around a picture or a row, which was what the pointer met. Now it meets what is drawn.

- A mouse that presses a picture and moves starts the browser's own drag of it, which cancels the pointer. A gesture of the SDK holds
  that off while it follows a press (#2757), and a raw listener followed one with nothing to hold it. An opaque listener does now, and
  so does one that holds the pointer. One that defers or lets the pointer through does not: it only overhears, and an app may stand one
  around its whole page, whose links and pictures are the browser's to drag. Writing `draggable="false"` on every picture would have
  taken that from a page with no listener at all.
- A drawing takes the pointer over its box, and its paths inherit it, so a stroke drawn over a region of a map took the region's
  press. The paths of a drawing with input shapes are no target, but for those shapes, which is what Photon hits.
- The host of a hint takes the pointer over its box. Flutter's `Tooltip` is an opaque `Listener` around its child for the same reason: a
  row it is about paints nothing between an icon and a word, and the hint closed on the way across. A host that is stretched takes the
  press across its width with it, as a `Hoverable` does (#3004).

### What is only pixels is inert

Two things are drawn and are not there to press: the copy that follows the pointer while an item is carried, and a layer that is
leaving, with the listeners it had already gone. Each said `pointer-events: none`, which its words no longer inherit, and `inert` says it
for all it holds. A dialog's card, which paints, had been in the way of the page for as long as it faded. The leaving layer is
`aria-hidden` too, as the copy is: a browser leaves what is inert out of its accessibility tree, and what reads roles off the markup,
an app's own tests among them, goes by that attribute alone.

### The layer's element gives it up, except while it is pressed

`.eq-layer` is on both elements a stack writes, the cell and the anchor of a `Positioned`. It replaces the walk that looked for a
bare box under every transparent wrapper (`LayerCore`, forty node kinds on each side, held together by a test): every layer gives the
pointer up now, so there is nothing to look for.

A selection is why it is not always so. Once a selection has begun in a layer's words, the browser extends it to the element under the
mouse, and past the end of the words that is now what lies behind: the selection jumped there. While something in the layer is pressed
the layer takes the pointer (`:active`), so the selection goes on in it, as before. A link that has an address and an `img` are left
out of that. No selection begins on one, since the browser drags it, and Firefox keeps what it dragged `:active` after the button is
up: the layer went on taking the pointer, and swallowed the next press beside it. An icon, a drawing and a canvas are not left out: the
browser drags none of them, and a selection does begin there.

What is left of it is words that are already selected and are then dragged out of a layer, in Firefox alone: the layer stays `:active`,
and the next press beside it is its own. No selector tells that drag from a selection.

### Alternatives

- **`pointer-events: none` on the layer alone** loses the words: the layer's text gave every press to what is behind, and could not be
  selected. This is what #2865 warned of.
- **Every box that paints nothing giving the pointer up**, the one that holds something too, is the rest of Flutter's answer. It is not
  this change: a box can paint in a state, on hover or once its header collapses, and each of those has to say so first (#3004).
- **Asking the app**, as MAUI does, puts a target's word into the vocabulary for something the SDK knows.

## What it costs

Six rules and two declarations in the theme's sheet, and a class on each layer, icon, picture and canvas: 730 bytes on most pages of the sample, 1.5%
of one at most, and 250 bytes at most compressed. The walk it replaces was longer than all of it, so the served runtime is 40 bytes
smaller.

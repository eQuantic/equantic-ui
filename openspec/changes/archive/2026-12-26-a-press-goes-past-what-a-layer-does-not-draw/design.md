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

A press on a button's label is the button's, and the browser gives it to the button since the label is in it. A disabled button takes
none, and its label with it: the press goes to the card around. So inside a control words and pictures inherit, and so they do in a
layer the page is used through (`eq-overlay-passthrough`), a toast's, which stays out of the page's way unless something in it
answers.

### The layer's element gives it up, except while it is pressed

`.eq-layer` is on both elements a stack writes, the cell and the anchor of a `Positioned`. It replaces the walk that looked for a
bare box under every transparent wrapper (`LayerCore`, forty node kinds on each side, held together by a test): every layer gives the
pointer up now, so there is nothing to look for.

A selection is why it is not always so. Once a selection has begun in a layer's words, the browser extends it to the element under the
mouse, and past the end of the words that is now what lies behind: the selection jumped there. While something in the layer is pressed
the layer takes the pointer (`:active`), so the selection goes on in it, as before.

### Alternatives

- **`pointer-events: none` on the layer alone** loses the words: the layer's text gave every press to what is behind, and could not be
  selected. This is what #2865 warned of.
- **Asking the app**, as MAUI does, puts a target's word into the vocabulary for something the SDK knows.

## What it costs

Four rules in the theme's sheet and a class on each layer, icon, picture and canvas: 474 bytes on most pages of the sample, 1.3%
of one at most, and 179 bytes at most compressed. The walk it replaces was longer than all of it, so the served runtime is 116
bytes smaller.

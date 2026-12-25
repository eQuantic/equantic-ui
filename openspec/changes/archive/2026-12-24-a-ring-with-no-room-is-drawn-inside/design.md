# Design

## Prior art

- **Flutter** draws a ring around a Cupertino control with `CupertinoFocusHalo`, a border painted over its child
  (`DecorationPosition.foreground`), and does nothing about a clip around it. Material's controls tint themselves and draw
  no ring. Painting over the child is the answer taken here for a ring inside.
- **WinUI** draws its focus visual outside, and `FocusVisualMargin` moves it, inside with a negative value: the app says
  so, control by control.
- **CSS** has the same limit for its own outline. MDN's page on `outline-offset` warns that one drawn outside is cut by an
  ancestor that clips or scrolls.
- **Blazor** and **MAUI** leave the ring to the platform.

None of them moves the ring by itself. An app here does not know which box clips its control, since a card of the catalog
does and a page of a strip does, so the SDK measures.

## Decisions

### Cut on two opposite sides

A ring outside is worth drawing while it goes around some of the control. One that a clip cuts at the left still shows
three sides, and two sides that meet in a corner show the other two. With two opposite sides cut, what is left is two
lines with nothing to say what is between them, or nothing at all.

*Considered:* a ring inside as soon as any side is cut. A list's first row and the last would have changed their ring from
the ones between them, and a ring inside a text covers its first letter, which is what a control at the edge of a column
often is.

A side counts as cut with less than the ring's 4dp, less half a unit that layout rounds.

### What scrolls is no edge

An edge a scroll view's content moves under is no edge of that content, so on the axis it scrolls a scroll view cuts
nothing: a row half scrolled out keeps the ring it had, and no ring flips while a list moves. Neither does what stands
around it, a card or the window the list fills, whose edges the content passes in the same move. Across it, and on an axis
its content fits, it is a clip like another. That is what gives a row of a list, from one side to the other, its ring.

### Inside, the focus colour is on the edge

The ring outside is 2dp of Surface, then 2dp of the focus colour. Inside it is the other way around: the focus colour is
on the control's edge and Surface parts it from what the control holds. It is drawn over the content, because a picture or
a layer placed in the control covers anything under it. The corner is the rounder of the control's and the clip's, at the
distance one stands from the other, and what is drawn is on the part of the control the clips leave.

### On the web the runtime measures, and the stylesheet draws

CSS has no question for "what clips me", so the focus of a control reads the boxes around it, in `focusin`, and marks the
control. The page hears of the focus last, since a table brings a cell in view as it hears of it, and may give the focus to
another cell. The mark changes only the rule that draws: whether a ring shows is still `:focus-visible`'s, and a
control the server wrote, before the runtime is there, keeps the ring outside. Both browsers scroll a control into view
before they tell the page of the focus, so what is measured is where it stands.

The ring inside is the control's `::after`. Measured, in Chromium and Firefox, with a filled box, a picture, and a picture
under a layer placed over it:

| Way | a filled box | a picture | under a layer |
|---|---|---|---|
| a shadow inside the child | whole | none | none |
| an outline of the child, offset inwards | whole | whole | none |
| `::after` of the control | whole | whole | whole |

`::before` is the slop of a small control's touch target, and `::after` was free. The control is a stacking context while
it has the focus, so no layer in it is over the ring. One that holds a panel or an overlay is none: a tree's menu opens
over the page from inside the tree, and a stacking context keeps in whatever is placed in it, so the rows below the tree
were over the menu and a press outside never reached the scrim that closes it. The ring is under those, whose layers start
at 1000, and under a pinned header, whose layer is 100: a tooltip at rest is such a panel, and the ring of a row that holds one
was over the header the row scrolled under. The focus colour is the border of that layer and Surface its shadow,
since a high contrast mode of the system keeps borders and drops shadows.

A row of tabs, a table and a list are boxes the browser rings itself. In a box that clips, with the same measure, Firefox
showed nothing of that ring for all three, and Chromium half of it for the first and the last and nothing for the table.
They take the ring inside as a pressable does, when the outline is the browser's: a box whose styles say how its focus
looks, or that it shows none, keeps what they say, so an app's own `HtmlElement` is never drawn over. A list that scrolls
what it holds would scroll the layer away with it, so its ring is one line, an outline of its own drawn inside its edge.
Something placed in that list over its edge is over the line, and such a list holds no control, or it would be no stop.
An image, a video or a canvas that is a stop of its own, an item sorted by the keyboard, can hold no layer either, and has
the same line.

It is measured once, when the focus arrives. A control that comes to fill its clip while it has the focus keeps the ring
it had until the focus comes back, and so does a table focused by a click, whose ring Chromium shows from the next key on.
Measuring at every write of the page would have the browser lay it out each time, for that.

What was measured is in the control's own `style`, so a render that writes that style takes it away with it. The end of a
write asks whether the control still has it, which lays nothing out, and measures that control again when it has not.

*Considered:* `overflow: clip` with `overflow-clip-margin` on the box that clips. It would let the ring through, and what
the box was clipping with it.

### On Photon the frame knows

The clips are kept in the paint walk, where they are pushed, only while something has the focus, and measured where they
are drawn on screen, since a control and what clips it can stand under different transforms. The ring inside is drawn once
the control's subtree is.

A pictured focus (`Simulated`) keeps the ring outside on both targets: the server draws one in a browser before anything
measures. A run of text that links keeps it too, since its box is its letters.

### The ring ends with its control

The ring was a flag the first box drawn took. It is an object of the control's now, dropped when its subtree is drawn. A
control in it, a button in a focused row, has its own or none.

It goes around the control's bounds, whatever the control is. A `Pressable` is as large as its child, which is what the
web draws the ring on, and what else takes the focus, a slider, a row of tabs, a group of options, a table, a scroll view,
has the browser's outline, around the whole of it. The first box a pressable held used to carry the ring on Photon, and the
first draft of this change kept that: a row was rung around the picture it starts with, or around the button it holds, and
a destination of a navigation bar around its icon's pill, where a browser rings all of it. A box, a row or a picture that
fills the control gives the ring its corners. A code editor and a sheet have none: both draw where the focus is
themselves, and the web's rule for them says so.

### The ring goes where the control is drawn

A box can move itself, a card a hover lifts, and a control and the clip around it can stand under different transforms. On
Photon the ring inside is drawn at the end of the control, out of the box's own transform, so it is given that transform
again, and what the clips leave is worked out in the control's own units, from the clips as the control sees them. In a
browser what is measured is on screen, so it is divided by how much larger than its layout the control is drawn, and the
border and the scrollbar of a box that clips are multiplied by how much larger that box is.

A stop that clips itself, an item of a `Sortable` whose box clips and has a border, cuts what is on its border. Its ring is
inside the border, with the corner the clip has there. Any other has it over its border, on its own edge.

### A pressable whose child draws no box

A picture that follows the theme's mode, or what watches whether it is in view, is a `display: contents` wrapper in a
browser, and the theme's ring, a shadow of the pressable's child, is a shadow of nothing: there was no ring with room for
one either. The first box in the wrapper is measured, and the control draws the ring itself, outside when there is room. It
is the theme's shadow there too: a box placed 4dp out of the control made the list or the page it ends scroll by as much.

### What is left

- A table in a browser moves its cells itself, under bands whose overflow is hidden, so a control wider than its band is
  taken as cut by it and is rung inside, where Photon rings it outside. It is seen whole either way it is scrolled.
- A drawer and a bottom sheet give the first focus, in a browser, to what dismisses them, which fills the window. A person
  who opens one with the keyboard sees a ring around the window now, where nothing said that Enter would close it.
- On Photon what a `Draggable` holds is measured where it was laid out, as its presses are (#2849), so a row swiped open is
  rung as if it were closed.

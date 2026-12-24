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
nothing: a row half scrolled out keeps the ring it had, and no ring flips while a list moves. Across it, and on an axis
its content fits, it is a clip like another. That is what gives a row of a list, from one side to the other, its ring.

### Inside, the focus colour is on the edge

The ring outside is 2dp of Surface, then 2dp of the focus colour. Inside it is the other way around: the focus colour is
on the control's edge and Surface parts it from what the control holds. It is drawn over the content, because a picture or
a layer placed in the control covers anything under it. The corner is the rounder of the control's and the clip's, at the
distance one stands from the other, and what is drawn is on the part of the control the clips leave.

### On the web the runtime measures, and the stylesheet draws

CSS has no question for "what clips me", so the first focus of a control reads the boxes around it, in `focusin`, and
marks the control. The mark changes only the rule that draws: whether a ring shows is still `:focus-visible`'s, and a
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
it has the focus, so no layer in it is over the ring. The focus colour is the border of that layer and Surface its shadow,
since a high contrast mode of the system keeps borders and drops shadows.

A row of tabs, a table and a list are boxes the browser rings itself. In a box that clips, with the same measure, Firefox
showed nothing of that ring for all three, and Chromium half of it for the first and the last and nothing for the table.
They take the ring inside as a pressable does, when the outline is the browser's: a box whose styles say how its focus
looks, or that it shows none, keeps what they say, so an app's own `HtmlElement` is never drawn over. A list that scrolls
what it holds would scroll the layer away with it, so its ring is one line, an outline of its own drawn inside its edge.
Something placed in that list over its edge is over the line, and such a list holds no control, or it would be no stop.

It is measured once, when the focus arrives. A control that comes to fill its clip while it has the focus keeps the ring
it had until the focus comes back, and so does a table focused by a click, whose ring Chromium shows from the next key on.
Measuring at every write of the page would have the browser lay it out each time, for that.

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
control in it, a button in a focused row, has its own or none, and a pressable that held no box is ringed around what it
holds, which is what the web does with the control's child. An image gives its corners.

Only a pressable gives its ring to its first box. In a browser what else takes the focus, a slider, a row of tabs, a group
of options, a table, a scroll view, has the browser's outline, which is around the whole of it, so on Photon the ring is
around its bounds too, with the corners of a box that fills it. A code editor and a sheet have none: both draw where the
focus is themselves, and the web's rule for them says so.

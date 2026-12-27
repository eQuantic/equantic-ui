# Proposal

Closes #2865 and #2871, two Bugs.

## Why

A `Stack` on the web puts each layer in an element as wide and as tall as the stack, so that the layer can stand anywhere in it.
That element took the pointer: a `Row` with a button at each end over a list, or a `Column` in a `Positioned` with four edges,
left what lies between and under its children out of reach, though nothing is drawn there. The one layer let through was a bare
box that paints nothing.

The other half is what is drawn. A row that paints nothing gives the pointer up, and giving it up inherits, so its words, its
icons and its pictures gave it up too: a press on a word drawn over a button of the page ran the button, and a listener around a
row of texts was told of a press that was not on them.

## Prior art

- **Flutter** asks each render object two things: whether something in it is hit, and whether it is hit itself. `RenderStack` and
  `RenderFlex` answer for their children alone, so a point beside them goes on to what is behind. `RenderParagraph` and
  `RenderImage` answer yes for themselves wherever they are laid out (`hitTestSelf`), and `RenderCustomPaint` does unless its
  painter says otherwise.
- **Blazor** leaves it to CSS, where an element takes the pointer over the whole of its box whether it draws there or not, and an
  overlay is made to let it through with `pointer-events: none` and to take it back on each child.
- **.NET MAUI** has `InputTransparent` on every element and `CascadeInputTransparent` on every layout, which the app sets on the
  layouts it stacks.

Flutter's is the one where an app writes nothing, and Photon's stack already answers so: only what draws or answers is a target.

## What Changes

- **A press beside what a stack's layer draws reaches what is under the layer** on the web, as on Photon: a press, a hover, a wheel
  and a file that is dropped. What the layer holds takes the pointer as before, a painted box, a control, a field, a canvas, a
  listener and a scroll view.
- **Words, an icon, a picture, a drawing and a canvas take the pointer where they are drawn**, whatever they stand in. The words of a
  control are the control's still, and those of a disabled one give the press to what is around it.
- **What is around what draws answers as it did.** An opaque `Listener` hears a press on a picture it holds to its up, where the browser
  would drag the picture and cancel the pointer. A shape that only decorates a drawing takes no press from the input shape under it.
  What a hint is about is one thing under the pointer, the room between its parts included.
- **BREAKING**: a `Row` or a `Column` that paints nothing, stacked over a page only to stop its presses, stops them no more. An
  opaque `Listener` does, or a box with a fill.

## What it does not do

- On Photon a press on words or on a picture drawn over a button still runs the button. That is #2923.
- An item that is carried still finds its drop zone through whatever stands over it. That is #2834.
- A selection that begins in a layer's words and is dragged past their end follows the mouse as it did, since a layer pressed inside
  takes the pointer until the button is up. One that begins beside the words begins on the page behind, as a press there does.
- In Firefox, after words that were already selected are dragged out of a layer, the next press beside it is still the layer's.

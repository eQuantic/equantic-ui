# Design

## The cut is a box around the background

`BoxStyle.Clip` already cuts a box's children on both targets: `overflow: hidden` in the browser, a clip of the display
list and of the input regions on Photon. A box the bar's size around the background, with `Clip`, is the whole change.

Two other places were considered and are wrong:

- **The bar's own box.** A box with `overflow: hidden` is a scroll container, and a sticky element pins against the
  nearest one: the toolbar nested in the bar would pin inside the bar, which never scrolls, and go up with it.
- **`pointer-events: none` on the background.** It gives the presses back and leaves the background painted over the rows
  halfway through the collapse, and a background that takes presses of its own would lose them.

The cut stays where the bar is and the background moves inside it, so the collapsed look stays on the inner box, and the
numbers of `fixtures/field-guide-collapse.json` do not change.

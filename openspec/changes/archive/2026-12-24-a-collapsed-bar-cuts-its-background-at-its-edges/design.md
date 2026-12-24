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

## What a clip still takes from a background that holds controls

Three things any box that clips does, which a background now meets. Each was measured in chromium and in firefox, and
none is done here, because each is the clip's and not the bar's:

- **The browser scrolls it to show what takes the focus.** With a button at the bottom of a background moved down by 54
  points, Tab to the button scrolls the cut by 54, so the background is drawn that much higher until the bar expands.
  With `overflow: clip` neither browser scrolls it, which is what #1037 writes for every box that clips.
- **It cuts a menu, a list or a tooltip opened inside it**, on the web alone. One opened from the bottom of the background
  is under the bar's end and is not seen. That is #2806.
- **It cuts the focus ring of a control that fills it.** That is #2807.

A cut that starts only once the bar has scrolled was considered for the last two. It gives them back at rest and takes
them away at the first point of scroll, so it hides the defects and settles neither.

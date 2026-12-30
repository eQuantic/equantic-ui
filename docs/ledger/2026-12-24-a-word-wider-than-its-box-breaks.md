- **2026-12-24 · A word wider than its box breaks inside it on every target.** On the web a long German compound or an
  address ran out of its text, over what stood beside it and past the page, since CSS breaks no word unless told to. One
  rule of the theme's stylesheet, `overflow-wrap: break-word` and `max-width: 100%`, now finds every type role's class,
  which both sides already write, so a node grows by nothing. `anywhere` breaks at the same places and was measured too: it
  squeezed a short word beside a long sentence to a letter a line. Photon broke the word in a plain text and clipped it in
  one with runs, a link in a sentence included, and its stand-in measurer kept it on one line, so a test counted fewer lines
  than a device drew. Both break it now, between two letters as a reader sees them, and what that costs follows the word's
  length: halving what was left for every line came to 24 ms a frame for a token of 2,000 letters, and starting from the
  count that likely fits, to 2.5. A text kept inside what holds it showed that on the web what a horizontal `ScrollView`
  holds was a block as wide as the view, so a line of a log was cut with nothing to scroll to: it stands in a room of its own
  now, as wide as it takes, as Photon and Flutter lay it out ([#2938](https://github.com/eQuantic/equantic-ui/issues/2938)).
  A picture that fills gives that room no width, and a control around a canvas, a frame or a grid that fills is as wide as
  its place, where it was 300 pixels around a picture and as wide as its cells around a grid: the list a wrapper read its child
  by knew a drawing and not those three.
  The rule finds a text by its role's class, which a box whose states change its type carries since #3297 too: held to its place,
  such a box was cut and its hover no longer widened it, so the rule passes a box by.
  On the web a container that takes its width from the word is still as wide as it
  ([#2912](https://github.com/eQuantic/equantic-ui/issues/2912),
  [#2930](https://github.com/eQuantic/equantic-ui/issues/2930)).

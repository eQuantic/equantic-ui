- **2026-12-24 · A word wider than its box breaks inside it on every target.** On the web a long German compound or an
  address ran out of its text, over what stood beside it and past the page, since CSS breaks no word unless told to. One
  rule of the theme's stylesheet, `overflow-wrap: break-word` and `max-width: 100%`, now finds every type role's class, which
  both sides already write, so a node and the served runtime grow by nothing. `anywhere` breaks at the same places and was measured too: it squeezed a short
  word beside a long sentence to a letter a line. Photon broke the word in a plain text and clipped it in one with runs, a
  link in a sentence included, and its stand-in measurer kept it on one line, so a test counted fewer lines than a device
  drew. Both break it now, between two letters as a reader sees them. On the web a container that takes its width from the
  word is still as wide as it ([#2912](https://github.com/eQuantic/equantic-ui/issues/2912),
  [#2930](https://github.com/eQuantic/equantic-ui/issues/2930)).

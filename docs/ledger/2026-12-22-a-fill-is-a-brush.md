- **2026-12-22 · A box's fill is one brush.** `Background` is a `Brush` on a box, a state and a flex: a closed set of a
  colour, linear and radial gradients of any number of stops, the three patterns, and a list of them painted in order,
  each kind drawn by the web, by Photon and by an email through one visitor, so a kind added later fails the build of
  every target that does not draw it. It replaces `Gradient`, `Glow` and `Patterns`, whose order on a box was fixed. A
  part look's fill is a `ThemeBrush`, a brush whose colours name the theme's roles. Photon reads a gradient of more than
  two stops from a stop table, and two stops keep the path they had. The committed metallib is now held to the Metal
  source it was compiled from and to the oldest macOS an app states
  A box costs less than it did: a `BoxStyle` went from 576 bytes to 376, and 10,000 filled boxes allocate 4.96 MB
  where they allocated 6.48. On an M4 Pro, 480 boxes of four layers take 1 ms to build their display list and 95 ms to
  render on Metal with a readback, a number to be taken again over the engine's scissor (#2608)
  ([#2528](https://github.com/eQuantic/equantic-ui/issues/2528),
  [#2226](https://github.com/eQuantic/equantic-ui/issues/2226)).

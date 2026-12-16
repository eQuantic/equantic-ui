- **2026-12-14 · A text, an image and the status components take every knob through their factory.** `Text`'s
  italic, semantics exclusion, runs, gradient and transition, `Image`'s dark artwork, radius, focal point and zoom,
  `Avatar`'s photo and presence, `Badge`'s neutral, dot and ring looks, `EmptyState`'s actions, `Markdown`'s style and
  `PageIndicator`'s variant are constructor parameters after the ones each had, and the factories mirror them, so a
  screen writes `Text(content, italic: true)` and never an initializer. The properties are read-only, an image checks
  its focal point and its zoom where it is built, every call site in the tree passes the knobs by name, the
  vocabulary's `Text` and `Image` take them in the C# order, and the 18 lines leave `factory-knobs.baseline.txt`.
  Nothing draws differently: the parity fixture and the variant matrix did not move
  ([#2147](https://github.com/eQuantic/equantic-ui/issues/2147)).

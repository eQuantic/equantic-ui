- **2026-12-27 · A navigation rail, a language switch, a sheet's status bar and a web frame take every knob through their
  factory.** `NavigationRail`'s alignment, `CultureSwitcher`'s size, shape and callback, `StatusBar`'s width and
  `WebFrame`'s sandbox, corners, message channel and two sizes are constructor parameters after the ones each had, and the
  factories mirror them, so a screen writes `WebFrame(content, "Preview", width: 390)` and never an initializer. The
  frame's sizes had been kept off its factory because a factory's default cannot say "fill the room": they are a
  `SizeValue?` now, and null is that room. The properties are read-only, the `WebFrame` factory sets nothing but the
  node's key after `new`, the vocabulary's `WebFrame` takes them in the C# order, and seven lines leave
  `factory-knobs.baseline.txt`. Nothing draws differently: the parity fixture and the variant matrix did not move
  ([#2148](https://github.com/eQuantic/equantic-ui/issues/2148)). Proposed and archived through OpenSpec
  (`openspec/specs/component-factories`).

- **2026-12-07 · A shortcut's focus scope is a factory argument, and every factory knob is held**: `Shortcut`'s
  `focusScoped` and `enabled` are constructor arguments its factory mirrors, where a screen set them in an
  initializer, against the rule that trees are written with factories. The factory contract's test now fails on an
  init-only knob a factory's type takes that its factory does not reach, the gap that let this one through; the 161
  knobs it measured when it arrived are a baseline that may only shrink, drained by
  [#2122](https://github.com/eQuantic/equantic-ui/issues/2122)
  ([#2074](https://github.com/eQuantic/equantic-ui/issues/2074), under
  [#2069](https://github.com/eQuantic/equantic-ui/issues/2069)).

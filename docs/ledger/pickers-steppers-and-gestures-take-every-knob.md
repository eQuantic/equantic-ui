- **2026-12-16 · A draggable, an adjustable, a stepper and the pickers take every knob through their factory.**
  `Draggable`'s axis, limits, rest offset, move callback, normalized report and follow, `Adjustable`'s value, role,
  words, axis and label, `Stepper`'s range, step, size, disabled state, suffix and label, `Calendar`'s label, the
  disabled state of `DatePicker`, `DateTimePicker`, `TimePicker` and `Select` and the hidden title of `DatePicker`,
  `DateTimePicker` and `Select` are constructor parameters after the ones each had, and the factories mirror them, so
  a screen writes `Stepper(count, Set, min: 1, max: 9)` and never an initializer. The properties are read-only,
  `OnReleased` and `OnAdjust` included, no factory of the family sets anything but the node's key after `new`, every
  call site in the tree passes the knobs by name, the vocabulary's `Draggable` and `Adjustable` take them in the C#
  order, and the 20 lines leave `factory-knobs.baseline.txt`. Nothing draws differently: the parity fixture and the
  variant matrix did not move ([#2144](https://github.com/eQuantic/equantic-ui/issues/2144),
  [#2149](https://github.com/eQuantic/equantic-ui/issues/2149)).

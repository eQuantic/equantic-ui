- **2026-12-22 · A button, a toggle, a pressable and a link take every knob through their factory.** `Button`'s
  disabled state, width, first focus and loading, `IconButton`'s disabled and selected states, `Checkbox`'s disabled
  state, label, error and mixed state, `Chip`'s variant, `SegmentedControl`'s stretch, size and disabled state, the nine
  knobs of `Pressable` and the four of `Link` are constructor parameters after the ones each had, and the factories
  mirror them, so a screen writes `Button("Save", onPressed: Save, disabled: !valid)` and never an initializer. The
  properties are read-only, `Pressable.OnPressed` and `Link.Destination` included, no factory of the family sets anything
  but the node's key after `new`, every call site in the tree passes the knobs by name, the vocabulary's `Pressable` and
  `Link` take them in the C# order, and the 15 lines leave `factory-knobs.baseline.txt`. Nothing draws differently: the
  parity fixture and the variant matrix did not move. The design panel describes an argument its method says nothing
  of with the words of the property it sets, so a knob keeps its description when it moves
  ([#2143](https://github.com/eQuantic/equantic-ui/issues/2143)).

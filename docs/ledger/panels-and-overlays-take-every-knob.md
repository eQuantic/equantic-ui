- **2026-12-12 · An anchored panel, an overlay and a banner take every knob through their factory.** `Anchored`'s
  twelve knobs, `Overlay`'s five, `Popover.Placement`, `Tooltip.Placement`, `Banner`'s actions and dismiss and
  `Drawer`'s edge and width are constructor parameters after the ones each had, and the factories mirror them, so a
  screen writes `Anchored(anchor, panel, open: isOpen, onDismiss: Close)` and never an initializer. The properties are
  read-only, every call site in the tree passes the knobs by name, the vocabulary's `Anchored` and `Overlay` take them
  in the C# order, and the 24 lines leave `factory-knobs.baseline.txt`. Nothing draws differently: the parity fixture
  and the variant matrix did not move ([#2140](https://github.com/eQuantic/equantic-ui/issues/2140),
  [#2141](https://github.com/eQuantic/equantic-ui/issues/2141)).

- **2026-12-21 · A part of a component takes its whole look from one value, and a button's kinds are recipes**:
  `PartStyle` states a part's padding, fill, ink, outline, shape, elevation, opacity, type, icon size and transition,
  and what a hover, a focus, a press and the disabled condition change (`PartDiff`), every member optional and laid over
  a box by one call, `ApplyTo`. A colour is a `ThemeColor`: a token, a role of the theme (`ColorRole`) or none, taken at
  an opacity and laid over another, and read from the theme where the component builds, so a recipe is the same value
  under every theme and a theme that recolours a role recolours it. `ButtonTheme.Container` is a `VariantStyles`, a look
  per variant, and `ButtonTheme.Default` states Photon's ten kinds in roles, which a theme that answers no Button slot,
  as none of the three apps measured does, is drawn by from its own palette. `Button` decides nothing by its variant, and
  a test reads the file to say so. The six loose members of the slot (`LabelWeight`, `LabelTracking`, `OutlineWidth`,
  `OutlineColor`, `QuietFill`, `LinkPaddingX`) are gone, with no forwarder. `MaterialTheme` states Material's filled,
  tonal, outlined and text buttons from Compose's token files at 41.1.19 and `MaterialButtons.Elevated` is the fifth, as
  a style. The part look crosses to the browser, a slot that is its record's default is not written, and the buttons of
  Photon drew byte for byte what they drew before. A state layer composited over a container differs by one in a channel
  between .NET and Chrome, which truncates. Proposed through OpenSpec (`a-part-takes-its-whole-look-from-one-value`), under
  [#2568](https://github.com/eQuantic/equantic-ui/issues/2568).

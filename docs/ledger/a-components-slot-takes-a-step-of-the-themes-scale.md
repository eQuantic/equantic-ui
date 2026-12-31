- **2026-12-27 · A component's slot takes a step of the theme's scale.** The sixty-eight gaps, paddings, insets and indents
  of the theme's component records are a `Space?` where they were a `float?`, and the control ladder's padding and gap are
  a `SpaceDensityLadder` and a `SpaceLadder`. A component hands the distance on to the node it builds, and the few that
  compute with one resolve it against the theme they draw in, a sliver grid's delegates included. The browser's slots hold
  the same type, a number on the wire still a number. `SpacingMembersAreSpacesTests` reads every member of a slot and every
  component's by reflection, so a distance added as a number fails the build's tests. The defaults are still the numbers they
  were, so no screen moved ([#2469](https://github.com/eQuantic/equantic-ui/issues/2469)).

- **2026-12-26 · A border leaves a gap for a child that sits on it** ([#3011](https://github.com/eQuantic/equantic-ui/issues/3011)).
  `Border.Cutout` leaves the top or bottom side undrawn where the child marked `BorderCutout(child, padding)` lies across
  it, as an outlined field's label asks. The web places empty pieces of the line around the child by CSS anchor
  positioning, with no script, so the server's first paint has the gap: Material Web's three pieces and a `fieldset` with
  a `legend` were measured against it and each missed the plain box's pixels or changed what a screen reader hears.
  Photon subtracts an interval from the band's coverage, and a draw command did not grow
  (`openspec/changes/archive/2026-12-27-a-border-leaves-a-gap-for-a-child-that-sits-on-it`).

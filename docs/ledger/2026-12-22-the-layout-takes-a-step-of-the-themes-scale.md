- **2026-12-22 · The layout takes a step of the theme's scale.** `EdgeInsets`' sides, the gaps of `Row`, `Column` and
  `Grid`, `Spacer`, `Positioned`, `Pinned`, `Anchored`, `Sortable` and `Divider` take a `Space` where they took a number
  of dp, and a number still converts by itself. The web writes a step as the scale's variable, in both producers, Photon
  resolves it in the measure and the email in its walk, each against the nearest theme. Two sides that may be steps have
  no sum, so `EdgeInsets.Horizontal` and `Vertical` are gone and `EdgeInsets.Resolve(scale)` answers the dp and the
  sums. The room of a border (#712) is dp, never a step, so it goes beside one: `calc(var(--eq-space-s4) - 2px)`. A
  literal still crosses as the number it is, so a page's state and a theme's JSON keep their shape. `Space.S1` to `S16`
  are still constants and the component slots still numbers, so no screen moved
  ([#2468](https://github.com/eQuantic/equantic-ui/issues/2468)).

- **2026-12-24 · A box's own blur is drawn on Photon**: a slice of #2529 taken by itself
  ([#2914](https://github.com/eQuantic/equantic-ui/issues/2914)). `BoxStyle.Blur` was drawn on the web and nowhere on the
  native targets, where a glow made of a blurred disc was a hard disc. Photon now draws the box, its shadow, its border and its
  children into a target of its own, blurs it and composites it once, at the box's opacity and through what clips the box. The
  pyramid is the one `BackdropBlur` has, whose four depths drew every radius past 16 device pixels alike: a depth and a tap
  offset now give the Gaussian deviation CSS names, computed from the taps' own variance and held to the pixels Chrome draws,
  and no shader changed. The target is as large as the glow and not as the window, and a box just past the window's edge casts
  inside it (`openspec/specs/box-paint`).

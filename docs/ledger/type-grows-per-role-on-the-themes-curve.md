- **2026-12-21 · A type role states how it grows with the person's text size**: `TypeStyle.Scaling` replaces `MaxScale` as
  `Platform` (the size the platform itself sets, what a style that states nothing has), `Linear(growth, ceiling)` (the
  handoff's formula, Photon's ten roles at their own pair), `Stops` (Apple's tables, a size and a line box at each of its
  twelve text sizes) or `Fixed`, resolved by one function that rounds to no step, so the web's 36.55 and Photon's agree.
  `SystemSettings.TypeScale` is a `TypeScale` that carries the platform's function: Android hands
  `TypedValue.applyDimension` (14 becomes 18.8 and 45 stays 45 at a font scale of 1.3) and iOS `UIFontMetrics`, which a
  simulator measured not to be Body's ratio (17 becomes 48 at the largest size, where Body is 53). The web writes every size
  as a function of `var(--eq-rem)`, which the browser resolves with no script, asks for the system's size with
  `<meta name="text-scale">`, and reaches Safari on iOS through the Body keyword on the body, which leaves the root at
  16px. Proposed and archived through OpenSpec ([#343](https://github.com/eQuantic/equantic-ui/issues/343), slice 7 of
  [#2450](https://github.com/eQuantic/equantic-ui/issues/2450)); a role under a `Theme` is
  [#2585](https://github.com/eQuantic/equantic-ui/issues/2585) and tracking on Photon
  [#2584](https://github.com/eQuantic/equantic-ui/issues/2584).

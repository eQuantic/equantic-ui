- **2026-12-16 · A theme states its spacing scale, and every target resolves a step against the nearest one.** `Space`
  is now a step of the theme's scale or a literal number, the ten `Space.S1` to `Space.S16` constants still carried
  beside it, so no screen moved by a pixel. `IAppTheme.Spacing` answers the 4dp grid by default, `PhotonTheme` and
  `MaterialTheme` state it, and `theme.With(spacing: SpaceScale.OnGrid(6))` gives a section another. The web declares
  the ten `--eq-space-*` at `:root` from the app theme and, where a `Theme`'s scale differs from the one in effect, again
  on its child's own element as atomic classes, in both producers and for a bridge drawn in a theme of its own, and a
  step is written as `var(--eq-space-s4)`. Photon's measure resolves against the theme in effect where a node stands,
  and an email resolves to px. The members that take a spacing change in the slices that follow
  ([#2448](https://github.com/eQuantic/equantic-ui/issues/2448)).

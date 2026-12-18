- **2026-12-16 · A theme states its spacing scale, and the targets can resolve a step against the nearest one.** `Space`
  is now a step of the theme's scale or a literal number, the ten `Space.S1` to `Space.S16` constants still carried
  beside it, so no screen moved by a pixel and nothing yet writes or measures a step: no member takes a `Space` until
  the next slice. `IAppTheme.Spacing` answers the 4dp grid by default, `PhotonTheme` and `MaterialTheme` state it, and
  `theme.With(spacing: SpaceScale.OnGrid(6))` gives a section another. The web declares the ten `--eq-space-*` at
  `:root` from the app theme and, where a `Theme`'s scale differs from the one in effect, again on its child's own
  element as atomic classes, in both producers and for a bridge drawn in a theme of its own; a browser reads them at
  each section of a served page. `TokenCss.Space` writes a step as `var(--eq-space-s4)`, Photon's measure and the email
  walk have the resolver that reads the theme in effect, and the client twins of the new types, their operators and
  their equality are executed against .NET. What each target draws with them comes with the members that take a
  `Space` ([#2448](https://github.com/eQuantic/equantic-ui/issues/2448)).

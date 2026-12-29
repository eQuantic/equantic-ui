- **2026-12-26 · An icon button and a chip take their look from the theme**: a slice of #2452
  ([#2997](https://github.com/eQuantic/equantic-ui/issues/2997)). `IconButtonTheme` and `ChipTheme` state a part look per
  kind, at rest, off and on, with a `Default` in theme roles, and the two kinds are vocabulary; neither component reads a
  colour of the theme or decides a look by its kind. Material's kinds, sizes and chips come from its token files, and a
  `ThemeColor` takes the midpoint Photon's tonal hover is. A chip takes `Disabled`, and an input or a filter chip says so
  whether or not it is pressed.

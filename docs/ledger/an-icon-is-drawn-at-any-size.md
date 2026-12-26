- **2026-12-25 · An icon is drawn at the size its language states**: an `Icon`, a `Spinner` and a box's icon size
  were 16, 20, 24 or 32 dp or they threw, the sizes of Photon's design system applied to every language, so
  `eQuantic.UI.Material` drew 20 where Material states 18. Each now takes any finite size above zero, what is no
  size is refused in the same words in C# and in the browser (whose spinner refused nothing, and whose vector took `NaN` on both sides), and Material's button,
  chip and segmented slot state 18. Photon needed no new mechanism, since it already rasterized a glyph on the
  device pixels its box covers and kept it by them
  ([#2571](https://github.com/eQuantic/equantic-ui/issues/2571)). Proposed and archived through OpenSpec
  (`openspec/specs/icon-sizes`).

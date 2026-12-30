- **2026-12-27 · A shadow is stated as its author states it, and an elevation level is a list**: a
  `ShadowSpec` had no horizontal offset and could not be inside its box, an elevation level was one
  shadow, a box kept three members for one list, and the two targets painted a list in opposite
  orders. Photon also drew a shadow under its box, rounded a square corner it spread, and its falloff
  was up to 0.27 of full coverage from the Gaussian a browser draws, where CSS allows 0.05.
  `ShadowSpec` now states both offsets and `Inner`, `IAppTheme.Elevation` answers a list,
  `BoxStyle.Shadow` and `InsetHighlight` went, and Photon draws the Gaussian of the rounded rectangle,
  cut out under the box ([#2482](https://github.com/eQuantic/equantic-ui/issues/2482), under
  [#2451](https://github.com/eQuantic/equantic-ui/issues/2451)). Proposed through OpenSpec
  (`openspec/changes/archive/2026-12-27-a-shadow-is-stated-as-its-author-states-it`).

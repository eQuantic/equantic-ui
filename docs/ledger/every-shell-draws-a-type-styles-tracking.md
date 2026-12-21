- **2026-12-21 · Every Photon shell draws a type style's tracking**: a Bug under #2498
  ([#2584](https://github.com/eQuantic/equantic-ui/issues/2584)). A type style's `Tracking` was drawn on the web as
  `letter-spacing` and never on Photon: only the approximate measurer read it, at the unscaled size, and CoreText,
  DirectWrite and Android drew every role at the font's own spacing, Material 3's tracked roles included.
  `TypeStyle.ScaledTracking` gives the tracking in the web's em ratio at a type scale, and each shell hands it to its
  engine: CoreText's tracking attribute, which draws an optional ligature apart as CSS does, DirectWrite's character
  spacing through `IDWriteTextLayout1`, Android's paint letter spacing in ems. `ATypeStylesTrackingIsDrawnTests`
  measures and draws a run of ten characters ten trackings wider on CoreText and DirectWrite, the second on the Windows
  runner, and fails with CoreText's tracking taken away. Proposed and archived through OpenSpec
  (`openspec/specs/typography`).

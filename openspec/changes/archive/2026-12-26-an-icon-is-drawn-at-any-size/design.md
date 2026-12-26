# Design

## Prior art

Read on 2026-12-25.

- **Flutter.** `Icon.size` is a `double?` in logical pixels, "Icons occupy a square with width and height equal to
  size. Defaults to the nearest IconTheme's [IconThemeData.size]"
  (<https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/icon.dart>). No set of sizes:
  the constructor asserts ranges for `fill`, `weight` and `opticalSize` and nothing for `size`. The glyph is drawn as
  text of `fontSize: iconSize`, so any size is rasterized at that size. Its Material 3 defaults state 18 for a
  button (`filled_button.dart`, `iconSize => 18.0`) and for a chip (`chip.dart`, `IconThemeData(size: 18.0)`). The
  cost: nothing refuses a negative size until a layout assertion, in debug only.
- **.NET MAUI.** `FontImageSource.Size` is a `double` in device-independent units, 30 by default, with no set and no
  validation (<https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/FontImageSource.cs>); the platform
  service rasterizes it at the size and the display scale asked
  (`FontImageSourceService.iOS.cs`, `GetPlatformImage(FontManager, scale)`).
- **Blazor.** Ships no icon component: its built-in list is forms, routing and layout
  (<https://learn.microsoft.com/aspnet/core/blazor/components/built-in-components>). An icon there is the page's
  CSS and takes any length.
- **Material's own values** (Compose Material 3, token files at version 41.1.19,
  <https://github.com/androidx/androidx/tree/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3>):
  `AssistChipTokens.IconSize`, `FilterChipTokens.IconSize`, `SuggestionChipTokens.LeadingIconSize`,
  `InputChipTokens.LeadingIconSize` and `.TrailingIconSize`, and `OutlinedSegmentedButtonTokens.IconSize` are
  `18.0.dp`; `ButtonDefaults.IconSize` (in `Button.kt`) is `18.dp`; the expressive button sizes state 20
  (`ButtonXSmallTokens`), 20 (`ButtonSmallTokens`), 24 (`ButtonMediumTokens`), 32 (`ButtonLargeTokens`) and 40
  (`ButtonXLargeTokens`).

What we do the same: any size, as every one of them. What we do better: one refusal, with the same words on every
target, for what is no size at all.

## Decisions

**The type stays `float`, in dp**, as every length in the vocabulary. Material states whole dp; nothing is gained by
an `int` that Flutter, MAUI and our own `Vector` do not have. No signature changes.

**What is refused is what is no size:** zero, a negative number, `NaN` and infinity. Infinity passes "above zero"
and would ask Photon for a raster with no end. The rule and its words are written once per side:
`IconSize.Require` in C# (internal, read by `Icon`, `Spinner` and `ContentStyle`) and `requireIconSize` in the
runtime, and a test on each side holds the whole message.

**No build diagnostic for a constant that is no size.** `[AllowedValues]` lists values, and "above zero" is not a
list. Teaching the analyzer `[Range]` would be a feature of its own for a mistake nobody has made; `Vector` and
`Spinner` never had one. The constructor refuses it on the server, so a page fails where it is drawn first.

**Photon needs no new mechanism.** `MeasureVisitor` gives the icon a square of its size; the realizer rasterizes the
glyph on the device pixels that square covers (`CurveRaster.Of`, the render scale and any transform included) and
`IconRasterCache` keys it by glyph and pixels (`CurvePixels`). There is no atlas of fixed steps to widen. A
fractional size lands on whole device pixels as a fill does.

**What bounds the cache with open sizes** is what already bounded it for a `Drawing` and a `Vector`, whose sizes
were never a set: 512 rasters, and past 64 MB the least recently used go, except the frame being drawn's. No cap is
added on one raster's size: an icon is now a `Vector` in this respect, and a cap belongs to both.

**The button's icon is 18, not 20.** `ButtonSmallTokens.IconSize` is 20 for the expressive small button, which has
16 dp of leading space; `MaterialTheme` draws the common button, 24 dp of padding, whose icon Compose's
`ButtonDefaults.IconSize` and Flutter state at 18. The extra small and extra large buttons are #2570's.

**The segmented slot's size is the stepper's.** `SegmentedTheme.IconSize` sizes the stepper's minus and plus, which
is built from that slot; it takes the segmented button's 18. A `SegmentedControl` hands its segments' content no
icon size today, under any theme, which this change leaves as it is.

**An email** refuses `Icon` and `Spinner`, so it has nothing to draw at any size.

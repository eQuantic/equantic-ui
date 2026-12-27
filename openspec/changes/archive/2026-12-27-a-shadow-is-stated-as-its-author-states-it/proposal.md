# Proposal

Closes #2482, slice 2 of `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md`, a sub-issue of
feature #2451 of epic #1035. It lands before the 1.0 tag by the owner's decision of 2026-12-21: it removes members
of `BoxStyle`, a contract record, which is free in preview and waits for a major afterwards.

## Why

`ShadowSpec` is `(OffsetY, Blur, Spread, Color)`. It has no horizontal offset and cannot be drawn inside its box,
`IAppTheme.Elevation(level)` answers one of them, and a box holds three members for one list (`Shadow`, `Shadows`,
`InsetHighlight`). Every author read states a list. Material 3 states two shadows a level, a key one and an ambient
one that also spreads. Fluent 2 states two a token. Ant Design states three, and casts a drawer's sideways. Polaris
draws a button as three shadows INSIDE it, and its hovered primary button as four inside and one outside in the
same list. Cura writes two rings inside a stamp in CSS, because no `ShadowSpec` can say them.

Measured for this change (design, "Measured"), the two targets also disagree about the shadows they both draw
today. The web paints the first of a list on top and Photon the last. The web never paints a shadow under its box
and Photon always does, which shows through a translucent fill. Photon rounds the corner of a spread shadow that
CSS keeps square. And Photon's falloff is up to 0.27 of full coverage away from the Gaussian a `box-shadow` is, where
the CSS specification allows 0.05. A shadow list "drawn alike on both targets" needs each of these closed.

## What Changes

- **A shadow states both offsets and whether it is inside the box.**
  `ShadowSpec(OffsetX, OffsetY, Blur, Spread, Color) { Inner }`. What each number means is stated once, for every
  target: the blur is a Gaussian whose standard deviation is half of it; the spread grows an outer shadow's shape
  and shrinks an inner one's, a square corner staying square; an outer shadow is painted outside the box alone and
  an inner one inside its border alone.
- **An elevation level is a list.** `IAppTheme.Elevation(level)` answers `IReadOnlyList<ShadowSpec>`, the first on
  top. `PhotonTheme` keeps one shadow a level, which is that language's rule. `MaterialTheme` states Google's two.
- **A box has one list.** `BoxStyle.Shadow` and `BoxStyle.InsetHighlight` go. The box's own `Shadows` are painted
  over its elevation's.
- **A part's look states shadows by role.** `PartStyle.Shadows` and `PartDiff.Shadows` (#2568) take `ThemeShadow`,
  a shadow whose colour is a `ThemeColor`, resolved where the part is drawn.
- **The web writes one `box-shadow` list**, an inner layer as `inset`, and pads a state's list so that a change
  glides layer by layer instead of jumping.
- **Photon draws what the web draws.** Its analytic shadow becomes the Gaussian of the rounded rectangle; an outer
  shadow is cut out under its box; an inner shadow is the same function read inside out, clipped to the padding box;
  a spread follows the corner rule; the list is painted first on top.
- **Nothing an app wrote keeps compiling by accident.** The migration, one line each:
  `new ShadowSpec(4, 12, 0, c)` is `new ShadowSpec(0, 4, 12, 0, c)`; `Shadow = s` is `Shadows = [s]`;
  `InsetHighlight = c` is `Shadows = [new ShadowSpec(0, 1, 0, 0, c) { Inner = true }]`; a theme's `Elevation`
  returns a list, and `[]` for level 0.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `box-paint`: the inset highlight's requirement goes, and the shadow list's arrive (what a shadow's numbers mean,
  the order, the cut under the box, the inner shadow, the elevation list, the authors' scenes).
- `interaction-states`: a state's shadow list, the shadow with no geometry, the focus ring beside the list and the
  glide are restated for one list of both kinds.
- `theme-slots`: a part's look states its shadows.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): `ShadowSpec`, `IAppTheme.Elevation`, `BoxStyle`, `OverriddenTheme`,
  `PhotonTheme`, and with #2568 `ThemeShadow`, `PartStyle`, `PartDiff`. **`eQuantic.UI.Material`**: its elevation.
- **The components**: 5 `Shadow =` sites, 1 `InsetHighlight =`, 14 `new ShadowSpec(` and 3 `Shadows =` under `src`
  and `samples` (`rg`, 2026-12-21).
- **The web realizer and the runtime's twin**: `ShadowList`, `StateShadowList`, `ShadowLayer`, the collapsed look's
  layers, `TokenCss.Shadow`, the elevation classes of `ThemeStylesheet`, `ThemeBridge`'s `elevations`, and
  `shadowList` and `layersOf` in the runtime. `DesignSystemTsGenerator` writes the lists.
- **eqc**: nothing new to translate. The transpiled pins and the component parity fixture are regenerated and
  their diffs read.
- **Photon**: `Sdf.cs` and `Sdf.slang` (regenerated outputs), `DisplayListBuilder.ShadowRRect`, the Reference
  backend, `EmitVisitor.Chrome`, the glide's channels, the native collapsed look, the sortable lift's shadow. No
  shell changes.
- **The email realizer**: its baseline's lines follow the members; an email still writes no shadow (#2556).
- **The SDKs and the templates**: untouched.
- **Public surface**: moves, in `eQuantic.UI.Primitives` and `eQuantic.UI.Material` (contract) and in
  `eQuantic.UI.Native.Engine` (experimental). **Developer surface outside C#**: does not move.
- **Principles**: 4 (written once, realized per target: both targets are held to one statement of a shadow), 5 (the
  member is `Inner`, the designers' and SwiftUI's word, never CSS's `inset`), 6 (Flutter first: design, "Prior art"),
  9 (the structural fix: the engine's falloff changes instead of the goldens' tolerance), 13 (the old shape goes).
  It bends none. It goes further than the plan's P1 in one place: the plan left the falloff of Photon's shadow as
  it is, and the measurement shows it has to change.
- **Depends on**: #2527 (on `main`), #2568 (the part look; this change reshapes it), and the engine drawing a
  command only where it can paint, which the design measures and the report proposes as its own issue.

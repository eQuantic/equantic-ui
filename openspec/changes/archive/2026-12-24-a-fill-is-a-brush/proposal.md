# Proposal

Closes #2528 (slice 3 of `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md`), a sub-issue of
#1041, itself a child of feature #2451 of epic #1035. Closes #2558 with it, a bug under #2498: the list of patterns
that lost its kinds on the wire no longer exists, and what replaces it crosses whole.

## Why

A box's fill is four members painted in a fixed order: `Background`, `Patterns`, `Glow` and `Gradient`. A gradient
has two stops, a third that only the web draws, and one of four lines. A glow is two stops and nothing else. Read
in the tree on 2026-12-21, Photon drops a gradient's third stop on all three backends, an email draws no gradient
at all, and a pattern reaches the browser's twin without its kind (#2558). A design that puts two gradients over a
tile, a gradient of five stops on an angle, or a gradient between two corners as Flutter and SwiftUI state one,
cannot be written.

A design system speaks of ONE fill: Material 3's tonal surfaces, a brand's gradient, Fluent's acrylic, Apple's
glass. Every framework read for this change has a type for it, and .NET's word is `Brush`. The slices after this
one (#2529 frosted, #2534 glass, #2535 the window's backdrop, #2536 a shader written in C#) each add a kind to it.

It lands before the 1.0 tag (the owner, 2026-12-21): it removes members from `BoxStyle`, which is free in preview
and impossible after it.

## What Changes

- **A fill is a `Brush`**, a closed set of the vocabulary drawn through `IBrushVisitor`, so a kind a realizer cannot
  draw does not compile. `BoxStyle.Background`, `StyleDiff.Background` and `FlexNode.Background` take one, and a
  `ColorToken` converts: `Background = theme.Surface` is written as it is today, at all 311 sites.
- **The kinds**: a solid; a linear and a radial gradient; the three patterns (`GridPattern`, `DrawingPattern`,
  `ImagePattern`), which keep every member they have; and layers, painted in the order written.
- **A gradient takes any number of stops**, placed as CSS places them, on a line that is an angle, a side or
  corner, or two points of the box. It holds its end colours past its ends and mixes premultiplied in sRGB. A turn
  round a point, the other ways past the ends, the other colour spaces and a stop's midpoint are #2611's change,
  not this one.
- **Every brush says where it is laid and where it stops against the border**: under it by default, as today,
  or at its inner edge (`ClipTo`), which is the question #712's design leaves to this slice.
- **Photon draws any number of stops**, from a stop table the shader reads on Metal, on Vulkan and in the
  Reference backend, mixed as `openspec/specs/box-paint` already requires of two.
- **A state's `Background` is the whole fill** while the state is active. A solid glides to a solid, and any other
  change of fill swaps at once. On the web a box that can show a fill that is not a `SolidBrush`, layered solids included, swaps every change of
  fill at once (the design's D12).
- **A brush crosses to the browser as its kind**: the wire writes a closed set by the kind it holds, and a Server
  Action's argument reads it back.
- **An email draws a gradient** over the gradient's own mean colour, which is what a client that reads no
  gradient shows.
- **A part look's fill names roles**: `PartStyle.Background` and `PartDiff.Background` (#2568) take a `ThemeBrush`,
  a brush whose colours the theme in hand resolves.
- **BREAKING**: `BoxStyle.Gradient`, `.Glow` and `.Patterns`, `StyleDiff.Gradient`, `IPatternVisitor` and
  `PatternKind` go. `LinearGradient` and `RadialGradient` keep their names and change their shape, and
  `LinearGradient`'s `Via` goes: a third stop is a stop. The lines an upgrading app writes:

  | Before | After |
  |---|---|
  | `Gradient = new LinearGradient(a, b)` | `Background = Brush.Linear(GradientDirection.ToRight, a, b)` |
  | `new LinearGradient(a, c, direction) { Via = b }` | `Brush.Linear(direction, a, b, c)` |
  | `Glow = new RadialGradient(a, b, cx, cy, rx, ry)` | `Brush.Radial(new Point(cx, cy), RadialExtent.Dp(rx, ry), a, b)` |
  | `Patterns = [p]` | `Background = p` |
  | two or more of them | `Background = Brush.Layered(colour, patterns…, glow, gradient)`, the order they were painted in |
  | `Hover = new StyleDiff { Gradient = g }` | `Hover = new StyleDiff { Background = … }`, the whole fill |

  A fill that is a colour alone is written as before.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `box-paint`: a box's fill is a brush from a closed set; a gradient's stops, lines, spread and mix; layers; the
  stop table; where a colour and a gradient are laid.
- `interaction-states`: a state's `Background` replaces the whole fill, and what glides; a collapsed look's fill is
  a solid.
- `style-coverage`: the enumeration's scenarios name members that exist, and a kind that holds its own set.
- `hydration-contract`: a value declared as a closed set crosses as the kind it holds.
- `email-realizer`: a message draws a solid and a gradient.
- `theme-slots`: a part look's fill is a brush whose colours name roles.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): `Brush` and its kinds, `IBrushVisitor`, `BrushKind`,
  `GradientStop`, `GradientLine`, `ThemeBrush`; `BoxStyle`, `StyleDiff`,
  `FlexNode`, `Text`, `RadialExtent`, `GradientDirection`; and, with #2568, `PartStyle` and `PartDiff`.
- **The web realizer** (`eQuantic.UI.Web`): `BrushLayers` in place of `PatternLayers`, `BackgroundLayers`,
  `TokenCss`, the state rules of `WebLoweringVisitor.Containers.cs`.
- **The runtime**: the twins in `shared/vocabulary.ts` and `shared/nodes.ts`, `lowering/styles.ts`, the generated
  enums, `shared/theme-slots.ts`; the served runtime's budget is recorded again.
- **The server** (`eQuantic.UI.Server`): `EqJson` writes a closed set by its kind, and reads a brush back.
- **Photon**: the engine (`Paint`, the stop table, `Rhi`, `Sdf.slang` and its generated outputs), the Reference,
  Metal and Vulkan backends, and the emitter (`EmitVisitor.Chrome.cs`, `EmitVisitor.Text.cs`, `PatternPainter`).
  No shell changes.
- **The email realizer** (`eQuantic.UI.Email`): the box's cell.
- **eqc**: nothing of its own. The conversion from a `ColorToken` passes through on the twin, so the transpiled
  pins of the sites that write a colour do not move.
- **The SDKs and the templates**: untouched; the samples that write a gradient or a pattern are migrated.
- **Public surface**: moves, with `*REMOVED*` lines (the design lists them). **Developer surface**: none.
- **The company site** (`equantic-web`) writes `Gradient =` 93 times, `Glow =` 31 and `Patterns =` 13: its own
  pull request migrates them when it takes the version this ships in. eQuantic Family and eQuantic.Auth write nine
  between them.
- **Principles**: 4 (written once, realized per target: the visitor and #2527's suite hold it), 5 (no target's
  word: `Brush` is .NET's, the spread's values Flutter's, and nothing is named for a CSS property), 6 (Flutter
  first: its `Gradient` and `BoxDecoration` weigh most in the design, and the two-point line is theirs), 9 (the
  structural fix: a closed set and a stop table, where there were four members and a comment), 13 (in preview the
  old shape goes: no `Via`, no `Gradient` member kept beside the brush), 14 (each gap found is listed with the
  slice that closes it). It bends none.
- **Depends on**: #2527, on `main`. #2568 for the part look alone (the design says which tasks). It does not wait
  for #1947: the design says what the two share.

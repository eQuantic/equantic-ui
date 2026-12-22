# Design

Slice 3 of `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md` (#2528, under #1041). It lands
before the 1.0 tag by the owner's decision of 2026-12-21: it removes members from `BoxStyle`, a contract record,
which is free in preview and impossible after the tag. So the test of every decision below is whether the kinds
that follow (#2529 frosted, #2534 glass, #2535 the window's backdrop, #2536 and #2537 a shader written in C#) only
ADD to the shape, and whether a fill of Material 3, Fluent 2, Apple, CSS, Flutter's `Gradient` and SwiftUI's
`ShapeStyle` can each be written in it exactly as its author states it.

Every claim about the tree names the file or the command that shows it, read on `e4d1ea181`. Every claim about a
design system, a framework, a platform or a specification names the page it was read on, in "Sources", each read on
2026-12-21. What those pages say is restated here, never quoted at length; an identifier, a default and a number
are the page's own.

## Prior art

**Flutter.** A box's fill is three members of `BoxDecoration`: one `Color?`, one `Gradient?` and one
`DecorationImage?`. The class page stacks them (colour, gradient above it, image on top) and the member pages say
the colour is ignored once a gradient is set, so the fill is a colour OR a gradient, then one image. There is no
list of layers. `backgroundBlendMode` blends the colour or gradient. A `Gradient` is abstract with three kinds:
`LinearGradient` (two `Alignment`s, fractions of the box, so one gradient serves boxes of any size),
`RadialGradient` (a centre, a radius that is a fraction of the box's shortest side, and a focal point and radius)
and `SweepGradient` (a centre and two angles in radians, clockwise from the positive x axis). Each takes colours,
optional stops (none means evenly spaced, a stop below an earlier one is raised to it), a `TileMode` (`clamp`,
`repeated`, `mirror`, `decal`) and a `GradientTransform`. Two gradients interpolate (`Gradient.lerp`): the master
source samples both at the union of their stops. A `DecorationImage` has a fit, an alignment, a repeat, an
opacity, a nine-patch centre and a colour filter. Nothing on those pages or in `gradient.dart` says in which colour
space, or whether premultiplied, a gradient mixes its stops. It got there one member per need, and it costs the
author a second widget (a `Stack` of `DecoratedBox`es) the day a design has two gradients, or a tile under one.

**Jetpack Compose.** `Brush` is a sealed class: `SolidColor`, and `ShaderBrush` with the linear, radial and sweep
gradients under it. A gradient's points are absolute offsets in the drawing area (the default runs from its
top-left to its bottom-right), its stops are pairs of a fraction and a colour, and it takes a `TileMode` with the
same four values. The sweep gradient takes a centre alone and starts at three o'clock. `Brush.composite` blends
two brushes. A brush is applied as `Modifier.background(brush, shape, alpha)` and as a border
(`Modifier.border(width, brush, shape)`). The name is the one .NET uses.

**SwiftUI.** One protocol, `ShapeStyle`, with 25 conforming types on its page: colours, `LinearGradient`,
`RadialGradient`, `EllipticalGradient`, `AngularGradient`, `MeshGradient`, `ImagePaint`, `Material`, the
hierarchical and semantic styles, and `Shader`. A gradient's points are `UnitPoint`s, fractions of the shape's
bounds that are not clamped to 0..1 and that mirror in a right-to-left layout. A radial gradient's radii are
plain numbers (the page states no unit), an elliptical one's are fractions of a unit square stretched to the
bounds, and an angular one takes a start and an end angle and says how the gap between them is filled. A gradient
chooses a `Gradient.ColorSpace`, `device` or `perceptual`; which space "perceptual" is, and which is the default,
no page read states. A style takes `opacity`, `blendMode` and `shadow`, and `foregroundStyle` paints text and
symbols with any style, a gradient included. `Glass` is NOT a `ShapeStyle`: it is a modifier with a shape. It is
the model to do better than (#2451's plan, 2.2): one type for every fill, materials included. It has one renderer,
so it holds no renderer to the set, and a layered fill is a `ZStack`.

**.NET MAUI and WinUI.** `Brush` is "an abstract class that paints an area with its output" (MAUI's page), with
`SolidColorBrush`, `LinearGradientBrush` and `RadialGradientBrush`; a brush is the `Background` of any element, a
shape's `Fill` and `Stroke`, and a `Border`'s `Stroke`. Points are fractions of the area (a linear brush defaults
to the diagonal). WinUI adds `ImageBrush` and `AcrylicBrush`, a `SpreadMethod` (`Pad`, `Reflect`, `Repeat`) and a
`ColorInterpolationMode` (sRGB, the default, or linear scRGB); its radial brush has a `GradientOrigin` and an
`InterpolationSpace`. Mica is not a brush there: it is a `SystemBackdrop` of a window, and since Windows App SDK
2.0 of a `SystemBackdropElement` with bounds of its own.

**Blazor** styles with CSS and has no model of a fill to read.

**CSS** is the one author that states layers: `background-image` is a list whose first image is nearest the
person, over one `background-color`, and each layer has its own size, position, repetition, origin, clip and
attachment (Backgrounds 3). A gradient is `linear-gradient()`, `radial-gradient()` or `conic-gradient()`, each
with a `repeating-` form, over a list of colour stops with optional positions and transition hints (Images 3 and
4). Stops mix premultiplied; the space is Oklab unless the gradient names one (`in oklch longer hue`), except that
two "sRGB-interpolating" colours (hex, named, `rgb()`, `hsl()`, `hwb()`, `transparent`) mix in gamma-encoded sRGB
(Color 4, the candidate recommendation draft of 17 December 2026).

**The Design Tokens format** types a gradient as a list of stops, each a colour and a position clamped to 0..1,
and nothing else: no kind, no line, no angle. Its own issue 101 asks whether it should say more.

What they agree on, and what decides this design:

1. **A fill is one value from a small set of kinds**, and four of the five frameworks have a type for it. .NET's
   word is `Brush`.
2. **A gradient is a line and a list of stops**, and the list's rules (evenly spaced when unplaced, never
   decreasing, the end colours held past the ends) are the same in CSS and in Flutter.
3. **The geometry differs by author, and that difference is real.** CSS gives a linear gradient an angle or a
   corner, on a line through the box's centre. Flutter, SwiftUI, Compose, MAUI and WinUI give it two points of the
   box. On a box that is not square the two are different pictures (measured below), so a set that holds one
   form cannot draw the other author's gradient.
4. **Nobody holds a renderer to the set, and only CSS layers.**

What this design does better: one closed set a build holds every realizer to (a kind a realizer cannot draw does
not compile, and a member it does not draw fails #2527's suite), layers in the set itself, both geometries, and
one stated mix on every target, where Flutter's and SwiftUI's pages state none.

`docs/FLUTTER-PARITY.md`'s row for `DecorationImage` on a `BoxDecoration` (today `BoxStyle.Patterns`) and its row
for shaders apply; both are rewritten by this change.

## The start, measured

**The members** (`src/eQuantic.UI.Primitives/Nodes/BoxStyle.cs`): `Background` (a `ColorToken?`), `Patterns` (a
list of `Pattern`, a closed set with `IPatternVisitor`, #1937), `Glow` (a `RadialGradient?`: two stops, a centre as
fractions, radii in dp) and `Gradient` (a `LinearGradient?`: two stops, a third in `Via`, one of four
`GradientDirection`s), painted in that fixed order from the bottom. `StyleDiff` holds `Background` and `Gradient`.
`FlexNode.Background` is a `ColorToken?` (`Nodes/FlexNode.cs`), and `Text` takes a `LinearGradient? gradient`.

**What each target draws of them today.** The web and the Reference backend from #2527's baselines (the three
files under `tests/*/Coverage/`); Metal and Vulkan by running the suites on this Mac on 2026-12-21, Vulkan through
MoltenVK: `AGradientRunsAsTheBrowserDrawsItTests`, `MetalParityTests`, `VulkanParityTests`, `AzulejoGoldenTests`
and `StyleCoverageTests`, 94 tests, none skipped, all green, and the email's `StyleCoverageTests`, 3 green.

| Fill | The web's server | The web's twin | Reference | Metal | Vulkan | Email |
|---|---|---|---|---|---|---|
| `Background` | drawn | drawn | drawn | drawn | drawn | drawn (`background-color`, `EmailVisitor.cs`) |
| `Gradient`, two stops, four directions | drawn | drawn | drawn | drawn | drawn | not drawn (fence #2528) |
| `Gradient.Via`, `.ViaPosition` | drawn | drawn | **not drawn** | **not drawn** | **not drawn** | not drawn |
| `Glow` | drawn | drawn | drawn | drawn | drawn | not drawn (fence #2528) |
| `Patterns` (grid, drawing, image) | drawn | **lost on the wire** (#2558) | drawn | drawn | drawn | not drawn (fence #2528) |
| `Text`'s gradient | drawn | drawn | two stops | two stops | two stops | refused (a ladder) |

The third stop is lost before any backend sees it: `EmitChrome` hands `Paint.Linear` the gradient's `From` and
`To` (`EmitVisitor.Chrome.cs`), and `Paint` holds two colours (`Native.Engine/Paint.cs`). The three backends then
agree on every scene: 29 golden scenes match the Reference backend on Metal and 29 on Vulkan, and the gradient
theory (a corner's line, a colour into transparent, a half-transparent stop, a glow) passes on all three. They
agree because there is one shader source (`Shaders/Sdf.slang`) and one normative C# (`Paint.ColorAt`).

**The engine already draws a list of stops**, for a mask: `MaskStops` lays any number of `OpacityStop`s in a
float texture that every backend reads texel by texel and searches by halves (`MaskStops.cs`,
`LayerOpacityMask.cs`, `maskOpacity` in `Sdf.slang`). The vocabulary already has the gradient this slice needs,
for opacity: `OpacityGradient` is a closed set of a linear and a radial kind, with stops resolved as CSS resolves
them, an angle clockwise from "toward the top", a centre as fractions and a `RadialExtent` (#1938). This design
imitates both and invents neither.

**The two targets do not lay a gradient in the same box today.** Photon draws it across the box's bounds
(`GradientLine.Across(bounds, …)`). The web writes `background-image` with CSS's default origin, the padding box,
and its default repetition, so under a border the gradient starts again. Measured in Chrome 159: a 200 px box
with a transparent 20 px border and `linear-gradient(to right, #000, #fff)` reads 232 five pixels in (the end of
the gradient, wrapped) and 0 at the padding edge; with `background-origin: border-box` it reads 7 and 26.

**The wire writes a value as its declared type** (`tests/eQuantic.UI.Web.Tests/Coverage/TwinForm.cs`), so a
member declared as an abstract record crosses as the base's members alone. That is #2558 for a list of patterns,
and it would be every fill once `Background` is declared as `Brush`.

**The call sites**, counted with `grep -rE` over `src` and `samples` (`.cs`, outside `obj`): `Background =` 311,
`Gradient =` 16, `Patterns =` 15, `Glow =` 0, `new LinearGradient(` 4, `new DrawingPattern(` 16, `new
GridPattern(` 3, `new ImagePattern(` 2. In the consumers: eQuantic's site (`equantic-web/src`) writes `Gradient =`
93 times, 15 of them with a `Via`, `Glow =` 31 and `Patterns =` 13; eQuantic Family 5 gradients; eQuantic.Auth 4
glows; Cura and falei.pt none.

## What each author states, and how the set holds it

| The author's fill | In the set |
|---|---|
| Material 3's surface roles (`surface`, `surfaceDim`, `surfaceBright`, the five `surfaceContainer` roles) | a solid of the role's token; in a recipe, a `ThemeColor` |
| Material 3's tonal elevation: `surfaceTint` at an alpha of `((4.5 × ln(dp + 1)) + 2) / 100` composited over `surface`, which Compose returns as ONE colour, and which its components no longer use by default (the container roles replaced it in 1.3.0) | a solid: the composite is `ColorToken.Over`, #2568's |
| Material 3's state layer: the content colour at 0.08, 0.1, 0.1 or 0.16 over the container | a solid composite; over a container that is not solid, a layer |
| A gradient in Material 3 | none is stated: no token file and no component default of Compose's `material3` holds one |
| Fluent 2's solid and smoke | solids (smoke is `colorBackgroundOverlay`, black at 0.4 or 0.5) |
| Fluent 2's acrylic | #2529's kind. On Windows it IS a brush with a tint, a tint opacity, a luminosity opacity and a fallback colour |
| Fluent 2's mica | #2535's kind. The layers over it are low-opacity solids, so a layered brush over it |
| Fluent's skeleton shimmer, `linear-gradient(to right, stencil1 0%, stencil2 50%, stencil1 100%)` | `Brush.Linear(GradientDirection.ToRight, stencil1, stencil2, stencil1)` |
| Apple's system and grouped backgrounds, and its fills | solids, each a semantic colour (the fills carry alpha) |
| Apple's standard materials and Liquid Glass | #2529's and #2534's kinds; the dimming layer under clear glass is a solid under it |
| SwiftUI's `LinearGradient(startPoint:endPoint:)`, Flutter's `LinearGradient(begin:end:)`, MAUI's and WinUI's `StartPoint` and `EndPoint` | `GradientLine.Between` |
| SwiftUI's `RadialGradient(center:startRadius:endRadius:)` | `RadialExtent.Dp(end, end)`, the start radius as the first stop's offset |
| SwiftUI's `EllipticalGradient`, WinUI's `RadiusX` and `RadiusY` | `RadialExtent.Fraction` |
| Flutter's `RadialGradient(radius:)` centred | the circle of `ClosestSide`, offsets scaled by twice the radius |
| SwiftUI's `AngularGradient`, Flutter's `SweepGradient`, CSS's `conic-gradient` | `Brush.Conic`: a sweep between two angles is the turn's fraction its offsets name |
| Flutter's and Compose's `TileMode`, WinUI's `SpreadMethod`, CSS's `repeating-` forms | `GradientSpread` |
| CSS's `in <space>`, SwiftUI's `colorSpace`, WinUI's `ColorInterpolationMode` | `ColorInterpolation` |
| CSS's stop list: positions, a stop with two positions, a transition hint, a hard stop | `GradientStop`: two stops of one colour, `Midpoint`, two stops at one offset |
| CSS's list of background layers | `Brush.Layered`, written the other way round |
| Flutter's `DecorationImage`, SwiftUI's `ImagePaint`, WinUI's `ImageBrush` | `ImagePattern`, as today |
| The Design Tokens gradient | any gradient kind's stops; the kind and the line are the consumer's, as the format leaves them |

What the set does NOT hold after this slice is in "Gaps this found". Each is a kind or a member that arrives
beside what is here and reshapes nothing.

## Decisions

### D1. A fill is a `Brush`: a closed set, a visitor, a kind as data

`Brush` is an abstract record of the vocabulary, closed as `Pattern` and `OpacityGradient` are (a `private
protected` constructor and dispatch). A realizer draws one through `IBrushVisitor<TState, TResult>`, one method
per kind, so a kind a realizer does not draw does not compile. `BrushKind`, an append-only enum, is what a brush
carries where only data travels, and the runtime's twin switches on it with an exhaustive check.

The kinds of this slice:

| Kind | What it is |
|---|---|
| `SolidBrush` | one `ColorToken` |
| `LinearGradient`, `RadialGradient`, `ConicGradient` | under the abstract `Gradient`: stops, a spread and a mix (D4 to D8) |
| `GridPattern`, `DrawingPattern`, `ImagePattern` | under `Pattern` and `ArtworkPattern`, as they are today. Their `Area` and `ClipTo` move up to `Brush` (D10) |
| `LayeredBrush` | brushes over one another (D3) |

`IPatternVisitor`, `PatternKind` and `Pattern.PatternKind` go: their three methods and three values join the
brush's. `LinearGradient` and `RadialGradient` keep their names and change their shape (a record of the set,
where each was a struct of two colours).

A brush is written through `Brush`'s static factories, which is the idiom the issues after this one already use
(`Brush.Layered`, `Brush.Frosted`): `Brush.Linear`, `Brush.Radial`, `Brush.Conic`, `Brush.Layered`. A pattern keeps
its constructor.

**Every brush answers its colours.** `Brush.Colors` is every `ColorToken` the brush paints with, in a stated
order, and `Brush.WithColors(colors)` is the same brush painted in others. Both are abstract, so a kind added
later cannot leave them out. Three things are built on them and on nothing else: `Brush.WithOpacity` (each
colour's alpha scaled, Flutter's `Gradient.withOpacity`), the part look's roles (D12), and the day a brush glides
to another of its shape. A raster tile states no colour, so `WithOpacity` leaves it as it is, which is the limit
#1937 recorded: no browser fades one layer of a background.

Why a class hierarchy and not a struct: the set has to stay open to kinds with payloads of their own (a shader's
record), and a visitor is the tree's instrument. It costs an object per filled box, since `Background =
theme.Surface` now builds a `SolidBrush`. `BoxStyle` loses two nullable structs and a reference in exchange, so
task 1.2 measures both (`Unsafe.SizeOf<BoxStyle>()`, and the bytes a built box allocates) before anything else
is written, as #507 measured `StyleDiff`.

### D2. Where a brush is taken, and a colour still converts

`BoxStyle.Background`, `StyleDiff.Background` and `FlexNode.Background` are a `Brush?`. A `ColorToken` and a
`ColorToken?` both convert implicitly (a null token is no brush: C# lifts no conversion to a reference type, so
the second operator is declared), and `Background = theme.Surface` is written as it is today. `BoxStyle.Gradient`,
`.Glow` and `.Patterns` and `StyleDiff.Gradient` go. `null` is still "paints nothing", which is what the web's
`pointer-events: none` rule reads (`PaintsNothing`).

`Text`'s parameter becomes `Gradient? gradient`: a text is painted in a colour or along any gradient of the set.

On the twin the conversion passes through (`[ConversionPassesThrough]`, as `SizeValue` from a number does): the
twin's `background` is a token or a brush and the lowering reads a bare token as a solid. So no page module grows
by a call per fill, and the transpiled pins of the 311 sites do not move.

`BoxStyle.Foreground` stays a `ColorToken`. Whether the ink a box hands down is a brush too is open question 2.

### D3. Layers, in the order they are painted

`Brush.Layered(a, b, c)` paints `a` first and `c` last, on top: the order `BoxStyle.Patterns` and a `Stack`
already have. A layered brush inside another is flattened where it is built, and an empty list is refused. The
fixed order of today (colour, patterns, glow, gradient) is therefore written out:

```csharp
// before
Background = theme.Surface, Patterns = [grid], Glow = glow, Gradient = sheen
// after
Background = Brush.Layered(theme.Surface, grid, glow, sheen)
```

CSS writes its list the other way (the first is on top, read in Backgrounds 3), so the web's lowering reverses
the list, as `BackgroundLayers` already does for the patterns.

A kind that reads what is behind the box (frosted, glass, the window's backdrop) is a layer like another. Where
in the list it may stand is its own slice's to refuse at construction: nothing here fixes it.

### D4. A gradient is a list of stops, resolved as CSS resolves them

```csharp
public readonly record struct GradientStop(ColorToken Color, float? Offset = null)
{
    public float Midpoint { get; init; } = 0.5f;
}
```

- A `ColorToken` converts to a stop, so `Brush.Linear(line, a, b, c)` is three colours evenly spaced, which is
  what a bare list means in CSS, in Flutter and in SwiftUI.
- `Gradient.Resolved` is the list every target draws, by the four steps of CSS Images 4's fix-up: the first stop
  without an offset takes 0 and the last 1; an offset below an earlier one is raised to it; a run without offsets
  is spaced evenly between its neighbours. An offset may lie outside 0..1, as a CSS stop may. Two stops at one
  offset are a hard step. Before the first stop the colour is the first's, and after the last the last's.
- One stop is a gradient (Images 4 allows it), and it draws as its colour.
- `Midpoint` is where, between the stop before and this one, the mix is half-way: CSS's transition hint, as a
  fraction of that span. Half is a straight mix; elsewhere the weight is `P ^ log_H(0.5)`, Images 4's formula.
- A number is refused where the gradient is built, naming its parameter: no stops, an offset that is not finite or
  past the bound `OpacityGradient.MaxMagnitude` already sets, a midpoint outside 0 to 1 exclusive.
- Two gradients are equal when their stops are, in order, as `OpacityGradient` compares.

The colour is first and the offset optional, where `OpacityStop` puts a required offset first. They differ
because a colour stop is usually unplaced and an opacity stop never is.

### D5. A linear gradient's line: an angle, a side or corner, or two points

`GradientLine` is a value with a kind and its numbers, as `RadialExtent` and `TileLength` are:

| Form | The line |
|---|---|
| `GradientLine.Angle(degrees)` | CSS's: through the box's centre, clockwise from "toward the top", as long as `abs(W × sin A) + abs(H × cos A)`, so the corners take the end colours. `LinearOpacityGradient.Axis` already computes it |
| a `GradientDirection`, which converts | CSS's `to <side>` and `to <corner>`. The enum gains `ToLeft`, `ToTop`, `ToTopRight` and `ToTopLeft` (appended). A corner's line is the one `openspec/specs/box-paint` already requires |
| `GradientLine.Between(start, end)` | two points as fractions of the box, the rule `ArtworkPattern.Anchor` and `Image.FocalPoint` follow. Offset 0 is at the first and 1 at the second, and a colour is constant along lines perpendicular to it in dp. Flutter's, SwiftUI's and Compose's |

The third form is why this is a type and not a number. Measured in Chrome 159 on a 400 by 240 box, black to
white: `to bottom right` reads 128 at the top-right corner, and a gradient between the top-left and bottom-right
corners reads 188 there. A design handed over as "top leading to bottom trailing" is the second, and only on a
square is it the first.

The internal helper `GradientLine` of `eQuantic.UI.Native.Components` takes another name.

### D6. A radial gradient is centred and sized as a mask's already is

`Brush.Radial(center, extent, stops)`: the centre as fractions of the box and the size a `RadialExtent`, both as
`RadialOpacityGradient` has them, with CSS's defaults (the centre, the farthest corner). `RadialExtent` gains the
CIRCLE of each of its four sizes (CSS's `circle closest-side`: one radius, the distance to that side or corner),
as four appended kinds, so a mask gains them too. The radii of an extent on a box are computed once, on
`RadialExtent`, for both sets: `RadialOpacityGradient.Radii` moves there.

### D7. A conic gradient turns round a point

`Brush.Conic(center, from, stops)`: offsets are fractions of one turn, starting at `from` degrees clockwise from
"toward the top" and turning clockwise, as CSS's does. Flutter's and Compose's sweep starts at three o'clock,
which is `from: 90`. Measured in Chrome 159: `conic-gradient(from 90deg, #f00, #00f)` reads (191, 0, 63) below
the centre, (128, 0, 127) to its left and (63, 0, 191) above it.

### D8. Past its ends a gradient holds, repeats, mirrors or stops

`Gradient.Spread` is a `GradientSpread`: `Clamp` (the default: the end colours hold), `Repeat` (CSS's
`repeating-` forms: the stops again, shifted by the distance from the first to the last), `Mirror` (back and
forth) and `Decal` (nothing is painted outside the stops). The four are Flutter's and Compose's; WinUI and SVG
have the first three. `Mirror` and `Decal` are no CSS keyword and are still exact there: a mirrored gradient is
its stops followed by their reverse, repeated, and a decal is a transparent hard stop at each end. Both measured
in Chrome 159.

### D9. A gradient mixes premultiplied, in the space it names

`Gradient.Interpolation` is a `ColorInterpolation`: an `InterpolationSpace` and, for a space with a hue, a
`HueArc` (`Shorter`, the default, `Longer`, `Increasing`, `Decreasing`). The default is `Srgb`, premultiplied,
which is what `openspec/specs/box-paint` already requires of two stops and what CSS Color 4 requires of the
colours a `ColorToken` holds. The mix is always premultiplied, as every CSS gradient's is.

The spaces: `Srgb`, `SrgbLinear`, `Oklab`, `Oklch`, `Lab`, `Lch`, `Hsl`, `Hwb`. Two things CSS names are left out,
each for a stated reason, and the enum is append-only:

- **`xyz`, `xyz-d65`, `xyz-d50` and `display-p3-linear` are `SrgbLinear`.** A straight line between two colours
  is the same line under any linear change of basis, and each of these is one from linear sRGB. Measured in
  Chrome 159, red to blue: `in xyz` and `in srgb-linear` both read (187, 0, 187) at the middle and (224, 0, 137)
  at a quarter.
- **The wide-gamut encodings** (`display-p3`, `a98-rgb`, `prophoto-rgb`, `rec2020`) arrive when a `Color` can
  hold a colour outside sRGB. Today none can, and no handoff read asks for one.

### D10. A brush says where it is laid and where it stops against the border

#712's design leaves this question here: a fill runs under the border, "as today and as CSS's default", or stops at
its inner edge, and that is a placement of the fill. A pattern already states one, so the two members that state
it move up from `Pattern` to `Brush`, and every kind has them:

- **`ClipTo` is where a fill stops.** The border area by default, for every kind: the fill runs to the box's edge,
  under the border, as every box in the tree is drawn today, as CSS clips a background and as Flutter paints a
  decoration. `ClipTo = BoxArea.Padding` stops it at the border's inner edge. Both are stated by an author: WinUI's
  `BackgroundSizing` is `OuterBorderEdge` or `InnerBorderEdge`, and its `Border` and `Control` default to the
  inner edge, where CSS defaults to the outer one. So neither can be the only answer, and a translucent stroke over
  a fill is drawn as its language draws it.
- **`Area` is where a brush is laid**: where a gradient's line and centre are measured and a tile starts. The
  border area by default for a solid and a gradient, which is where Photon draws them today and where Flutter,
  SwiftUI and Compose lay a fill; the padding area by default for a tile, as #1937 and #1939 settled it. So the web
  writes `border-box` as a gradient layer's origin when its box has a border, and the wrapped gradient measured
  above goes. Photon does not change.
- **One case differs between the targets, and is a gap**: a gradient whose author states `Area = BoxArea.Padding`
  (or `Content`) and leaves `ClipTo` at the border area, on a box with a border. Photon holds the end colours under
  the border, as D8's `Clamp` reads. The web writes `padding-box` as the layer's origin, and CSS repeats a
  background image outside its positioning area, so under the border it draws the gradient again from its other
  end. CSS has no clamp for a layer: drawing it there needs the stops rewritten against the border's width, which
  neither a corner direction nor a radial extent can express. Nothing in the tree states it.
- A tile's `Attachment` stays a pattern's.

**The three areas against #712's border**, so the two designs say one thing. The border area is the box's edge,
whatever the border's alignment: a border outside the edge lies beyond every fill. The padding area is the border
area less each side of a border that is inside the edge and in the layout (#712's default). A border that is
centred, outside or an overlay takes nothing from it: #712 draws each of them over the box, and on the web each
is an outline, so CSS's padding box is the whole box there too. The content area is the padding area less the
padding. `PatternPlacement.Of` is the one place Photon computes them, and #2482's inner shadow takes the same
padding area ("the box inside the room its border takes").

### D11. One normative answer, in the vocabulary, and one stop table in the engine

`Gradient.ColorAt(t, mode, contrast)` is the colour at a position along the gradient, `[ServerOnly]`, as
`OpacityGradient.OpacityAt` is: the stops, the midpoints, the space and the arc. `Gradient.Sampled(mode,
contrast)` is the list a target that can only mix premultiplied in sRGB draws: the resolved stops themselves when
the space is `Srgb` and every midpoint is half, and otherwise those stops subdivided until a straight mix between
neighbours is within half a level of 255 of `ColorAt` everywhere. Photon, an email and the web's one image form
(D13) draw `Sampled`. The browser computes the rest itself from the CSS it is handed.

So every colour space and every midpoint costs the engine nothing: it draws one thing, a table of premultiplied
sRGB stops.

- `Paint` gains the conic kind, a spread and a stop table. The table is a data texture laid out as `MaskStops`
  lays a mask's, read by `Load`, never through a sampler, and searched by halves, so a hard stop stays hard and
  a pixel costs `O(log N)`. Past the texture any device holds, the list is resampled, never refused.
- **Two stops in sRGB with `Clamp` keep the path they have**, in the uniforms, so every golden of today holds
  byte for byte and the common gradient costs no texture.
- A glyph run tinted by a gradient reads the same table.
- The Reference backend's C# is normative and `Sdf.slang` transliterates it, as that file does for a mask and a
  tile. `scripts/generate-shaders.sh` is the one writer of the generated shaders.

### D12. A state's `Background` is the whole fill, and what glides

- A diff's `Background` REPLACES the box's fill while the state is active. A diff used to swap the colour and the
  gradient apart and leave the glow and the patterns, which no author's state does. A state that keeps a layer
  restates it.
- A solid that becomes another solid glides, on both targets, as `background-color` and Photon's colour clock do
  today. Any other change of fill swaps at once on both: CSS types `background-image` as discrete (Backgrounds 3),
  and Photon does the same so the two agree. "Gaps this found" names the slice that makes a gradient glide.
- `BoxStyle.Collapsed` refuses a `Background` that is not a solid, where it refused a `Gradient`: a collapse
  blends, and only a colour blends.
- A `Vector`'s hover reads its diff's `Background` as the shape's fill (`EmitVisitor.Media.cs`,
  `WebLoweringVisitor.Graphics.cs`). It takes a solid and refuses another kind where the node is built.

### D13. The web: one layer per brush, in CSS's own words

`BrushLayers` implements `IBrushVisitor` in place of `PatternLayers`, and `backgroundEntries` in
`lowering/styles.ts` is its twin, byte for byte.

- A solid at the bottom of the fill is `background-color`. Anywhere else it is an image of one colour
  (`linear-gradient(c, c)`: two equal stops, since a gradient of one stop is drawn only since Chrome 135,
  Firefox 136 and Safari 18.4, in 2025).
- A gradient is its CSS function with its stops as written: `repeating-` for `Repeat`, `in <space>` only when the
  space is not `Srgb`, a midpoint as a hint. Gradient interpolation spaces are Baseline widely available since
  2026-12-11 (Chrome 111, Firefox 127, Safari 16.2); the page already needs `light-dark()` (Chrome 123, Firefox
  120, Safari 17.5), which is newer in two of the three.
- **`GradientLine.Between` has no CSS function, and is drawn exactly anyway.** A line along one axis is `to
  right` or `to bottom` with its offsets rescaled. A diagonal one is an SVG image with no intrinsic size and
  `background-size: 100% 100%`, whose `linearGradient` is in `userSpaceOnUse` with its points in percent: the
  percentages resolve against the box, so the line is the two points in pixels. Measured in Chrome 159: a 400 by
  240 box reads 0, 188, 68 and 254 at its four corners, and a 240 by 400 one 68 and 187, as the arithmetic says.
  An SVG paint server mixes straight, so the image's stops are `Sampled`. It varies by mode and contrast through
  the custom properties a tile already uses.
- A state's rule writes every background list, and `background-image: none` when the state's fill has no image
  layer, so nothing of the base shows through.

### D14. A brush crosses to the browser as its kind (#2558 closes here)

`EqJson` writes a value whose declared type is a closed set of the vocabulary as the kind it holds, a list of
them element by element: System.Text.Json's own polymorphism, set by one resolver modifier that finds the closed
sets in the assembly and names none. The browser already revives a closed hierarchy from the kind it writes as
data (`$kindOf` in `utils/hydrate.ts`, `DeclaresItsKind` in `HydrationSpec.cs`). A solid whose `Area` and
`ClipTo` are both the border area crosses as the token it holds, so the bytes of every fill written before do not
change. A solid that states another area crosses as the other kinds do, with its kind, colour and areas: as a bare
token it would arrive running under the border again. The crossing is one way, to the browser: the server cannot
read a value typed `Brush` back (only a `SolidBrush` from its token), which no page's state or action asked of it
before this slice.

#2558's list of patterns no longer exists, a list of brushes (a layered brush's) crosses whole, and a crossing
test writes every kind and reads it back. `TwinForm`'s loss check then finds nothing under `Background`, and the
web's baseline loses its `BoxStyle.Patterns.*` line.

### D15. An email draws a colour, and a gradient over its own colour

An email writes a solid as it does today. A gradient is written twice on the cell: as one colour (`background-color`, the
gradient's mean over its stops, the colour CSS Images 3 gives a gradient too small to draw) and, over it, as
`background-image` with the `Sampled` stops in the plain syntax. The plan said "a gradient's first stop"; this is
closer to the author and costs nothing, since a client that cannot read the function drops it and keeps the
colour.

That is a ladder, with its evidence: caniemail's data (API 1.0.4, updated 2026-09-16) lists `linear-gradient()`
as drawn by Apple Mail and Gmail and not by any Outlook, Yahoo or AOL, and `background-color` as drawn by every
client it tests. A tile in an email, and a brush's `Area` and `ClipTo` there, are fences on #2556, which decides
the rest of a message's cell.

### D16. A part look's fill is a `ThemeBrush`

This is the gap #2568's design names for this slice. `PartStyle.Background` and `PartDiff.Background` become a
`ThemeBrush?`, the mirror of `Brush` as `ThemeColor` is of `ColorToken`: a brush whose colours the theme in hand
resolves.

```csharp
Background = ColorRole.Base                                            // a role: a solid
Background = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base)  // Material's hovered state layer
Background = brand                                                     // a ColorToken: a literal
Background = Brush.Linear(GradientDirection.ToRight, brandA, brandB)   // a brush of the theme's own tokens
Background = ThemeBrush.Of(sheen, ColorRole.Base, ColorRole.Pressed)   // a brush, its colours from the theme
Background = ThemeColor.None                                           // no fill, over a look that states one
```

- It converts from a `ThemeColor`, a `ColorRole`, a `ColorToken` and a `Brush`, so every line #2568 wrote
  compiles as it is, and a theme that states a gradient of its own tokens writes the brush.
- It is named by the convention #2482's design set for the three slices (`ThemeShadow`, `ThemeBorder`): the
  `Theme…` twin of a value that holds a `ColorToken`. Those two mirror their value member by member. A brush is a
  closed set of kinds, eight now and twelve after #2536, so its twin is ONE type, the shape and its colours, and
  no kind added later owes a twin.
- `ThemeBrush.Of(shape, colors)` is the general door: the shape, with the colours `Brush.Colors` lists replaced
  in order by these. It is one member for every kind, the ones after this slice included (a frosted brush's
  tint, a shader's colours), and a kind's own factory beside it is additive when a language's recipe wants one.
- `Resolve(theme, variant)` answers a `Brush?` by `WithColors`, and `PartStyle.ApplyTo` calls it. A look that
  states no `Disabled` is dimmed with `WithOpacity`, as #2568's D4 dims a colour.
- **No node holds a `ThemeBrush`, and `Brush` holds tokens alone**, so #2568's rule stands as written: no
  realizer learns of a role. A `Brush` that could name a role would have made each of the 3 members that take
  one refuse it at run time; two types refuse it when the app compiles.
- `PartStyleMirrorTests` reads a `Brush` as a `ThemeBrush`, and its baseline loses the `later` lines of
  `Gradient`, `Glow` and `Patterns`. `ThemeBridge.SlotValue` gains the form: a solid as the `ThemeColor` it is,
  so no slot written before changes a byte, and another kind as the brush and its colours.
  `NoShippedThemesSlot_CopiesOneOfItsRoles` reads the colours of a slot's brush.

### D17. The suite asks about every kind

`StyleSurface` already asks about every concrete kind of an abstract record a member takes. Three things move:
a kind that holds brushes of its own (a layered one) is sampled with a layer of each other kind and is not
descended again; `FlexNode`'s own style members get a stage; and the scenario that names
`BoxStyle.Gradient.Via` names a member that exists.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| A kind | `BrushLayers` and its twin | `BrushPainter` | the cell's declarations | `IBrushVisitor`; `assertNever` on `brushKind` |
| A member of a kind | lowered, cross-pinned with the twin | the Reference backend's pixels | the markup | #2527's suite, each baseline losing its #2528 lines |
| A gradient of any stops | the CSS function | the stop table | the mean, and the function | Chrome 159's readings as assertions, on the Reference backend, Metal and Vulkan |
| A space, a midpoint | `in <space>`, a hint | `Sampled` | `Sampled` | `ColorAt` against Chrome's readings; a cross-pin golden |
| `Between` | a CSS line, or the SVG image | two points | the function when it has one | the corner readings above, on both targets |
| Layers | the lists, reversed | painted in order | the bottom colour and the top gradient | one golden both targets are compared with |
| Where a brush stops | `background-clip` and `background-origin`, by layer | the area's rounded rectangle, from `PatternPlacement` | a fence under #2556 | a translucent border over a fill at both values of `ClipTo`, a pixel under the border asserted on each target |
| The crossing | every kind written and read back | | | a crossing test; `TwinForm` finds no loss |
| A part look | resolved before lowering | resolved before the emit | the same | `PartStyleMirrorTests`; the recoloured-role tests |

**What a target itself cannot do**, each with its evidence, and nothing else is a fallback here:

- **An email client that draws no gradient** (every Outlook, Yahoo and AOL in caniemail's data): the gradient's
  mean colour.
- **A raster tile cannot be faded** by a brush's opacity on the web, so it is on no target (#1937).
- **A browser older than Baseline's gradient interpolation** drops a declaration that names a space. The only
  browsers that draw `light-dark()` and not this are Firefox 120 to 126.

## The surface that moves

- `eQuantic.UI.Primitives`, arriving: `Brush`, `BrushKind`, `IBrushVisitor<TState, TResult>`, `SolidBrush`,
  `Gradient`, `ConicGradient`, `LayeredBrush`, `GradientStop`, `GradientLine`, `GradientSpread`,
  `ColorInterpolation`, `InterpolationSpace`, `HueArc`, `ThemeBrush`; four values of `GradientDirection` and four
  of `RadialExtentKind`, appended; `RadialExtent`'s circles and its radii on a box.
- Changing shape: `LinearGradient`, `RadialGradient`, `Pattern` (now a `Brush`, its `Area` and `ClipTo` declared
  on `Brush`), `BoxStyle.Background`,
  `StyleDiff.Background`, `FlexNode.Background`, `Text`'s `gradient`, `PartStyle.Background`,
  `PartDiff.Background`.
- `*REMOVED*`: `BoxStyle.Gradient`, `.Glow`, `.Patterns`; `StyleDiff.Gradient`; `IPatternVisitor`; `PatternKind`;
  `Pattern.PatternKind` and `Pattern.Accept`'s old signature; `LinearGradient`'s `From`, `To`, `Direction`, `Via`
  and `ViaPosition`; `RadialGradient`'s six members; `RadialOpacityGradient.Radii`.
- The runtime: the twins in `shared/vocabulary.ts` and `shared/nodes.ts`, `lowering/styles.ts`, the generated
  enums, `shared/theme-slots.ts`. The engine: `Paint`, `Rhi`, `Sdf.slang` and its three generated outputs.
- The developer surface outside C#: nothing.
- The lines an app meets:

| Before | After |
|---|---|
| `Background = colour` | the same |
| `Gradient = new LinearGradient(a, b)` | `Background = Brush.Linear(GradientDirection.ToRight, a, b)` |
| `new LinearGradient(a, c, direction) { Via = b }` | `Brush.Linear(direction, a, b, c)`; with a `ViaPosition`, `new GradientStop(b, position)` |
| `Glow = new RadialGradient(a, b, cx, cy, rx, ry)` | `Brush.Radial(new Point(cx, cy), RadialExtent.Dp(rx, ry), a, b)` |
| `Patterns = [p]` | `Background = p` |
| any two of them | `Background = Brush.Layered(colour, patterns…, glow, gradient)`, the old order written out |
| `Hover = new StyleDiff { Gradient = g }` | `Hover = new StyleDiff { Background = … }`, the whole fill |
| `Text(…, gradient: new LinearGradient(a, b))` | `Text(…, gradient: Brush.Linear(GradientDirection.ToRight, a, b))` |

## How it depends on what is open beside it

- **#1947** (a raster source never decides an atomic class by its hash alone; open, not this lane's, designed on
  2026-12-21 on `fix/a-raster-source-never-names-a-shared-class`). This slice does not wait for it. An image tile
  lowers to the same declaration through the same sheet, so until #1947 lands the exposure is the one `main` has,
  wider by one path: a state's `Background` can hold an image tile, so an app-written source can reach a STATE's
  rule, where today only the base's can. #1947's design makes a declaration own its class where the class is
  made, in both sinks, so a brush inherits the fix wherever it lowers, a state's rule included. Whichever lands
  second keeps the test of that path (task 4.8). The image form of D13 holds stops and colours and no source an
  app writes, and its gradient's id is local to its own document.
- **#2558** closes here (D14).
- **#2568** (`PartStyle`, `PartDiff`, `ThemeColor`; designed, being implemented). Every group of the tasks but 8
  stands on `main` as it is. Group 8 needs #2568 on `main`. If this lands first, #2568 takes `ThemeBrush` in its
  own pull request, and its mirror baseline never gains the three `later` lines.
- **#2480** (a token's pairs per contrast level). A brush's colours are tokens, resolved as a token is. The
  legs a varying image layer writes are however many #2480 lands.
- **#2482 and #712** (a shadow, a border; designed on 2026-12-21 on
  `feat/a-shadow-and-a-border-as-their-author-states-them`, both read for this design). The three agree on:
  - **the part look's twins**: `ThemeColor`, `ThemeShadow`, `ThemeBorder` and `ThemeBrush`, each converting from
    its literal and answering it from `Resolve(IAppTheme, Variant)`, under #2482's one rule of the mirror test;
  - **where a fill stops** (D10), which #712's D9 leaves to this slice;
  - **the paint order of a box**: the outer shadows, the brush's layers from the first to the last, the inner
    shadows "over every layer of the box's fill and under its border", then the border;
  - **a brush on a border or a shadow** is one additive member of `Border` and of a shadow after this slice
    (#712's D9, #2482's D9). A side and a shadow keep a colour.
  - **two requirements this change and #712's both restate.** `interaction-states`' "A hover applies every member of
    its diff on every target" and "A collapsed look interpolates or is refused" are modified by both. A MODIFIED block replaces
    its requirement whole, so the change archived second restates it from the spec as it then is. The CLI refuses
    a block that drops a scenario the spec holds, which is the guard (task 10.4).
  - All three rewrite `EmitChrome` and `DiffDeclarations`; each lands whole and the later ones rebase.
  - **#2608**, the engine's scissor, which #2482's design found: on Metal and Vulkan every command is a pass over
    the whole surface, so each layer of a brush costs one, as each fill member does today. It is not this slice's
    blocker, since a fill of today's members costs what it cost. It is what makes a list of layers affordable, and
    task 5.8 measures a layered fill before and after it.
- **#2529, #2534, #2535, #2536**: each adds a kind, a method of the visitor, a value of `BrushKind`, and its
  answer to `Colors` and `WithColors`. `BoxStyle.BackdropBlur` stays until #2529.

## Gaps this found, each for another slice

Each is ours, none is a target's, and each ADDS a kind or a member.

| The gap | Evidence | What closes it |
|---|---|---|
| A layer blends with what is under it in another mode | CSS's `background-blend-mode` (16 modes, the layers blended as an isolated group); Flutter's `backgroundBlendMode`; Compose's `Brush.composite`; SwiftUI's `blendMode` on a style; Windows' acrylic, whose shipped recipe is a luminosity blend and a colour blend | a `Blend` member of a brush, and the box's fill composited as one group on Photon. New, under #1041, before #2529, which needs two of the modes |
| A brush glides to another of its shape | Flutter's `Gradient.lerp` | colours interpolated through `Colors` and `WithColors` on Photon, registered custom properties on the web. New, under #2451 |
| A radial gradient's focal point | Flutter's `focal` and `focalRadius`; WinUI's `GradientOrigin` | a member of `RadialGradient`; the web draws it as the SVG image of D13 |
| A gradient that follows the reading direction | SwiftUI's `UnitPoint` mirrors in a right-to-left layout; Flutter's `AlignmentDirectional` | directional forms of `GradientLine` |
| A gradient's own transform | Flutter's `GradientTransform`; Compose's `ShaderBrush.transform` | a member of `Gradient` |
| A mesh gradient | SwiftUI's `MeshGradient` (iOS 18) | a kind, with a stated fallback where a target has none, as a shader's |
| A region of an image as the tile; a nine-patch | SwiftUI's `ImagePaint.sourceRect`; Flutter's `centerSlice` | members of `ImagePattern` |
| A radial radius as a fraction of the shortest side, off centre | Flutter's `RadialGradient.radius` | a form of `RadialExtent`; no browser primitive measures the shortest side, so the web's leg needs its own answer |
| The ink as a brush, and Apple's hierarchical styles | SwiftUI's `foregroundStyle` | #2454's plan, with vibrancy (open question 2) |
| A border, or a shadow, painted with a brush | MAUI's `Border.Stroke`; Compose's `border(width, brush, shape)` and its `Shadow` | one member of `Border` and of a shadow once the brush exists, as #712's and #2482's designs say; a side keeps a colour |
| A mask's line is an angle alone | `LinearOpacityGradient` | it takes a `GradientLine`, one more break of this kind |

## Measured, and not

Measured for this design, on 2026-12-21:

- The suites on the three backends and in an email, above.
- In Chrome 159 (headless, a page written for each): the corner and two-point readings of D5; the wrapped
  gradient of "The start"; a solid as an image layer over a gradient ((128, 0, 0) and (255, 127, 127) at the two
  ends of 50% red over black to white); the conic readings of D7; a repeating gradient's period; the mirror and
  the decal of D8; the two linear spaces of D9; `in oklch` red to blue at the middle, (185, 0, 194), and with
  `longer hue`, (0, 146, 0); `in oklab`, (140, 83, 162); `in hsl`, (254, 0, 255); a hint at 20%, which reads
  (126, 0, 128) there; red, transparent, blue over white, which reads (255, 128, 128) and (127, 127, 255) at the
  quarters; five stops on 30 degrees on a 400 by 240 box, which reads (255, 2, 0) at its bottom-left corner,
  (0, 255, 0) at its centre, (249, 255, 0) at (100, 200) and (0, 7, 248) at (300, 40); and the circle of
  `closest-side` at 25% 50%, which reads 128 at 50 px and 254 at 100.
- caniemail's data file, read whole for the ten features D15 rests on.
- The call sites and the consumers, by the commands above.

Not measured, and each is a task: the SVG image form in Firefox and Safari; the bytes a built box allocates
before and after; how many of the 311 sites hand a `ColorToken?`; the mean colour's arithmetic against a client;
the subdivision `Sampled` needs for each space (how many stops half a level costs). No line of code was written,
and nothing was drawn on a device.

## Open

Settled on 2026-12-21 by the epic's session, unless the owner objects:

1. **Two pull requests.** Groups 1 to 5 and 7 to 10 are this slice, #2528. Group 6 (the conic kind, `GradientSpread`,
   `ColorInterpolation`, `Midpoint`) is [#2611](https://github.com/eQuantic/equantic-ui/issues/2611), 8 points, under
   #1041. Its conic kind adds a method to `IBrushVisitor`, so whether it lands before the tag is asked of the owner.
2. **The ink** stays a colour in `BoxStyle.Foreground`, and a text takes a gradient by its own parameter. A brush ink
   can arrive beside it in `ContentStyle` when #2454 designs Apple's hierarchical styles.
3. **The names** stand: `Brush`, `GradientSpread`, `ColorInterpolation`, `InterpolationSpace`, `HueArc`, `Midpoint`,
   `GradientLine.Between`, `LayeredBrush`, `ThemeBrush`.
4. **A layer's blend mode** is [#2612](https://github.com/eQuantic/equantic-ui/issues/2612), under #1041, before #2529.

Still open:

5. **Which space SwiftUI's `perceptual` is.** Unstated on every page read. The HIG package's plan (#2454)
   measures it against SwiftUI's rendering before it writes `Oklab`.

## Sources, each read on 2026-12-21

- CSS Images 3 (candidate recommendation draft, 18 December 2023), sections 3 to 3.4.3:
  <https://www.w3.org/TR/css-images-3/>
- CSS Images 4 (working draft, 30 September 2025), sections 3 and 11, and the editor's draft compared with it:
  <https://www.w3.org/TR/css-images-4/>, <https://drafts.csswg.org/css-images-4/>
- CSS Color 4 (candidate recommendation draft, 17 December 2026), chapter 13:
  <https://www.w3.org/TR/css-color-4/#interpolation>
- CSS Backgrounds and Borders 3, the layering and `background-image` sections:
  <https://www.w3.org/TR/css-backgrounds-3/#layering>
- Compositing and Blending 1, `background-blend-mode`: <https://www.w3.org/TR/compositing-1/#background-blend-mode>
- CSS Backgrounds and Borders 3, `background-image`'s property table (its animation type):
  <https://www.w3.org/TR/css-backgrounds-3/#background-image>
- MDN's compatibility data for `light-dark()`:
  <https://bcd.developer.mozilla.org/bcd/api/v0/current/css.types.color.light-dark.json>
- MDN's six gradient pages and their compatibility data, and webstatus.dev's Baseline date for gradient
  interpolation: <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Values/gradient/linear-gradient>,
  <https://bcd.developer.mozilla.org/bcd/api/v0/current/css.types.gradient.linear-gradient.json>,
  <https://api.webstatus.dev/v1/features/gradient-interpolation>
- The Design Tokens format, 9.7, the draft and the 2025.10 report: <https://www.designtokens.org/tr/drafts/format/#gradient>
- Flutter: <https://api.flutter.dev/flutter/painting/Gradient-class.html>,
  <https://api.flutter.dev/flutter/painting/LinearGradient-class.html>,
  <https://api.flutter.dev/flutter/painting/RadialGradient-class.html>,
  <https://api.flutter.dev/flutter/painting/SweepGradient-class.html>,
  <https://api.flutter.dev/flutter/dart-ui/TileMode.html>,
  <https://api.flutter.dev/flutter/painting/BoxDecoration-class.html>,
  <https://api.flutter.dev/flutter/painting/DecorationImage-class.html>,
  <https://api.flutter.dev/flutter/painting/Decoration-class.html>, and
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/painting/gradient.dart>
  (searched whole, read in part)
- Compose: <https://developer.android.com/reference/kotlin/androidx/compose/ui/graphics/Brush>,
  <https://developer.android.com/reference/kotlin/androidx/compose/ui/graphics/TileMode>,
  <https://developer.android.com/develop/ui/compose/graphics/draw/brush>, and the `background` and `border`
  modifier pages under <https://developer.android.com/reference/kotlin/androidx/compose/foundation/>
- .NET MAUI: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/brushes/> and its four pages
- WinUI and Windows: <https://learn.microsoft.com/en-us/windows/apps/develop/platform/xaml/brushes>,
  <https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.media.gradientbrush>,
  <https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.media.radialgradientbrush>,
  <https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.media.acrylicbrush>,
  <https://learn.microsoft.com/en-us/windows/apps/design/style/acrylic>,
  <https://learn.microsoft.com/en-us/windows/apps/design/style/mica>,
  <https://learn.microsoft.com/en-us/windows/apps/develop/ui/system-backdrops>,
  <https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.backgroundsizing>,
  <https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.border.backgroundsizing>, and
  `controls/dev/Materials/Acrylic/AcrylicBrush.cpp` of <https://github.com/microsoft/microsoft-ui-xaml>
- Fluent 2: <https://fluent2.microsoft.design/material>, and Fluent UI's tokens and its skeleton and dialog
  styles under <https://github.com/microsoft/fluentui/tree/master/packages>
- Material 3, from Compose's source under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>:
  `ColorScheme.kt`, `Surface.kt`, `Ripple.kt`, and `tokens/` (`StateLayerTokens.kt`, `ElevationTokens.kt`,
  `ColorLightTokens.kt`, `ColorDarkTokens.kt`, `PaletteTokens.kt`; all 132 token files searched for a gradient);
  the release notes at <https://developer.android.com/jetpack/androidx/releases/compose-material3>; Material
  Web's token files under <https://github.com/material-components/material-web/tree/main/tokens>
- Apple, each from the page's data under <https://developer.apple.com/tutorials/data/>:
  `documentation/swiftui/shapestyle.json`, `gradient.json`, `gradient/colorspace.json`, `lineargradient.json`,
  `radialgradient.json`, `ellipticalgradient.json`, `angulargradient.json`, `meshgradient.json`, `unitpoint.json`,
  `imagepaint.json`, `material.json`, `glass.json`, `view/glasseffect(_:in:).json`,
  `view/foregroundstyle(_:).json`, `design/human-interface-guidelines/materials.json`,
  `design/human-interface-guidelines/color.json`, `documentation/uikit/ui-element-colors.json`
- caniemail: <https://www.caniemail.com/api/data.json>

Read on 2026-12-22, for the engine's stop table: Slang's texture types (`Load`)
<https://docs.shader-slang.org/en/latest/external/stdlib-reference/types/0texture-01/index.html>, and Vulkan's
formats chapter, which makes `VK_FORMAT_R32_SFLOAT` as a sampled image mandatory
<https://docs.vulkan.org/spec/latest/chapters/formats.html>.

What those pages did not say, so this design does not claim it: the colour space Flutter, SwiftUI, Compose or
MAUI mixes a gradient in, or whether premultiplied; which space SwiftUI's `perceptual` is; the unit of SwiftUI's
radial radii; whether WinUI's relative points skew a gradient with its box; how a repeating conic gradient
repeats (Images 4 says only that it reads as its sibling does); whether Color 4's sRGB rule is per pair of stops
or per gradient when a gradient mixes both kinds of colour; what a material does under less transparency. Carbon,
Primer, Polaris, the Atlassian Design System, Ant Design and Lightning were not read for a fill. Figma's own
documentation of a gradient was not read. `m3.material.io` answered an empty page.

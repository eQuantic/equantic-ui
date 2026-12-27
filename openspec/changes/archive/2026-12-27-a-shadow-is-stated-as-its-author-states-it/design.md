# Design

Slice 2 of `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md` (#2482), designed together with
slice 7 (#712, `a-border-states-its-line-and-each-of-its-sides`) because both reshape `BoxStyle` and the part look
of #2568. The test of every decision: can Material 3, Fluent 2, Carbon, Polaris, Ant Design, Primer and Apple each
be written exactly as its author states it, as a value, and is it then drawn alike on the web and on Photon.

Every claim about the tree names the file or the command that shows it, read on `e4d1ea181`. Every claim about a
design system, a framework, a platform or a browser names the page it was read on, in "Sources", each read on
2026-12-21. Every number under "Measured" was measured for this design on that day.

## Prior art

**Flutter.** A box's shadows are `BoxDecoration.boxShadow`, "A list of shadows cast by this box behind the box",
each a `BoxShadow`: a colour, an offset, a `blurRadius`, a `spreadRadius` ("The amount the box should be inflated
prior to applying the blur") and a `blurStyle`. Its page names no shadow drawn inside the box, and neither does the
`boxShadow` page say in which order the list is painted. So Flutter cannot state Polaris's button or Cura's stamp,
and a Flutter author reaches for a package or a custom painter. It got there by modelling the shadow a material
surface casts, which is always outside.

**Jetpack Compose.** Two answers. `Modifier.shadow()` "creates an elevation-based shadow" that "simulates an
overhead light source", and "You can only use elevation with `Modifier.shadow()`, and cannot customize properties
like shadow spread or radius". Since 1.9.0, `Modifier.dropShadow()` and `Modifier.innerShadow()` take a
`Shadow(radius, color or brush, spread, offset, alpha, blendMode)`, and they stack: the page's "realistic" example
chains two drop shadows and five inner ones, and "The `innerShadow()` modifier draws on *top* of the content", so
the author has to place each modifier before or after the background. It costs the person the order of a modifier
chain where a design token is one list.

**SwiftUI.** `shadow(color:radius:x:y:)`, whose radius is "A measure of how much to blur the shadow", and
`ShadowStyle.drop` and `ShadowStyle.inner` ("Inner shadows draw on top of the source content by blurring, tinting,
inverting and offsetting its per-pixel alpha values"). No spread. The pages do not say how the radius maps to a
Gaussian, and Apple's Human Interface Guidelines publish no shadow value.

**.NET MAUI.** One `Shadow` a `VisualElement`: `Radius`, `Opacity`, `Brush` ("only currently supports a
`SolidColorBrush`") and `Offset`. No list, no spread, no inner shadow.

**Blazor** styles with CSS and has no model of its own to read here.

**CSS**, which every token file read is written in: `box-shadow` is "a comma-separated list of shadows, ordered
front to back", each two offsets, a blur, a spread, a colour and `inset`. The specification states what this
design takes as the meaning of the numbers, quoted in D1.

**The design tokens format** (the community group's draft of 2026-09-08, which says of itself "Do not refer to this
document directly"): a shadow is a colour, `offsetX`, `offsetY`, `blur`, `spread` and an optional `inset`, "Whether
this shadow is inside the containing shape", and a shadow token is one of them "or an array of shadow objects".

What they agree on, and what this design does better: the authors' tokens are CSS's list, and only CSS and the
tokens format can state all of it. Flutter and MAUI cannot state an inner shadow, SwiftUI cannot state a spread,
and Compose states both but as an order of modifiers. Here it is one list of one value, the first on top, that a
theme answers, a box holds, a part's look states by role and both realizers draw from one definition.
`docs/FLUTTER-PARITY.md` has no row for a box's shadow list; this change adds it.

## What the authors state, and whether a `ShadowSpec` holds it

| Author | Read in | What it states | Needs |
|---|---|---|---|
| Material 3 | Material Web's `_elevation.scss` | per level a key shadow at 0.3 (`0 1 2 0`, `0 1 2 0`, `0 1 3 0`, `0 2 3 0`, `0 4 4 0`) and an ambient one that spreads (`0 1 3 1`, `0 2 6 2`, `0 4 8 3`, `0 6 10 4`, `0 8 12 6`), each on its own layer, the ambient one painted after | a list, a spread |
| Fluent 2 | `shadows.ts` | six tokens, each `0 0 2px ambient, 0 Npx 2Npx key` (8px ambient from 28 up), and the same six again in brand colours | a list, colours the theme passes in |
| Carbon | `_box-shadow.scss` | one layer, `0 2px 6px` in the theme's `shadow` | nothing new |
| Ant Design | `alias.ts` | three layers a token; a drawer's cast sideways (`-6px 0 16px 0`, `-3px 0 6px -4px`, `-9px 0 28px 8px`); four tokens inside the box (`inset 10px 0 8px -8px`) | a horizontal offset, a negative spread, an inner shadow |
| Polaris | `shadow.ts` | `shadow-button`: `0px -1px 0px 0px #b5b5b5 inset, 0px 0px 0px 1px rgba(0, 0, 0, 0.1) inset, 0px 0.5px 0px 1.5px #FFF inset`; `shadow-button-primary-hover`: four inner layers and one OUTER (`0px -1px 0px 1px #1A1A1A`) | inner and outer in one list, half pixels |
| Primer | `shadow.json5` | lists of typed layers, some with `inset: true` | the same |
| Apple | SwiftUI's pages | a colour, a radius, two offsets, drop or inner; no value published | the same members; the radius's unit is the HIG package's to measure (#2454) |
| Cura | `landing.css` | `inset 0 0 0 5px #FFFFFF, inset 0 0 0 6.5px #1B5E4B` | inner rings |

Material's tone by level is not a shadow: it is a surface's colour, and it is #2450's M7 (`SurfaceAt(level)`).
Compose's own shadow on Android is the platform's light model, which no token states and which is not reproduced
here: Material's VALUES are the pairs above, the ones Google publishes for a target that has no such light.

## Decisions

### D1. A shadow's numbers mean one thing on every target

`public readonly record struct ShadowSpec(float OffsetX, float OffsetY, float Blur, float Spread, ColorToken Color)`
with `public bool Inner { get; init; }`. The vocabulary states the meaning in its own words, and the words are the
CSS specification's, because that is the language every author's values were written in:

- **Offsets are physical**: positive `OffsetX` casts to the right of the screen, positive `OffsetY` down. They do
  not mirror with the reading direction, since a light does not. Ant Design states a drawer's shadow per side
  (`boxShadowDrawerRight`, `boxShadowDrawerLeft`), and a component whose side follows the reading direction picks
  the shadow of the side it stands on.
- **Blur** is a Gaussian whose standard deviation is half the blur ("a Gaussian blur with a standard deviation
  equal to half the blur radius"). Zero is a sharp edge. A negative blur is refused where the list is written
  (`BoxStyle.Shadows`, `StyleDiff.Shadows`), because CSS rejects the whole declaration and Photon would not.
- **Spread** moves the shape's straight edges outward for an outer shadow and inward for an inner one, and its
  corners by the same amount, except where the corner is tighter than the spread: "when the border radius is less
  than the spread distance […] the spread distance is first multiplied by the proportion 1 + (r-1)³, where r is the
  ratio of the border radius to the spread distance". A square corner stays square.
- **An outer shadow** has the shape of the box and is painted outside the box's edge only ("it is clipped inside
  the border-box of the element"), under the box's fill.
- **An inner shadow** has the shape of the box inside its border's room (the padding box) and is painted inside it
  only, over the box's fill and under its border.
- **`IsNone`** is a shadow whose two offsets, blur and spread are all zero. It draws nothing on any target.

`Inner` and not `Inset`: the designers' and SwiftUI's word (plan, open question 8). `Inset` is the name a border's
room would want (#712), and CSS's.

### D2. An elevation level is a list, and a box has one list

`IAppTheme.Elevation(int level)` answers `IReadOnlyList<ShadowSpec>`, the first on top, and an empty list for a
level with no shadow. A theme answers the same instance for a level every time (Photon asks every frame). How many
levels a theme has is the theme's: Photon and Material have five, Fluent 2 six tokens.

`BoxStyle.Shadow` and `BoxStyle.InsetHighlight` go. A box's shadows are, the first on top:

1. its own `Shadows`, in the order written (under a state, the state's `StyleDiff.Shadows` in their place);
2. the list of its `Elevation` (under a state, of the state's `Elevation`).

The box's own come first, where the web has written the elevation first until now: a ring or a glow is stated for
this box at an exact colour, and a level's blurred depth painted over it would tint it. The focus ring stays ahead
of both. Inner and outer layers never cover each other (one is inside the box over its fill, the other outside
under it), so the order only matters within a kind.

`PhotonTheme` keeps its five values, each as a list of one: "Exactly one shadow per node" is that language's rule
(`Tokens.cs`), no longer the vocabulary's. `MaterialTheme` states Material Web's pairs, the ambient layer first
because Material Web paints it last, both black (Material's `shadow` role in either scheme; the vocabulary holds
no such role of its own) at 0.15 and 0.3 in each mode. That changes
what an app on `MaterialTheme` sees, towards Google's own: today it draws one shadow a level at alphas of its own
(`MaterialTheme.cs`, `Shadow(0.15f, 0.36f)` to `Shadow(0.22f, 0.52f)`).

### D3. A part's look states shadows by role: `ThemeShadow`

#2568's part look mirrors `BoxStyle` and resolves colours by role, and it left `Shadow`, `Shadows` and
`InsetHighlight` out "for #2482's list". This change brings the list in:

- `public readonly record struct ThemeShadow(float OffsetX, float OffsetY, float Blur, float Spread, ThemeColor Color)`
  with `Inner`, a `ShadowSpec` converting to it implicitly (a literal), and `Resolve(IAppTheme, Variant)` answering
  the `ShadowSpec`, or nothing when its colour resolves to none.
- `PartStyle.Shadows` and `PartDiff.Shadows`, each `IReadOnlyList<ThemeShadow>?`. `ApplyTo` resolves them into
  `BoxStyle.Shadows` and `StyleDiff.Shadows`. `Merge` takes the upper look's list whole, as a state's replaces the
  base's.
- `PartStyleMirrorTests` learns the pair (a `ShadowSpec` mirrors as a `ThemeShadow`), and the three `later #2482`
  lines leave `part-style-mirror.baseline.txt`.
- The bridge writes a `ThemeShadow` as its five values, its `ThemeColor` in the form #2568 gave one, and `inner`.

So Fluent's brand shadows are a recipe's `Shadows` naming the brand role, and the focus ring Fluent draws inside a
button (`0 0 0 strokeWidthThin colorStrokeFocus2 inset`, the gap #2568's design names) is expressible as a value.

**The name is a convention for three slices.** `ThemeColor` is the part look's twin of `ColorToken`. This change's
twin is `ThemeShadow`, #712's is `ThemeBorder`, and #2528's brush, which that slice designs, should be named the
same way. One rule in the mirror test serves all three: a value type that holds a `ColorToken` mirrors as the
`Theme…` type that holds a `ThemeColor`.

### D4. The web writes one list, and pads it so a change glides

One `box-shadow`: the focus ring's slot, then the outer layers (own, then elevation), then the inner layers, each
`x y blur spread colour` and `inset` for an inner one. Writing the kinds apart changes no pixel, and it is what
lets a change glide: CSS animates a shadow list "by computed value […] appending blank shadows (transparent 0 0 0 0)
with a corresponding inset keyword as needed to match the longer list if the shorter list is otherwise compatible",
and a list whose kinds differ at one position does not interpolate at all. Measured in Chrome 159: a list that
gains an outer layer ahead of an inner one jumps to its end value at once, and the same lists with a blank outer
layer written into the shorter one glide.

So a box that casts an inner layer in any of its lists (at rest, hover, focus, pressed, scrolled or collapsed) writes
every one of them with as many outer layers as the longest, the missing ones as `0 0 0 0 transparent`, and reserves
two layers in the ring's slot, since the focus ring is two shadows. A box with no inner layer writes its lists as they
are: an outer-only list glides without padding, and its CSS does not move. The inner layers need no padding: they end
the list, where CSS pads by itself. The rule is the same in C# and in the twin,
which must write the same string (the class a declaration hashes to is how hydration recognises the server's
markup). The elevation classes of `ThemeStylesheet` write each level's list.

The vocabulary's rule, which the padding realizes: **a change of a box's shadows glides layer by layer within each
kind**, the n-th outer layer to the n-th outer layer and the n-th inner to the n-th inner, and a layer with no
counterpart from or to a transparent one of no size.

### D5. Photon's shadow is the Gaussian of the rounded rectangle

`Sdf.ShadowCoverage` is today `1 − smoothstep(−1.5σ, +1.5σ, d)` of the distance to the edge, "A normative CHOICE (a
Gaussian approximation)". Measured against a Gaussian of σ = blur/2 over the shape, it is between 0.10 and 0.27 of
full coverage away, at every radius and blur tried, where CSS allows a browser 0.05. Half of that is the corner: a
function of the distance alone gives 0.5 at a square corner, where the blurred shape is 0.25.

The engine's shadow becomes the blurred shape itself, in `Sdf.cs` first and transliterated into `Sdf.slang`:

- along a row the Gaussian of a span has a closed form, two error functions of the span's ends;
- the rows are summed across the part of the shape within three standard deviations of the pixel. Eight rows hold
  the error at or below 0.018 over the grid measured; four leave 0.061 where a large radius meets a small blur;
- a rectangle is the product of two closed forms, exact, with no sum;
- the error function is one stated approximation, the same in C# and in the shader;
- a blur too small for eight rows is drawn with σ no less than 1/√12 of a device pixel, the standard deviation of a
  pixel's own box, so a 0.5 blur does not alias. A blur of zero keeps the hard coverage.

The requirement is the bound, not the recipe: within 0.02 of the Gaussian, on a grid a test draws. The engineer may
sum fewer rows where a pixel sees no corner, and the test still holds it.

It costs the CPU ten times more a shadow pixel (13 ns to 130 ns, one thread), which only the Reference backend
pays, and the Reference backend is "golden-test infrastructure only, never a product tier". On the GPU it is paid
only where D6 leaves a shadow to draw.

### D6. An outer shadow is cut out under its box, and an inner one is the same function read inside out

One mechanism for both kinds. A shadow command's shape is the box it is cut against: its bounds for an outer shadow,
its padding box for an inner one. The offset, the spread and whether it is inner ride `GradientStart` and
`GradientEnd`, the slots a solid paint leaves unused, and the shadow's own rounded rectangle is derived from them
(`Sdf.ShadowShape`, corners by D1's rule): a second rounded rectangle is eight floats, and a solid paint's spare
slots hold four. The GPU's uniforms carry both rectangles, the box in `ColorB` and `Gradient`.

- outer: `coverage = shadow(shape) × (1 − inside(box)) / (1 − inside(box) × covered)`
- inner: `coverage = (1 − shadow(shape)) × inside(padding box)`

where `shadow` is D5 and `inside` the antialiased coverage every fill uses. An inner shadow of no blur is then
crisp at half pixels (Polaris's `0px 0.5px 0px 1.5px`), and a pixel wholly inside an opaque box leaves an outer
shadow's fragment before D5 runs, which is most of a card's area. `Unsafe.SizeOf<DrawCommand>()` is asserted not to
grow.

`covered` is the alpha of what the box paints along its own edge (its background, and a border drawn on all four
sides over it), which the command carries, and 0 where the box paints nothing there. Cut by `1 − inside` alone, a
pixel the rounded edge covers in part loses that part twice, once to the cut and once to the box composited over what
is left, and the page shows through between an opaque box and its own shadow. A browser draws no seam there. Divided
so, the box over the shadow adds up to the whole pixel: with an opaque box, `(1 − inside)` of shadow plus `inside` of
box, and where the box paints nothing the cut is CSS's own.

`EmitStyledChrome` paints the outer layers under the fill from the last to the first, and the inner layers over
every fill layer and under the border, from the last to the first, so the first of each kind is on top.
`EmitInsetHighlight` goes with the member.

### D7. One glide for the list

Photon has two glides today, the elevation's four tracks and the custom list's by position. They become one, over
D2's list, by D4's rule: by kind, then position. `GlideChannel` gains the horizontal offset and loses the four of
the elevation's own glide, and `TransitionClock` remembers how many positions of each kind it drew. The collapsed look,
which blends "elevations and shadows as their shadow lists", pairs its layers the same way on both targets.

### D8. A command is drawn where it can paint

Measured, and the largest finding of this design: on Metal and on Vulkan every draw is "the fullscreen triangle (3
vertices)" (`Rhi.cs`, `IRhiCommandList.Draw`) with nothing bounding it, so a command costs a pass over the whole
surface whatever it paints. (Fixed since: #2608 landed on `main` before this change, and each GPU draw takes a
scissor from `DisplayList.ScissorOf`, which follows a shadow's offset, spread and blur.) A thousand fills of a 4 by 4 square take 3.75 ms on a 640 by 400 surface and 62.81 ms
on a 2560 by 1600 one. So a shadow layer costs a control what a card costs: 480 controls take 16.7 ms a frame with
no shadow and 79.0 ms with three layers each.

This is the engine's defect and not a shadow's, and it is the difference between an author's list being affordable
and not. The display list already computes what a command can reach (`DisplayList.Reach`, written for the layers).
The fix is that both GPU command lists take that rectangle as a scissor before each draw. It is its own
issue, #2608, ahead of this change's Photon group, because every screen gains from it and it has its own proof (the two
numbers above converging). This change's last Photon task measures the same scenes again.

### D9. What does not arrive

- **A shadow painted with a brush**, as Compose's `Shadow` takes one. No author read states one. It is one member
  beside the colour once #2528's brush exists.
- **A shadow that follows an outline that is not a rounded rectangle** (Ant Design's `dropShadowPopover`, a filter
  over a popover and its arrow). It follows slice 14's shape (#2533).
- **A blend mode**, which Compose's `Shadow` has and no author read states.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| A shadow's numbers | `box-shadow`, which the browser draws by the same definition | D5 and D6, from `Sdf.cs` | none | a test that compares Photon's shadow with a numerically blurred shape, within 0.02 |
| The order | the list's own | painted last to first | none | one scene of two overlapping rings, the same pixel asked on both |
| The cut under the box | CSS's | D6 | none | a translucent box over a shadow, the pixel under its centre |
| An inner shadow | `inset` | D6 | none | Polaris's button, pixel by pixel on its rim |
| The list of a level | the level's class | the same list | none | `MaterialTheme`'s list against the token file's numbers |
| A glide | D4's padding | D7 | none | the computed list halfway in a browser; the frame halfway on Photon |
| Every member | | | | `StyleCoverageTests`: `OffsetX` and `Inner` are probed on every realizer, and the lines of the removed members leave the three baselines |

**What a target itself cannot do.** An email draws no shadow; its baseline holds that as a fence under #2556, which
decides it from the clients. Nothing else: no difference between the web and Photon is accepted here.

## The surface that moves

- `eQuantic.UI.Primitives`: `ShadowSpec`'s constructor and `Deconstruct` take five values where they took four
  (`*REMOVED*` for the four), `ShadowSpec.OffsetX` and `.Inner` arrive, `IAppTheme.Elevation` and
  `OverriddenTheme.Elevation` change their return type, `BoxStyle.Shadow` and `BoxStyle.InsetHighlight` go, and
  `ThemeShadow`, `PartStyle.Shadows` and `PartDiff.Shadows` arrive.
- `eQuantic.UI.Material`: `MaterialTheme.Elevation`.
- `eQuantic.UI.Native.Engine` (experimental): `Sdf.ShadowCoverage` and `DisplayListBuilder.ShadowRRect`.
- The developer surface outside C#: nothing.
- The theme's JSON: `elevations` holds a list a level. The served runtime's budget is read after the twin changes.

## Measured

On an Apple M4 Pro, .NET SDK 10.0.301, the engine of this branch, from a program kept out of the tree. Vulkan is
MoltenVK, the development driver, which translates to Metal.

**The falloff against a Gaussian of σ = blur/2**, a box of 80 by 48 at scale 1, the largest difference in coverage
over every pixel, for radii 0, 4, 12 and 24 and blurs 2, 4, 8, 16 and 32:

| | Lowest | Highest |
|---|---|---|
| Today's smoothstep of the distance | 0.100 | 0.271 |
| The error function of the distance | 0.019 | 0.251 |
| Rows summed, 4 | 0.009 | 0.061 |
| Rows summed, 8 | 0.002 | 0.018 |
| Rows summed, 16 | 0.001 | 0.016 |

The last two meet at blur 2, where what is left is the reference's own pixel.

**A shadow pixel on the CPU**, one thread: 13.3 ns today, 12.0 ns the error function of the distance, 78.5 ns four
rows, 130.2 ns eight.

**A frame of 2560 by 1600 at scale 2**, the median, with the commands the engine has today:

| Scene | Reference | Metal | Vulkan |
|---|---|---|---|
| 24 cards of 280 by 220, no shadow | 23.0 ms | 1.14 ms | 1.03 ms |
| the same, 1, 2, 3, 5 layers at blur 16 | 50.7, 74.2, 103.4, 143.3 | 1.71, 1.88, 2.43, 3.99 | 1.72, 2.45, 3.28, 5.28 |
| the same, 2 layers at blur 4, 32, 64 | 63.8, 87.9, 106.6 | 2.06, 2.11, 2.22 | 2.48, 2.52, 2.53 |
| 480 controls of 96 by 32, no shadow | 20.6 ms | 16.7 ms | 17.4 ms |
| the same, 1, 3, 4 layers at blur 2 | 45.6, 92.3, 118.7 | 42.5, 79.0, 90.1 | 37.7, 68.8, 84.6 |

On the GPU a layer costs the same whatever its blur and whatever its box, and 480 small controls cost fifteen times
24 large cards: the cost is the number of commands.

**A thousand fills of a 4 by 4 square**, by the surface: Metal 3.75 ms at 640 by 400, 14.06 at 1280 by 800, 62.81
at 2560 by 1600 and 289.70 at 5120 by 3200; Vulkan 4.71, 17.80, 66.94 and 284.69; the Reference backend, which
bounds its loop, 4.45, 5.44, 8.34 and 16.50.

**In Chrome 159**, headless, at one device pixel a unit, from a page written for it and its screenshot read pixel
by pixel:

- of `0 0 0 10px red, 0 0 0 20px blue` the pixel 5 out is red and the pixel 15 out blue: the first is on top;
- the centre of that box, which has no fill, is the page's white: no shadow is painted under the box;
- a spread of 10 on a square corner reaches 10 pixels along the diagonal: the corner stays square;
- with a 3px border, an inner ring of 4 starts at the fourth pixel: an inner shadow is inside the border;
- halfway through a change from `A` to `A, B` the list is `A` and `B` at half its size and alpha; from
  `A, inset C` to `A, B, inset C` it is already the end list; with a blank outer layer written into the first, it
  glides.

Read in the tree: the web writes the elevation, the single shadow, the list and the highlight in that order
(`ShadowList`, `WebLoweringVisitor.Containers.cs`), which CSS paints first on top, and Photon draws them in that
order (`EmitStyledChrome`), the first underneath. `DisplayListBuilder.ShadowRRect` adds the spread to every radius.

Not measured: Safari and Firefox; a device; how SwiftUI's radius maps to a Gaussian.

Read on 2026-12-24, with the change being written: Material Web's file to its end (the key shadow is its `::before`
at 0.3, the ambient its `::after` at 0.15, so the ambient one is painted on top), and Fluent's light theme
(`lightColor.ts`): `colorNeutralShadowAmbient` is `rgba(0,0,0,0.12)` and `colorNeutralShadowKey`
`rgba(0,0,0,0.14)`.

## Open

Settled on 2026-12-21 by the epic's session, unless the owner objects:

1. **The box's own shadows paint over its elevation's** (D2), as the design states. It moves a pixel only where a box has both and they overlap.
2. **`MaterialTheme`'s shadows change** to Google's two layers a level: fidelity to its author is the rule.
3. **Offsets are physical** (D1). A mirrored offset is the component's to pick.
4. **The names** stand: `Inner`, `ThemeShadow`.
5. **The engine's scissor** is [#2608](https://github.com/eQuantic/equantic-ui/issues/2608), a bug with the Bug Hunter, and a blocker of this slice. The tasks that do not need it go first.

## Sources, each read on 2026-12-21

Material Web's file to its end, and Fluent's light theme's shadow colours
(<https://raw.githubusercontent.com/microsoft/fluentui/master/packages/tokens/src/alias/lightColor.ts>), were read on
2026-12-24.

- CSS Backgrounds and Borders Module Level 3, sections 6.1 to 6.1.3, and the property's table (its animation
  type): <https://www.w3.org/TR/css-backgrounds-3/#box-shadow>
- Material Web, elevation:
  <https://raw.githubusercontent.com/material-components/material-web/main/elevation/internal/_elevation.scss>
  (read to its end on 2026-12-24)
- Fluent UI, shadow tokens:
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/tokens/src/utils/shadows.ts>
- Polaris, shadow tokens:
  <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-tokens/src/themes/base/shadow.ts>
- Ant Design, alias tokens:
  <https://raw.githubusercontent.com/ant-design/ant-design/master/components/theme/util/alias.ts>
- Primer, shadow tokens (its structure, not each value):
  <https://raw.githubusercontent.com/primer/primitives/main/src/tokens/functional/shadow/shadow.json5>
- Carbon, the box shadow mixins:
  <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/utilities/_box-shadow.scss>
- The design tokens format, the draft of 2026-09-08, the shadow type: <https://www.designtokens.org/tr/drafts/format/>
- Flutter, `BoxShadow` and `BoxDecoration.boxShadow`:
  <https://api.flutter.dev/flutter/painting/BoxShadow-class.html>,
  <https://api.flutter.dev/flutter/painting/BoxDecoration/boxShadow.html>
- Compose, `Shadow` and the shadows guide:
  <https://developer.android.com/reference/kotlin/androidx/compose/ui/graphics/shadow/Shadow>,
  <https://developer.android.com/develop/ui/compose/graphics/draw/shadows>
- SwiftUI, from each page's data:
  <https://developer.apple.com/tutorials/data/documentation/swiftui/view/shadow(color:radius:x:y:).json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/shadowstyle.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/shadowstyle/inner(color:radius:x:y:).json>
- .NET MAUI, shadow: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/shadow?view=net-maui-10.0>

What those pages did not say, so this design does not claim it: the order Flutter paints a shadow list in; the
unit of SwiftUI's radius; the alpha of Fluent's shadow colours, which its themes pass in; each value of Primer's
tokens; Atlassian's elevation tokens, which were not read. `m3.material.io` was not tried.

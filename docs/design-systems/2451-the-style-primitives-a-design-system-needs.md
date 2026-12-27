# #2451: the style primitives a design system needs, drawn alike on both targets

The plan of feature [#2451](https://github.com/eQuantic/equantic-ui/issues/2451) of epic
[#1035](https://github.com/eQuantic/equantic-ui/issues/1035), written on 2026-12-19 against the tree
this branch was cut from (`70ac89f83`, the branch of #2450's plan). The epic's frame is
[README.md](README.md), and the plan before this one is
[#2450's](2450-the-theme-holds-every-value-a-design-system-varies.md). Section 6 is the order the
slices land in, and slice 19 (#2602) is implemented, with #2452's slice 3.

Every claim about the tree names the file or the command that shows it. Every claim about a design
system, a framework, a platform or a browser names the page it was read on, in section 9, with the
date. `m3.material.io` and the HTML of Apple's Human Interface Guidelines answer a fetch that runs
no script with an empty page, as #2450's plan found: Material's values were read from Google's
published token files and Compose's reference and source, and the HIG from the JSON its pages are
built from. Carbon, the Atlassian Design System and Lightning were not read to a point where a claim
could be cited, and this plan makes none about them.

## 1. The start, measured

| Child | What the issue says | What the tree has on 2026-12-19 |
|---|---|---|
| #498 a hover recolours what its box holds | `StyleDiff` has no foreground | **Delivered by #614 (closed 2026-11-12), and the issue stayed open.** `StyleDiff.Foreground` and `BoxStyle.Foreground` exist (`Nodes/StyleDiff.cs`, `Nodes/BoxStyle.cs`), the web writes `color` in the state's rule (`WebLoweringVisitor.Containers.cs`, `if (diff.Foreground is { } fg) declarations.Add(("color", …))`), Photon lays the diff over the style and hands the ink down (`EmitVisitor.Chrome.cs`, `Foreground = diff.Foreground ?? style.Foreground`; `EmitState.Ink`), and `AForegroundDescendsTests` holds it. The rest of the look a box hands down is `ContentStyle` (#1577). So #2450's gap G12 is closed in the tree, and its slice 11 waits on nothing here. |
| #497, #1089 text decoration | a Text cannot be struck through or underlined | Confirmed. `rg "Decoration\|LineThrough\|Underline" src/eQuantic.UI.Primitives` finds no member. The code editor draws a strike as a 1dp `Positioned` box (`CodeBlock.cs`, `CodeDecorationKind.Strike`), and the go-to field shows a deprecated symbol in the muted ink (`CodeGoToView.cs`, `entry.Deprecated ? theme.TextMuted`). The only decoration is the escape hatch's (`HtmlStyle.TextDecoration`). |
| #496 balanced and pretty lines | a Text breaks as late as it can | Confirmed: `rg "TextWrap\|text-wrap" src` finds an icon's name and nothing else. On Photon the lines are broken by each shell's text service (`ITextMeasurer.Measure(content, style, typeScale, maxWidth, maxLines)`, implemented by `CoreTextService`, `DirectWriteTextService` and `AndroidTextService`). |
| #682 an Image fills its column | it takes a fixed width and height | Confirmed: `Image(string source, float width, float height, …)` (`Nodes/Image.cs`), where `Drawing` takes a `SizeValue` width and derives its height from the artwork's aspect (`Vector/Drawing.cs`, `HeightAt`). |
| #1041 materials | a box's fill is separate members no realizer is held to | Confirmed and measured wider. The fill is `Background`, `Gradient`, `Patterns`, `Glow`, `BackdropBlur` and `InsetHighlight`, with `Blur` beside them (`Nodes/BoxStyle.cs`). Patterns alone are a closed set with a visitor (`IPatternVisitor`, #1937). Read in the code, Photon ignores two members today: `BoxStyle.Blur` (`rg "style\.Blur" src/eQuantic.UI.Native.Components` finds nothing, and the member's own comment calls it a fence) and a gradient's `Via` stop (`EmitVisitor.Chrome.cs`: "native paints From→To until the 3-stop paint lands"). `InsetHighlight` was a third until #1036. A gradient has two stops and an optional third on one of four fixed lines (`LinearGradient.cs`, `GradientDirection.cs`), and the engine's paint is two stops (`Native.Engine/Paint.cs`). Nothing fails when a realizer skips a member: the only reflection guards are that a state's rule is written for every member of a diff on the web (`SimulatedStateTests.EveryMemberOfADiff_HasAPlaceInTheSimulatedStyle`). |
| #1049 own shapes and shaders | `Canvas` has no paths, and a material of the app's own has no door | Half overtaken. A path is already data both targets draw: `VectorPath` lowers the whole SVG command set to moves, lines and cubics, and Photon fills and strokes it into coverage through `IIconRasterizer` (the platform's, and `PortableIconRasterizer` in plain C#), for an `Icon` and a `Drawing`. What has no door is a box whose OUTLINE is a path (its fill, border, shadow and clip are a rounded rectangle's, `DrawCommandKind.FillRRect`, `StrokeRRect`, `ShadowRRect`), and a shader of the app's own. `scripts/generate-shaders.sh` compiles `Sdf.slang` to Metal and SPIR-V and to nothing a browser runs (`rg -i "wgsl\|webgpu" scripts src` finds one line, a "far future" note in `docs/NATIVE-GPU-ENGINE-PLAN.md`). |
| #2482 an elevation level is as many shadows as its language states | `ShadowSpec` is one shadow | Confirmed and wider: `ShadowSpec(OffsetY, Blur, Spread, Color)` (`Theme/Tokens.cs`) has no horizontal offset and no way to be drawn inside the box, and `IAppTheme.Elevation(int)` answers one. A box can already carry a list (`BoxStyle.Shadows`), beside a single `Shadow` and the `InsetHighlight`. |
| #346 continuous corners | decided on 2026-09-26: a superellipse wherever the target can draw it | Not started: `rg "Superellipse\|CornerProfile\|corner-shape" src` finds nothing. |
| #712 dashed borders | a border is always solid | Confirmed: `BorderWidth`, `BorderColor` and `BorderSides`, one width and one colour for every side. |
| #1037 a one-axis clip | `Clip` clips both axes and makes the box a scroller on the web | Confirmed: `Overflow = style.Clip ? "hidden" : null` (`WebLoweringVisitor.Containers.cs`). Measured in section 7: with `hidden` on one axis the other computes to `auto` and the box scrolls by script. |
| #203, its fourth fence | custom size-class thresholds as a theme knob | Not started: `WindowSizeClasses.MediumMinDp = 600` and `ExpandedMinDp = 840` are constants (`Nodes/WindowSizeClasses.cs`), and there are three classes. |
| #1947, #1948 | open tasks of #1042, which is closed | As filed: a raster tile's shared class, and the memory a tile composite takes. They stay as they are, and slice 3 lands after #1947 or with it, since both touch the lowering of a tile. |

Measured in the consumers. Cura's `landing.css` is 145 lines (`Cura.Web/wwwroot/css/landing.css`),
and nine of its rules are this feature's: `#page { overflow-x: clip }` (#1037),
`h1, h2, h3 { text-wrap: balance }` (#496), an underline with `text-underline-offset: 3px` on one
link (#497), three `img { width: 100%; height: auto; aspect-ratio: … }` rules (#682), and
`#stamp { box-shadow: inset 0 0 0 5px #FFFFFF, inset 0 0 0 6.5px #1B5E4B }`, two rings drawn inside
the box, which no `ShadowSpec` can say. falei.pt, eQuantic's site and eQuantic.Auth hold seven
`Hoverable` between them (`rg "Hoverable\("`), the rebuild #498 described.

### 1.1 What Track S already settled

`docs/STYLE-SEMANTICS-PLAN.md` is #203's track, complete on 2026-07-30, and this plan keeps all of
it: one semantics for both targets, no ceiling on what can be expressed ("when something cannot be
expressed, that is a vocabulary bug"), and styles as immutable values that the web turns into atomic
rules and Photon into memoized paint. It settled the six axes (layout, paint, type, state, adaptive,
motion), the atomic engine, wrap, grid, the state diffs, the adaptive subtree and the scroll
semantics. Its section 4 left four fences "until a real screen demands them". Three have been lifted
in part since, and this plan finishes each:

| Fence of Track S | Since | What is left, and where |
|---|---|---|
| Per-side borders | `BorderSides` names the sides, at one width and one colour | each side's own width and colour, and a line that is not solid (slice 7) |
| Arbitrary clip paths | a subtree fades along a mask (#1938) | a box's outline as a path (slice 14), and a clip on one axis (slice 9) |
| Backdrop filters | `BackdropBlur` on both targets | the rest of a frosted material, and glass (slices 4, 15, 16) |
| Custom size-class thresholds as a theme knob | nothing | slice 11 |

### 1.2 What this plan corrects in the plan before it

#2450's plan lists G12, "a state diff cannot recolour what a box holds", as open and makes its slice
11 depend on #498. The tree has had it since #614. Nothing else of that plan is contradicted. Three
of its rows land here as it asked: G11 (slice 2), G13 (slice 4) and what G12 meant (closed).

## 2. The model

### 2.1 What the reference systems draw

Read from each author's own token files and pages (section 9).

| Primitive | What the authors state |
|---|---|
| Shadows | Fluent 2: six tokens, each two layers, an ambient one and a key one. Material 3: two layers per level, a key shadow at 0.3 and an ambient one at 0.15 that also spreads (level 3 is `0 1 3 0` and `0 4 8 3`). Ant Design: three layers per token, the drawer's cast sideways (`-6px 0 16px 0`), and four tokens drawn inside the box (`inset 10px 0 8px -8px`). Primer: up to five layers, and one drawn inside. Polaris: a button is three shadows drawn INSIDE it (`0px -1px 0px 0px #b5b5b5 inset, 0px 0px 0px 1px rgba(0,0,0,0.1) inset, 0px 0.5px 0px 1.5px #FFF inset`), a hovered one four with horizontal offsets, and its bevel four. The Design Tokens Format Module types a shadow as colour, offset on each axis, blur, spread and an optional `inset`, and a shadow token as one or a list. |
| Text decoration | Fluent 2's link: no line at rest, an underline on hover and while pressed, a DOUBLE underline under keyboard focus, always underlined inside a sentence, at the thin stroke width. Ant Design has three tokens for a link's decoration at rest, hovered and focused. The Design Tokens typography type has no decoration. |
| Line breaking | No author's type scale states one: Compose's Material 3 type tokens set a line height style and a platform style, and no line break. Compose itself offers `LineBreak.Simple`, `Heading` and `Paragraph` on a `TextStyle`. The handoffs ask for it (eQuantic's site and Cura balance their headings). |
| Borders | Fluent 2's input is one border whose bottom side has ANOTHER colour (`border: 1px solid colorNeutralStroke1`, `borderBottomColor: colorNeutralStrokeAccessible`) at a medium corner radius, and its underline variant keeps the bottom side alone. The Design Tokens border is a colour, a width and a stroke style, and a stroke style is `solid`, `dashed`, `dotted` and five more, or a dash array with a line cap. |
| Corners and shapes | SwiftUI's rounded rectangle takes a corner style, `circular` ("quarter-circle rounded rect corners") or `continuous` ("continuous curvature rounded rect corners"), and its glass takes a capsule by default. Compose has a rectangle with cut corners. Material 3 Expressive names 35 shapes (`MaterialShapes`: a cookie, a clover, a burst, a heart, a pill), each a `RoundedPolygon` a component can take as it is or morph between, in an API still marked experimental. |
| Materials | Apple: Liquid Glass in a regular and a clear variant for the functional layer, four standard materials (ultra-thin, thin, regular, thick) for the content layer, and on macOS a blending behind the window or within it. The glass's appearance "can differ in response to certain system settings", among them the "accessibility settings that reduce transparency or increase contrast". Fluent 2: solid, acrylic ("a semi-transparent material that replicates the effect of frosted glass"), mica ("subtly tinted with someone's desktop background color") and smoke. Windows states acrylic's recipe (background, blur, exclusion blend, colour and tint overlay, noise) and that it becomes a solid colour when the person turns transparency effects off, in battery saver and on low-end hardware. |
| States | Material's pressed state is a ripple that starts at the press position (Compose's `ripple()`, an `Indication` that reads `PressInteraction.Press.pressPosition`). Ant Design's is a wave: a shadow that spreads from 0 to 6px while it fades from 0.2 to 0. |
| Focus | Material's ring is 3px in the secondary colour, fully rounded by default. Ant Design's outline is twice its line width. |
| Window classes | Material: five width classes (compact below 600dp, medium to 840, expanded to 1200, large to 1600, extra-large above). Fluent 2: six (small from 320, medium 480, large 640, x-large 1024, xx-large 1366, xxx-large 1920). |

What the table shows, and what decides this feature:

1. **A paint is a list, and the author's list is taken whole.** A shadow token is one to five
   layers, inside or outside, cast on either axis. A fill is layers. No fixed set of single-valued
   members can hold them, and a member per layer kind (`Shadow`, `Shadows`, `InsetHighlight`) is
   three names for one list.
2. **The kinds are few and closed, and each language picks among them.** Solid, gradient, pattern,
   frosted, glass, the window's own backdrop, a shader. Every author's material is one of these with
   its own numbers.
3. **A state changes more than the box.** Fluent underlines on hover and doubles the line on focus.
   Material spreads a ripple from the press. What a state can change is the whole look a box hands
   down and the effect its language states, and never only the box's fill.
4. **What only the target knows decides the drawing, never the build.** Less transparency, whether
   the browser can draw a superellipse, whether the window has a backdrop. The value carries what
   the target needs to answer (a frosted brush its opaque leg), as a `ColorToken` carries its legs.

### 2.2 How the frameworks carry it

- **Flutter.** A box is a `BoxDecoration`: a colour, a gradient over it, an image over that, a
  border, shadows, and a shape that is a rectangle or a circle. Its page names no backdrop and no
  material (a blur is a filter of its own, `BackdropFilter`), and `BorderStyle` is `none` or
  `solid`. Another outline is a `ShapeDecoration`, with `RoundedSuperellipseBorder` among its
  borders, which "mimics the rounded rectangle style commonly seen in iOS design". A text's
  decoration is four members of `TextStyle` (the lines, a colour, a style, and a thickness "as a
  multiplier of the thickness defined by the font"), and its page names no way to balance lines. A
  shader of the app's own is a GLSL file declared in `pubspec.yaml` and loaded as a
  `FragmentProgram`, with its floats set by name and index. It got there by adding one type per
  need, and it costs the author a different API for each of colour, gradient, blur and shader, and a
  second language for the last.
- **Jetpack Compose.** How a paragraph breaks is a member of its `TextStyle` (`lineBreak`), so a
  type role can carry it. A shape of Material's is a `RoundedPolygon`, taken as it is or as one end
  of a morph. The press effect is an `Indication`, and the ripple is one: Material's own components
  create theirs with `ripple()`, the per-subtree configuration is "only intended for per-component
  customization" ("Global/theme-wide customization is not supported with these APIs"), and a design
  system of its own provides "your own ripple API that delegates to the ripple node". Its pages on
  brushes, borders and shapes were not read for this plan.
- **SwiftUI.** One protocol, `ShapeStyle` ("a color or pattern to use when rendering a shape"),
  holds colours, five gradients, the materials from ultra-thin to bar, the hierarchical styles and
  a `Shader`. A material is a fill like a colour. A shader is a Metal function with typed
  arguments, used as a fill or as a colour, distortion or layer effect. Glass is a modifier,
  `glassEffect(_:in:)`, with a shape.
- **.NET.** MAUI and WinUI both call the thing a `Brush`: in MAUI "an abstract class that paints an
  area with its output", shipped as a solid and two gradient brushes and assigned to `Background`,
  `Stroke` and `Fill`; in WinUI acrylic "is a type of Brush". A shader written in C# exists in .NET
  for DirectX alone: ComputeSharp runs "C# code in parallel on the GPU through DX12, D2D1, and
  dynamically generated HLSL".
- **Blazor** styles with CSS and has no model of its own to read here.

SwiftUI's is the model to do better than: one type for every fill, materials included. It does not
hold a renderer to the set, since it has one renderer. The others leave the author with separate
doors, and none states what a material becomes when the person asks for less transparency: the
platform decides behind the API.

### 2.3 The rule that decides every mechanism here

**What a realizer draws is a closed set or a member, and both are held: a kind of a closed set by a
visitor every realizer implements, so a kind it cannot draw does not compile; a member by a probe
that fails when setting it changes nothing a realizer draws. A difference between targets is
written down as a ladder with its evidence, in a baseline that only shrinks, and only where the
target's platform is the limit.**

A visitor alone is not enough, and the tree shows why: a method can exist and draw nothing, and a
plain member (`Blur`, a gradient's third stop, `InsetHighlight` before #1036) has no method at all.
So the feature's first slice is the instrument, and every later slice shrinks its baseline.

The rule of #2450's section 2.3 holds here unchanged. A fill, a shadow, a border and a decoration
are written in a node's member by code with no theme in hand, so each is a value made of tokens the
target resolves. What only the target knows (less transparency, what the browser can draw) never
reaches a build: a frosted brush carries its opaque leg and the target picks.

### 2.4 The decisions

**P0. Every style member reaches every realizer (#1041).** A suite enumerates by reflection every
settable member of the style vocabulary (`BoxStyle`, `StyleDiff`, `ContentStyle`, `TypeStyle`,
`TextRun`, the style members of `Text`, `Icon` and `Image`, and each value type they hold, down to a
gradient's stop and a shadow's offset; every kind of a closed set). For each it draws a scene with
the member at its default and at a sample, on the web's server lowering, on the runtime's twin
through a shared fixture, on Photon's Reference backend and in an email, and fails when the two
draw the same. The exceptions are three baselines that only shrink, each line a `fence` (ours,
naming the issue that closes it) or a `ladder` (the target's, naming the evidence).

**P1. A shadow is stated as its author states it (#2482).** `ShadowSpec` gains the horizontal
offset and whether it is drawn inside the box, `IAppTheme.Elevation(level)` answers a list, and a
box has one list: `BoxStyle.Shadow` and `InsetHighlight` go, the second being an inner shadow of
`0 1 0 0`. Photon gains the inner shadow as an analytic rounded-rectangle shadow read inside out.

**P2. A box's fill is a brush (#1041).** `BoxStyle.Background` and `StyleDiff.Background` become a
`Brush`, a closed set drawn through `IBrushVisitor`, and a `ColorToken` converts to one, so
`Background = theme.Surface` is written as it is today (296 sites under `src/` and `samples/`,
`rg "Background ="`). The kinds: a solid colour; a linear and a radial gradient of any number of
stops, on a line given by a corner or an angle; the three patterns, which become kinds; layers of
brushes in paint order; frosted; glass; the window's backdrop; a shader. `Gradient`, `Glow`,
`Patterns` and `BackdropBlur` fold into it. The word is .NET's own. SwiftUI's word, `Material`, is
also the last name of the namespace `eQuantic.UI.Material`, and C# resolves a name against the
namespaces of each enclosing namespace before it reads a `using` (the language specification,
7.8.1: "If `I` is the name of a namespace in `N`" comes first), so inside the SDK and its tests
`Material.Frosted` would name the namespace. Read in the specification, not compiled here.

**P3. Frosted, with an opaque leg, and less transparency (#1041, G13).** A frosted brush states its
blur, its tint, its saturation and its grain, and the colour it becomes when the material cannot or
should not be drawn. `SystemSettings` (#2450's M2) gains its fifth member, required of every shell,
and each target resolves the brush: frosted, or its opaque leg under the setting. `BoxStyle.Blur`,
the box's own pixels blurred, stays a member and is drawn by Photon.

**P4. Glass, and the window's backdrop (#1041).** Glass refracts and lights what is behind it,
drawn by Photon's own shader on every native target and by a blur with a highlight on the web. The
window's backdrop is the material the platform composes behind the window (mica and background
acrylic on Windows, the blending behind the window on macOS), which only the platform can draw.

**P5. Text decoration is a value of the look (#497, #1089).** A `TextDecoration` states its lines
(under, over, through, combined), their style (solid, double, dotted, dashed, wavy), a thickness, a
colour, an offset, and whether an underline skips the letters that descend through it. A run, a
paragraph and a type role carry one, a box hands one down in `ContentStyle`, and a state changes it
in `StyleDiff`, which is how Fluent's link is written. On Photon the realizer draws the rules itself
from the font's metrics and the lines' geometry, the same on every shell.

**P6. A paragraph states how it breaks (#496).** `TextWrap` is `Simple`, `Balance` or `Pretty`, on
the type style, where the measurer, the rasterizer and the raster cache already agree, so a role
can carry it and a `Text` can name its own. Balance on Photon is one pass above every shell's text
service: the narrowest width that keeps the line count.

**P7. A border is one value: its line, and each side (#712).** `BoxStyle.Border` replaces
`BorderWidth`, `BorderColor` and `BorderSides`: a side is a width, a colour and a line (solid,
dashed, dotted), and a border is one side for all or four of them, by start and end.

**P8. A corner has a profile (#346).** `CornerRadii` states whether its corners are circular, a
superellipse or cut, so the theme's `Shape(scale)` answers it and every box, image and clip follows.

**P9. A clip names its axes and never scrolls (#1037).**

**P10. An image is sized by layout (#682).** A `SizeValue` on each axis and an aspect, declared or
read from the file when the app builds.

**P11. The window's classes are the theme's (#203).** The theme states where each class starts, an
adaptive subtree takes any thresholds, and a distance can step by class.

**P12. The focus indicator and the press effect are the theme's.** Both are drawn by the realizers
today, in Photon's own look, on every language. The theme states the indicator as rings (a width,
an offset, a colour) and the press effect as one of a closed set (none, a ripple from the press, a
wave).

**P13. A box takes an outline, and a brush of the app's own is a shader (#1049).** The path fence
is decided: a design system's shape is DATA, a path in the unit box that the realizers rasterize
once per size, and `ICanvasPainter` keeps its fence, since a path drawn again every frame is what
the SDF engine exists to avoid. A shader is written in C#, in a subset a generator lowers to the
language Photon's shaders are written in, run as it is by the Reference backend and compiled for
Metal, Vulkan and the browser's WebGPU. `docs/FLUTTER-PARITY.md` records why the SDK has no
`FragmentProgram`: "a consumer shader would have to exist twice and match". Written once in C#, it
exists once.

**P14. A part is drawn for its control's state, and a control is a scope (#2602).** Added on
2026-12-22, with #2452's slice 3. Since #1391 a box inside an enabled `Pressable` takes that
control's hover, focus and press, on both targets. What was missing is every other control: one made
of several nodes (a field, a slider) says it is one with the `Control` node, and the boxes whose
nearest control it is take its states; a `Pressable` inside it is a part of it, a `Control` nested in
it a control of its own; a disabled control shows none of its states, its hover included; and a
slot states a part beside the container (`ButtonTheme.Icon`). Selected and disabled stay conditions,
laid over when the part is built (#2568).

## 3. Where the SDK keeps a language from its author's values, and the change that closes each

Each row is a limit of ours, never of a target.

| # | The gap | Evidence | The structural change | Slice |
|---|---|---|---|---|
| H1 | Nothing fails when a realizer does not draw a style member | section 1, #1041; #1036 | the probe and its baselines (P0) | 1 |
| H2 | A shadow has no horizontal offset and cannot be drawn inside the box; an elevation is one | Polaris, Ant Design, Primer, Fluent 2, Material 3; Cura's stamp | **Closed by #2482.** `ShadowSpec` widened, `Elevation` a list, one list on a box, the inner shadow in the engine (P1) | 2 |
| H3 | A gradient has two stops, a third the web alone draws, and four lines | `LinearGradient.cs`, `Paint.cs`; the Design Tokens gradient is a list of stops | gradient brushes of any number of stops, a stop table in the engine (P2) | 3 |
| H4 | A fill's kinds are separate members in a fixed order | `BoxStyle.cs` | `Brush`, a closed set with a visitor, and layers in the author's order (P2) | 3 |
| H5 | A frosted surface is a blur radius; its tint, saturation and grain are the app's to compose, and nothing answers less transparency | `BoxStyle.BackdropBlur`; Windows' acrylic recipe and its fallbacks; #2450's G13 | the frosted brush with its opaque leg, and the fifth setting (P3) | 4 |
| H6 | Photon never draws `BoxStyle.Blur` | section 1 | Photon draws it through the pyramid `BackdropBlur` uses | 4 |
| H7 | Text has no decoration, and a state cannot change one | #497; Fluent 2's link | `TextDecoration` on the run, the style, the look and the diff (P5) | 5 |
| H8 | A paragraph cannot balance its lines | #496; the handoffs | `TextWrap` (P6) | 6 |
| H9 | A border has one colour and one width for all its sides, and one line | Fluent 2's input; #712 | **Closed by #712.** `Border` (P7) | 7 |
| H10 | A corner is circular | #346; SwiftUI's `continuous`; Compose's `CutCornerShape` | the corner profile in the SDF (P8) | 8 |
| H11 | A clip scrolls on the web and cannot name an axis | #1037; section 7 | P9 | 9 |
| H12 | An image cannot take the width it is given | #682; Cura's three rules | P10 | 10 |
| H13 | The window's classes are three, at fixed widths | Material's five, Fluent 2's six | P11 | 11 |
| H14 | The focus ring is Photon's on every language | `EmitVisitor.Chrome.cs` ("2dp Surface gap + 2dp FocusRing"); the web's `--eq-ring`; Material's 3px ring | the theme's rings (P12) | 12 |
| H15 | A press is a fill swap; Material's spreads from the press and Ant Design's is a wave | Compose's `ripple()`; Ant Design's `wave/style.ts` | the press effect (P12) | 13 |
| H16 | A box's outline is a rounded rectangle | Material 3 Expressive's 35 shapes; the engine's three rounded-rectangle commands | a shape as data, and the fill, border, shadow, clip and hit test that follow it (P13) | 14 |
| H17 | No glass | Apple's Liquid Glass | the glass brush (P4) | 15 |
| H18 | The window's own material cannot be asked for | Fluent 2's mica; macOS's blending behind the window | the backdrop brush, read by the shells (P4) | 16 |
| H19 | A material of the app's own has no door, and Photon's shaders reach no browser | #1049 | the shader brush (P13) | 17, 18 |
| H20 | Read, not driven: a box's shadows are written to the web in the list's order, where CSS paints the first on top, and Photon draws them in the list's order, the first underneath | `ShadowList` in `WebLoweringVisitor.Containers.cs`; the `foreach` in `EmitVisitor.Chrome.cs` | **Closed by #2482.** one order, the author's (the first on top), on both. Slice 2's first task is the test that shows it | 2 |
| H21 | Only a `Pressable` is a control, and a slot states one part of a button | `TextInput.cs` keeps `_focused` and rebuilds on focus; Fluent's input wrapper (`:hover`, `:focus-within`) and its `subtle` button's icon; Material Web's `.selected:not(.disabled):active .handle` | the `Control` node and `ButtonTheme.Icon` (P14) | 19 |
| H22 | A box glides every channel on one motion | Compose: a state layer in 15 ms, a button's shape on a spring of 1.0 and 1600, a handle on one of 0.9 and 1400 | closed: a transition states a motion per channel, and a state the motion into it | #2728, #3012 |

## 4. The surface that moves

In preview a signature widens and the old one goes. Each slice's own OpenSpec change states its
lines; this is the whole feature's.

| Slice | Arrives | Goes | The line an app meets |
|---|---|---|---|
| 1 | nothing public: tests, a fixture and three baselines | nothing | none |
| 2 | `ShadowSpec.OffsetX`, `.Inner`; `IAppTheme.Elevation` answers `IReadOnlyList<ShadowSpec>` | `ShadowSpec`'s four-value constructor; `BoxStyle.Shadow`; `BoxStyle.InsetHighlight` | `new ShadowSpec(4, 12, 0, c)` is `new ShadowSpec(0, 4, 12, 0, c)`; `Shadow = s` is `Shadows = [s]`; `InsetHighlight = c` is `Shadows = [new ShadowSpec(0, 1, 0, 0, c) { Inner = true }]`; a theme's `Elevation` returns a list |
| 3 | `Brush` and its kinds, `IBrushVisitor`, `GradientStop`; `BoxStyle.Background` and `StyleDiff.Background` take a brush | `BoxStyle.Gradient`, `.Glow`, `.Patterns`; `StyleDiff.Gradient`; `LinearGradient`'s `Via`; `IPatternVisitor` | `Gradient = g` is `Background = Brush.Layered(colour, g)`, or `g` alone when there was no colour under it; a colour is written as before |
| 4 | `FrostedBrush`; `SystemSettings.ReducedTransparency` | `BoxStyle.BackdropBlur`, `StyleDiff.BackdropBlur` | `BackdropBlur = 12` over a translucent `Background` is `Background = Brush.Frosted(12, tint, opaque)` |
| 5 | `TextDecoration`, `TextLines`, `TextLineStyle`; `TypeStyle.Decoration`, `TextRun.Decoration`, `ContentStyle.Decoration`, `StyleDiff.Decoration`, `Text`'s parameter | nothing | none |
| 6 | `TextWrap`; `TypeStyle.Wrap`, `ContentStyle.Wrap`, `Text`'s parameter | nothing | none |
| 7 | `Border`, `BorderSide`, `BorderLine`; `BoxStyle.Border`, `StyleDiff.Border` | `BoxStyle.BorderWidth`, `.BorderColor`, `.BorderSides`; `StyleDiff.BorderWidth`, `.BorderColor` | `BorderWidth = 1, BorderColor = c` is `Border = new(1, c)`; with `BorderSides = BorderSides.Bottom` it is `Border = Border.Only(BorderSides.Bottom, 1, c)` |
| 8 | `CornerProfile`, `CornerRadii.Profile` | nothing | none |
| 9 | `ClipAxes` | `BoxStyle.Clip` as a `bool` | `Clip = true` is `Clip = ClipAxes.Both` |
| 10 | `Image`'s width and height as `SizeValue`, its aspect | its two `float` sizes | a number still converts; nothing to write |
| 11 | `IAppTheme.WindowClasses`; `WindowSizeClass.Large`, `.ExtraLarge` (appended); an adaptive subtree by thresholds; a distance that steps by class | `WindowSizeClasses`' two constants | none for an app that named no constant |
| 12 | `FocusIndicator`, `FocusRing`, `IAppTheme.FocusIndicator` | nothing public | none |
| 13 | `PressEffect` and its kinds, `IPressEffectVisitor`, `IAppTheme.PressEffect` | nothing | none |
| 14 | `BoxShape` and its kinds, `BoxStyle.Shape`, `Image`'s shape | nothing | none |
| 15, 16 | `GlassBrush`, `BackdropBrush` | nothing | none |
| 17, 18 | `ShaderBrush`, the shader contract and its generator; the SDK's shader toolchain packages; an MSBuild property if the toolchain needs one | nothing | none |

Beside the C#: the runtime's twins (`shared/nodes.ts`, `shared/vocabulary.ts`, `core/html-style.ts`,
the generated design system), the theme bridge's pinned JSON for slices 2, 11, 12 and 13, the
component parity fixture and the transpiled pins (both regenerated, their diffs read),
`docs/design/tokens.json` where Photon's own values move (the shadow list of each elevation level),
`Sdf.slang` and its generated outputs for slices 2, 3, 7, 8, 14 and 15, and the served runtime's
budget. The developer surface outside C# moves in slice 17 alone, if the shader toolchain takes a
property.

## 5. Each target, and what holds it

| Mechanism | The web | Photon | Email | The guard |
|---|---|---|---|---|
| P0 | the server lowering and the twin, cross-pinned by one fixture | the Reference backend's pixels | the message's markup | the suite itself: its enumeration is asserted first, and each baseline only shrinks |
| P1 shadows | one `box-shadow` list, `inset` for an inner one | `ShadowRRect` per outer layer; an inner layer is the same analytic shadow of the padding box, inverted and clipped to it | none (clients drop shadows): a ladder line | the probe; a golden of Polaris's button and Fluent's level 16 on both targets with a pixel assertion beside each |
| P2 brushes | one `background` layer per brush, the solid last; a gradient's stops as written | a solid and a two-stop gradient as today; more stops through a stop table the shader samples, as a masked layer's texture already "holds the mask's stops" (`DisplayList.cs`, `DrawCommand.TextureId`) | a solid colour, and a gradient's first stop | `IBrushVisitor`; the probe over every kind; the corner and interpolation requirements of `openspec/specs/box-paint` kept |
| P3 frosted | `backdrop-filter: blur() saturate()`, the tint over it, the grain as a tile; under `prefers-reduced-transparency: reduce` the opaque leg | the backdrop pass, then a saturation and tint composite, then the grain as a tile; the opaque leg under the setting | the opaque leg | one test per shell that drives the setting; a cross-pin golden of the two targets at both values |
| P4 glass, backdrop | a blur with a highlight; the backdrop brush's opaque leg | glass by the engine's shader; the backdrop by the shell, where the platform has one | the opaque leg | goldens per backend; one test per shell that the window asked for its backdrop |
| P5 decoration | `text-decoration-*` and `text-underline-offset`; under a state through a custom property the text reads, which inherits | rules drawn by the realizer from the font's metrics and each line's fragments, with the gaps read from the glyph coverage | `text-decoration` inline | the probe; a cross-pin of the rule's position and thickness; Fluent's link driven through hover, press and focus on both |
| P6 wrap | `text-wrap` | balance: one search above the text service; pretty: the platform's paragraph breaking where it has one, and one rule elsewhere | none: a ladder line | a corpus whose balanced lines hold the same words on both targets |
| P7 border | `border` per side, `border-style` | a ring whose sides take their own colour and width, mitred as CSS mitres them; dashes along the outline | per side, solid | the probe; goldens of Fluent's input and of a dashed rounded box |
| P8 corners | `corner-shape` where the browser has it | the corner's distance function, in fill, stroke, shadow and clip | circular | goldens; a cross-pin where the browser draws it |
| P9 clip | `overflow: clip` on the named axes | the clip rectangle left open on the other axis | none | a test that a clipped box cannot be scrolled by script; Cura's page |
| P10 image | `width`, `height` and `aspect-ratio` | measured at the laid-out width | a width in pixels | the probe; Cura's three frames |
| P11 classes | the gates' media queries written from the theme | the size class resolved against the theme | the widest | a theme with other thresholds, on both |
| P12 focus, press | the rings and the effect written from the theme | drawn from the theme | none | Material's ring and ripple and Ant Design's wave driven on both |
| P13 shape, shader | a vector layer under the content and a clip; a WebGPU layer, or the brush's fallback | coverage rasterized once per size; the generated shader per backend | the fallback | a cross-pin golden per shape and per shader |

**What a target itself cannot do.** These are limits of a platform, each with its evidence, and the
only fallbacks this plan declares:

- **A superellipse corner in a browser without `corner-shape`.** MDN marks the property as limited
  availability. There the corner is circular, so the difference between two readers is their
  browser (#346, decided on 2026-09-26).
- **Balanced lines in a browser without `text-wrap: balance`**, and past six lines in Chromium and
  ten in Firefox, where the browser stops balancing. Photon stops at six too, so the targets agree.
  **Pretty** is the browser's own judgement and cannot be pinned across targets.
- **Less transparency on Android**: MDN lists no Android setting for the media feature, and none
  was found for the shell. The Android shell states `false`. Unverified beyond that page.
- **Less transparency in a browser without the media feature** (MDN: limited availability,
  experimental): the page never learns the setting and keeps the material.
- **Refraction on the web.** CSS has a backdrop blur and no refraction. Glass there is its blur,
  its tint and its highlight.
- **The window's backdrop** exists where the platform composes one behind the window: Windows 11
  and macOS. On iOS, Android and the web the brush draws its opaque leg.
- **A shader in a browser without WebGPU** (MDN: limited availability, secure contexts only) and in
  an email: the brush's stated fallback.
- **An email** draws no shadow, blur, state or shader. Each is a line of its baseline, written once.

## 6. The slices

Vocabulary before realizers, and `main` whole after each. The points are this plan's estimate, for
the orchestrator to set against what the board delivered before.

| # | What holds | Type | Points | Issue | Depends on |
|---|---|---|---|---|---|
| 1 | Every style member is drawn by every realizer, or stands on a ladder that names its evidence | Task | 5 | #2527, under #1041 | none |
| 2 | A shadow is stated as its author states it, and an elevation level is a list of them | User Story | 8 | #2482, widened | 1; #2464 (the same theme files; #2467 touches them too, and whichever lands second resolves the conflict) |
| 3 | A box's fill is a brush from a closed set every realizer draws | User Story | 13 | #2528, under #1041 | 1; #1947 |
| 4 | Frosted glass is a brush with an opaque leg, and less transparency reaches every target | User Story | 8 | #2529, under #1041 | 3; #499 (`SystemSettings`) |
| 5 | Text is underlined, struck through or overlined, on a run, a paragraph, a role or a state | User Story | 8 | #497, with #1089 as its task | 1 |
| 6 | A paragraph balances its lines or avoids a one-word last line | User Story | 5 | #496 | 1 |
| 7 | A border states its line and each of its sides | User Story | 8 | #712, widened | 1 |
| 8 | A corner is circular, a superellipse or cut, as the theme's shape states | User Story | 8 | #346, retitled | 1 |
| 9 | A box clips on the axes it names, and a clip never scrolls | User Story | 3 | #1037 | none |
| 10 | An image takes the width it is given, at the aspect it declares or its file has | User Story | 5 | #682 | none |
| 11 | The window's size classes are the theme's to state | User Story | 8 | #2530, under #203 | #2464 (the same theme files; #2467 touches them too) |
| 12 | The focus indicator is the theme's rings | User Story | 5 | #2531, under #2451 | 2 |
| 13 | A press shows the effect its language states | User Story | 8 | #2532, under #2451 | 3 |
| 14 | A box takes the outline its design system draws | User Story | 13 | #2533, under #1049 | 2, 3, 7 |
| 15 | Glass refracts and lights what is behind it | User Story | 13 | #2534, under #1041 | 4 |
| 16 | A window takes its platform's backdrop material | User Story | 8 | #2535, under #1041 | 4 |
| 17 | A brush of the app's own is a shader written in C#, drawn by every Photon backend | User Story | 13 | #2536, under #1049 | 3 |
| 18 | The same shader is drawn by the browser, with its stated fallback where there is no WebGPU | User Story | 8 | #2537, under #1049 | 17 |
| 19 | A part takes its look for its control's state, and a control of several nodes is one control | User Story | 8 | #2602, under #2451 | #2568, #2569 (`docs/design-systems/2452-…`, slices 2 and 3) |

155 points by this estimate, beside #1947 and #1948 as they are filed. #498 is closed as delivered
by #614. #1041 and #1049 stay parent Features, as #1040 did in #2450, and #203 closes when slices 7,
8, 9 and 11 have.

**Slice 1** closes H1 and is this plan's OpenSpec change,
`every-style-member-reaches-every-realizer`. Done when the suite enumerates the style vocabulary by
reflection and checks its own enumeration; a member a realizer draws no differently from its
default fails naming the member and the realizer; the twin is held to the server's lowering for
every member through one fixture; and each of the three baselines lists every exception with its
kind, its reason and, for a fence, its issue. The baselines as first written ARE the measured start
of the rest of this feature: this plan expects `BoxStyle.Blur` and the third gradient stop on
Photon's, and it is the suite, never this page, that says what else.

**Slice 2** closes H2 and H20. Done when a theme states an elevation as a list and both shipped
themes do (Photon's keeps one shadow per level, its own rule); Polaris's button and its hovered
state, Ant Design's drawer and Cura's stamp are each written from the author's values and drawn
alike on both targets; a shadow's glide runs layer by layer; and `Shadow` and `InsetHighlight` are
gone, with the inset highlight's requirement in `openspec/specs/box-paint` restated as an inner
shadow's.

**Slice 3** closes H3 and H4. Done when a colour still converts where one is written today; a
gradient of five stops on an angle is drawn alike on both targets, its stops mixed as the
`box-paint` spec already requires of two; layers paint in the author's order; the three patterns
are kinds of the one set; and the baseline of slice 1 loses the third stop.

Slice 3 as built (#2528, `openspec` change `a-fill-is-a-brush`): the closed set is a solid, linear and radial
gradients of any number of stops, the three patterns and layers of them, and a theme's part look states it as a
`ThemeBrush`. A conic turn, a repeating or mirrored gradient, a mix in another space and a stop's midpoint are
#2611's. The change's design lists the other gaps it found, each a slice of its own: a blend mode per layer, a
brush that glides to another of its shape (until then only a solid glides, and on the web not in a box that can
show another kind of fill), a focal point, a line that follows the reading direction, a gradient's own transform,
a mesh, a region of an image as the tile, a radius on the shortest side, a brush as ink, a border or a shadow
painted with a brush, and a mask's line. An email's `Area` and `ClipTo` wait on #2556.

**Slice 4** closes H5, H6 and #2450's G13. Done when Windows' acrylic recipe and Apple's regular
material are each written as a frosted brush from the author's numbers; every shell states the
setting and follows it; the page follows the media feature; under the setting both targets draw
the opaque leg; and Photon draws a box's own blur.

**Slice 5** closes H7, #497 and #1089. Done when a run, a paragraph and a role each carry a
decoration; Fluent's link is written from its source (none, underline on hover and press, double
under focus); a rule sits where the font says on every shell and skips descenders where asked
(its first task measures what Chromium and WebKit draw by default, which this plan did not);
Markdown's `~~` and the code editor's deprecated symbol and strike use it; and Cura's rule goes
with its offset of 3.

**Slice 6** closes H8. Done when the headline of #496 breaks as its design reads on both targets,
and Cura's rule goes.

**Slice 7** closes H9. Its first task measures the dashes Chromium and WebKit draw at widths 1, 2
and 3 on a rounded box, since CSS leaves them to the browser, and Photon draws that rule. Done when
Fluent's input is drawn from its source on both targets, and falei.pt's two dashed outlines are.

**Slice 8** closes H10. Its first task draws SwiftUI's continuous corner beside the superellipse at
several exponents and settles the one both targets share.

**Slices 9 and 10** are #1037 and #682 as written. Slice 10 is delivered (#682): `Image` takes a `SizeValue` on each
axis and an `aspectRatio`, its source is an `ImageSource` (a location with the size its file states), the web SDK writes
the pictures under `wwwroot` into a typed catalog, `Images`, each size read from the file's header, and a box nothing can
know is a build error (EQ3109) or an exception that names the source.

**Slice 11** closes H13 and Track S's last fence. A distance that steps by class is a case of
#2448's `Space` beside the one #2450's M4 adds, in the room #2467 left for it.

**Slices 12 and 13** close H14 and H15, and each adds a member to the theme: they land after #2464,
whose change settles how a theme's JSON grows.

**Slice 14** closes H16 and the first half of #1049. Its first task measures the cost of the
coverage of Material's 35 shapes at three sizes, which decides the cache.

**Slices 15 and 16** close H17 and H18. Slice 15's first task settles whether the Apple shells host
the system's own glass or Photon draws it (section 8).

**Slices 17 and 18** close H19 and the second half of #1049.

## 7. Measured for this plan

In Chrome 159 (headless, 2026-12-19), each from a page written for it:

- **A decoration under a state reaches the text inside a flex box.** A text that reads
  `text-decoration-line: var(--eq-deco, none)` computes `none`, and `underline` with the style
  `double` once the box around it sets the two properties, so a state's rule on the box changes the
  line of every text below it with no script. `text-underline-offset: 3px` computes as written.
- **Balanced lines keep the line count.** "Three packages. One call in, one call out." at 28px in a
  box 500 wide breaks into lines of 461 and 47, and under `text-wrap: balance` into 269 and 238. At
  380, 420 and 460 the balanced lines are the same two. At 540 it is one line either way. `pretty`
  changed none of three paragraphs, each of whose last lines held more than one word.
- **A clip on one axis is not a scroller.** `overflow-x: clip; overflow-y: visible` computes as
  written, and `scrollLeft = 50` leaves it at 0. `overflow-x: hidden; overflow-y: visible` computes
  `hidden` and `auto`, and `scrollLeft = 50` scrolls it.
- **`corner-shape` is supported**, and `squircle` computes to `superellipse(2)`.
- **Supported there too**: `backdrop-filter: blur() saturate()`, `mix-blend-mode: plus-lighter`, a
  `box-shadow` list that mixes inner and outer layers with half pixels, `conic-gradient`, a wavy
  decoration, `overflow-clip-margin`, the `prefers-reduced-transparency` query, and `navigator.gpu`.

In the tree, by the commands section 1 names, and by counting: `Background =` 296 times under
`src/` and `samples/`, `Gradient =` 26, `Patterns =` 18, `BackdropBlur =` 3, `Shadow =` 13,
`BorderWidth =` 140, `BorderColor =` 116, `Clip = true` 24.

Not measured: anything on a device or in Safari or Firefox, and nothing on Photon was driven. Each
slice's first task is the measurement its design rests on.

## 8. Open

1. **A shader in C#, or in Slang.** #1049 says "as a shader in the language Photon's are written
   in". This plan writes it in C# and lowers it to that language, because the product principle
   leaves an app writing C# and nothing else, and because the same method then runs unchanged on the
   Reference backend, which is how a golden holds it. It costs a generator and a toolchain the SDK
   ships per operating system, as it ships bun. The alternative is a `.slang` file the app adds,
   which costs a second language. **Decided by the owner on 2026-12-20: in C#.**
2. **Glass on Apple's platforms.** Whether the iOS and macOS shells host the system's own glass
   behind Photon's layer, or Photon draws glass itself there as everywhere. What would settle it: a
   spike that puts a system glass view under a transparent Metal layer and measures the frame, and
   Apple's reference for the view.
3. **Vibrancy.** Apple's labels over a material take their colour from what is behind them, at four
   levels, and the HIG states no recipe. The web has `plus-lighter` (section 7). Whether this is a
   blend mode a foreground states, or a fifth member of a brush's contract, is for the plan of the
   HIG's package (#2454) to settle against SwiftUI's rendering.
4. **Concentric corners.** Whether a corner that follows its container's (the container's radius
   less the padding) is a value the layout resolves. To settle when the HIG's package is planned.
5. **A border's brush.** `BorderSide` takes a colour. A gradient border (MAUI assigns a brush
   to "the `Stroke` property of a `Border`") is additive, and no author read here asks for one.
6. **A conic gradient.** SwiftUI and CSS have one, and no author read here states one in a token.
   It is one more kind of the closed set, appended when a language or a handoff asks.
7. **Pretty on Photon**, where a shell has no paragraph breaking of its own: the one rule this plan
   states (no one-word last line when a second break exists) or nothing. Slice 6 settles it against
   what Android's and Apple's own strategies do.
8. **The names.** `Brush` over `Fill`; `Inner` (SwiftUI's and the design tools' word) over the
   Design Tokens module's `inset`; `TextWrap`'s `Simple` (Compose's word). The owner's ear.
9. **The exact dashes**: whether a design system needs a dash array beside the two keywords. The
   Design Tokens module has one, and no author read here states one.
10. **H20 is read, not driven.** If the two targets already paint a shadow list in one order, the
    row goes.

## 9. Sources, each read on 2026-12-19

Read as the page itself:

- Fluent UI's shadow tokens: <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/tokens/src/utils/shadows.ts>
- Fluent UI's input: <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-input/library/src/components/Input/useInputStyles.styles.ts>
- Fluent UI's link: <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-link/library/src/components/Link/useLinkStyles.styles.ts>
- Fluent 2, material: <https://fluent2.microsoft.design/material>, and layout: <https://fluent2.microsoft.design/layout>
- Windows, acrylic material: <https://learn.microsoft.com/en-us/windows/apps/design/style/acrylic>
- Windows, `UISettings.AdvancedEffectsEnabled`: <https://learn.microsoft.com/en-us/uwp/api/windows.ui.viewmanagement.uisettings.advancedeffectsenabled>
- Material Web, elevation: <https://raw.githubusercontent.com/material-components/material-web/main/elevation/internal/_elevation.scss>, and its focus ring: <https://raw.githubusercontent.com/material-components/material-web/main/docs/components/focus-ring.md>
- Compose Material 3's type tokens: <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/TypographyTokens.kt>
- Compose, `LineBreak`: <https://developer.android.com/reference/kotlin/androidx/compose/ui/text/style/LineBreak>
- Compose, `MaterialShapes`: <https://developer.android.com/reference/kotlin/androidx/compose/material3/MaterialShapes>
- Compose, indication and ripple: <https://developer.android.com/develop/ui/compose/touch-input/user-interactions/migrate-indication-ripple>
- Compose, window size classes: <https://developer.android.com/develop/ui/compose/layouts/adaptive/use-window-size-classes>
- Android, `LineBreaker`: <https://developer.android.com/reference/android/graphics/text/LineBreaker>
- Polaris's shadow tokens: <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-tokens/src/themes/base/shadow.ts>
- Ant Design's alias tokens: <https://raw.githubusercontent.com/ant-design/ant-design/master/components/theme/util/alias.ts>, and its wave: <https://raw.githubusercontent.com/ant-design/ant-design/master/components/_util/wave/style.ts>
- Primer's shadow tokens: <https://raw.githubusercontent.com/primer/primitives/main/src/tokens/functional/shadow/shadow.json5>
- Design Tokens Format Module, editors' draft: <https://www.designtokens.org/tr/drafts/format/> (both halves)
- Apple, Human Interface Guidelines, Materials, from the page's data: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/materials.json>
- SwiftUI, `glassEffect(_:in:)`, `ShapeStyle` (the first 100,000 characters of 122,522) and `Shader`, from each page's data: <https://developer.apple.com/tutorials/data/documentation/swiftui/view/glasseffect(_:in:).json>, <https://developer.apple.com/tutorials/data/documentation/swiftui/shapestyle.json>, <https://developer.apple.com/tutorials/data/documentation/swiftui/shader.json>
- UIKit, `isReduceTransparencyEnabled` and `NSParagraphStyle.LineBreakStrategy`; AppKit, `accessibilityDisplayShouldReduceTransparency`: <https://developer.apple.com/tutorials/data/documentation/uikit/uiaccessibility/isreducetransparencyenabled.json>, <https://developer.apple.com/tutorials/data/documentation/uikit/nsparagraphstyle/linebreakstrategy-swift.struct.json>, <https://developer.apple.com/tutorials/data/documentation/appkit/nsworkspace/accessibilitydisplayshouldreducetransparency.json>
- Flutter, `TextStyle`, `BoxDecoration`, `BorderStyle`, `RoundedSuperellipseBorder`: <https://api.flutter.dev/flutter/painting/TextStyle-class.html>, <https://api.flutter.dev/flutter/painting/BoxDecoration-class.html>, <https://api.flutter.dev/flutter/painting/BorderStyle.html>, <https://api.flutter.dev/flutter/painting/RoundedSuperellipseBorder-class.html>
- Flutter, fragment shaders: <https://docs.flutter.dev/ui/design/graphics/fragment-shaders>
- .NET MAUI, brushes: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/brushes/>
- ComputeSharp: <https://raw.githubusercontent.com/Sergio0694/ComputeSharp/main/README.md>
- The C# language specification, basic concepts, 7.8 "Namespace and type names": <https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/basic-concepts>
- .NET MAUI, handlers, and Flutter's `matchesGoldenFile`, for the first slice's design: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/handlers/>, <https://api.flutter.dev/flutter/flutter_test/matchesGoldenFile.html>
- SwiftUI, `RoundedCornerStyle.continuous`, from the page's data, and Compose's `CutCornerShape`, from its source: <https://developer.apple.com/tutorials/data/documentation/swiftui/roundedcornerstyle/continuous.json>, <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/foundation/foundation/src/commonMain/kotlin/androidx/compose/foundation/shape/CutCornerShape.kt>
- Slang, the WGSL target: <https://shader-slang.org/slang/user-guide/wgsl-target-specific.html>
- MDN, `text-wrap-style`, `corner-shape`, `overflow`, `prefers-reduced-transparency` and the WebGPU API (the first 100,000 characters of each of the first four): <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/text-wrap-style>, <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/corner-shape>, <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/overflow>, <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/At-rules/@media/prefers-reduced-transparency>, <https://developer.mozilla.org/en-US/docs/Web/API/WebGPU_API>

What those pages did not say, so this plan does not claim it: which browsers and versions draw
`corner-shape`, `text-wrap` and the reduced transparency query (MDN's tables were past what was
read; Chrome 159 was measured instead); the notification iOS posts when the transparency setting
changes; how Flutter's superellipse and fragment shaders behave on the web; and the alpha of
Fluent's shadow colours, which its themes pass in.

Not reached: <https://m3.material.io>, the HTML of
<https://developer.apple.com/design/human-interface-guidelines/>, and Material Web's focus ring
token file at version 0.192 (404).

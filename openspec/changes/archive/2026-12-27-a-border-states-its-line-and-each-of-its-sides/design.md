# Design

Slice 7 of `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md` (#712), designed together with
slice 2 (#2482, `a-shadow-is-stated-as-its-author-states-it`), which it lands after. The test of every decision:
can CSS's border, Material 3's outline, Apple's stroke, Fluent 2's input and a handoff's stroke each be written
exactly as its author states it, as a value, and is it then drawn alike on the web and on Photon.

Every claim about the tree names the file or the command that shows it, read on `e4d1ea181`. Every claim about a
design system, a framework, a platform or a browser names the page it was read on, in "Sources", each read on
2026-12-21. Every number under "Measured" was measured for this design on that day.

## Prior art

**Flutter.** A `Border` is four `BorderSide`s, each a colour, a width, a `style` and a `strokeAlign`.
`BorderStyle` is `none` or `solid`, above the comment "if you add more, think about how they will lerp": no dashes.
`strokeAlign` runs from -1 (`strokeAlignInside`, the default) through 0 (`strokeAlignCenter`) to 1
(`strokeAlignOutside`), and it decides the room: "`strokeAlignInside` provides padding with full `width`",
"`strokeAlignCenter` provides padding with half `width`", "`strokeAlignOutside` provides zero padding, as stroke is
drawn entirely outside". A border whose sides differ is where Flutter stops: "If a `borderRadius` is specified,
there is the requirement that the border has uniform color and style", "A borderRadius can only be given on
borders with uniform colors", and "A Border can only draw strokeAlign different than BorderSide.strokeAlignInside
on borders with uniform colors". Its source points to a package for the rest. So Flutter cannot draw Fluent's
input, one rounded border with another colour on its bottom side. It got there by painting a uniform border as one
rounded rectangle and a varied one as four trapezoids.

**Jetpack Compose.** `Modifier.border(width, color or brush, shape)`, "Modify element to add border with appearance
specified with a `width`, a `color` and a `shape` and clip it", and `BorderStroke(width, brush)`. One width, one
paint, every side. Its source draws the content and the border in one draw modifier, which measures nothing, so the border has no
room of its own. Material's outlined field states an outline of 1dp at rest and under hover and 3dp under focus
(`OutlinedTextFieldTokens` 41.1.19): a change this vocabulary can only state without moving layout if a border
can take no room.

**SwiftUI.** A stroke is a shape's: `stroke(_:lineWidth:antialiased:)` "Traces the outline of this shape with a
color or gradient", and a `StrokeStyle` holds `lineWidth`, `lineCap`, `lineJoin`, `miterLimit`, `dash` and
`dashPhase`. Neither page says where the stroke sits against the shape's edge, and `strokeBorder`'s page was not
reached at the address tried.

**.NET MAUI.** `Border` is a control with one `StrokeThickness`, "of type `double`", a `Stroke` that is a `Brush`,
and `StrokeDashArray`, `StrokeDashOffset`, `StrokeLineCap`, `StrokeLineJoin` and `StrokeMiterLimit`: a pen. No
side has a width or a colour of its own. WinUI, beside it, has `BackgroundSizing`, whether "The element's
background extends to the inner edge of the border" or "under the border to its outer edge".

**Blazor** styles with CSS and has no model of its own to read here.

**CSS**, which Fluent, Carbon, Polaris, Primer and Ant Design are written in: a width, a colour and a line style a
side, inside the box and counted in its size. It shapes the corner ("The padding edge (inner border) radius is the
outer border radius minus the corresponding border thickness"), leaves the join of two colours loosely bound
("Color and style transitions must be contained within the segment of the border that intersects the smallest
rectangle that contains both border radii as well as the center of the inner curve"), and leaves dashes to the
browser ("There is no control over the spacing of the dots and dashes, nor over the length of the dashes"). An
`outline` is its second line: "Unlike other areas of the box, outlines don't take up space".

**Figma**, where a handoff states it: `strokeAlign`, "The alignment of the stroke with respect to the boundaries
of the shape", is `'CENTER' | 'INSIDE' | 'OUTSIDE'`.

**The design tokens format** (the community group's draft of 2026-09-08, which says of itself "Do not refer to this
document directly"): a border is a colour, a width and a stroke style, and a stroke style is one of `solid`,
`dashed`, `dotted`, `double`, `groove`, `ridge`, `outset`, `inset`, or a `dashArray` with a `lineCap`.

What they agree on, and what this design does better. A side is a width, a colour and a line everywhere but in
the pen model, and where a stroke sits is stated by Flutter and by Figma. Nobody has all of it: Flutter has sides
and alignment and neither dashes nor sides that differ on a rounded box; CSS has sides and dashes and no alignment;
Compose, SwiftUI and MAUI have one pen. Here a border is one value that states its sides, its lines, where it sits
and whether it takes room, and both realizers draw every border the value can state.
`docs/FLUTTER-PARITY.md`'s row for a decoration's border applies, and this change widens it.

## What the authors state, and whether a `Border` holds it

| Author | Read in | What it states | Needs |
|---|---|---|---|
| Fluent 2 | `useInputStyles.styles.ts` | `border: 1px solid colorNeutralStroke1`, `borderBottomColor: colorNeutralStrokeAccessible`, `borderRadius: borderRadiusMedium`; hover and pressed change the two colours; the underline variant keeps the bottom side alone | a colour a side, on a rounded box; a state's whole border |
| Material 3 | `OutlinedTextFieldTokens`, Compose's `Border.kt` | an outline of 1dp, 3dp under focus, drawn by a modifier that takes no room | a border over the box |
| Carbon | `_file-uploader.scss` | `border: 1px dashed $border-strong` | a dashed line |
| Apple | SwiftUI | a stroke that traces a shape's outline, with a dash array; no value published, and where it sits is not on the pages read | nothing this change lacks but the dash array (D5) |
| A handoff | Figma | a stroke inside, centred or outside | alignment |
| The tree | `Pinned.ScrolledBase`, a callout's accent bar, a table's cell | one side alone, at radius 0 and at a radius | sides, and the corner where one ends |

Fluent's focus line under an input is NOT a border. Its source draws it as a second element under the field
(`'::after'`, a 2px bottom border clipped to its last two pixels, grown by a transform), so it is a part of the
field with its own motion, and it belongs to the field family's slot (#2452). This change draws the input at rest,
hovered and pressed, and the issue's "focus" is corrected to that.

## Decisions

### D1. A border is one value: `Border`, of four `BorderSide`s

```csharp
Border = new Border(1, theme.Border)                                   // every side, solid
Border = new Border(1, theme.BorderStrong, BorderLine.Dashed)          // Carbon's uploader
Border = Border.Only(BorderSides.Bottom, 1, theme.Border)              // a rule under a header
Border = new Border(stroke, stroke, stroke, accessible)                // Fluent's input: start, top, end, bottom
Border = new Border(1, outline) { Overlay = true }                     // Material's outline
Border = new Border(2, ring) { Align = BorderAlign.Outside }           // a handoff's outside stroke
```

- `public readonly record struct BorderSide(float Width, ColorToken Color, BorderLine Line = BorderLine.Solid)`.
  A width of zero is no side.
- `public enum BorderLine { Solid, Dashed, Dotted }`, append-only as every enum of the vocabulary. A dashed line is
  square-ended dashes and a dotted one dots one width across, square up to 3 wide and round above, the lengths and the
  shapes D5's.
- `public readonly record struct Border`: `Start`, `Top`, `End` and `Bottom`, in the order `EdgeInsets` takes its
  four, mirrored by the reading direction as `EdgeInsets` and `BorderSides` are; `Align` and `Overlay` (D2);
  `IsNone`, `IsUniform`, `Room` (D3) and `WithColor(ColorToken)`, the same border in another colour, which is what
  most states write. A negative width is refused where it is written.
- A value and not a class, where `StyleDiff` is one: a box carries its border every frame, and a border on every
  side allocates nothing. The engineer measures `Unsafe.SizeOf<BoxStyle>()` before and after, as #507 did: the
  three members that go are 32 bytes by this design's count, and a `Border` that holds one side inline and its
  other three behind a reference only when they differ is 48.
- `BoxStyle.BorderWidth`, `.BorderColor` and `.BorderSides` go. `BorderSides` stays an enum, for `Border.Only`.

### D2. A border says where it sits, and whether it is drawn over the box

Two members, because the authors state two things:

- `Border.Align`, a `BorderAlign`: `Inside` (the default) puts the whole width inside the box's edge, `Center`
  half on each side of it, `Outside` all of it outside. Flutter's and Figma's three.
- `Border.Overlay`: the border is drawn over the box and its content and takes no room. Compose's border, and a
  design tool's stroke.

The corner radius is the box's edge's, wherever the border sits: a stroke's own edges are that radius less or
more the distance to them, and a square corner stays square, as CSS's inner radius is and as Chrome draws an
outline (measured).

**An aligned or overlaid border has four sides alike.** `Align` other than `Inside`, or `Overlay`, on a border
whose sides differ in width, colour or line is refused where it is written, naming the member. No author read
states one, Flutter refuses the same, and lifting it later is additive (the web then draws it with an element of
its own). What stays expressible, and what each is: inside and in the layout (CSS, WinUI, Flutter's `Container`,
every border in the tree today), any sides; inside and over the box (Compose, Material); centred (Flutter, a handoff);
outside (Flutter, a handoff, a ring).

### D3. The room a border takes is its resting border's

A box keeps, between its edge and its padding, the part of each side that lies inside its edge, unless the border
is an overlay: the width for `Inside`, half of it for `Center`, nothing for `Outside`. `Border.Room` answers it as
an `EdgeInsets`, and `MeasureVisitor.InsetsOf` adds it to the padding, where it reads `BorderWidth` and
`BorderSides` today.

The room is the RESTING border's. A state's border (D4) is drawn from the box's edge in the same room and over the
padding where it is wider, and layout never moves under a state. That is what Photon does today, since `InsetsOf`
reads the box's own style, and what the web does not: a hover that widens a CSS border moves the content. The web
holds the content still by taking the difference from the padding in the state's own rule.

A border inside the edge that keeps room is drawn under the box's content, as today; an overlay, and a centred or
outside border, whole, over it, as CSS paints an outline (2026-12-26: D7 writes an outline for them, which covers the
box's content on both halves).

**Where the padding cannot hold a state's wider side** (2026-12-26). Padding and resting border take the difference only
up to their sum: a pinned header's hairline under a header with no padding, or a ring around a box with none, has no
room to give. On the web such a side keeps the resting CSS width and draws the rest as an INSET box-shadow, one layer a
side (the start and the end mirrored by `--eq-inline`), composed with the box's own shadows. A box-shadow draws solid
alone, so a dashed or dotted state side wider than the room is refused where the box lowers, naming what to add. On
Photon the whole state border is drawn from the edge in the resting room, under the content.

**The inset side has a position of its own in the list** (2026-12-26, in place of the open question). CSS writes
`box-shadow` whole, so two states that hold at once would have hidden each other: one drawing an inset side and another
stating only its elevation wrote two lists, and the later rule's won (a focus ring on a box with no room, under a press
that raises it). A box whose states draw a side with an inset shadow, and only such a box, holds one more position in
every list it writes, as the focus ring has: `var(--eq-border-inset)`, after the outer layers and before the inner ones.
The box declares the property blank at rest, so that a box around it does not hand its own state down; a state that
states a border writes the property, blank where it needs no inset side, and writes `box-shadow` only when it states a
shadow. A pinned header whose scrolled style states a border is such a node too: its chrome has no resting border, so
the header declares the property blank and reads it in a list of its own, as a box does. The property holds one layer where every such state's sides are one spread, else four, one a side, the same
number in every state of the box, so that CSS pairs the lists and glides. The alternative first written, a uniform
state border as an outline with a negative offset, paints over the content and holds one colour and one width, where
Photon draws the state's whole border under the content.

### D4. A state's border is the whole border

`StyleDiff.Border` is a `Border?` that replaces the box's while the state is active, as `StyleDiff.Shadows`
replaces the list. `StyleDiff.BorderColor` and `.BorderWidth` go. A hover that recolours says the width again:
`Hover = new StyleDiff { Border = rest.WithColor(theme.BorderStrong) }`.

One value where there were two members, because a colour alone has no answer for a border with four of them, and
"the width of the base, in the diff's colour, on the base's sides" was three rules a realizer had to rebuild
(`DiffDeclarations` in `WebLoweringVisitor.Containers.cs` does). Flutter and Compose replace the side whole too.

`BoxStyle.Collapsed` refuses a border whose widths, lines, alignment or overlay differ from the box's own, where it
is written, naming the member: a collapsed look blends, and of a border only the colours blend. Today it refuses
`BorderWidth` for the same reason. The box's `Border` and its `Collapsed` are checked against each other by
whichever is written second.

### D5. Dashes and dots follow the rule the browser draws

CSS states none, so the rule is the measured browser's, and Photon draws it. Chrome's is Blink's
`StyledStrokeData` (`DashEffectFromStrokeStyle` and `SelectBestDashGap`), and the engineer's measurement of
2026-12-26 in Chromium 145 reads what that source says:

| Line | Width | A dash | A gap |
|---|---|---|---|
| Dashed | below 3 | three widths | two widths |
| Dashed | 3 and up | two widths | one width |
| Dotted | 1 to 3 | a SQUARE dot one width across | one width, never given along an open side |
| Dotted | above 3 | a round dot one width across | one width |

This corrects "round dots" as first written: Chrome draws square dots up to 3 wide (it dashes a thin dotted line),
and round ones above.

The widths of the table are **device pixels**: Chrome paints at the device's scale and picks the rule there, so a 2
wide border at scale 2 is 4 pixels, which dashes two widths and one and dots round. Read in Chromium on Linux at scale 2,
2026-12-26 (the cross-target check of the dashes scene).

- **The gaps give, for dashes, round dots and closed lines.** A line of length `L` takes `n` dashes of length `d` with
  `(L - n d) / (n - 1)` between them, `n` the count whose gap is nearest the nominal one, so a side begins and ends on a
  whole dash. A line no longer than two dashes is drawn whole, and one no longer than two dashes and a gap takes two,
  both scaled to fit.
- **The gaps of square dots along an open side never give.** Up to 3 wide, a dot off the pixel grid reads grey, so
  the dots stay one width apart, with a whole dot at each end, and the side takes what its length leaves,
  `(L - w) mod 2w`, at its ends. Less than half a period is added to the gaps: one pixel to the start's, two pixels one
  to each end's. More than half a period leaves the rest of one short, taken from them the same way. Exactly half a
  period is taken from them at 1 and 2 wide, and at 3 wide makes both end dots 4 long. Each case is Chromium 145's,
  pixel for pixel, read on the top side of boxes 40 to 45 long on Linux (2026-12-26,
  `AThinDottedSideEndsAsChromeDrawsItTests`).
- **A square corner** belongs to both of its sides' dashes: a side's line runs the box's whole outer length, along
  the middle of its width.
- **A border with four sides alike on a rounded box** is one closed line around the middle of its width,
  starting at the end of the top start corner's arc, with `n` dashes and `n` gaps, `(L - n d) / n` between them. A round
  dot of a closed line is centred where its dash starts, as Blink strokes dashes of no length with round caps. Square
  dots give here too: around arcs no gap keeps them on the grid, and keeping it at one width left a long dash where the
  line closes (seen 2026-12-26).
- **A border whose sides differ, on a rounded box**, carries each side's pattern on its own line, from one corner's
  join to the next, ending on whole dashes.

Photon states this in `Sdf.cs`, and `Sdf.slang` transliterates it.

**What other browsers do, measured or read on 2026-12-26.** Firefox 146 spaces dots apart with a different phase and
rounds them from 3 wide. WebKit (`GraphicsContext::dashedLinePatternWidthForStrokeWidth`) draws dashes and gaps of
three widths and fills each corner with a square, and strokes a rounded border's path with dashes of three widths.
So the dashes of a browser other than Chrome differ from Photon's, which CSS allows.

**WebKit 26 and Firefox 146, measured on Linux (2026-12-26).** At one device pixel a unit, WebKit draws a dashed side of 1,
2 and 3 as dashes and gaps of three widths, and dots as Chrome does; Firefox shifts some runs by a pixel. The join of two
colours and the taper of a side that meets none are Chrome's in WebKit but for the levels of antialiasing along the line,
and an outline at offsets of minus the width, minus half and zero is Chrome's pixel for pixel in WebKit; Firefox differs
in a few antialiased pixels on a radius.

A dash array of the author's own (the tokens format's `dashArray`, Figma's dash and gap, MAUI's
`StrokeDashArray`) is not in this change. No design language read states one, and the web cannot write one as a
border: it needs the vector layer slice 14 (#2533) builds. It is one member beside `Line` then, a measure a dashed
line takes when stated, and it reshapes nothing here.

### D6. Photon draws the border as CSS shapes it

Today a border on every side is one centred stroke on a deflated rounded rectangle, and a border on some sides is
that stroke drawn once a side under a rectangular clip, which squares the corner where a side ends
(`EmitBorderEdge`). Measured in Chrome 159, a bottom side alone on a box with a radius of 20 is painted 10 pixels
above the bottom edge at the corner, where the band a clip leaves ends at 6: CSS tapers it.

The engine gains the border's own shape, in `Sdf.cs` first and transliterated into `Sdf.slang`:

- **The band** is the box's rounded rectangle less the one inside it: inset by each side's width, each corner's
  radius less the two widths that meet there, one on each axis, floored at zero. So a corner between two widths is
  an ellipse's arc and the band changes width smoothly around it, and a side that meets no side runs out to
  nothing. The inner shape's distance is the first-order one (the implicit function over the length of its
  gradient), stated as normative.
- **Two colours meet** on the straight line from the box's corner to the inner shape's corner, each pixel on it a
  mix of the two by coverage. Measured in Chrome 159 at equal widths, at 8 against 24 and at a radius of 24.
- **Sides that share a colour and a line are one command**, whatever their widths. A border of four colours is
  four. A command carries the four widths and which sides it paints in slots a solid paint leaves unused, and
  `Unsafe.SizeOf<DrawCommand>()` is asserted not to grow, or its growth is measured and said.
- **Two commands on a seam** (2026-12-26): source-over of two half coverages leaves a quarter of the ground showing,
  so the earlier command divides its coverage by `1 - band × alpha × share` of what a later one paints over it, and the
  two composite to their mix. Each side's later alpha rides the solid paint's unused end colour.
- **A rounded side's line** for dashes runs on a circle of the outer radius less a quarter of the two widths that meet
  at the corner, from where the join line crosses it.
- **Alignment** moves the band: its outer shape is the box's edge grown by the part outside it.
- **An overlay** is emitted after the box's children.

It costs less than what it replaces. Measured with the engine's commands of today, 480 controls take 36.0 ms a
frame on Metal with a border as one stroke and 99.5 ms as four clipped strokes, since every command is a pass over
the surface (#2482's design, D8). After this a border by side is one command where its sides share a colour.

### D7. The web writes each side, and an outline for a border that takes no room

- Inside and in the layout: CSS's own border. One shorthand when the sides are alike, as today; the widths, the
  styles and the colours by side when they differ, logical where the start and the end differ, as the widths are
  written today (#1568).
- Aligned or overlaid: `outline`, with `outline-offset` at minus the width, minus half of it, or zero. Measured in
  Chrome 159: it follows the box's radius at each of the three, stays square on a square box, and takes no room.
  For `Center` that keeps room, the padding grows by half the width.
- A state's rule writes the state's border and the padding that holds the content still, and the property that holds
  D3's inset shadow for what the padding cannot hold. A state over a resting outline writes its own outline, or `outline: none` for one inside; a
  state outline over a resting CSS border makes that border's colour transparent.
- A shape's hover (`WebLoweringVisitor.Graphics.cs`) reads its stroke from the state's border, its colour and width.
  A path's stroke is one line, so `VectorShape.Hover` refuses a border whose sides differ, whose line is not solid or
  that states an alignment or an overlay, where the shape is built, rather than drawing part of it.

The twin writes the same declarations byte for byte.

### D8. A part's look states its border by role: `ThemeBorder`

#2568's part look holds `BorderWidth` and `BorderColor` and left `BorderSides` out "for #712's border". With the
convention #2482 set (`ThemeShadow`):

- `ThemeBorderSide(float Width, ThemeColor Color, BorderLine Line = BorderLine.Solid)` and `ThemeBorder`, the
  mirrors of `BorderSide` and `Border`, a `Border` converting to a `ThemeBorder`, and
  `Resolve(IAppTheme, Variant)` answering the `Border`.
- `PartStyle.Border` and `PartDiff.Border` in place of their `BorderWidth` and `BorderColor`. A look laid over
  another replaces its border whole, as a state does.
- A look that states no `Disabled` dims each side's colour by the theme's disabled opacity, as #2568's D4 dims
  `BorderColor`.
- `ButtonTheme.Default`'s outline is `new ThemeBorder(1, ColorRole.BorderStrong)`. Material's is
  `new ThemeBorder(1, ColorRole.Border) { Overlay = true }`, which is what Compose draws and what #2568 could not
  say: its button's padding is then Material's, measured from the edge.
- An app that wrote `new ButtonTheme { Container = new() { Outline = new() { BorderWidth = 2 } } }` writes
  `Border = new ThemeBorder(2, ColorRole.BorderStrong)`: the colour said again.

### D9. What does not arrive, and whose it is

- **Where a fill stops** is not here: #2528 is in the tree, and a brush's `ClipTo` says it, the padding box being
  what CSS calls so, inside the border the web writes as a CSS border. A centred, outside or overlaid border is an
  outline there, so the padding box is the box itself, on Photon too.
- **A border painted with a brush**, as Compose's `border` ("a `width`, a `brush` and a `shape`"), SwiftUI's
  stroke ("a color or gradient") and MAUI's `Stroke` take one. #2528's brush exists, and a border brush is still one
  additive member of `Border`, a brush over the whole band in place of its sides' colours, which is how those three
  state it. A side keeps a colour.
- **A border that follows an outline that is not a rounded rectangle**: slice 14 (#2533).
- **The focus ring's own geometry** against an outside border: #2531, whose rings state an offset.
- **`double`, `groove`, `ridge`, `inset`, `outset`**: CSS's and the tokens format's; no design language read
  states one. Each is a value appended to `BorderLine`.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| Sides | CSS's border by side | D6's band | CSS's border by side, inline | Fluent's input in one golden both targets are compared with, a pixel asserted on each side and on the seam |
| A corner where a side ends | CSS's taper | D6's inner shape | CSS's | the pixel 10 above the bottom edge of a box with a radius of 20 and a bottom side of 6 |
| Lines | `border-style` | D5 | `border-style` | the run lengths along a side, within a device pixel of the browser's |
| Alignment and overlay | `outline` | the band moved; emitted after the children | a fence under #2556 | a text's position with and without the border; a pixel outside the edge |
| A state | the border and the padding that holds the content | the state's border in the resting room | none | the content's bounds read before and under the state, on both |
| Every member | | | | `StyleCoverageTests`: each member of `Border` and `BorderSide` and each value of the two enums is probed on every realizer |

**What a target itself cannot do.**

- **A browser's own dashes.** CSS states no length, so a browser other than the one measured may space them
  otherwise. The web's dashes are the browser's; Photon draws the measured rule.
- **An email** writes a border by side with its line. Whether a mail client draws an outline is not known here, so
  `Align` and `Overlay` stand in its baseline as a fence under #2556.

## The surface that moves

- `eQuantic.UI.Primitives`: `Border`, `BorderSide`, `BorderLine`, `BorderAlign`, `BoxStyle.Border` and
  `StyleDiff.Border` arrive, with `ThemeBorder`, `ThemeBorderSide`, `PartStyle.Border` and `PartDiff.Border`.
  `*REMOVED*`, each with its getter and its `init`: `BoxStyle.BorderWidth`, `.BorderColor`, `.BorderSides`,
  `StyleDiff.BorderWidth`, `.BorderColor`, `PartStyle.BorderWidth`, `.BorderColor`, `PartDiff.BorderWidth`,
  `.BorderColor`.
- `eQuantic.UI.Material`: nothing public; its recipes' values.
- `eQuantic.UI.Native.Engine` (experimental): the border's command and its distance function.
- The developer surface outside C#: nothing.

## Measured

In Chrome 159, headless, at one device pixel a unit, from a page written for it and its screenshot read pixel by
pixel:

- **Dashes**, the runs along the top side of a box 300 wide, in pixels, dash then gap: at 1px 3 and 2; at 2px 6
  and 4; at 3px 6 and 3; at 4px 8 and 4; at 6px 12 and 6, with a gap one pixel off here and there. **Dots**: 1 and
  1, 2 and 2, 3 and 3, 4 and 4, 6 and 6. On a square box a side begins and ends with a whole dash.
- **The join**: of a 16px border in four colours on a square box, the pixel above the line from the outer corner
  to the inner one is the top's colour, the pixel below it the right side's, and a pixel on it their average. With
  a top of 8 and a right side of 24 the line is still the one between the two corners. On a radius of 24 the
  colours change between 44 and 46 degrees, on the same line.
- **A side alone on a rounded box**: a bottom side of 6 on a radius of 20 is black 10 pixels above the bottom
  edge, 4 in from the left.
- **An outline**: 4px at an offset of -4 fills the four pixels inside the edge and follows a radius of 12; at 0 it
  fills the four outside, rounded at about 16; on a square box its corner is square.

On an Apple M4 Pro, a frame of 2560 by 1600, the median, with the commands the engine has today: 480 controls of 96
by 32 with no border, one stroke, and four clipped strokes take 18.8, 36.0 and 99.5 ms on Metal, 17.1, 35.7 and
85.6 on Vulkan (MoltenVK), and 22.3, 32.8 and 25.1 on the Reference backend, whose loop the clip bounds. 24 cards
of 280 by 220 take 1.09, 1.88 and 4.47 ms on Metal and 1.02, 1.79 and 4.04 on Vulkan.

Counted in the tree: `BorderWidth =` 142 times, `BorderColor =` 119, `BorderSides =` 9, under `src` and `samples`.

**The engineer's measurements, 2026-12-26**, Chromium 145.0.7632.6 and Firefox 146.0.1 headless, one device pixel a
unit:

- **Dashes around a radius of 12** run one closed pattern around the middle of the width, at 1, 2, 3, 4 and 6 wide,
  each with the straight part's lengths.
- **The join** in four colours is the diagonal from the outer corner to the inner one in both engines, the pixel on
  it their average, and a bottom side of 6 on a radius of 20 is black 10 pixels above the bottom edge in both.
- **An outline** at offsets of -4, -2 and 0 on a radius of 12 follows the radius the same way in both, the diagonal
  through the corner crossing it where a border's does at -4, and at 0 on a square box its corner is square.
- **The size of `BoxStyle`** before this change: 296 bytes (`ColorToken` is 28).
  After it: 312 bytes. `Border` is 48 (one `BorderSide` of 36 inline, the reference to the other three, the alignment
  and the overlay), `StyleDiff` stays 8. A border of four sides alike allocates nothing.

Not measured: Safari, and an outline in an email client. WebKit's rule above is read in its source and measured on
the delivery's Linux runner, not on this Mac, which has no WebKit installed.

## Open

Settled on 2026-12-21 by the epic's session, unless the owner objects:

1. **A border's paint**: a side holds a colour. A brush over the whole band is one additive member after #2528 (D9), so this slice does not wait for it.
2. **A state says the whole border** (D4); `WithColor` is the short form.
3. **An aligned or overlaid border has four sides alike** (D2). Lifting it is additive.
4. **The names** stand: `Overlay`, `BorderAlign`, `BorderLine`, `Border.Only`, `ThemeBorder`.
5. **The estimate** is 13 points on the board, with alignment and overlay in it: Material's outlined field needs them exactly.
6. **A dash array a handoff states** is [#2609](https://github.com/eQuantic/equantic-ui/issues/2609), after #2533. **The engine's scissor** is [#2608](https://github.com/eQuantic/equantic-ui/issues/2608), a blocker of this slice as of #2482.

## Sources, each read on 2026-12-21

- CSS Backgrounds and Borders Module Level 3, sections 3.2, 4.2 and 4.4:
  <https://www.w3.org/TR/css-backgrounds-3/>
- MDN, `outline`: <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/outline>
- Fluent UI, the input's styles:
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-input/library/src/components/Input/useInputStyles.styles.ts>
- Compose, `Border.kt`:
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/foundation/foundation/src/commonMain/kotlin/androidx/compose/foundation/Border.kt>
- Compose Material 3, `OutlinedTextFieldTokens.kt`, version 41.1.19:
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/OutlinedTextFieldTokens.kt>
- Carbon, the file uploader's styles:
  <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/components/file-uploader/_file-uploader.scss>
- Flutter, `borders.dart` and `box_border.dart`, and `BorderSide`'s page:
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/painting/borders.dart>,
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/painting/box_border.dart>,
  <https://api.flutter.dev/flutter/painting/BorderSide-class.html>
- .NET MAUI, `Border`: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/border?view=net-maui-10.0>
- WinUI, `BackgroundSizing`: <https://learn.microsoft.com/en-us/uwp/api/windows.ui.xaml.controls.backgroundsizing>
- Figma, `strokeAlign`: <https://developers.figma.com/docs/plugins/api/properties/nodes-strokealign/>
- The design tokens format, the draft of 2026-09-08, the stroke style and border types:
  <https://www.designtokens.org/tr/drafts/format/>
- SwiftUI, from each page's data:
  <https://developer.apple.com/tutorials/data/documentation/swiftui/shape/stroke(_:linewidth:antialiased:).json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/strokestyle.json>
- Read on 2026-12-26, Blink's dashed and dotted strokes:
  <https://chromium.googlesource.com/chromium/src/+/main/third_party/blink/renderer/platform/graphics/styled_stroke_data.cc>
- Read on 2026-12-26, WebKit's:
  <https://github.com/WebKit/WebKit/blob/main/Source/WebCore/platform/graphics/GraphicsContext.cpp> and
  <https://github.com/WebKit/WebKit/blob/main/Source/WebCore/rendering/paint/BorderPainter.cpp>

- Read on 2026-12-26, for the scenes' values (`BorderScenes`, the goldens both targets are compared with):
  - Fluent's light theme, <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/tokens/src/alias/lightColor.ts>
    with `global/colors.ts` and `global/borderRadius.ts` beside it: `colorNeutralStroke1` `#d1d1d1`,
    `colorNeutralStrokeAccessible` `#616161`, hovered `#c7c7c7` and `#575757`, pressed `#b3b3b3` and `#4d4d4d`,
    `borderRadiusMedium` 4px.
  - Material 3's `OutlinedTextFieldTokens.kt`, `ColorLightTokens.kt` and `PaletteTokens.kt` (androidx-main):
    `OutlineWidth` 1dp, `FocusOutlineWidth` 3dp, `Outline` `#79747E`, `Primary` `#6750A4`, `CornerExtraSmall` 4dp.
  - Carbon's `_file-uploader.scss` and <https://unpkg.com/@carbon/themes/scss/generated/_themes.scss>: a drop area of
    `1px dashed $border-strong`, 96px tall, `border-strong-01` `#8d8d8d` in the white theme.

What those pages did not say, so this design does not claim it: the order in which Compose's border modifier
draws the content and the border, beyond that it draws both; whether a Figma stroke counts in auto layout; where a SwiftUI stroke sits against its shape's edge;
any border value of Apple's. SwiftUI's `strokeBorder` (404 at the address tried) and Ant Design's dashed button
were not read.

## Context

#815's `Field` needs the outline of Material's field (D5: the label is laid out at its raised place, over the
container's top edge). This is that change's D6 and group 3, delivered on their own, with their measures (1.7, 1.8).

## Prior art

- **Flutter** (`input_border.dart`): the gap is the border's own job. `OutlineInputBorder.gapPadding` is 4, and
  `paint(gapStart, gapExtent, gapPercentage, textDirection)` builds the path of the rounded rectangle without
  `(gapExtent + 2 * gapPadding) * gapPercentage` of the top side, from the start of the reading direction. A gap that
  starts inside a corner cuts the corner's arc.
- **Jetpack Compose** (`TextFieldImpl.kt`, `outlineCutout`): the outline is drawn whole and clipped by
  `clipRect(…, ClipOp.Difference)` around the label: its measured width times the progress, 4 dp to each side.
- **Material Web** (`_outlined-field.scss`): the outline is three pieces, and the middle one holds the label, so the
  label has to be a child of the outline, and the top side only can be open.
- **HTML**: a `fieldset` draws its top border around its `legend`, the `legend` its own direct child.
- **.NET MAUI** has no outline gap (`Entry`). **Blazor** has no vocabulary of its own for it: CSS has no border with a
  gap.

Taken: the gap as a property of the border, stated by a mark on whatever sits there (Flutter), as an interval left out
of the band (Compose). Better here: the marked child can be anywhere in the box's tree, and either edge; the corners
stay whole; the web's first paint is the gap, with no script.

## Decisions

### The vocabulary

`Border.Cutout` and `BorderCutout(child, padding)`. The box that claims a mark is the nearest box around it whose
border states a cutout, at rest or in any state: D5's label sits in a slot of its own inside the container, so "the
nearest box" would be the slot. Where a box holds more than one mark, the last one wins, so a responsive arm can
state its own. A box that states a cutout and holds no mark is refused when it is realized, naming `Border.Cutout`. A
mark no box claims is only its child.

The gap is on the side the child's laid out rectangle lies across: the top side where the child starts above the inner
edge of the top side, the bottom side where it ends below the inner edge of the bottom one. It runs along the child's
rectangle grown by the padding, never into a corner or a side: it is clamped to
`[max(radius, start width), width - max(radius, end width)]`, the radius the box's largest, at most half its height.
The left and right sides are never cut: no design system read cuts them, and #815 needs the top alone.

A state's border is the whole border, its gap included (#712's D4). The gap's length grows from the start of the
reading direction on the box's transition of `StyleChannels.Size`, the geometry channel, and closes the same way. A
pinned header's scrolled border is drawn whole. A border with a cutout in an email is drawn whole (#2451's fence).

### The web: measured

Three techniques, each a page under Playwright in Chrome 159, Firefox 162 and WebKit 27.2, 2x, a box of 200 x 56 on a
gradient, compared pixel by pixel with the plain box:

| Technique | At rest | Open | What it cannot do |
|---|---|---|---|
| Material Web's three pieces | 64 pixels differ at the corners (worst 56) at radius 4; a dashed line differs on every side | the label must be the middle piece | a label anywhere else in the box; the bottom side |
| `fieldset` and `legend` | the top side moves down by half the legend (1400 to 2500 pixels differ) | the legend must be its first child | keep the box's geometry; a `fieldset` is a `group` named by the legend in Chrome and Firefox, and a disabled one disables its fields |
| Pieces placed by CSS anchor positioning | identical | identical outside the gap in Chrome and WebKit, corners to radius 9999, fractional positions, an outside and a centred border, translucent, dotted but 16 pixels, right to left | below |

**Chosen: anchor positioning.** The marked child takes `anchor-name`, the box `anchor-scope`, and the box draws no
`border` or `outline` of its own: its room is padding, and five empty pieces draw the line, each placed by the
anchors. No script, so the server's first paint has the gap.

- `eq-cut-rest`: the whole line, shown while the gap is closed, so a box with a gap to open is at rest the plain box.
- `eq-cut-start`, `eq-cut-end`: a window from the line's edge to the gap, holding a whole copy of the line.
- `eq-cut-top`, `eq-cut-bottom`: the top or bottom line across the gap, `round(down, …)` of the child's distance from
  that edge making it nothing where the child lies across it.

The line's widths, lines, colours, radius and place are custom properties of the box, which its state rules set, so
a state's border is the four sides' as #712 draws it. The corners are written apart from the line, each radius as
`calc(radius + var(--eq-cut-o))`: a state of the corners or the size alone writes no line property, and a radius
follows how far the active border reaches outside. A collapsed look blends the two colour properties the pieces
read, and the pieces leave out of their transition what the box leaves out of its own (`--eq-cut-glide`, their list): without
that, measured in Chromium, the line's colour glided behind the scroll while a plain border's followed it.
`--eq-cut-p`, registered as a number, is the gap's progress and glides with the transition. The rules are the shell's
static sheet, so a box's classes hold the variables alone.

A line drawn inside the edge lies under the box's content, as a plain border does, so its pieces go behind it
(`--eq-cut-z: -1`) and the box must be a stacking context. Only such a box is isolated (`eq-cut-under`, written when
its border at rest or in a state is inside the edge): isolating every cut box would hold a raised child under what
follows the box. A box that is isolated does hold one there, which a plain box does not.
Bytes: a cut-out box writes 9 empty elements (the five pieces, four of them holding a copy of the line) and its
variables; the sheet grows by the rules once, 22 of them: 4,165 bytes, 722 gzipped, in the sample's served shell, which
an app that never cuts a border pays too.

What differs from a plain border on the web, each measured:

- A **dashed** line's dashes start elsewhere on the windows' copies (362 pixels at radius 4): the copy is 10000 px
  long, because CSS has no way to size it to the box from inside its window.
- **Firefox** at a fractional position snaps the windows' copies apart from the box (507 pixels, worst 122).
- A **transform** on the child moves the gap in WebKit (the anchor's rectangle there is the transformed one) and not in
  Chrome or Firefox. #815's label moves vertically only at its raised place, so the gap is where it is.
- A box with `Clip` clips a centred or outside line, which a plain `outline` is not.
- A browser without anchor positioning draws the border whole (`@supports not (anchor-scope: --a)`).

**Four different sides, and a side of no width** (the sheet's `round(down, …, 0px)` for one), measured on the sample's
`border-cutout-sides`: both targets draw the four widths, the dashed and the solid, and no line where a side has no
width. A corner that tapers into nothing ends in a point the two antialias each their own way: Chrome is 55/255 from
Photon at worst, 90 of 168,960 pixels beyond 4/255 (Firefox 162 53/255 and 132 pixels, WebKit 27.2 60/255 and 101).
Chrome draws the cut box's two such corners as it draws a plain box's of the same border (0/255 over 1,152 pixels), so
the difference is the border's own, and the cross-target check holds that scene by a bound of its own.

### Photon

The band less an interval: the command says which sides are cut and from where to where, and `Sdf.Border` (the
shader's twin) subtracts the interval's coverage in the half of the box the cut side is in. A `DrawCommand` does not
grow: the flags ride in `StrokeWidth`'s bits and the interval in `TextureId`, which a border has no use for, as two
16-bit fixed numbers of 1/16 dp from the band's left edge (4095 dp at most). Photon lays out left to right until it
mirrors its layout, so its gap grows from the left and a right-to-left page's gap is where its child is laid out.

The frame, measured (task 1.2): 480 boxes of 60 x 24 with a border drawn over each, whole and then cut around a
child, on the Reference backend at 2x (2400 x 1152), the best of 15 runs on a loaded Mac. Both draw 481 commands;
the emit goes from 5.7 to 6.3 ms (the claim and the interval, about 1.4 µs a box) and the Reference draw from 1011 to
1062 ms (5%). The GPU backends were not timed: the shader pays one test of the command's bits per border pixel, and the
interval's coverage only where a side is cut.

## Measured, and not

Measured: the three techniques above; the Reference backend's frame; Metal against the Reference on cut boxes
(`TreeGpuParityTests`); the accessibility tree of the pieces (empty elements) and of a `fieldset`. Not measured: Safari
itself (WebKit's build stands for it), a high contrast mode, Vulkan's picture of a cut, the GPU backends' frame.

## Open, the owner's

Nothing: the five points of this slice were answered with #815's change (2026-12-26).

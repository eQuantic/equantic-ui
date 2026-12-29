# interaction-states Specification

## Purpose
What a box looks like while an interaction state is active: the partial style (`StyleDiff`) a state
lays over the base, how each of its members applies on the web and on Photon, and how the lists a
state shares with the base (the shadows, the background layers) are written while it is active, so
a hover, a focus and the states that follow them mean the same thing on every target.

## Requirements

### Requirement: A hover applies every member of its diff on every target

While a box is hovered, every member its `Hover` diff sets SHALL apply, on the web and on Photon:
background, border, elevation, opacity, backdrop blur, transform and custom
shadows. A member the diff leaves unset SHALL keep the base value.

#### Scenario: A hover that lifts a box

- **WHEN** a box declares `Hover = new StyleDiff { Transform = Transform2D.Translate(0, -2) }` and the
  pointer is over it
- **THEN** the web writes `transform: translate(0, -2px)` under the box's `:hover` class, and Photon
  draws the box translated two units up

#### Scenario: A hover that raises the elevation, on Photon

- **WHEN** a box at elevation 1 declares `Hover = new StyleDiff { Elevation = 3 }` and is hovered
- **THEN** Photon draws elevation 3's shadow, where it drew elevation 1's

### Requirement: A state's shadow list composes the way the base's does

While a state is active, the box's shadow list SHALL be the state's own shadows (or the base's), then the list of
the state's elevation (or of the base's), so a state that changes one keeps the other. The web's `box-shadow` writes that
list's outer shadows before its inner ones, which CSS paints apart.

#### Scenario: A hover that deepens the elevation of a glowing card

- **WHEN** a box with a glow and an inner highlight in its `Shadows` declares `Hover = new StyleDiff { Elevation = 3 }`
- **THEN** the web's `:hover` `box-shadow` lists the glow, the layers of level 3 and the inner highlight, where a
  state that wrote its level alone would drop the other two

#### Scenario: A hover that replaces the box's own shadows

- **WHEN** a box at elevation 2 with a glow declares `Hover = new StyleDiff { Shadows = [larger] }`
- **THEN** both targets draw the larger glow over level 2's layers

#### Scenario: A hover that drops the shadow

- **WHEN** a box whose only shadow is elevation 2 declares `Hover = new StyleDiff { Elevation = 0 }`
- **THEN** the web's `:hover` writes no layer of its own, so the base's shadow does not show through

### Requirement: A state's background layers compose the way the base's do

While a state sets `Background`, the box's fill SHALL be the state's brush and nothing of the base's, on both
targets. The web SHALL write, under the state, `background-color` and every background list the state's brush
has, one entry per layer as the base writes them. A state's brush with no image layer SHALL write
`background-image: none` when the box's fill at rest, or another of its states', has an image layer, and SHALL write
no `background-image` when none has, so that a box whose fills are all solids writes none; a clip is written and
replaced the same way. A fill that changes from a solid to a solid SHALL glide when the box's transition covers
colours, as it did, and any other change of fill SHALL apply at once on both targets, with one limit on the web: CSS
takes a transition from the style arrived at, so a box that can show a fill that is not a `SolidBrush` (a gradient,
a pattern or layers, layers of solids alone included), at rest or in a state, SHALL apply every change of fill at once there, a solid to a solid included, and a re-render from such a fill
to a solid, which the new style alone decides, still fades the colour under it on the web.

#### Scenario: A hover gradient over a patterned box

- **WHEN** a box whose fill is a grid over a colour declares `Hover = new StyleDiff { Background =
  Brush.Layered(colour, grid, sheen) }`, `sheen` a linear gradient
- **THEN** the web's `:hover` writes the gradient and the grid as `background-image`, and `auto` and the grid's
  size as `background-size`

#### Scenario: A hover of one colour over a gradient

- **WHEN** a box whose fill is a gradient declares `Hover = new StyleDiff { Background = theme.Surface }` and is
  hovered
- **THEN** the web's `:hover` writes the colour and `background-image: none`, Photon draws the colour alone, and
  neither draws the gradient

#### Scenario: A box of solids alone

- **WHEN** a box filled with a colour declares a hover, a focus and a press of other colours
- **THEN** the web writes each state's `background-color` and no `background-image`

#### Scenario: An image in one state, cleared by another

- **WHEN** a box filled with a colour declares a hover of a gradient and a press of a colour
- **THEN** the press writes `background-image: none`, so the pressed box shows the colour alone while the pointer is
  over it

#### Scenario: A box that can show a gradient

- **WHEN** a box with `Transition` over colours, filled with a colour, declares a hover of another colour and a press
  of a gradient
- **THEN** the web leaves `background-color` out of its transition, so the hover applies at once, where Photon
  glides it

#### Scenario: A gradient that becomes another

- **WHEN** a box with `Transition` over colours hovers from one gradient to another
- **THEN** both targets draw the second from the first frame of the hover

### Requirement: A shadow with no geometry is not drawn

A shadow whose two offsets, blur and spread are all zero SHALL draw nothing on either target, inner or outer. The
web SHALL leave it out of the `box-shadow` list, on both of its producers, except where it stands for a layer
another of the box's states has, as the blank layer that state glides from.

#### Scenario: A list with a zero shadow in it

- **WHEN** a box declares `Shadows = [new ShadowSpec(0, 0, 0, 0, c), new ShadowSpec(0, 2, 4, 0, c)]`
- **THEN** the web's `box-shadow` lists the second shadow alone, and Photon draws one shadow

### Requirement: An element carries each atomic class once

An element's class attribute SHALL name each atomic class once, on both web producers, including
the one class the two spellings of a vendor-prefixed property share.

#### Scenario: A backdrop blur

- **WHEN** a box declares a backdrop blur, at rest or under a state
- **THEN** its class attribute names the blur's class once

### Requirement: A control's press shows on every box inside it

While a `Pressable` is pressed, every box inside it that declares a `Pressed` diff SHALL apply it, on
the web and on Photon, with every member applying as a hover's do and the lists it shares with the
base composed as a hover's are, up to a control nested in it: the boxes of a nested control SHALL
apply their `Pressed` diff only while that control is the one pressed, and a pressed nested control
SHALL leave the control around it unpressed. A disabled control SHALL show no press.

#### Scenario: A button that presses in

- **WHEN** a `Pressable` over a box with `Pressed = new StyleDiff { Transform = Transform2D.Scale(0.985f) }`
  is pressed with the pointer
- **THEN** the web writes `transform: scale(0.985)` under the pressed family's selector for the box's
  class, and Photon draws the box scaled to 0.985 about its centre

#### Scenario: A simulated press

- **WHEN** the same control is drawn inside `Simulated(SimulatedState.Pressed, …)`
- **THEN** both targets draw the box pressed with nothing held

#### Scenario: A disabled control, pictured or inside a pressed control

- **WHEN** a disabled `Pressable` whose box declares a `Pressed` diff is drawn inside
  `Simulated(SimulatedState.Pressed, …)`, or inside an enabled `Pressable` that is pressed
- **THEN** neither target draws the box pressed, and the web writes it no press rule

#### Scenario: A row pressed around a control

- **WHEN** a pressable row holds a pressable control, each of their boxes declaring a `Pressed` fill,
  and the row is pressed outside the control
- **THEN** both targets draw the row's box pressed and the control's box unpressed, the web through a
  pressed family that leaves out a box under a control that is not active

#### Scenario: A control pressed inside a row

- **WHEN** the control in that row is pressed
- **THEN** both targets draw the control's box pressed and the row's box unpressed, the web through a
  pressed family that selects the active control holding no active control

#### Scenario: A picture of a row around a control

- **WHEN** that row, with a text beside the control, is drawn inside
  `Simulated(SimulatedState.Pressed | SimulatedState.Focused, …)`
- **THEN** both targets picture the row pressed and focused, ring included, and the control in it
  neither pressed nor focused, keeping its real press and focus rules on the web

### Requirement: A control's focus shows on every box inside it

While a `Pressable` has keyboard focus, every box inside it that declares a `Focus` diff SHALL apply
it, on the web and on Photon, up to a control nested in it, whose boxes SHALL apply their `Focus` diff
only while that control is the one focused.

#### Scenario: A focused control

- **WHEN** a `Pressable` over a box with `Focus = new StyleDiff { Border = new Border(2, theme.FocusRing) }`
  takes keyboard focus
- **THEN** the web writes the border under the focus family's selector for the box's class, and
  Photon draws the box with that border

#### Scenario: A row focused around a control

- **WHEN** a pressable row holding a pressable control takes keyboard focus
- **THEN** both targets draw the row's box focused and the control's box unfocused, the web through a
  focus family that leaves out a box under a control inside the focused one

### Requirement: Pressed beats focus, and focus beats hover

When more than one state applies to a box, the press SHALL win over the focus and the focus over the
hover, member by member, on both targets, whatever order the rules reach the stylesheet in.

#### Scenario: A hovered, focused and pressed box

- **WHEN** a box declares `Hover`, `Focus` and `Pressed` diffs that each set `Opacity`, and its control
  is hovered, focused and pressed at once
- **THEN** the box shows the `Pressed` diff's opacity on both targets

### Requirement: The focus ring keeps the box's shadows

The focus ring SHALL be drawn beside a focused control's own shadows, inner and outer, and its elevation's, on both
targets, over all of them, and a simulated focus SHALL draw it as a real one does.

#### Scenario: A raised button takes focus on the web

- **WHEN** a `Pressable` over a box at elevation 2 takes keyboard focus
- **THEN** the box's computed `box-shadow` lists the 2dp Surface gap, the 2dp focus ring and the level's layers

### Requirement: A change of a box's shadows glides layer by layer

A box with a `Transition` over the shadow channel SHALL glide its shadow list between states on both targets,
layer by layer within each kind: the n-th outer layer to the n-th outer layer and the n-th inner to the n-th inner,
each its offsets, blur, spread and colour, and a layer with no counterpart from or to a transparent one of no
size. A change of elevation SHALL glide every layer of the level the same way.

#### Scenario: A glow that deepens on hover

- **WHEN** a box with `Transition = new TransitionSpec(StyleChannels.Shadow, 100)` and a shadow of its own is
  hovered and its hover replaces that shadow with a larger one
- **THEN** the frame 50ms later draws a shadow between the two, on Photon, and the computed `box-shadow` halfway
  holds one, in a browser

#### Scenario: A level that rises under a two-layer theme

- **WHEN** a card under `MaterialTheme` glides from elevation 1 to elevation 3
- **THEN** halfway its ambient layer and its key layer are each between their two values, on both targets

#### Scenario: A state that adds an outer layer to a box with an inner one

- **WHEN** a box whose `Shadows` hold one outer and one inner shadow is hovered and its hover holds two outer
  shadows and the same inner one
- **THEN** halfway the second outer layer is at half its size and alpha and the inner one is unchanged, in a
  browser and on Photon, where a list written as it stands would jump to its end

### Requirement: A pinned header's scrolled style applies every member on every target

While the surface a `Pinned` header pins to has scrolled past `Pinned.ScrolledThreshold` (8dp), every
member of its `ScrolledStyle` SHALL apply, on the web and on Photon, under the header's own `Transition`.
Its `Border` is the whole border it states, a hairline along the bottom edge as
`Border.Only(BorderSides.Bottom, 1, line)`, and the header draws none when it states none. The surface SHALL be
the nearest ScrollView around the header, or the page when there is none.

A header hands no type down, so a `ScrolledStyle` that sets `Type` SHALL be refused: a box inside the header sets it in its
own `Scrolled` look.

#### Scenario: The member a developer reaches for first

- **WHEN** a header's `ScrolledStyle` sets `Elevation = 2`, and the page scrolls past 8px
- **THEN** the web writes the elevation's shadow under the header's `[data-eq-scrolled]` rule, and
  Photon draws it while the scroll view is past 8dp

#### Scenario: A header in a scrolling panel

- **WHEN** a header pinned inside a ScrollView panel is on a page that scrolls, and only the page has
  scrolled
- **THEN** the header is not scrolled; when the panel scrolls past the threshold, it is

#### Scenario: The threshold

- **WHEN** the surface is at 8 and then at 9
- **THEN** the header is not scrolled at 8 and is at 9, on both targets

#### Scenario: A type no text would take

- **WHEN** a header is built with `ScrolledStyle = new StyleDiff { Type = type }`
- **THEN** building it throws, naming the box's `Scrolled` look, on both targets

### Requirement: A state's border is drawn in place of the box's

While a state is active, the `Border` its diff sets SHALL be drawn in place of the box's, every side of it, on the
web as on Photon, in the room the box's resting border keeps. A diff that sets none SHALL keep the box's. The border
drawn, and the place of the content, SHALL be the same whichever state under it is active too, whether either border is
drawn inside, on or outside the edge, or draws nothing.

#### Scenario: A hover that recolours one side's neighbours

- **WHEN** a box with `Border = new Border(stroke, stroke, stroke, accessible)` declares
  `Hover = new StyleDiff { Border = new Border(strokeHover, strokeHover, strokeHover, accessibleHover) }`
- **THEN** under the pointer both targets draw three sides in `strokeHover` and the bottom in `accessibleHover`

#### Scenario: A hover border on a box that draws one edge

- **WHEN** a box with `Border = Border.Only(BorderSides.Bottom, 1, c)` declares
  `Hover = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 2, c) }`
- **THEN** the web's hover rule widens the bottom side alone, never a shorthand that draws four edges, and the
  box's content does not move

#### Scenario: A focus that thickens an overlaid outline

- **WHEN** a box with `Border = new Border(1, outline) { Overlay = true }` declares
  `Focus = new StyleDiff { Border = new Border(3, primary) { Overlay = true } }` and its control takes focus
- **THEN** both targets draw 3 units of `primary` inside its edge, and its content does not move

#### Scenario: A border inside the edge over a state's that is laid over it

- **WHEN** a box with `Populated = new StyleDiff { Border = new Border(2, a) { Overlay = true } }` and
  `Focus = new StyleDiff { Border = new Border(2, b) }` is populated, and its control takes focus
- **THEN** both targets draw 2 units of `b` and nothing of `a`

#### Scenario: A focus ring on a box with no room, under a press that raises it

- **WHEN** a box with neither padding nor border declares `Focus = new StyleDiff { Border = new Border(2, ring) }`
  and `Pressed = new StyleDiff { Elevation = 2 }`, and its control is focused and held down
- **THEN** both targets draw the ring inside the box's edge and the raised shadow

#### Scenario: A box inside a box, each drawing a state's border with no room

- **WHEN** the pointer is over an outer box and not over the box inside it, and both declare a hover border their
  padding cannot hold
- **THEN** the outer box draws its border and the inner one draws none

### Requirement: A pressed fill is its surface's Pressed diff

A control SHALL draw a pressed fill only through the `Pressed` diff of the box it fills, on the web and
on Photon, with no other mechanism writing a background under the pressed family. The fill SHALL beat
the box's own fill, its hover's and its control's focus's, and a control whose boxes declare no
pressed background SHALL keep their own fill while pressed.

#### Scenario: A filled button pressed

- **WHEN** a primary `Button` is pressed with the pointer
- **THEN** the web writes the variant's `Pressed` colour as `background-color` under the pressed
  family's selector for the surface's class, with no `!important` and no custom property on the
  control, and Photon draws the surface in that colour

#### Scenario: A hovered button pressed

- **WHEN** a primary `Button` is hovered and then pressed with the pointer
- **THEN** both targets draw the surface in the variant's `Pressed` colour, not its `Hover` colour

#### Scenario: A control with no pressed fill

- **WHEN** a `Pressable` over a filled box that declares no `Pressed` diff is pressed
- **THEN** both targets draw the box in its own fill, never transparent

#### Scenario: A simulated press

- **WHEN** a primary `Button` is drawn inside `Simulated(SimulatedState.Pressed, …)`
- **THEN** both targets draw the surface in the variant's `Pressed` colour with nothing held, and the
  web writes no `eq-pressed` marker on the control

### Requirement: A hover inside a control is the control's

A box inside an enabled control, a `Pressable` or a `Control`, SHALL apply its `Hover` diff while that control is
hovered, on the web and on Photon, wherever the pointer is over the control, and a box of a control nested in it
SHALL react to its own control. A box inside a disabled control SHALL NOT apply its `Hover` diff, up to an
enabled control nested in it. A box outside every control SHALL apply its `Hover` diff while it is itself
hovered.

#### Scenario: An arrow that nudges when its button is hovered

- **WHEN** a `Pressable` holds a label and an arrow whose box declares
  `Hover = new StyleDiff { Transform = Transform2D.Translate(2, 0) }`, and the pointer is over the
  label
- **THEN** both targets draw the arrow translated two units right

#### Scenario: A control nested in a hovered control

- **WHEN** a hovered row holds a nested control whose box declares a `Hover` diff, and the pointer is
  over the row outside the nested control
- **THEN** neither target applies the nested control's `Hover` diff

#### Scenario: An icon that lights apart from its label

- **WHEN** a `Pressable` over a box with `Foreground = grey` and `Hover = new StyleDiff { Foreground = dark }`
  holds a `Text` and, in a box with `Hover = new StyleDiff { Foreground = brand }`, an `Icon`, and the pointer is
  over the text
- **THEN** both targets draw the text in `dark` and the icon in `brand`, and with the state read from the icon's
  own box the icon would be `dark`

#### Scenario: A box inside a disabled control

- **WHEN** a disabled `Pressable` holds a box that declares a `Hover` diff and the pointer is over that box
- **THEN** neither target applies it, and the web writes it no hover rule

### Requirement: A foreground descends to the text and icons that name none

A box MAY state a `Foreground`, and its `Hover`, `Focus` and `Pressed` diffs MAY state one too. A
`Text`, an `Icon`, a `Vector` and a `Spinner` that name no colour of their own SHALL be drawn in the foreground
of the nearest box above them that states one, resolved for that box's state, and in the theme's
`TextPrimary` when no box above them states one, on the web and on Photon.

#### Scenario: A label and an arrow that brighten under the pointer

- **WHEN** a `Pressable`'s surface states `Foreground = theme.TextSecondary` and
  `Hover = new StyleDiff { Foreground = theme.TextPrimary }`, and holds a `Text` and an `Icon` with no
  colour, and the control is hovered
- **THEN** both targets draw the text and the icon in `TextPrimary`, and in `TextSecondary` at rest

#### Scenario: A text that names its colour keeps it

- **WHEN** a `Text` with `Color = theme.Colors(Variant.Primary).Base` sits inside a box that states a
  foreground
- **THEN** both targets draw the text in its own colour

### Requirement: A translation can be a fraction of the box's own size

`Transform2D` SHALL carry a translation in fractions of the box's own laid-out width and height,
beside the translation in units, and both targets SHALL draw their sum.

#### Scenario: A band that starts outside its box

- **WHEN** a 200-unit-wide box declares `Transform = Transform2D.FractionalTranslate(-1.3f, 0)`
- **THEN** the web writes `translate(-130%, 0)` and Photon draws the box 260 units to the left

### Requirement: A navigation destination previews its selection when pressed

The pill of every destination of `BottomNavigation` and `NavigationRail` but the selected one SHALL
be pressed into the selection's own pill, `Primary.Subtle` at 40% opacity, on the web and on Photon,
never into `SurfaceSubtle`, the colour the handoff gives the hover. The selected destination's pill
SHALL keep its colour pressed.

#### Scenario: An unselected destination pressed

- **WHEN** a destination that is not the selected one is pressed
- **THEN** both targets draw its pill in `Primary.Subtle` at 40% opacity, never in the hover's colour

#### Scenario: The selected destination pressed

- **WHEN** the selected destination is pressed
- **THEN** its pill keeps `Primary.Subtle`

### Requirement: A chip rests, hovers and presses as B8 draws it

An unselected filter `Chip` SHALL rest outlined, with no fill, a 1dp `BorderStrong` edge and
`TextPrimary` text, and SHALL hover and press on `SurfaceSubtle`, on the web and on Photon. An Input chip SHALL draw its
label in `TextPrimary` and its close glyph in `TextMuted`.

#### Scenario: An unselected filter chip at rest

- **WHEN** an unselected filter chip is drawn
- **THEN** both targets draw it with no fill, a 1dp `BorderStrong` edge and a `TextPrimary` label

#### Scenario: An unselected filter chip hovered or pressed

- **WHEN** the pointer rests on an unselected filter chip, or the chip is pressed
- **THEN** both targets fill the chip whole with `SurfaceSubtle`

#### Scenario: An Input chip

- **WHEN** a removable Input chip is drawn
- **THEN** its label is `TextPrimary` and its close glyph `TextMuted`

### Requirement: A box follows the scrolled state of the header it is in

A box's `Scrolled` diff SHALL apply, every member of it, while the nearest `Pinned` around the box is
scrolled, which is while that header's surface has scrolled past `Pinned.ScrolledThreshold`, on the web
and on Photon, under the box's own `Transition`. A box inside no header SHALL never show it, and a header
SHALL be tracked whether or not it declares a `ScrolledStyle` of its own.

#### Scenario: The badge gives way to the mark

- **WHEN** a header holds a box with `Scrolled = new StyleDiff { Opacity = 0, Transform = Transform2D.Scale(0.6f) }`
  and the page scrolls past 8px
- **THEN** the web writes the opacity and the transform under a rule that selects on the header's
  `data-eq-scrolled`, and Photon draws the box faded and scaled while the scroll view is past 8dp

#### Scenario: A box in no header

- **WHEN** a box with a `Scrolled` diff is in no `Pinned`, on a page that has scrolled
- **THEN** the box keeps its resting style on both targets

#### Scenario: A header nested in another

- **WHEN** a box is in a header pinned inside a ScrollView that is itself inside a pinned header, and only
  the outer header is scrolled
- **THEN** the box keeps its resting style; when only the inner header is scrolled, it shows its diff

### Requirement: A control's states are laid over the scrolled diff

When a box is in a scrolled header and its own or its control's state applies too, the state SHALL win
over the `Scrolled` diff, member by member, and the `Scrolled` diff SHALL win over the box's resting
style, on both targets, whatever order the rules reach the stylesheet in.

#### Scenario: A link in a scrolled header is hovered

- **WHEN** a box declares a `Background`, a `Scrolled` diff and a `Hover` diff that each set the fill,
  its header is scrolled and the pointer is over it
- **THEN** the box shows the hover's fill on both targets, and with the pointer away, the scrolled fill

### Requirement: A control's reset of the user agent's button is one class

Every pressable SHALL carry the class `eq-press`, enabled or not, on both web producers, in the same place of its class
attribute, and the theme's stylesheet SHALL state its rule once: no padding, background or border, the inherited face
and colour, start alignment and `pointer-events: auto`. An enabled pressable SHALL take `cursor: pointer` from
`eq-pressable`. A pressable SHALL NOT name an atomic class for any of these.

#### Scenario: A button and a disabled one

- **WHEN** a page draws an enabled `Pressable` and a disabled one
- **THEN** the first's class attribute starts `eq-pressable eq-press` and the second's `eq-press`, neither names an
  atomic class for padding, background, border, font, colour, alignment, pointer-events or cursor, and the page
  hydrates with no difference

### Requirement: What every layout box declares is one class

Every `Box`, `Row` and `Column` SHALL carry the class `eq-box` first in its class attribute, on both web producers, and
the theme's stylesheet SHALL state its rule once, before every other class rule: `box-sizing: border-box` and
`pointer-events: auto`. A layout box SHALL NOT name an atomic class for either, except a box that paints nothing, which
SHALL keep its atomic `pointer-events: none`, outranking the rule.

#### Scenario: A box that paints and a row that does not

- **WHEN** a page draws a `Box` with a background inside a `Row` with none
- **THEN** both class attributes start `eq-box`, the box names no atomic class for `box-sizing` or `pointer-events`, the
  row names the atomic `pointer-events: none`, a press on the row's empty part reaches what is behind it, and the page
  hydrates with no difference

### Requirement: A box blends into its collapsed look as its header collapses

A box's `Collapsed` diff SHALL apply in proportion to the fraction of the nearest COLLAPSING header around it, a
`Pinned` whose `CollapseExtent` is above zero: `clamp((Offset - top) / CollapseExtent, 0, 1)`, `top` being where that
header is drawn. Each member the diff names SHALL be drawn at its resting value plus the fraction of the way to the
diff's value, on the web and on Photon, continuously as the view scrolls, with no component built again. Colours SHALL
blend premultiplied in sRGB, transforms component by component, elevations and shadows as their shadow lists. A
header that collapses nothing SHALL pass the fraction of the one around it through. A box in no collapsing header SHALL
keep its resting look.

#### Scenario: Half collapsed

- **WHEN** a box with `Opacity = 1` and `Collapsed = new StyleDiff { Opacity = 0, Background = white }` over a resting
  black fill is in a header with `CollapseExtent = 144` scrolled by 72 points
- **THEN** the box is drawn at opacity 0.5 with a fill of sRGB (0.5, 0.5, 0.5), on the web and on Photon

#### Scenario: Nothing is built

- **WHEN** that header's scroll view is scrolled from 10 to 40 points, its sliver ranges unmoved
- **THEN** the box's opacity follows from 0.93 to 0.72 on both targets and no component is built again

#### Scenario: A toolbar nested in the bar

- **WHEN** a box with a `Collapsed` diff is inside a pinned header that collapses nothing, inside a header that
  collapses, scrolled half way
- **THEN** the box is drawn at half its diff, the outer header's fraction, on both targets

#### Scenario: A re-render keeps the look

- **WHEN** the page renders again while the header is half collapsed
- **THEN** the box is still drawn at half its diff on the web, before and after the next scroll

### Requirement: A collapsed look sits between the scrolled look and a control's states

The `Collapsed` blend SHALL be laid over the box's `Scrolled` diff and under its hover, its control's focus and its
control's press, member by member, on both targets, whatever order the rules reach the stylesheet in. A member the
`Collapsed` diff names SHALL follow the scroll without the box's `Transition`.

#### Scenario: A hovered action in a collapsing bar

- **WHEN** a box declares a fill, a `Collapsed` diff that changes its opacity and a `Hover` diff that changes its fill,
  its header is half collapsed and the pointer is over it
- **THEN** it shows the hover's fill and half its collapsed opacity, on both targets

### Requirement: A collapsed look interpolates or is refused

`BoxStyle.Collapsed` SHALL refuse, where it is written, a diff whose `Background` is not one plain colour (a solid
brush laid and clipped at the border box), or a `Border` whose widths, lines, alignment or overlay differ from the
box's own, naming the member: only a colour blends between two looks, where a fill is laid or clipped does not, and of
a border only the colours blend. The box's `Border` and its `Collapsed` SHALL be checked against each other by
whichever is written second. A collapsed border of the box's own shape SHALL blend each side's colour.

#### Scenario: A gradient in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Background = Brush.Linear(…) }`
- **THEN** the construction throws an `ArgumentException` naming `Background`

#### Scenario: A colour clipped to the padding box in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Background = new SolidBrush(theme.Surface) {
  ClipTo = BoxArea.Padding } }`
- **THEN** the construction throws an `ArgumentException` naming `Background`

#### Scenario: A colour in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Background = theme.Surface }`
- **THEN** it is built, and the fill blends toward that colour as the header collapses

#### Scenario: A wider border in a collapsed look

- **WHEN** a `BoxStyle` is written with `Border = new Border(1, c)` and
  `Collapsed = new StyleDiff { Border = new Border(2, c) }`, in either order
- **THEN** the construction throws an `ArgumentException` naming `Border`

#### Scenario: A border that fades in

- **WHEN** a box with `Border = Border.Only(BorderSides.Bottom, 1, transparent)` and
  `Collapsed = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 1, line) }` is in a header half collapsed
- **THEN** both targets draw its bottom side at half of `line`'s alpha

### Requirement: A pictured focus rings the control a focus reaches

A focus pictured by `Simulated(SimulatedState.Focused, …)` SHALL ring the control a real focus lands on. For a pressable whose content is one control, and which lends itself to it, that is the control. For every other pressable it is the pressable itself, one that holds a control among other things included. The server and the browser SHALL write the same tree.

#### Scenario: A menu around the button that opens it

- **WHEN** a `Menu` around an `IconButton` is drawn inside `Simulated(SimulatedState.Focused, …)`
- **THEN** the ring is the button's, on the web and on Photon, and the element around it has none

#### Scenario: A pressable row that holds a button

- **WHEN** a pressable row of a text and a button is drawn inside the same picture
- **THEN** the ring is the row's

### Requirement: A state changes a box's corners

A `StyleDiff` MAY state `CornerRadius`. While the state is active the box SHALL be drawn with those corners in
place of its own, on the web and on Photon, in its fill, its border, its shadows and its clip, in every family a
diff is read in: a hover, a control's focus and press, a header's scroll and a header's collapse, which SHALL
blend each corner by the header's fraction. A diff that states none SHALL keep the box's corners.

#### Scenario: A button that squares its corners when pressed

- **WHEN** a `Pressable` over a box 40 high with `CornerRadius = new(999)` and
  `Pressed = new StyleDiff { CornerRadius = new(8) }` is pressed
- **THEN** the web writes `border-radius: 8px` under the pressed family's selector for the box's class, and
  Photon draws the box, its border and its shadow with corners of 8

#### Scenario: A pictured press

- **WHEN** the same control is drawn inside `Simulated(SimulatedState.Pressed, …)`
- **THEN** both targets draw the corners of 8 with nothing held

### Requirement: A state changes a box's own size about its centre

A `StyleDiff` MAY state `Width` and `Height`, each a number. While the state is active the box's own rectangle
SHALL have that size about the centre of the rectangle layout gave it, what the box holds SHALL be laid out in
the new rectangle, and nothing outside the box SHALL move: its parent SHALL measure and place it at its resting
size, on the web and on Photon. A `Transform` in the same diff SHALL apply to the resized rectangle about the same
centre.

#### Scenario: A handle that grows while its switch is pressed

- **WHEN** a box 52 by 32 holds, 8 from its top and its start, a box with `Width = 16`, `Height = 16` and
  `Pressed = new StyleDiff { Width = 28, Height = 28 }`, which holds a centred 8 by 8 box, all inside a
  `Pressable` that is pressed
- **THEN** on both targets the handle is drawn 28 by 28 from 2,2 to 30,30 in the track, its centre at 16,16
  where it rested, the 8 by 8 box is centred in it, and the track keeps its rectangle

#### Scenario: Siblings in a row

- **WHEN** a row of a 40 wide box, a 16 by 16 box that states `Hover = new StyleDiff { Width = 28, Height = 28 }`
  and a 40 wide box, with a gap of 8, is hovered on the middle box
- **THEN** on both targets the first and the third box and the row keep every coordinate, and the middle box is
  drawn 28 by 28 about its resting centre

#### Scenario: A thumb that widens from the edge it rests against

- **WHEN** a 27 by 27 box states `Pressed = new StyleDiff { Width = 34, Transform = Transform2D.Translate(3.5f, 0) }`
  and its control is pressed
- **THEN** both targets draw it 34 wide with its start edge where it rested

### Requirement: A state's size replaces a size the box states

The web realizer, the runtime's twin and Photon SHALL refuse a box whose state sets `Width` or `Height` while the box does not state both its own
`Width` and its own `Height` as fixed numbers, with the vocabulary's own message naming the member.
`BoxStyle.Collapsed` SHALL refuse, where it is written, a diff that sets `Width` or `Height`. The email realizer
draws no state and asks nothing of one.

#### Scenario: A state's width on a box that hugs

- **WHEN** a box with no `Width` and `Hover = new StyleDiff { Width = 28 }` is realized on the web, by the
  runtime's twin or on Photon
- **THEN** each fails with the same message, which names `Width` and says to state both of the box's sides

#### Scenario: A state's width on a box that states its width alone

- **WHEN** a box with `Width = 16`, no `Height` and `Hover = new StyleDiff { Width = 28 }` is realized on the
  web, by the runtime's twin or on Photon
- **THEN** each fails with that message: a wider box could wrap its content again and grow taller, which would
  move what is around it

#### Scenario: A size in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Height = 20 }`
- **THEN** the construction throws an `ArgumentException` naming `Height`

### Requirement: A state's corners and size glide on the geometry channel

A box SHALL glide its corners between two looks under the entry of its transition that covers them, the last one over
`StyleChannels.Corners`, `StyleChannels.Size` or `StyleChannels.All`, and a state's size under the last one over
`StyleChannels.Size` or `StyleChannels.All`, on the web and on Photon, a glide reversed mid-flight starting from what
is drawn. Each
corner of a box that states its width or its height, and whose states or collapsed look name corners, SHALL be
interpolated as it is drawn, on both targets; any other box's corners are interpolated as written and held where
each target draws them. Photon holds a corner to half the shorter side of the rectangle it draws. The web writes
each look's corners held to half the shorter side the box can have while that look is in force: on each axis the
look's own size, or the resting one where it names none, and every size a state in force with it lays, a state over
it in the cascade always and a state under it only where the look names no size on that axis. The resting corners
are held to the resting size. Corners no entry covers SHALL change at once, and so SHALL a state's size no entry
covers. While a size glides, nothing outside the box SHALL move.

A resting size that changes SHALL glide under the same transition, and SHALL add up with what a state's size adds
to it or takes from it: the web glides the resting size on the room the box stands in and writes a state's size as
what it adds over that room, as Photon glides the two on a track each.

#### Scenario: A full corner half way to a small one

- **WHEN** a box 40 high with `CornerRadius = new(999)`, `Pressed = new StyleDiff { CornerRadius = new(8) }` and a
  linear transition of 100 ms over `StyleChannels.Size` has been pressed for 50 ms
- **THEN** both targets draw corners of 14, the web having written the resting corner as 20px

#### Scenario: A corner under a press while a hover sizes the box

- **WHEN** a box of 16 by 16 states `Hover = new StyleDiff { Width = 28, Height = 28 }` and
  `Pressed = new StyleDiff { CornerRadius = new(999) }`, and is pressed under the pointer
- **THEN** both targets draw it 28 by 28 with corners of 14, the web having written `border-radius: 14px` under the
  pressed family

#### Scenario: A resting size that changes out of a press

- **WHEN** the handle of 16 that is 28 when pressed is released as the screen builds it resting at 24, under a
  transition over `StyleChannels.Size`
- **THEN** both targets glide it from 28 to 24 without passing under 24, Photon drawing 26 half way through a
  linear one

#### Scenario: A handle half way

- **WHEN** the handle of 16 that is 28 when pressed has been pressed for half of a linear transition over
  `StyleChannels.Size`
- **THEN** both targets draw it 22 by 22 about its resting centre, and its siblings have not moved

#### Scenario: A box that names no geometry

- **WHEN** the same handle states `Transition = TransitionSpec.Colors()` and is pressed
- **THEN** the next frame draws it 28 by 28

#### Scenario: The corners on a motion of their own

- **WHEN** the handle of 16 that is 28 when pressed, with corners of 2 at rest and of 6 pressed, states a linear
  transition of 400 ms over `StyleChannels.Size` and then one of 100 ms over `StyleChannels.Corners`, and has been
  pressed for 100 ms
- **THEN** both targets draw it 19 by 19 with corners of 6

#### Scenario: The corners alone

- **WHEN** the same handle states only a linear transition of 100 ms over `StyleChannels.Corners` and has been pressed
  for 50 ms
- **THEN** both targets draw it 28 by 28 with corners of 4

### Requirement: Less motion draws a state's shape and size at once

While the person has asked for less motion, a state's corners and size SHALL be drawn at once, whatever the box's
transition names. Photon's clock SHALL snap them. On the web the SDK's one rule for less motion, under which every
transition it writes takes no time (#2673), SHALL cover them, and this change SHALL write no rule of its own.

#### Scenario: A pressed handle under less motion

- **WHEN** the handle with a transition over `StyleChannels.All` is pressed while the setting is on
- **THEN** Photon's next frame draws it 28 by 28, and the web writes the box's transition as it writes any other,
  with no less-motion rule of this change's own

### Requirement: A control of several nodes is one control

A `Control` SHALL draw nothing, take no focus and add no geometry, and every realizer SHALL realize it. While it
is enabled, every box whose nearest control it is SHALL apply its `Hover` diff while the pointer is over anything
the control holds, its `Focus` diff while a stop the control holds has the focus that stop shows, and its
`Pressed` diff while a press is held on anything the control holds, on the web and on Photon, in the order
pressed over focus over hover. On the web each SHALL be a rule selecting on the control's host, with no handler
and the same markup before and after hydration. A `Simulated` node SHALL picture a `Control` as it pictures a
`Pressable`.

A pointer or a press SHALL be on what it lands on, the frontmost thing under the point that draws or answers: what a
dialog, or a sibling stacked over a control, draws there takes both from the control, and neither is on a control
where it draws nothing. The control a press is in SHALL be the nearest one around what the press lands on. What a
control holds in a layer of its own, an `Overlay`, the panel of an `Anchored` or a floating `Pinned`, SHALL be a
part of it, wherever it is drawn.

#### Scenario: Two fingers on two controls

- **WHEN** two fingers go down on Photon, each on a part of a `Control` of its own, and the first lifts
- **THEN** both controls' parts are drawn pressed while both are down, and the second's alone after the first lifts

#### Scenario: A label that follows its field's focus

- **WHEN** a `Control` holds a box with `Focus = new StyleDiff { Foreground = accent }` over a `Text`, beside a
  `TextEntry`, and the entry takes the focus by a press or by the keyboard
- **THEN** both targets draw the text in `accent`, the web through a rule on the control's host, and nothing is
  built again

#### Scenario: A box that follows its field's hover

- **WHEN** the pointer is over the text of that field
- **THEN** a box in the same `Control` that declares a `Hover` border is drawn with it on both targets

#### Scenario: The pointer between two parts

- **WHEN** the pointer is in the gap a `Column` leaves between the field's label and its entry, where nothing is drawn
- **THEN** neither target draws that border

#### Scenario: A panel of a disabled field

- **WHEN** a `Control` with `disabled: true` holds an `Overlay` whose box declares a `Hover` diff, and the pointer is
  over that box
- **THEN** neither target applies the diff

#### Scenario: A pictured field

- **WHEN** the field is drawn inside `Simulated(SimulatedState.Focused, …)`
- **THEN** both targets draw the text in `accent` with nothing focused

#### Scenario: A dialog over a field

- **WHEN** a modal `Overlay` covers a field in a `Control` and is pressed, on a button of its own or on its scrim
- **THEN** neither target draws the field pressed

#### Scenario: A pressable stacked over a field

- **WHEN** a `Stack` holds the field and, over it, a painted `Pressable`, which is pressed
- **THEN** neither target draws the field pressed

### Requirement: A box follows the nearest control, and a control stops at a control of its own

A box SHALL take its states from the nearest `Pressable` or `Control` around it. A `Pressable` inside a `Control`
SHALL be a part of it: its focus and its press SHALL be the control's too. A `Control` nested in a `Control` SHALL
be a control of its own, enabled or disabled: its focus and its press SHALL NOT be the outer control's, and a
disabled one lends no state while it stops them. A hover SHALL reach every control around the pointer. A `Pressable` nested in a `Pressable` SHALL stay two controls.

#### Scenario: A button inside a field

- **WHEN** a `Control` holds a label box with a `Focus` diff, a `TextEntry` and a `Pressable` whose box declares a
  `Focus` diff of its own, and the pressable takes keyboard focus
- **THEN** both targets apply the pressable's box's diff and the label's

#### Scenario: A control of its own inside a field

- **WHEN** the same pressable is wrapped in a `Control` of its own and takes keyboard focus
- **THEN** both targets apply the pressable's box's diff and not the label's; with the focus on the entry, the
  label's and not the pressable's box's

#### Scenario: A track pressed around a thumb

- **WHEN** a `Control` holds two pressables and, beside them, a box with a `Pressed` diff, and one of the
  pressables is pressed
- **THEN** both targets apply the box's `Pressed` diff

#### Scenario: A disabled control inside a field

- **WHEN** a field's `Control` holds a disabled `Control` with a part and a `TextEntry` in it, and the part is
  pressed or the entry focused
- **THEN** neither target applies the `Pressed` or the `Focus` diff of the field's own boxes

### Requirement: A disabled control shows none of its states

No box inside a disabled `Control` or a disabled `Pressable` SHALL apply a `Hover`, a `Focus` or a `Pressed` diff,
real or pictured, up to an enabled control nested in it, on the web and on Photon.

#### Scenario: A disabled field

- **WHEN** a `Control` with `disabled: true` holds a box with a `Hover` border and the pointer is over it, or the
  control is drawn inside `Simulated(SimulatedState.Hovered | SimulatedState.Focused, …)`
- **THEN** neither target draws the border, and the web writes the box no state rule

#### Scenario: A state pictured inside a disabled control

- **WHEN** a disabled `Control` or `Pressable` holds a `Simulated(SimulatedState.Hovered, …)` around a box with a `Hover`
  fill, at rest, in a scrolled header with a `Scrolled` fill, or in a collapsing one with a `Collapsed` fill
- **THEN** neither target draws the hover's fill: the box is drawn at rest, in its scrolled look and in its collapsed one

### Requirement: A control with no room around it is ringed inside

A focused control that what clips it, a box, a scroll view or the window, cuts on two opposite sides SHALL have its focus
ring drawn inside, on the web and on Photon: the focus colour on the edge of what the clips leave of it, then Surface,
over what the control holds, with the rounder of the control's corner and the clip's. In a browser a list that scrolls
what it holds SHALL have the focus colour's line alone, and a box whose own styles say how its focus looks SHALL keep what
they say. A side is cut when less than the ring's 4dp, less the half unit that layout rounds, stands between the control and
the clip. On an axis its content scrolls, a scroll view SHALL cut nothing, and neither SHALL what clips the scroll view.
The ring SHALL be under a pinned header the control is scrolled beneath, and SHALL make nothing around the control scroll.
Every other control SHALL keep its ring outside. A pictured focus and a run of
text that links SHALL keep it outside.

#### Scenario: A picture that fills a card opens a page

- **WHEN** a `Pressable` or a `Link` that holds an image fills a box that clips with a corner of 16, and Tab reaches it
- **THEN** the whole ring is seen, over the image, inside the control and with that corner

#### Scenario: A row of a list

- **WHEN** a row goes from one side of a scrolling list to the other, and Tab reaches it
- **THEN** its ring is inside the row, whole, wherever the list stands

#### Scenario: A row with a tooltip, half under a pinned header

- **WHEN** a row that holds a tooltip has the focus and the list scrolls it half under its pinned header
- **THEN** the header covers the part of the ring that is under it

#### Scenario: An item that clips itself and has a border

- **WHEN** an item sorted by the keyboard is a box that clips, with a border of 2, as wide as the window
- **THEN** both lines of its ring are seen, inside the border

#### Scenario: A list that fills the window

- **WHEN** a list that scrolls fills the window or a card, and a row of it from one side to the other is half scrolled out
- **THEN** the row's ring is the one it had in view, inside, around the whole row

#### Scenario: A menu that opens in the control

- **WHEN** a tree from one side of the window to the other has the focus, and one of its rows opens a menu
- **THEN** the menu is over what the page draws below the tree, and a press outside closes it

#### Scenario: A table in a card

- **WHEN** a table fills a card that clips with a corner of 16, and Tab reaches the table
- **THEN** the whole ring is seen, inside the card and with that corner

#### Scenario: A control in an open panel

- **WHEN** a panel opens from a control in a card that clips, and Tab, or the panel as it opens, puts the focus on a control in it
  that is as wide as the card
- **THEN** its ring is outside it, since nothing around the panel's anchor cuts a panel, and it is inside only where the panel's own
  box, cut to the room the window has, leaves it none

#### Scenario: A button in the corner of a card

- **WHEN** a button stands at the top left of a card that clips and leaves room at its right and below
- **THEN** its ring is outside it, on the sides the card leaves

#### Scenario: A control with room

- **WHEN** a control has 4dp or more on each side
- **THEN** its ring is the one it had, outside it

### Requirement: A focus ring is around the control that has the focus

The focus ring SHALL be drawn around the control that has the focus, around all of it: a row is rung whole, on the web and
on Photon, whatever its first part is and whatever else it holds, with the corners of the box, the row or the image that
fills it. No other control's box SHALL take it. A control moved by a transform SHALL have it where the control is drawn. A
code surface and a sheet surface SHALL draw none, since the caret and the active cell say where the focus is.

#### Scenario: A pressable around a text

- **WHEN** a `Pressable` around a text stands above a card, and Tab reaches it
- **THEN** the ring is around the text, on the web and on Photon, and the card has none

#### Scenario: A row that holds a button

- **WHEN** Tab reaches a `Pressable` around a row of a text and a button
- **THEN** the ring is around the row, on the web and on Photon, and not around the button

#### Scenario: A picture that follows the theme's mode

- **WHEN** Tab reaches a `Pressable` around an image that has a dark source
- **THEN** the ring is around the image, in a browser too, where that image is in a wrapper that draws no box

#### Scenario: A row of tabs

- **WHEN** Tab reaches a row of tabs whose third tab is chosen
- **THEN** the ring is around the row, on the web and on Photon, and not around its first tab

### Requirement: A control's parts follow whether its entry holds text

A box SHALL apply its `Populated` diff while the control it is inside is populated. A control SHALL be populated
while a `TextEntry` it holds, and no control nested in it holds, has text, or as its `Control` states: a `Control`
whose `Populated` is true is populated whatever it holds, and one whose `Populated` is false is not. On the web the
diff SHALL be a rule selecting on the control's host, with no handler and the same markup before and after hydration,
so a field the server wrote with a value is drawn populated before any script runs. On Photon it SHALL follow the
entry's text from one frame to the next, with nothing built again. A disabled control SHALL still show it.

#### Scenario: A label that follows what its field holds

- **WHEN** a `Control` holds a box with `Populated = new StyleDiff { Foreground = accent }` over a `Text`, beside a
  `TextEntry("")`, and a person types one character
- **THEN** both targets draw the text in `accent`, and nothing is built again

#### Scenario: A field the server wrote with a value

- **WHEN** the same field is served with `TextEntry("Ada")` and the page's scripts are not run
- **THEN** the browser draws the text in `accent`

#### Scenario: A control that says it is populated

- **WHEN** a `Control(child, populated: true)` holds the box and no entry
- **THEN** both targets draw the text in `accent`, and with `populated: false` around an entry that holds text
  neither does

#### Scenario: An entry in a control of its own

- **WHEN** a `Control` holds the box and, nested in it, a `Control` around a `TextEntry("Ada")`
- **THEN** neither target draws the outer box's text in `accent`

#### Scenario: A disabled field with a value

- **WHEN** the field is `Control(child, disabled: true)` and its entry holds text
- **THEN** both targets draw the text in `accent`, and no hover, focus or press of it

### Requirement: A populated diff lies under a control's hover, focus and press

When more than one diff applies to a box, they SHALL be laid member by member in this order, the later over the
earlier, on both targets: the box's own style, its scrolled diff, its collapsed look, its `Populated` diff, its
`Hover` diff, its `Focus` diff, its `Pressed` diff. The elevation and the shadows are one member of the collapsed look:
where a diff over it sets either, the box SHALL be drawn with that one and its own other one, and not with the blend's.

#### Scenario: A populated and focused box

- **WHEN** a box declares `Populated` and `Focus` diffs that each set `Foreground`, and its control is populated and
  focused
- **THEN** the box's text is drawn in the focus diff's colour on both targets

#### Scenario: A populated box that raises its shadow under a collapsing header

- **WHEN** a box with an elevation of 1 and a shadow of its own declares a `Collapsed` diff that changes both and
  `Populated = new StyleDiff { Elevation = 3 }`, its control is populated and its header is half collapsed
- **THEN** both targets draw the elevation of 3 and the box's own shadow

#### Scenario: A populated box under a scrolled header

- **WHEN** a box inside a scrolled `Pinned` declares `Scrolled` and `Populated` diffs that each set `Opacity`, and its
  control is populated
- **THEN** the box shows the populated diff's opacity on both targets

### Requirement: A state changes the type of the text its box hands down

`StyleDiff.Type` SHALL replace, while its state is active, the type the box hands down to the text and the entry
inside it that state none of their own, on the web and on Photon. It SHALL glide on the geometry channel under the
box's transition: the size, the line height and the tracking interpolate, and the text is set at each frame in the
interpolated style. Under less motion it SHALL be drawn at once.

A state's type that names neither a family nor the code face SHALL leave the face as it is under that state, and one that
is not italic the slant: the one of a state under it that is active too, else the box's.

#### Scenario: A label that shrinks under focus

- **WHEN** a box hands down a type of 16 on 24 and declares `Focus = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Regular) }`,
  and its control takes the focus
- **THEN** the text's line box is 16 high and its glyphs are set at 12 on both targets, within a device pixel of each
  other

#### Scenario: The glide

- **WHEN** the box's transition names `StyleChannels.Size` and the focus arrives
- **THEN** halfway through the transition's time on a linear curve the text is set at 14 on a line of 20, on both
  targets

#### Scenario: A text that states its own type

- **WHEN** the text inside the box is `Text("x", TypeRole.Caption)`
- **THEN** the state does not change it

#### Scenario: Two states, one that names a face

- **WHEN** a box's `Populated` type names a family and is italic, its `Focus` type names neither, and its control holds text
  and the focus
- **THEN** the text is set at the focus's size in the populated type's family, italic, on both targets

### Requirement: A state states the motion into it

A `StyleDiff` SHALL state a `Transition`, and while its state holds its entries SHALL be laid over the box's own
transition, channel by channel, as `TransitionSpec.Merge(box, state)` reads: a channel the state names glides on the
state's motion, and every other channel keeps the box's. So a change INTO the state SHALL glide on the state's motion,
and the change back to rest on the box's own, on the web and on Photon. A state that states none SHALL keep the box's.
A diff that states only a transition SHALL count as stating something (`StyleDiff.IsEmpty` is false). A
`BoxStyle.Collapsed` look that states one SHALL be refused where it is written, naming `Transition`, since a collapsed
look follows the scroll.

#### Scenario: Half way in and half way out

- **WHEN** a box of opacity 0.2 states a linear transition of 100 ms over `StyleChannels.Opacity` and
  `Hover = new StyleDiff { Opacity = 1, Transition = t }`, `t` a linear transition of 400 ms over the same channel,
  and the pointer has been over it for 200 ms; and then, the glide ended, the pointer has been away for 50 ms
- **THEN** both targets draw it at 0.6 the first time, and at 0.6 the second

#### Scenario: A state that states no motion

- **WHEN** the same box's hover states no transition and the pointer has been over it for 50 ms
- **THEN** both targets draw it at 0.6, on the box's 100 ms

#### Scenario: A state that names another channel

- **WHEN** the same box's hover states a transition over `StyleChannels.Colors` alone
- **THEN** its opacity glides in and out on the box's 100 ms

#### Scenario: A state that states only a motion

- **WHEN** a box states `Focus = new StyleDiff { Transition = t }` and nothing else of the focus
- **THEN** the diff is not empty, and a value a rebuild changes while the control is focused glides on `t`

#### Scenario: A collapsed look with a motion

- **WHEN** a box is written with `Collapsed = new StyleDiff { Opacity = 0, Transition = t }`
- **THEN** it is refused with an `ArgumentException` naming `Transition`

### Requirement: Between states, a channel glides on the motion of the look arrived at

The transition of a box in several states SHALL be its own with each state's laid over it in the states' order, the
scrolled look, the populated one, the hover, the focus and the press, channel by channel, and a change SHALL glide on
what that answers AFTER the change, on the web and on Photon. From one state straight into another, a channel SHALL
take the second state's motion where it names the channel. When a state ends and another still holds, it SHALL take
the motion of the state that still holds. Two states that hold at once and name different channels SHALL both apply.

#### Scenario: Hovered, then pressed

- **WHEN** a box's hover states a grey fill and a linear transition of 400 ms over `StyleChannels.Colors`, its press a
  white fill and one of 100 ms, and it is pressed under a pointer that has rested on it
- **THEN** both targets draw the fill half way from grey to white 50 ms after the press

#### Scenario: Released while hovered

- **WHEN** the press of that box is released once its fill is white, and the pointer stays on it
- **THEN** both targets draw the fill half way from white to grey 200 ms after the release, on the hover's motion

#### Scenario: Two states that name different channels

- **WHEN** a box's focus states a linear transition of 400 ms over `StyleChannels.Colors`, its press corners of 6 and
  one of 100 ms over `StyleChannels.Corners`, and the focused box is pressed while its screen builds it again with
  another fill
- **THEN** both targets draw the corners where they end 100 ms later, and the fill a quarter of its way

### Requirement: The web writes a state's motion as a custom property per channel

A box one of whose states states a transition SHALL declare, in its resting rule, a custom property for each channel
such a state names, `--eq-glide-` followed by `colors`, `opacity`, `transform`, `shadow`, `filters`, `size` or
`corners`, holding the timing that channel has at rest, and no time where the rest does not glide it; its `transition`
list SHALL read that property for every property of the channel; and each state's rule SHALL declare the property for
the channels it names, in the family the state's other declarations use, an entry over `StyleChannels.Size` declaring
both `size` and `corners`. Every time in such a property SHALL be written as every time of a transition is, so that
less motion covers it. A box none of whose states states a transition SHALL write no such property and the list it
writes today. The server's lowering and the runtime's twin SHALL write the same declarations byte for byte, and no
script SHALL run for a state's motion.

#### Scenario: The declarations of a state's motion

- **WHEN** the box of "Half way in and half way out" is lowered inside no control
- **THEN** its resting rule declares `--eq-glide-opacity: calc(100ms * var(--eq-motion, 1)) cubic-bezier(0, 0, 1, 1)`
  and `transition: opacity var(--eq-glide-opacity)`, and its hover rule declares the same property with `400ms`

#### Scenario: A channel only a state glides

- **WHEN** a box states no transition and `Focus = new StyleDiff { Foreground = accent, Transition = TransitionSpec.Colors(45) }`
- **THEN** its resting rule declares `--eq-glide-colors` with no time and lists the colours' properties on it, so the
  ink glides into the focus and changes at once out of it

#### Scenario: A box inside a box in its state

- **WHEN** a box whose hover re-times `StyleChannels.Opacity` holds a box that states a state's motion over the same
  channel, and the outer one is hovered
- **THEN** the inner box glides on its own resting motion, in Chrome and in Firefox

#### Scenario: A box whose states state no motion

- **WHEN** a box with `Transition = TransitionSpec.Colors()` and a hover that states a fill is lowered
- **THEN** its declarations are the ones it had before this change, byte for byte

#### Scenario: The twin writes the same

- **WHEN** the box of "Half way in and half way out" is lowered by the server and by the runtime's twin
- **THEN** the two write the same classes and the same rules

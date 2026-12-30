# layout Specification

## Purpose
How a node takes its place in the box its parent gives it, its line box, its size and its position,
the same on the web and on Photon, so one tree lays out alike on every target.

## Requirements

### Requirement: A Text has its own line box on every target

A `Text` SHALL be laid out on its own line box, at the line height its type style says, whatever its
parent is. On the web it SHALL lower as a block (the multi-line clamp keeping the box the clamp
needs), so a block parent's strut never reaches it.

#### Scenario: A small label in a padded pill

- **WHEN** a Box with padding 6 by 2 and a 1px border holds a Text at `TypeStyle(10, 15, …)`
- **THEN** the Box is 21px tall in Chromium and the Text 15px, at 3px from the box's top, the same as
  through a Column

#### Scenario: A Text that is a flex item

- **WHEN** a Text sits directly in a Row
- **THEN** its geometry is what it was, since a flex item was a block already

### Requirement: A drawing at a fill width keeps the artwork's aspect

A `Drawing` whose width is `SizeValue.Fill` and whose height is omitted SHALL be as wide as its
parent offers and as tall as that width divided by the artwork's aspect, on the web (server render
and hydration, with identical markup) and on Photon. An explicit height SHALL win over the aspect.
A drawing at a dp width SHALL lay out exactly as before.

#### Scenario: A filling drawing in a 400dp column

- **WHEN** a `Drawing` of a 480 × 832 artwork with `width: SizeValue.Fill` is laid out in a column
  400dp wide
- **THEN** its box is 400 × 693.33dp on Photon, and the web lowers it to `width: 100%` with
  `aspect-ratio: 0.5769`

#### Scenario: A dp width is unchanged

- **WHEN** a `Drawing` of a 3 : 1 artwork is given `width: 240`
- **THEN** its box is 240 × 80, as before

### Requirement: A positioned child is placed by fractions of its stack and of itself

A `Positioned` child SHALL be placed at its point offsets plus its fraction offsets times the
stack's size on that axis, and then moved by its shift times its own size, on both targets. With
neither a start nor an end (or a top nor a bottom) set, the axis SHALL keep the stack's alignment.

#### Scenario: A tooltip centred above a point

- **WHEN** a 100 × 30 child is positioned in a 400 × 800 stack with `StartFraction = 0.5`,
  `TopFraction = 0.25`, `Top = -16`, `ShiftX = -0.5` and `ShiftY = -1`
- **THEN** Photon places it at x = 150, y = 154, and the web lowers the anchor to
  `left: 50%`, `top: calc(25% - 16px)` and `transform: translate(-50%, -100%)`

#### Scenario: An end fraction

- **WHEN** a 40 × 20 child is positioned in a 400 × 800 stack with `EndFraction = 0.1`
- **THEN** Photon places its right edge 40dp from the stack's right edge (x = 320)

### Requirement: An auto-fill track repeats as often as fits

A grid whose columns are one `GridTrack.AutoFill(min, weight)` SHALL have as many columns as fit
tracks of at least `min` with the grid's gap between them (at least one), and SHALL share the
remaining width between them. A grid that combines an auto-fill track with any other track SHALL be
refused at construction.

#### Scenario: Cards in an 820dp panel

- **WHEN** a grid of `GridTrack.AutoFill(210)` with a 10dp gap is laid out 820dp wide
- **THEN** it has 3 columns of 266.67dp on Photon, and the web lowers it to
  `grid-template-columns: repeat(auto-fill, minmax(min(210px, 100%), 1fr))`

#### Scenario: Narrower than one track

- **WHEN** the same grid is laid out 150dp wide
- **THEN** it has one column 150dp wide

#### Scenario: Combined with another track

- **WHEN** a grid is constructed with `[GridTrack.AutoFill(210), GridTrack.Fixed(40)]`
- **THEN** construction throws, naming the auto-fill track as one that must stand alone

### Requirement: A Text takes the width its parent decides

A `Text` SHALL take the width its parent decides, where the parent decides one: a `Box` with a width,
a `Row` or a `Column` that stretches its children on that axis, and the page itself. Its lines SHALL
align across that width on every target. Its height SHALL stay the height of its lines inside a Box,
and a block stretch SHALL stop at an inline boundary, where the text keeps its content's width.

#### Scenario: A centred line in a sized Box

- **WHEN** a `Box` 300 wide holds a single-line `Text` with `Align = TextAlignment.Center`
- **THEN** the line is drawn centred across the 300, on Photon as on the web

#### Scenario: A centred paragraph in a stretching Column

- **WHEN** a `Column` 380 wide with `Cross = CrossAlign.Stretch` holds a two-line centred `Text`
- **THEN** both lines centre across the 380, the longest one included

#### Scenario: A button's label in a sized Box

- **WHEN** a `Box` 300 wide holds a `Pressable` whose child is a centred `Text`
- **THEN** the button hugs its label, as a `button` does inside a `div`

### Requirement: A stack caps a layer only where Photon does

On the web, a `Stack`'s layer SHALL be capped by the stack only on an axis Photon measures it against
the stack's extent: an axis the layer's child fills, an axis a `ScrollView` hugs, and either axis of a
layer that holds a scroller further down. On any other axis
the layer's size SHALL count toward the stack's own minimum, on the server and in the twin alike, so a
line cannot squeeze a hugging stack below its content.

#### Scenario: A hugging stack beside a wider sibling

- **WHEN** a row 726 wide holds a hugging `Stack` around a box 44 wide, or a hugging column of them, and a box 768 wide
- **THEN** the stack or the column is 44 wide in Chrome, as on Photon

#### Scenario: A filling scroller

- **WHEN** a `Stack` that fills a box 482 wide holds a horizontal `ScrollView` whose width is Fill, around 4000 of content
- **THEN** the stack is 482 wide and its cell is written `min-width: 0` and `min-height: 0`

#### Scenario: A hugging scroller

- **WHEN** the same stack holds a horizontal `ScrollView` with no width of its own
- **THEN** the stack is 482 wide and its cell is written `min-width: 0` and `min-height: 0`

#### Scenario: A layer that holds a scroller

- **WHEN** a `Stack` that fills a box 482 wide holds a hugging `Column` around a horizontal `ScrollView` over 4000 of content
- **THEN** the stack is 482 wide and the cell is written `min-width: 0` and `min-height: 0`

#### Scenario: A fixed layer that holds a scroller

- **WHEN** a `Stack` holds a box 44 wide around a column that holds a horizontal `ScrollView`
- **THEN** its cell is written `min-height: 0` and no `min-width`, the box's own width bounding the track

#### Scenario: A layer of a fixed size

- **WHEN** a `Stack` holds a box 44 wide and 24 tall, or a `ScrollView` 300 wide and 20 tall
- **THEN** its cell is written neither `min-width` nor `min-height`

#### Scenario: A layer that fills one axis

- **WHEN** a `Stack` holds a box whose width is Fill and whose height is 20
- **THEN** its cell is written `min-width: 0` and no `min-height`

### Requirement: A Positioned's anchor carries its key, bookmark and origin

The anchor a `Stack` builds for a `Positioned` SHALL carry the Positioned's key, its bookmark as the
element's `id` with the room a bookmark keeps above itself, and its origin, as the funnel writes them
on every other node's element, on the server and in the twin alike.

#### Scenario: A bookmarked Positioned

- **WHEN** a `Stack` holds `new Positioned(child, top: 0, end: -28) { Bookmark = "request", Key = "request-card", Origin = "Landing.cs:42" }`
- **THEN** its anchor has the id `request`, the key `request-card`, the attribute `data-eq-origin="Landing.cs:42"` and a `scroll-margin-top`, on both sides of hydration

#### Scenario: A component the stack expands

- **WHEN** a `Stack` holds a component that builds a `Positioned`, or one that builds a box, each with a `Bookmark`
- **THEN** the anchor, or the box's element, has that id, on both sides of hydration

### Requirement: A positioned child that fills spans the stack its flow sized

A `Stack` SHALL be sized by its flow children before its positioned children are measured. A positioned child that fills an axis it is anchored on SHALL span that axis between its anchors, on both targets, also when the stack sizes from its content. The axis it spans SHALL be decided by the stack, whatever the stack's own parent left open. A child anchored at both edges of an axis SHALL be offered the room between them whatever the child is, a component, a scroller, a canvas or a theme as well as a box: what fills SHALL stop at the far anchor, a scroller that hugs its content SHALL be capped there, and what has a size of its own SHALL keep it. What hugs SHALL be its content's height between a top and a bottom, where the stack has the height for it, a component that builds it included, and a room smaller than that SHALL take nothing from it. On Photon a stack SHALL measure an anchored child once in a pass: a `LayoutBuilder` that is that child, as written or built by a component, a theme or a moving value, SHALL be told the room between the anchors and no other, whatever builds the anchors, and SHALL NOT run again in a frame that changes neither.

#### Scenario: An action behind a row

- **WHEN** a `Stack` that fills a 400dp width holds `Positioned(Box { Width = 96, Height = Fill }, top: 0, bottom: 0, end: 0)` and a box 78dp tall in its flow
- **THEN** the stack is 78dp tall, and Photon places the action at x = 304, 96 x 78, as the web's absolute box spans its grid

#### Scenario: Through a component

- **WHEN** the positioned child is built by a component
- **THEN** it spans the stack's height in the same way

#### Scenario: A swipeable row

- **WHEN** a `SwipeableRow` holds a row 78dp tall, under a box that hugs its height
- **THEN** its action is 78dp tall on Photon, as on the web

#### Scenario: Any child between two anchors

- **WHEN** a component that builds a box filling both axes is positioned at `top: 12, start: 12, end: 30, bottom: 72` in a stack 400 by 721
- **THEN** it stands at 12, 12 and is 358 by 637 on both targets, and so is a filling scroller, a canvas or a theme there, and on Photon an animated builder and an adaptive node

#### Scenario: A hugging column between two anchors

- **WHEN** a hugging `Column` of boxes 10, 12 and 10 tall, the middle one in a `Flexible`, is positioned at `top: 4, bottom: 6` in a stack 78 tall by its content, or at `top: 40, bottom: 40` in one fixed at 100
- **THEN** it is 32 tall on both targets, as written or built by a component

#### Scenario: A builder inside a component between two anchors

- **WHEN** a component that builds a `LayoutBuilder` is positioned at `top: 10, start: 0, bottom: 10` in a stack 400 by 600, by a component of its own or not, and four frames are drawn
- **THEN** Photon runs the builder once, with a room 400 by 580

### Requirement: A SafeArea takes its child's size on every target

A `SafeArea` SHALL take its child's size on each axis, with the insets inside the box it takes. On the web, a child that lowers to `width: 100%` or `height: 100%` SHALL make the area take the same, with `box-sizing: border-box` and the child's `max-width`, also when the child is a component. Around an `AdaptiveNode`, the area SHALL fill an axis that every arm fills.

#### Scenario: A page that fills, beside an overlay

- **WHEN** a `Stack` holds a `SafeArea` around a column that fills, and an `Overlay`, in a window 1100 wide
- **THEN** the page is 1100 wide on the web, as on Photon

#### Scenario: A rail built by a component

- **WHEN** a `Row` that fills a window 720 tall holds a `SafeArea` around a `NavigationRail`, all inside a `SafeArea` around an `AdaptiveNode` whose arms both fill
- **THEN** the rail is 720 tall on the web, from the top, as on Photon

#### Scenario: An arm that hugs

- **WHEN** one arm of an `AdaptiveNode` in a `SafeArea` fills the height and the other hugs it
- **THEN** the area does not take `height: 100%`

#### Scenario: A child that hugs

- **WHEN** a `SafeArea` holds a `Text`
- **THEN** the area is written with no width, height or box sizing of its own

### Requirement: Every layout-transparent wrapper passes its child's fill through

Every reader that decides whether a node fills (`Fills` on the web, its TypeScript twin and `FillsOf` on Photon) SHALL look through every wrapper `IsLayoutTransparent` names, and through no other.

#### Scenario: Every wrapper the vocabulary declares

- **WHEN** each layout-transparent wrapper, around a box that fills its height, is positioned at `top: 30` in a stack 90dp tall
- **THEN** Photon measures it 60dp tall

#### Scenario: The browser's list

- **WHEN** the vocabulary declares a layout-transparent wrapper
- **THEN** the TypeScript `fills` has a case for its node kind, or a test fails naming it

### Requirement: A LayoutBuilder builds its child for the room its parent gives

A `LayoutBuilder` SHALL take its room as a `Box` whose `Width` and `Height` are `Fill` does, and its builder
SHALL be handed a `BoxConstraints` whose minimums are zero and whose maximum on each axis is the size the parent
decides there, or `float.PositiveInfinity` where the box's size on that axis is left to what it holds. Its child
SHALL be what the builder answers, laid out as that box's child. The builder SHALL run again when the room
changes or the node is built again, and not when the same node is laid out again in the same room. Photon and
the web SHALL hand the builder the same constraints for the same tree in the same window.

#### Scenario: A builder in a box of 300 by 200

- **WHEN** a `LayoutBuilder` stands in a `Box` 300 wide and 200 tall
- **THEN** its builder is handed `BoxConstraints(0, 300, 0, 200)`, on Photon and on the web

#### Scenario: A builder in a column sized by what it holds

- **WHEN** a `LayoutBuilder` stands in a `Column` that sizes its height from its children, inside a window 400
  wide
- **THEN** its builder is handed a maximum width of 400 and an unbounded maximum height, on both targets

#### Scenario: A narrower room builds another child

- **WHEN** a builder answers a `Row` at a maximum width of 480 or more and a `Column` below it, and its box goes
  from 600 to 360 wide
- **THEN** the child becomes the `Column`, and the components it holds are the builder's new ones

#### Scenario: The same room builds nothing again

- **WHEN** a frame lays out a `LayoutBuilder` whose node and room are the ones its builder last ran for
- **THEN** the builder does not run, and the child it built stays

#### Scenario: A parent that measures the builder twice in a frame

- **WHEN** a `ConstrainedBox` with a minimum width of 200 stands in a `Row` and holds a `LayoutBuilder`, so the
  box first hands it an unbounded width and then, settled at its minimum, measures it again at 200, in every
  frame
- **THEN** the builder runs once for each of the two rooms, and from the second frame on the child the box
  settled on stays, with its components mounted

#### Scenario: A box its parent decides at zero

- **WHEN** a `LayoutBuilder`'s box is given a width of zero by its parent
- **THEN** its builder is handed a maximum width of zero, not an unbounded one, on both targets

### Requirement: What a builder answers stands where the builder does

What a `LayoutBuilder` or an `AnimatedBuilder` answers SHALL be inside everything that holds the builder. On
Photon a chord of the subtree's own, a scroll view that brings a control into view and a wheel SHALL read it
as they read any other child, though it is built when the frame shows it, as a layer over the page is.

#### Scenario: A chord of the subtree's own

- **WHEN** a focus-scoped `Shortcut` holds a `LayoutBuilder` that answers a button, the keyboard is on that button, and the chord is pressed
- **THEN** the shortcut answers

#### Scenario: A control past the end of the view

- **WHEN** Tab reaches a button 600 down a scroll view 200 tall whose child is a `LayoutBuilder`
- **THEN** the view scrolls to the button

### Requirement: The server writes a LayoutBuilder empty

The server SHALL write a `LayoutBuilder` as the filling box with nothing in it, since it has no box to measure.
The browser's first lowering SHALL write the same box, so hydration adopts it. The browser SHALL then measure
the room the box is given, independently of what it holds, run the builder, and draw its child.

#### Scenario: A page holding a builder

- **WHEN** a page whose body is a `LayoutBuilder` is served and hydrated in a browser 1024 wide
- **THEN** the served markup holds the empty box, and after hydration the box holds what the builder answers
  for a maximum width of 1024

### Requirement: An author holds and applies BoxConstraints

`BoxConstraints` SHALL answer as Flutter's value does: `Tight` and `Loose`, `IsTight`, `HasBoundedWidth`,
`HasBoundedHeight`, `Biggest`, `Smallest`, `Constrain`, `Enforce`, `Loosen` and `Deflate`, with an unbounded
maximum as `float.PositiveInfinity`. The browser's twin SHALL answer what .NET answers for the same arguments, in
single precision. A `ConstrainedBox` SHALL give its child the room its parent gives, at most its constraints'
maximums, and SHALL be at least their minimums, as a `Box` with those bounds is on every target.

#### Scenario: Enforcing inside a parent's room

- **WHEN** `new BoxConstraints(minWidth: 100, maxWidth: 400).Enforce(BoxConstraints.Tight(new Size(300, 50)))`
  is computed in .NET and in the browser
- **THEN** both answer a minimum and maximum width of 300 and a minimum and maximum height of 50

#### Scenario: A ConstrainedBox in a wide slot

- **WHEN** a `ConstrainedBox(BoxConstraints.Loose(new Size(320, 480)), child)` stands in a column 600 wide whose
  children stretch
- **THEN** it is 320 wide on both targets, and its child is laid out within 320

### Requirement: A delegate lays out a node's children

A `CustomMultiChildLayout` SHALL lay out its children, each a `LayoutId`, with its `MultiChildLayoutDelegate`, on
Photon and in the browser: `LayoutChild(id, constraints)` SHALL measure the child with that id as the content of a
box with those bounds and answer its size, and `PositionChild(id, offset)` SHALL place it at that offset from the
node's origin. The default `Layout` SHALL ask `GetSize` first and run `PerformLayout` with the size constrained to
the room; a delegate that overrides `Layout` SHALL answer the node's size after laying its children out.

#### Scenario: A radial menu

- **WHEN** a delegate's `GetSize` answers 240 by 240 and its `PerformLayout` places six 48 by 48 children on a
  circle of radius 96 around the centre
- **THEN** each child's box is at the same offset on Photon and in the browser, and the node is 240 by 240

#### Scenario: A masonry grid sized by its children

- **WHEN** a delegate overrides `Layout`, lays out children of different heights in two columns of half the room's
  width and answers the height of the taller column, inside a column whose height is sized by content
- **THEN** the node is the room's width and that height, and every child sits under the one before it in its
  column, alike on both targets

### Requirement: The delegate is told the room a filling box has

The delegate SHALL be told the room as a `LayoutBuilder` is: on an axis the parent decides, that size as the
maximum; on an axis sized by content, an unbounded maximum; and zero minimums. The node SHALL be the room's size on
an axis the parent decides and the delegate's size on an axis sized by content, and a delegate that answers an
infinite size on an unbounded axis SHALL be refused with a message naming the size it answered and the room.

#### Scenario: Inside a column

- **WHEN** a custom layout stands in a 320-wide column that sizes its height from its children
- **THEN** the delegate is told a maximum width of 320 and an unbounded maximum height, on both targets

### Requirement: Each child is laid out exactly once, by an id it carries

Each child SHALL be laid out exactly once per layout, as Flutter asks: a second `LayoutChild` for the same id, an id
no child carries, two children with one id and a child the delegate did not lay out SHALL be refused, each with a
message naming the child's id, the same on both targets. The message SHALL NOT name the delegate's type: a bundle
renames a class, and a minified one leaves it a letter, so the browser cannot say the name .NET says. `HasChild(id)` SHALL answer whether a child carries that id, so a delegate lays out a
child that is not always there. Ids SHALL be compared by `Equals` on Photon and by value in the browser.

#### Scenario: A missing optional child

- **WHEN** a delegate lays out its badge only when `HasChild("badge")`, and the node has no badge
- **THEN** the layout runs without it on both targets

#### Scenario: A child left out

- **WHEN** a delegate lays out two of a node's three children
- **THEN** the layout is refused with a message naming the third child's id

### Requirement: A single child is laid out with its own delegate

A `CustomSingleChildLayout` SHALL size itself with `GetSize(constraints)`, measure its child with
`GetConstraintsForChild(constraints)` and place it at `GetPositionForChild(size, childSize)`, the room's biggest,
the room and the origin by default.

#### Scenario: A child centred in a fixed box

- **WHEN** a delegate answers a 200 by 100 size and places its child at the centre
- **THEN** a 50 by 20 child is at (75, 40) on both targets

### Requirement: The server writes the children and the browser places them

The server SHALL write the node's children, each in a wrapper at the node's origin, inside a box hidden until the
browser's first layout places them. The browser SHALL run the delegate after its own layout, place each child, and
run it again when the room or a child's size changes, with nothing built.

#### Scenario: Hydration keeps the server's children

- **WHEN** a page with a custom layout is served and the browser hydrates it
- **THEN** the children the server wrote are the ones the browser places, and the box is shown once they are placed

#### Scenario: A delegate that throws

- **WHEN** a page holds two custom layouts and the first one's delegate throws in the browser
- **THEN** the second is laid out and shown as if the first were not there, the first stays hidden, and what its
  delegate threw is reported as an uncaught error

#### Scenario: A child placed toward an edge

- **WHEN** a delegate places a child near the edge of the box, measured in a room larger than the child
- **THEN** nothing of that room reaches past the box: a scrolling ancestor scrolls over the box and the children
  as they are drawn, as on Photon

### Requirement: The children are read in their order

The reading order of a custom layout's children SHALL be the order of its children list, on every target, wherever
the delegate places them.

#### Scenario: A layout placing the last child first

- **WHEN** a delegate places the third child at the top left and the first at the bottom right
- **THEN** a screen reader reaches the first child first, on the web and on Photon

### Requirement: Email refuses a custom layout

The email walk SHALL refuse a `CustomMultiChildLayout` and a `CustomSingleChildLayout`, with the reason it refuses
a `LayoutBuilder`.

#### Scenario: A custom layout in a message

- **WHEN** an email's tree holds a `CustomMultiChildLayout`
- **THEN** the email build fails naming the node and the reason

### Requirement: A decoration past its surface paints behind the content and is clipped by a clipping surface

A `Positioned` child at negative offsets, or with fractions that place it past its `Stack`, SHALL take no part in the
stack's layout and SHALL paint past the stack's edges. Placed as the stack's first child, it SHALL paint behind every
later child of the stack and above the background of the box the stack sits in, on both targets. A surface whose
`BoxStyle.Clip` is set SHALL clip it to the surface's rounded rectangle, on both targets.

#### Scenario: A slab's corner field

- **WHEN** a box with a background, a 20 dp radius and `Clip = true` holds a `Stack` whose first child is a
  `Positioned` 240 × 240 box at `top: -60, end: -60` and whose second child is the slab's text
- **THEN** on both targets the field is drawn over the slab's background and under its text, and nothing of it is
  drawn outside the slab's rounded rectangle

#### Scenario: An overhang into empty space

- **WHEN** the hero's `Stack` holds, as its first child, a `Positioned` field at `top: -64, end: -80` with
  `StartFraction = 0.08, Start = 80, BottomFraction = 0.04, Bottom = 64`
- **THEN** the field reaches 64 dp above and 80 dp past the end of the stack on both targets, its width is 92% of the
  stack's and its height 96%, and the stack's own size is what its other children give it

### Requirement: A press takes the room of what it holds

A `Pressable` SHALL be laid out as a box on every target: a parent that hugs it SHALL be as tall as what the press holds, and
a `Positioned` around it SHALL put what it holds at the offsets it was given, at each of the four edges, whatever its height
and whatever the page's own text size. It SHALL keep the width of what it holds where its parent does not stretch it. A
`Pressable` that holds one control and nothing else, through what draws no box or through another such press, SHALL be as wide
as that control there, so the room beside the control presses nothing, and one around a control that fills its width SHALL let
it fill. On the web two of these are still not so, in a parent that is a plain block. A press around one control shorter than a
line of text takes that line's height, and stands off a bottom edge by the difference. A press around a box that holds a control
and more is as wide as its parent.

#### Scenario: At each edge of a stack

- **WHEN** a press around a 16 by 16 icon, a 40 by 40 box, or a line of text 18 tall is placed at 10 from the top or the
  bottom and 20 from the start or the end
- **THEN** in chromium and in firefox what it holds stands 10 and 20 from those edges, as on Photon

#### Scenario: In a box

- **WHEN** a `Box` with no height holds a press around a 40 by 40 box
- **THEN** it is 40 tall on both targets, and the press is 40 wide

#### Scenario: Around another control

- **WHEN** a `Box` 200 wide holds a press whose content is a `Button` 40 by 40
- **THEN** the box is 40 tall, the press is 40 wide, and a click beside the button presses nothing

#### Scenario: Around a control that fills

- **WHEN** a `Box` 200 wide holds a press whose content is a `Button` with `Expand`
- **THEN** the button is 200 wide

### Requirement: A box anchored at both edges of a stack spans them as a block does

A positioned child that does not fill, anchored at both the start and the end of a `Stack` whose width is known, SHALL
take the width between its anchors as a block takes its container's width on the web, on both targets. The stretch
SHALL be a block's: an inline boundary (a `Pressable`, a `Link`) SHALL stop it, the height SHALL NOT be stretched
between a top and a bottom anchor, and under a shift the child SHALL keep its own width.

#### Scenario: An hour line

- **WHEN** a `Stack` 128dp wide and 320dp tall holds `Positioned(Box { Height = 1, Background = line }, top: 40, start: 0, end: 0)`
- **THEN** Photon draws the line at (0, 40), 128 x 1, as wide as the web draws it

#### Scenario: An outline inset from both edges

- **WHEN** the same stack holds `Positioned(Box { Height = 60, Border = new Border(2, c) }, top: 80, start: 2, end: 2)`
- **THEN** Photon draws the outline at (2, 80), 124 x 60

#### Scenario: Where the stretch stops

- **WHEN** the child is a `Pressable` around a box with no width, or a box with no width under `ShiftY = -0.5`, or a box
  30dp wide anchored at the top and the bottom
- **THEN** the pressable and the shifted box keep their content's width, and the box between the top and the bottom
  keeps its content's height

### Requirement: A flexible grid column holds its share

A `Grid` column of `GridTrack.Flex(weight, min)` SHALL be, on the web and on Photon, its weighted part of the width the
fixed and auto columns and the gaps leave, and never less than `min`, which is 0 unless stated. A column whose part is
less than its minimum SHALL be its minimum, and the other flexible columns SHALL share what is then left. Its items SHALL
NOT change it: an item wider than its column overflows it and widens no column. Where the minimums do not fit, the
columns SHALL overflow the grid. In a width with no bound a flexible column SHALL be its minimum on Photon. The web SHALL
write such a track as `minmax(<min>, Nfr)`, with `0` for no minimum, never as a bare `Nfr`, which CSS reads as
`minmax(auto, Nfr)`, a column never narrower than its items, and SHALL write weights under 1 in proportion, the least of
them as `1fr`, because CSS gives no column the rest where the weights it shares by add up to less than 1. A minimum that is negative or not finite SHALL be refused.

#### Scenario: An item wider than its share

- **WHEN** a grid 400 wide with a gap of 10 has four `GridTrack.Flex()` columns and an item 300 wide in its first
- **THEN** every column is 92.5 wide, on the web as on Photon, and the item overflows the first

#### Scenario: What the web writes

- **WHEN** a grid of `[GridTrack.Flex(1), GridTrack.Flex(3), GridTrack.Fixed(240)]` is lowered for the web
- **THEN** its template is `minmax(0, 1fr) minmax(0, 3fr) 240px`, from either web lowering

#### Scenario: A share under the minimum

- **WHEN** a grid 300 wide with no gap has the columns `GridTrack.Flex(1, 200)`, `GridTrack.Flex(1)` and `GridTrack.Flex(1, 60)`
- **THEN** they are 200, 40 and 60 wide, on the web as on Photon

#### Scenario: Weights under 1 beside a held column

- **WHEN** a grid 300 wide with no gap has the columns `GridTrack.Flex(0.5f, 64)`, `GridTrack.Flex(0.3f, 64)` and `GridTrack.Flex(0.2f, 64)`
- **THEN** they are 147.5, 88.5 and 64 wide, on the web as on Photon, and leave nothing of the grid empty

#### Scenario: Minimums that do not fit

- **WHEN** a grid 100 wide with no gap has the columns `GridTrack.Fixed(80)` and `GridTrack.Flex(1, 64)`
- **THEN** they are 80 and 64 wide, and the second ends 44 past the grid

#### Scenario: A minimum that is no width

- **WHEN** an app asks for `GridTrack.Flex(1, -1)`
- **THEN** it is refused where it is written, in C# and in the browser

### Requirement: A focus takes the size its child was drawn at

On the web, the host of a `Focus` and of a `FocusScope` SHALL take `100%` of each axis that what its child lowered to takes `100%` of, with the child's `max-width` and a minimum of 0 on that axis, also when the child is a component, as a `SafeArea` does. On an axis its child does not fill it SHALL state no size. A text field is centred in the height it
stands in and does not fill it: the host around one SHALL be as tall as what it stands in and never under the field's own
height, and a `Positioned` around either SHALL be as tall as the field.

#### Scenario: A number field in a row

- **WHEN** a `Row` that fills its width holds a `NumberInput`, which draws its field inside a `Focus` that settles what was typed when the keyboard leaves
- **THEN** the field is as wide as the row on the web, as on Photon and as it was before it had a `Focus` around it

#### Scenario: A component that states its own width

- **WHEN** a `Row` that fills a window 720 tall holds a `Focus` around a component that builds a box 80 wide filling its height
- **THEN** the focus's host is 80 wide and 720 tall

#### Scenario: A field in a corner of a stack

- **WHEN** a stack 400 tall holds a `TextEntry` positioned at `top: 8` with no `bottom`, with a `Focus` around it and
  without
- **THEN** the field is drawn 8 from the top, at its own height, on the web as on Photon

### Requirement: A grid says where an item shorter than its row stands

A `Grid` SHALL take a `Cross`, with the values a `Row`'s takes. An item shorter than its row SHALL stand at the row's top for
`Start`, in its middle for `Center` and at its foot for `End`, in each row by that row's own height, on the web and on Photon. The
default SHALL be `Stretch`, and the web SHALL write no declaration for it. An item that states no height and whose content fills
its height SHALL be as tall as its row in a browser, whatever the grid's `Cross`. A grid whose height is known before its rows,
because it states it, fills one that is known or is stretched to one, SHALL share what its rows and their gaps leave of it equally
among its rows, on the web and on Photon.

#### Scenario: Items in the middle of rows of different heights

- **WHEN** a grid of two columns with `CrossAlign.Center` holds an item 80 tall beside one of 24, and in its next row one of 24
  beside one of 40
- **THEN** the items of 24 stand 28 under the top of the first row and 8 under the top of the second

#### Scenario: A grid taller than its rows

- **WHEN** a grid 200 tall with a gap of 10 and `CrossAlign.Center` holds two rows, each an item of 24
- **THEN** each row is 95 tall, and the items stand 35.5 and 140.5 under the grid's top, on the web and on Photon

#### Scenario: A layer of a stack

- **WHEN** an item of a grid with `CrossAlign.Center` is a `Stack` that holds a box 24 tall, beside an item 80 tall
- **THEN** the stack is 24 tall in the row's middle, since no layer of it was asked to fill

#### Scenario: Nothing said

- **WHEN** a grid with no `Cross` is lowered for the web
- **THEN** its markup carries no `align-items`

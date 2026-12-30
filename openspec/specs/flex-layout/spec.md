# flex-layout Specification

## Purpose
How a flex container shares its main axis among its children: the weight, the basis and the shrink
a `Flexible` declares, the weight a `Spacer` declares, and that every target renders the numbers the
app wrote.

## Requirements

### Requirement: A zero weight takes no share of the leftover

A `Flexible` whose weight is zero SHALL take no share of its container's leftover main-axis space,
on the web and on Photon. It SHALL keep its basis when it declares one, and SHALL be sized by its
content when it does not, its main axis decided by that content.

#### Scenario: A zero weight beside a weight of one

- **WHEN** a row 1440 wide holds `Flexible(pane, flex: 0, basis: 540)` and `Flexible(pane, flex: 1)`
- **THEN** the first item is 540 wide and the second 900, on Photon and in a browser

#### Scenario: A zero weight without a basis

- **WHEN** a row 1440 wide holds `Flexible(box, flex: 0)` around a 200-wide box, and `Flexible(pane, flex: 1)`
- **THEN** the first item is 200 wide and the second 1240

#### Scenario: A Fill inside a zero weight without a basis

- **WHEN** a row 1440 wide holds `Flexible(pane, flex: 0)` around a pane whose width is Fill, and `Flexible(pane, flex: 1)`
- **THEN** the first item is 0 wide and the second 1440, as a browser lays out a `width: 100%` inside a `flex-basis: auto` item

#### Scenario: A wrapping row

- **WHEN** a wrapping row 1154 wide holds `Flexible(pane, flex: 0, basis: 540)` and `Flexible(pane, flex: 1, basis: 380)`
- **THEN** both sit on one line, the first 540 wide and the second 614

#### Scenario: An overflowing line

- **WHEN** a row 400 wide holds a box fixed at 100 and `Flexible(pane, flex: 0, basis: 540)`
- **THEN** the zero weight gives space back by its shrink and is 300 wide, and with `shrink: 0`, alone in the same row, it keeps all 540

#### Scenario: A hugging row

- **WHEN** a row with no width of its own, in 300 of space, holds a box fixed at 40 and `Flexible(box, flex: 0)` around a box fixed at 60
- **THEN** the row is 100 wide, because a zero weight declares no intent to fill

### Requirement: The server and the browser write the same declaration

The server render and the browser's twin SHALL lower a `Flexible` to the same `flex` declaration:
`flex: <weight> <shrink> <basis>`, the basis in px when one is declared, `auto` for a zero weight
without one, and `0%` for any other weight without one, and SHALL give it a minimum main size of
zero. A declared basis SHALL be written by the rule every other length is written by, `TokenCss.Px`
on the server and its twin `px` in the browser: two decimals at most, and no trailing zeros.

#### Scenario: A zero weight at a basis

- **WHEN** `Flexible(child, flex: 0, basis: 540)` is lowered by the server and by the twin
- **THEN** both write `flex: 0 1 540px`, and the component parity fixture finds the two lowered trees identical, class hashes included

#### Scenario: A zero weight without a basis

- **WHEN** `Flexible(child, flex: 0)` is lowered by the server and by the twin
- **THEN** both write `flex: 0 1 auto`

#### Scenario: A fractional basis

- **WHEN** `Flexible(child, flex: 1, basis: 540.125f)` and `Flexible(child, flex: 1, basis: 540.12f)` are lowered by the server and by the twin, which holds the second basis as the float 540.1199951171875
- **THEN** both write `flex: 1 1 540.13px` and `flex: 1 1 540.12px`, and the component parity fixture finds the two lowered trees identical, class hashes included

#### Scenario: A zero weight's shrink factor

- **WHEN** `Flexible(child, flex: 0, basis: 540, shrink: 3)` and `Flexible(child, flex: 0, basis: 540, shrink: 1)` are lowered in a row by the server and by the twin
- **THEN** both write `flex: 0 3 540px` and `flex: 0 1 540px`, each with `min-width: 0`, and the component parity fixture finds the two lowered trees identical, class hashes included

### Requirement: A number a Flexible cannot hold is refused where it is written

A negative weight, a negative shrink, and a basis that is negative or not a finite number SHALL be
refused where they are written, never clamped: in C# with an `ArgumentOutOfRangeException` naming
the property, through the constructor and through an object initializer alike, and in the browser's
twin with a `RangeError`, through its parameters and through its trailing config.

#### Scenario: A negative weight in C#

- **WHEN** an app builds `Flexible(child, flex: -1)` or `new Flexible(child) { Flex = -1 }`
- **THEN** an `ArgumentOutOfRangeException` whose parameter is `Flex` is thrown

#### Scenario: A basis that is not a size

- **WHEN** an app builds `Flexible(child, basis: float.NaN)` or `Flexible(child, basis: -20)`
- **THEN** an `ArgumentOutOfRangeException` whose parameter is `Basis` is thrown

#### Scenario: The twin's trailing config

- **WHEN** the browser builds `new Flexible(child, 1, 0, 1, { flex: -1 })`
- **THEN** a `RangeError` is thrown

### Requirement: A flexible Spacer's weight is one or more

A flexible `Spacer`'s weight SHALL be 1 or more, and a weight below 1 SHALL be refused where it is
written, never raised to 1: in C# with an `ArgumentOutOfRangeException` whose parameter is `Flex`,
through the constructor, the factory and an object initializer alike, and in the browser's twin with
a `RangeError`, through its parameter and through its trailing config. The rigid form,
`Spacer.Fixed` (`Gap` through the factories), SHALL keep a weight of zero and the length it was
given.

#### Scenario: A weight below one in C#

- **WHEN** an app builds `Spacer(0)`, `new Spacer(-3)` or `new Spacer { Flex = 0 }`
- **THEN** an `ArgumentOutOfRangeException` whose parameter is `Flex` is thrown

#### Scenario: A weight below one in the twin

- **WHEN** the browser builds `new Spacer(0)`, `new Spacer(0.5)`, `UI.spacer(0)` or `new Spacer(1, { flex: 0 })`
- **THEN** a `RangeError` is thrown

#### Scenario: The rigid form and a weight as written

- **WHEN** an app builds `Spacer.Fixed(24)` or `Gap(24)`, and a row that holds `new Spacer(3)`
- **THEN** the rigid spacer's weight is 0 and its length 24, and the row's spacer is lowered to `flex: 3 1 0%`

### Requirement: A zero weight gives space back as the web lets it

In a line that overflows, a `Flexible` of weight zero SHALL give space back on Photon as the web's
`flex: 0 <shrink> <basis>; min-width: 0` lets it in a browser (`min-height: 0` in a column): as far
as nothing, whatever the min-content of what it holds; in proportion to its shrink times its size;
and together with the other items that shrink, whether it holds text or not. A share that would
carry it below nothing SHALL stop there, and what it could not give SHALL be shared among the
others. In a single-line column an item the web writes a minimum for SHALL shrink as far as that
minimum, by its size: a box or a flex container that fills the column and declares no fixed width, and
a scroller or a table viewport whose height is not fixed. Any other item SHALL keep the height it
measured, which is its min-content height, and text SHALL NOT be cut.

#### Scenario: Past its child's min-content

- **WHEN** a row 400 wide holds a box fixed at 100 and `Flexible(box 400 wide, flex: 0, basis: 540)`, or the same zero weight without a basis
- **THEN** the zero weight is 300 wide on Photon, as in Chrome, and the line ends at the row's end

#### Scenario: By its shrink times its size

- **WHEN** a row 1000 wide holds `Flexible(pane, flex: 0, basis: 540, shrink: 3)` and `Flexible(pane, flex: 0, basis: 540, shrink: 1)`
- **THEN** they are 480 and 520 wide

#### Scenario: Beside a box that fills the row

- **WHEN** a row 1000 wide holds `Flexible(box 400 wide, flex: 0, basis: 540, shrink: 3)` and a box whose width is Fill
- **THEN** they are 206.11 and 793.89 wide

#### Scenario: Holding text

- **WHEN** a row 400 wide holds `Flexible(Text("aaaa"), flex: 0, basis: 300)` and `Flexible(box 300 wide, flex: 0, basis: 300)`, and a row 300 wide holds `Flexible(Text("aaaa"), flex: 0, basis: 300, shrink: 3)` and `Flexible(Text("bbbb"), flex: 0, basis: 200, shrink: 1)`
- **THEN** the first two are 200 and 200 wide, and the second two 136.36 and 163.64

#### Scenario: A column on Photon

- **WHEN** a column 400 tall holds a box fixed at 100 and `Flexible(box, flex: 0, basis: 540)`
- **THEN** the zero weight is 300 tall on Photon, as in Chrome, and the column's content ends at 400

#### Scenario: A column beside a hugging item

- **WHEN** a column 400 tall holds a box that hugs a box 100 tall, and `Flexible(box, flex: 0, basis: 540)`
- **THEN** the hugging box keeps its 100 and the zero weight is 300 tall

#### Scenario: A column beside what fills it

- **WHEN** a column 400 tall holds a box whose width and height are Fill, a row that fills it, or a `ScrollView` around 900 of content that fills it or hugs, and `Flexible(pane, flex: 0, basis: 540)`
- **THEN** they are 170.21 and 229.79 tall on Photon, as in Chrome

#### Scenario: Two Fill siblings

- **WHEN** a column 300 tall holds two boxes whose height is Fill, or a row 300 wide two boxes whose width is Fill
- **THEN** each is 150 on the main axis on Photon, as in Chrome, and neither lands past the line's end

#### Scenario: A column stops at the minimum the web writes

- **WHEN** the first item is a box that fills, with a `MinHeight` of 300 or of 400, or a box that fills the column's height at a fixed width of 200
- **THEN** the first are 300 and 100 tall, and 400 and 0, and the last 400 and 0, because a fixed width is the web's `flex-shrink: 0`

#### Scenario: A padded item in a column

- **WHEN** the first item is a box or a row that fills, with 150 of padding above and below
- **THEN** they are 315.63 and 84.38 tall, because an item is asked by its inner size and keeps its padding

#### Scenario: What adds no box on the web

- **WHEN** the first item is a box that fills, inside an `InView` or a `Presence`
- **THEN** they are 170.21 and 229.79 tall, as written directly

#### Scenario: What a component builds in a column

- **WHEN** the first item is a component that builds a box that fills, or one that fills the height at a fixed width of 200
- **THEN** they are 170.21 and 229.79 tall, or 400 and 0, as written directly

### Requirement: A Flexible's slot sizes the item, and a fixed child keeps its own size

A `Flexible` SHALL take its item's size on Photon, in a single line (its share, its basis, or what an
overflowing line left it) and on a wrapping line (the size its line resolved, or its basis when the
line neither grows nor shrinks), and its child SHALL keep a main size its node declares, wider than
the item or narrower, as a browser keeps such a child inside its flex item and lets it overflow: a
fixed or window-relative `SizeValue` it carries (a box's style, a flex container, a grid, a stack, a
scroller, a canvas, a web frame) or a size its constructor demands (an image, an icon, a vector, a
drawing, a spinner, a camera preview), read of the node the child measured to: through transparent
wrappers and a value for a subtree (a `Theme`, a `Directionality`), through a component to what it built, and
through an `AdaptiveNode` to the arm laid out in its place. A `ScrollView` SHALL keep
its declared width only up to the item, as the web's `max-width: 100%` caps it, and SHALL be capped
itself, through any transparent wrapper and as an arm, so it paints, clips and scrolls at that width,
its scroll range taken at that width on a single line and on a wrapping one. A child that
declares no main size SHALL fill the item: an auto or Fill box, and a `Text`, whose line box the item
is. Every node type of the vocabulary that declares a size SHALL be read as declaring it, on each axis
it declares one.

#### Scenario: A fixed child in a zero weight that shrank

- **WHEN** a row 400 wide holds a box fixed at 100 and `Flexible(box 400 wide, flex: 0, basis: 540)`
- **THEN** the item is 300 wide, and the box inside it is 400 wide from the item's start

#### Scenario: A fixed child in a narrower share

- **WHEN** a row 600 wide holds `Flexible(box 400 wide, flex: 1)` and `Flexible(pane, flex: 1)`
- **THEN** the first item is 300 wide and its box 400

#### Scenario: A fixed child in a wider share

- **WHEN** the same row holds `Flexible(box 100 wide, flex: 1)` first
- **THEN** the first item is 300 wide and its box 100

#### Scenario: A fixed child a component builds

- **WHEN** the first Flexible holds a component that builds a box 400 wide
- **THEN** the first item is 300 wide and what the component built 400

#### Scenario: A child without a size of its own

- **WHEN** the first Flexible holds a box whose width is Fill, or a centred `Text`
- **THEN** the child is 300 wide, the slot

#### Scenario: A camera preview

- **WHEN** the first Flexible holds `CameraPreview(session, 320, 240)`, or a row 400 wide holds a box fixed at 100 and `Flexible(CameraPreview(session, 320, 240), flex: 0, basis: 540)`
- **THEN** the preview is 320 wide in its 300 item

#### Scenario: A scroller's width is a ceiling

- **WHEN** the first Flexible holds a `ScrollView` 400 wide, or one 100 wide
- **THEN** the first is 300 wide, the slot, and the second 100

#### Scenario: The ceiling reaches the scroller

- **WHEN** the first Flexible holds `Pinned(ScrollView { Width = 400 })`, or a horizontal `ScrollView` 400 wide around 800 of content
- **THEN** the wrapper and the scroller are both 300 wide, and the horizontal scroller's range is 500

#### Scenario: A button around a theme that holds a fixed child

- **WHEN** a `Flexible` in a row 240 wide holds a `Pressable` around a `Theme` around a box 60 wide
- **THEN** the pressable is 60 wide on Photon, as it is on the web, and the rest of the share takes no press

#### Scenario: A child that declares its size through an arm

- **WHEN** the first Flexible holds an `AdaptiveNode` whose arm is a box 400 wide, or one whose arm is a box 100 wide
- **THEN** the arm is 400 wide in its 300 item, or 100

#### Scenario: A scroller arm

- **WHEN** the first Flexible holds an `AdaptiveNode` whose arm is a horizontal `ScrollView` 400 wide around 800 of content, or one 100 wide
- **THEN** the first arm is 300 wide and scrolls by 500, and the second is 100 wide and scrolls by 700

#### Scenario: A scroller on a wrapping line

- **WHEN** a wrapping row 300 wide holds `Flexible(ScrollView { Width = 400 }, flex: 1, basis: 300)` around 800 of content, or the same with a basis of 200
- **THEN** the scroller is 300 wide and scrolls by 500

#### Scenario: A wrapping line that holds still

- **WHEN** a wrapping row 540 wide holds `Flexible(box 400 wide, flex: 0, basis: 540)`, `Flexible(box 600 wide, flex: 0, basis: 540)` or `Flexible(box 400 wide, flex: 1, basis: 540)`, and a wrapping row 1000 wide holds `Flexible(box 400 wide, flex: 0, basis: 540)` and `Flexible(box 100 wide, flex: 0, basis: 200)`
- **THEN** each item in the row of 540 is 540 wide with its box at its own width, and in the row of 1000 the second item starts at 540

#### Scenario: Every node type that declares a size

- **WHEN** the vocabulary's node types are taken from the Primitives assembly, and each one that declares a width or a height is given a fixed one
- **THEN** `DeclaredSize` reads each as Fixed on that axis, and a `SizeValue` declared as Fill as Fill, through every node type that takes its one child's size

### Requirement: A weighted item starts from its basis

A `Flexible` whose weight is above zero SHALL start from its basis, or from nothing when it declares
none, and SHALL grow by its share of the leftover on top of that start, on the web and on Photon, as
a browser resolves `flex: <weight> <shrink> <basis>`. Weights that sum to less than one SHALL share
only that fraction of the leftover, as Flexbox §9.7 does; only an animated weight sums that low. The
start SHALL follow the weight the app declared and the share the weight an animation resolves, so a
weight animated to zero at a basis glides down to the basis and lands there.

#### Scenario: A basis beside a weight of the same size

- **WHEN** a row 1440 wide holds `Flexible(pane, flex: 1, basis: 540)` and `Flexible(pane, flex: 1)`
- **THEN** the first item is 990 wide and the second 450, on Photon and in Chrome

#### Scenario: Weights share what is left over their bases

- **WHEN** a row 1000 wide holds `Flexible(pane, flex: 2, basis: 100)`, `Flexible(pane, flex: 1, basis: 200)` and a box fixed at 100
- **THEN** the items are 500, 400 and 100 wide, where sharing the whole row by weight gives 600 and 300

#### Scenario: A weighted basis in an overflowing line

- **WHEN** a row 400 wide holds a box fixed at 100 and `Flexible(pane, flex: 1, basis: 540)`, or holds `Flexible(pane, flex: 1, basis: 540, shrink: 0)` alone
- **THEN** the weighted item is 300 wide, and with `shrink: 0` it keeps all 540

#### Scenario: A weight animated to zero

- **WHEN** a row 1440 wide holds `Flexible(pane, flex: 1, basis: 540) { AnimateChanges = true }` and its weight changes to 0
- **THEN** the item glides from 1440 down to 540 over the motion's duration, never growing on the way and with no frame that jumps, and lands on 540

### Requirement: A wrapping line breaks a weighted item without a basis on nothing

A wrapping line SHALL break a weighted `Flexible` that declares no basis against a hypothetical size
of zero, as CSS starts it from `0%`, on the web and on Photon, and SHALL count the gap between two
items whatever size they ask for. On an unbounded main axis, where no line resolves, the item SHALL
take its child's size, as a single line gives it.

#### Scenario: Two weights around content wider than half the line

- **WHEN** a wrapping row 1000 wide holds two `Flexible(box 600 wide, flex: 1)` without a basis
- **THEN** both sit on one line, at x 0 and 500, each 500 wide, on Photon and in Chrome

#### Scenario: With a gap

- **WHEN** the same row has a gap of 10
- **THEN** both sit on one line, each 495 wide, the second at x 505

#### Scenario: A line that leaves the item nothing

- **WHEN** a wrapping row 100 wide holds a box fixed at 100 and `Flexible(Text("hello big world"), flex: 1)`
- **THEN** both sit on one line, the Flexible 0 wide and its text wrapped in that width, and the line as tall as the text

#### Scenario: On an unbounded axis

- **WHEN** a wrapping row inside a horizontal `ScrollView` holds `Flexible(box 600 wide, flex: 1)`
- **THEN** the item is 600 wide on Photon

### Requirement: A line that stretches keeps a declared cross size

A flex line that stretches its children on the cross axis SHALL keep a cross size a child declares,
fixed or window-relative, as CSS's stretch fills only an auto cross size: read by the same classifier
the main axis reads, of the node the child measured to, which is what a component built.

#### Scenario: Every node type that declares a height and draws

- **WHEN** a row 400 wide and 100 tall that stretches holds a `Box`, a `Stack`, a `Canvas`, a `CameraPreview` or a `ScrollView` 20 tall
- **THEN** each is 20 tall on Photon, as in Chrome

#### Scenario: A window-relative height

- **WHEN** the same row, in a window 800 tall, holds a box whose height is `WindowMinus(750)`
- **THEN** the box is 50 tall on Photon, not the row's 100

#### Scenario: A code surface with a note open

- **WHEN** the same row holds a `CodeSurface` around a box 20 tall with a note open
- **THEN** the surface is 20 tall on Photon, as without the note

#### Scenario: A web frame on Photon

- **WHEN** the same row holds a `WebFrame` 20 tall
- **THEN** it is not stretched to the row's 100 on Photon, where a web frame measures as nothing

#### Scenario: What a component builds

- **WHEN** the same row holds a component that builds a box 20 tall
- **THEN** the component's item is 20 tall on Photon

### Requirement: A scroller fixed on a line's axis is not squeezed

A `ScrollView` with a fixed size on a flex line's axis SHALL keep it on the web and on Photon, and its
width SHALL be a ceiling at the line's width wherever it stands in the line, as the web's
`max-width: 100%` makes it. A scroller that hugs that axis SHALL still give way.

#### Scenario: A fixed width wider than the row

- **WHEN** a row 400 wide holds a box fixed at 100 and a horizontal `ScrollView` 540 wide
- **THEN** they are 100 and 400 wide, on Photon and in Chrome

#### Scenario: A fixed width that fits

- **WHEN** the scroller is 200 wide
- **THEN** it keeps 200

#### Scenario: A hugging scroller

- **WHEN** the scroller declares no width
- **THEN** it is 300 wide

#### Scenario: A fixed height in a column

- **WHEN** a column 400 tall holds a box fixed at 100 and a `ScrollView` 540 tall
- **THEN** the scroller keeps 540, on Photon and in Chrome

#### Scenario: Fixed across a column, free down it

- **WHEN** a column 400 tall holds a box fixed at 100 and a `ScrollView` 540 wide with no height of its own, around 800 of content
- **THEN** the scroller is 300 tall, on Photon and in Chrome

#### Scenario: A fixed width in a column

- **WHEN** a column 200 wide holds a horizontal `ScrollView` 540 wide
- **THEN** it is 200 wide

### Requirement: A Flexible on a line its content sizes takes what the line has left

On a line with no leftover to share, whose main axis its content sizes and whose room is finite, a `Flexible` with
content SHALL contribute its content's size measured in the room the line has left once its rigid items and gaps are
laid, never the line's whole room. Flexibles that together overrun that room SHALL each give back by its shrink weight
times its size, as a browser shrinks flex items from their content size.

#### Scenario: An entry between an icon and a button

- **WHEN** a row of a 20dp icon, a flexible text entry and a 48dp button, with 10dp gaps, lies in a field that fills a
  hugging column of a 292dp grid cell, padded 14dp a side
- **THEN** the entry is 264 − 20 − 48 − 20 = 176dp wide, and the button ends inside the field, inside the cell

#### Scenario: Two entries side by side

- **WHEN** two flexible entries of one weight and a 48dp button lie in the same row
- **THEN** the two entries share the 196dp the button and the gaps leave, alike

#### Scenario: A short label

- **WHEN** a flexible holds a two-letter label in the same row
- **THEN** it keeps its own width

### Requirement: A Flexible's child fills its share on both axes

A `Flexible`'s share SHALL be a slot, and a child that declares no size SHALL fill the slot on both axes, on every target,
whatever the child is: a box, a container, a control, a text. On the cross axis the slot SHALL be the container's extent
where the container stretches its children, and the child's own size under any other alignment. A child that declares a
size on an axis SHALL keep it on that axis, from the slot's start, and a `Pinned` SHALL keep its content's height, in a
slot and wherever else it stands, an anchor of a `Stack` included. A node that takes its child's size, a component, a control around its content, an anchor, SHALL be laid out in the slot as what it
holds is: it SHALL fill the axes that fills and no other. The slot SHALL NOT change what the containers around it
read as the least width its content needs. There SHALL be no second node and no setting for a child that does not fill: a
child that keeps its content's size is put in a container that fills the slot and aligns it.

#### Scenario: A pane in a column's share

- **WHEN** a column 160 tall holds a head of 40 and `Flexible(a box without a size)`
- **THEN** the box is 120 tall and as wide as the column, on the web and on Photon

#### Scenario: A fixed child

- **WHEN** the share holds a box of 60 by 24
- **THEN** the box is 60 by 24 at the slot's start

#### Scenario: A container that keeps its child's size

- **WHEN** the share, 200 by 160, holds a `Stack` that centres a box 60 by 24 by its content, or a `Row` of that box
- **THEN** the container fills the share, and the box is 60 by 24 at the middle of it, or at its start and the middle of its
  height

#### Scenario: A share under a least height

- **WHEN** a box states a least height of 100 and no height, and holds a column or a row that fills it, with a box 40 by 40 before
  a share
- **THEN** a child of the column's share that states no size is 60 tall and one of the row's 100, and a share's child that states
  a least height of 60 is as tall as its share, with what fills it

#### Scenario: A list taller than its share

- **WHEN** the share holds a `ScrollView` without a height whose content is 400 tall
- **THEN** the scroller is as tall as the share, and its content scrolls in it

#### Scenario: A row that centres its children

- **WHEN** a row 160 tall that centres its children holds `Flexible(a box 24 tall by its content)`
- **THEN** the box is 24 tall, as wide as the share, in the middle of the row

#### Scenario: A control around a pane

- **WHEN** the share holds a `Pressable`, a `Link` or a `Hoverable` around a box without a size
- **THEN** the control and the box both fill the share, and a press anywhere in the share is a press of the control

#### Scenario: A control around a fixed box

- **WHEN** the share holds a `Pressable` around a box of 60 by 24
- **THEN** both are 60 by 24 at the slot's start, and a press in the rest of the share reaches no control

#### Scenario: An anchor in a share

- **WHEN** the share holds an `Anchored` whose anchor is a box without a size
- **THEN** the anchor fills the share, and its panel and its scrim are laid out as they are anywhere else

#### Scenario: A pinned child at a bottom anchor

- **WHEN** a stack 90 tall positions, at `bottom: 10`, a `Pinned` around a box that fills its height and holds 12 of content
- **THEN** the box is 12 tall and ends 10 above the stack's bottom, on the web and on Photon

#### Scenario: A control in an arm of an adaptive node

- **WHEN** the share holds an `AdaptiveNode` whose one arm is a box without a size and whose other is a `Pressable` around a
  box of 60 by 24
- **THEN** the pressable is 60 by 24 at the slot's start wherever its arm is shown, whichever of the two is written first

#### Scenario: What a component or a moving value holds changes size

- **WHEN** the share holds a control around a component, or an `AnimatedBuilder`, whose box starts or stops stating a size,
  directly or through a wrapper that draws no box
- **THEN** the control is as large as it is when the whole page is laid out again, and the rest of the page is as it was

#### Scenario: A pinned child of a scroller whose content fills it

- **WHEN** a `ScrollView` 100 tall whose content fills its viewport holds a `Pinned` around a box that fills its height and
  holds 24 of content
- **THEN** both are 24 tall, on the web and on Photon

### Requirement: A line that overflows starts at its start

The children of a line SHALL start at its start and run past its end where they overflow it, whichever `MainAlign` the line has, on the web and on Photon, in a row and in a column, in a line that wraps and in one that does not. `MainAlign` SHALL place only what the line has left over, so where the children fit they stand in the middle, at the end or spread as it says. The start is the reading direction's.

#### Scenario: A centred row whose child is wider than it

- **WHEN** a row 400 wide, padded by 16, with `main: MainAlign.Center`, holds a box fixed at 1280
- **THEN** the box starts at 16 on Photon and in a browser, and a scroller around the row reaches all of it

#### Scenario: A line at its end whose child is longer than it

- **WHEN** a column 400 tall, padded by 16, with `main: MainAlign.End`, holds a box 1280 tall
- **THEN** the box starts at 16 on Photon and in a browser

#### Scenario: A child that fits

- **WHEN** the same lines hold a box of 100
- **THEN** it starts at 150 where the line centres it and at 284 where it stands at the end, on Photon and in a browser

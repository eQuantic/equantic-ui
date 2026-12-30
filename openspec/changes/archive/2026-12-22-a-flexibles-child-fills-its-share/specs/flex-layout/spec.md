# flex-layout

## ADDED Requirements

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

## MODIFIED Requirements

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

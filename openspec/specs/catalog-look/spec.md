# catalog-look Specification

## Purpose
Every look a component of the catalog draws is moved by its theme slot, or is listed with the issue that makes it moved. A test draws the catalog under two themes that differ only in their slot values, and names each look that stays the same, each slot member that moves nothing, and each component that draws no look. The lists only shrink, so a design language's recipe, which is a slot filled from its author's specification, reaches every look the component draws (#2452).

## Requirements

### Requirement: Every look a component writes is moved by its theme slot, or is listed

The SDK's tests SHALL hold a census of the catalog's looks. For every component of the catalog,
derived from the build output and never listed, in every cell of its variant matrix (variant, size
and density), filled with something to show (a collection of three elements, a word where it may go
without one), and with each of its public switches (a `bool`, an enum, a builder or a handler it may go without)
thrown alone and each `bool` state it holds as a field turned on, the census SHALL build the
component under a probe theme and under the same theme with every member of every slot record set to
another value, and SHALL compare the two built trees node by node before any realizer runs. A look
whose value is the same in every build SHALL be an entry of the component's family, named by the
innermost component of the catalog that built the node, the node and the member that carry it, and
its value. A look whose value differs, in a node both builds hold, is moved and is no
entry; a node only one build holds says nothing about its looks, and the children of a node SHALL be
aligned by their kinds, not by their index. A look that differs when only the component's data does
is layout and is no entry. A positioned node's offsets are anatomy. An entry no baseline lists SHALL
fail the census, naming it.

#### Scenario: A look written beside the slot is named

- **WHEN** a component of the probe assembly builds `new Text(title, TypeRole.Caption, color)` and its
  slot record has no member for that text's type
- **THEN** the census reports `<Component>  Text.Role  Caption`, and fails while no baseline lists it

#### Scenario: A look read from the slot is no entry

- **WHEN** a component of the probe assembly builds the same text with
  `slot?.TitleRole ?? TypeRole.Caption`
- **THEN** the census reports nothing for that text

#### Scenario: A look is attributed to the component that wrote it

- **WHEN** a component of the probe assembly builds another component of the catalog, which writes a
  border width of its own
- **THEN** the entry names the inner component, once, and the outer component has none for it

#### Scenario: A slot value that removes a node hides no look

- **WHEN** a component draws a padded wrapper with an opacity of its own unless its slot says no padding
- **THEN** the census still reports the wrapper's opacity, since the wrapper's existence is what the slot moved

#### Scenario: What the data decides is no look

- **WHEN** a component sizes a bar by each value it is given and draws it at an opacity of its own
- **THEN** the census reports the opacity and not the size

#### Scenario: A look drawn only with something to show is found

- **WHEN** a component draws a header only for a column it is given
- **THEN** the census draws it with one column, and names the header's role

#### Scenario: A value a component refuses is no verdict on any look

- **WHEN** moving a slot member to one of its second values makes a component throw
- **THEN** the census drops that value for that member alone, draws the cell again, and names no look as
  moved or unmoved from the failed build

### Requirement: The census's themes differ in slot values alone

The probe theme and every moved theme SHALL answer the same foundation: the same colour for every
role and every variant, the same type scale, shape scale and elevations. The probe theme's slots
SHALL be the SDK's own theme's (`PhotonTheme`). A moved theme SHALL set every leaf member of every
slot record, a ladder's every rung and a nested slot's every member included, to a value that
differs from the probe theme's, and the census SHALL try each candidate value in turn before it
calls a look unmoved. A value a component refuses SHALL be found and dropped for the one member it
was moved to, and a cell no candidate could draw SHALL fail the census, so that a refusal is never
read as a look no slot moves. A slot member whose type has no second value SHALL fail the census,
naming the record and the member.

#### Scenario: A foundation colour read directly is unmoved

- **WHEN** a component builds a box whose `Foreground` is `theme.TextSecondary`
- **THEN** the census reports `<Component>  Box.Foreground  TextSecondary`, because no slot value
  changes it

#### Scenario: A slot's fallback does not hide that the slot is read

- **WHEN** a component builds a box with `Padding = slot?.Padding ?? 14` and the SDK's theme states
  `Padding = 14`
- **THEN** the moved theme states another number, the two builds differ, and the census reports
  nothing for that padding

#### Scenario: A new kind of slot member asks for its second value

- **WHEN** a slot record gains a member of a type the census has no second value for
- **THEN** the census fails naming the record, the member and the type

### Requirement: The census reads looks, and leaves anatomy and the developer's nodes alone

The census SHALL read, for every node a component built: every style member the vocabulary's style
surface enumerates for that node or its box, the same inside each state's diff, and the distances
and fixed sizes of a node that holds children (a gap, a padding, a width or a height that is a
number, a minimum, a maximum). It SHALL NOT read a size that fills or hugs, an alignment, a line
limit, a clip, a cursor, a role, a label or a handler. It SHALL NOT read a node that the test handed
the component through a constructor argument or a property, nor anything that node holds. A member
at its type's default in every build is no entry.

#### Scenario: The developer's own text is not the component's look

- **WHEN** a component is built with `new Text("Save", TypeRole.BodyM, color)` as its child, and
  draws it inside its container
- **THEN** the census reports nothing for that text's role or colour

#### Scenario: A state's diff is read

- **WHEN** a component builds a box whose `Hover` sets `Background = theme.SurfaceSubtle`
- **THEN** the census reports `<Component>  Box.Hover.Background  SurfaceSubtle`

#### Scenario: Structure is not a look

- **WHEN** a component builds a row with `Width = SizeValue.Fill` and `Cross = CrossAlign.Center`
- **THEN** the census reports nothing for the width or the alignment

### Requirement: Every member of a slot moves a component, or is listed

For every leaf member of every slot record, the census SHALL build, under a theme that moves that
member alone, every component the record styles: each component whose `style` parameter is of the
record's type, and every sized control for the control ladder. A member that changes no built tree
in any cell SHALL be an entry of the family's baseline, `<Record>.<Member>  moves nothing`.

#### Scenario: A member no component reads is named

- **WHEN** a slot record of the probe assembly has a member its component never reads
- **THEN** the census reports `<Record>.<Member>  moves nothing`

#### Scenario: A member read in one cell alone is not dead

- **WHEN** a member is read only by the outline variant of a control
- **THEN** the census finds the cell whose tree it changes, and reports nothing for it

### Requirement: The census says when it is blind

The census SHALL list what it could not see: a form a control refused whole, a cell no theme could
draw, a slot member every second value of which was refused, and a cell the probe theme cannot draw
that the variant matrix does not list. While anything is listed its test SHALL fail and the
regenerator SHALL remove nothing, and a slot member every value of which is refused SHALL never be
named as moving nothing.

#### Scenario: A form no one can draw is not a silent pass

- **WHEN** a component throws as soon as it is given something to show
- **THEN** the census names it as blind, and does not regenerate

#### Scenario: A member read only between two items is no dead member

- **WHEN** a component reads a slot member only between two of its items
- **THEN** the census, which fills three items, does not report it as moving nothing

### Requirement: A component that draws no look is named

For every component of the catalog whose built trees hold no look at all, in any cell and form, the
census SHALL name it as an entry of its family's baseline, `<Component>  draws no look`, so that a
component the census cannot reach, or that owns no look, is a line with its reason and never a silent
pass.

#### Scenario: A component nobody can draw a look of is a line

- **WHEN** a component builds nothing but a constraint around the developer's child
- **THEN** the census reports `<Component>  draws no look`, and fails while no baseline lists it

### Requirement: The looks no slot moves are a list per family that only shrinks

The census's entries SHALL be held in one baseline file per family, the families being those the
catalog's customization baselines declare, so a component has one owner. Every entry SHALL carry a
reason: the issue of the change that moves it, or `kept:` and why the look is the component's own.
An entry with no decided reason SHALL fail. An entry the census no longer finds SHALL fail until the
file is regenerated, and regenerating SHALL remove entries and never write one. An entry in a file
whose family does not own its component SHALL fail.

#### Scenario: An entry is decided

- **WHEN** a baseline line reads `DataTable  Text.Role  Caption  later`
- **THEN** the census fails, naming the line: its reason is neither an issue nor `kept:` and why

#### Scenario: A look that moved leaves the list on record

- **WHEN** a change makes a component read a look from its slot, and the family's baseline still
  lists it
- **THEN** the census fails until the file is regenerated, and the regenerated file has lost that
  line and gained none

### Requirement: The census reaches every component and every slot record

The census SHALL assert its own enumeration before it reads a look: that the derived catalog holds
the components the SDK ships and each is built in at least one cell or is a line of the variant
matrix's baseline with its reason, and that every slot property of the theme is among the records
it moves.

#### Scenario: A component nobody can build is not a silent pass

- **WHEN** a component joins the catalog and plausible arguments cannot build it
- **THEN** the census fails naming it, until it is built another way or listed with why it cannot be
  drawn

#### Scenario: A new slot joins with no edit

- **WHEN** `IAppTheme` gains a slot property
- **THEN** the census moves its members and asks which components it styles, with no edit to the
  suite

### Requirement: An icon button and a chip write no look of their own

`IconButton.Build` and `Chip.Build` SHALL read no variant's colours and no colour of the theme, and decide no part of a
look by their kind: the census's lines for the two SHALL be `kept:` ones, each saying why a member of a record the
family shares moves nothing of it.

#### Scenario: A look put back in a component

- **WHEN** `Chip.Build` paints a selected chip with `theme.Colors(Variant.Primary).Subtle` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look

#### Scenario: A rung an icon button has no use for

- **WHEN** the census moves `IconButtonTheme.Controls.Gap.Medium`
- **THEN** no icon button changes, and the baseline's line for it says `kept:` and that an icon button holds one glyph

### Requirement: The selection controls write no look of their own

`Checkbox.Build`, `RadioGroup.Build`, `Switch.Build` and `Slider.Build` SHALL read no variant's colours and no colour
of the theme: each part's look is its slot's. The census's lines for the four SHALL be `kept:` ones, each saying why
the look is the component's own.

#### Scenario: A look put back in a component

- **WHEN** `Checkbox.Build` paints a checked box with `theme.Colors(Variant.Primary).Base` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look

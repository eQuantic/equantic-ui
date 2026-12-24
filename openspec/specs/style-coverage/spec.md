# style-coverage Specification

## Purpose
Every member of the style vocabulary is drawn by every realizer, the web's server lowering, the runtime's twin, Photon and the email, or stands in that realizer's baseline with what closes it: a fence citing its issue, a ladder with the target's own evidence, or unprobed. A suite reads the vocabulary from the assembly, so a new member is held the day it is added, and the baselines only shrink.

## Requirements

### Requirement: The style vocabulary is enumerated from the assembly

The suite SHALL take every member it asks about from the assembly of the vocabulary and from no list of its own: the
settable members of `BoxStyle`, `StyleDiff`, `ContentStyle`, `TypeStyle` and `TextRun`; the settable members of every
vocabulary value type reached from one of them, to any depth; every value of an enum a member takes; every concrete
kind of an abstract record a member takes; the style members a `FlexNode` holds of its own; and the optional
constructor parameters and init-only members of every concrete node that has no child. A kind that holds values of
its own abstract record (a layered brush) SHALL be asked about with one of each other kind inside it, and not
descended into again. The suite SHALL assert its own enumeration before it asks anything.

#### Scenario: A member is added to a style value

- **WHEN** a settable member is added to `BoxStyle` and no test is changed
- **THEN** the suite asks every realizer about the new member by its path

#### Scenario: A value is appended to an enum a member takes

- **WHEN** a value is appended to `GradientDirection`
- **THEN** the suite asks every realizer about that value of every member that takes the enum

#### Scenario: A kind is added to a closed set

- **WHEN** a concrete kind of `Brush` is added to the vocabulary
- **THEN** the suite asks every realizer about that kind, and about each settable member of it

#### Scenario: A kind that holds its own set

- **WHEN** the suite reaches `LayeredBrush` under `BoxStyle.Background`
- **THEN** it asks about a layered brush that holds one of each other kind, and its paths end there

#### Scenario: The enumeration finds nothing

- **WHEN** a rule of the enumeration stops descending into the value types a member holds
- **THEN** the suite's first test fails naming a member it is known to hold, a gradient stop's offset under
  `BoxStyle.Background`, before any realizer is asked

#### Scenario: A type has no sample

- **WHEN** a member's type has no sample the suite can set
- **THEN** the suite fails naming the type and the member's path

### Requirement: A member a realizer does not draw fails, naming both

For each member the suite SHALL draw one stage twice, with the member as the stage has it and at a sample that
differs, and SHALL fail when a realizer hands its target the same for both, naming the member's path and the
realizer, unless that realizer's baseline holds the member. What is compared SHALL be the whole of what the realizer
hands its target: on the web the lowered tree and the rules its classes name, on Photon the Reference backend's
pixels with the semantics tree and the frame's regions, in an email the message's markup. A sample of a paint member
SHALL leave the stage's layout as it was.

#### Scenario: Photon stops drawing a member the web draws

- **WHEN** Photon's emit of `BoxStyle.InsetHighlight` is removed
- **THEN** the suite fails naming `BoxStyle.InsetHighlight` and Photon, and the web's leg passes

#### Scenario: A member that shows only beside another

- **WHEN** the suite asks about `BoxStyle.BorderColor`
- **THEN** the stage already has a border of a width, the probe changes the colour alone, and every realizer that
  draws a border passes

#### Scenario: A member drawn only in a state

- **WHEN** the suite asks about `BoxStyle.Hover.Foreground`
- **THEN** the stage is drawn in the hovered state, and a realizer that draws the text in the same ink for the stage
  and for the probe fails

#### Scenario: A member that changes no pixel

- **WHEN** the suite asks Photon about `BoxStyle.Cursor`
- **THEN** the frame's cursor region differs between the stage and the probe, and the probe passes

### Requirement: The web's twin lowers every probe as the server does

The suite SHALL write, for each probe, the member's path, the sample in the form the twin holds it and the server's
lowered tree into one fixture, and a spec of the runtime SHALL lower the same probe through the twin and compare it
with the server's. A probe present on one side only SHALL fail on the other.

#### Scenario: The twin writes a declaration the server does not

- **WHEN** the twin's lowering of a box writes a padding the server writes on the other axis
- **THEN** the runtime's spec fails naming the member whose probe differs

#### Scenario: A sample has no form in the browser

- **WHEN** a member's sample cannot be written in the form the twin holds
- **THEN** the suite fails where it writes the fixture, naming the type

### Requirement: An exception is a line of a baseline that only shrinks

Each realizer SHALL have one baseline of the members it does not draw. A line SHALL name a member's path, or a path
ending in `.*` for everything under it, and a reason that opens with its kind: `fence #N:` for what the SDK does not
draw yet, with the issue that closes it; `ladder:` for what the target's platform cannot do, with its evidence;
`unprobed:` for a node the suite has no stage for yet. The update, behind `EQ_UPDATE_STYLE_COVERAGE=1`, SHALL keep
the lines that still occur and write none.

#### Scenario: A fence cites no issue

- **WHEN** a line's reason opens with `fence` and names no issue
- **THEN** the suite's format test fails naming the line

#### Scenario: A line outlives its reason

- **WHEN** a baseline holds a member the realizer now draws
- **THEN** the suite fails naming the line to remove

#### Scenario: A line is removed while the member is still not drawn

- **WHEN** the line of a member a realizer does not draw is deleted
- **THEN** the suite fails naming the member and the realizer

#### Scenario: The update is run with a new exception present

- **WHEN** the suite is run with `EQ_UPDATE_STYLE_COVERAGE=1` and a member no line covers is not drawn
- **THEN** no line is written for it, and the suite fails naming the member

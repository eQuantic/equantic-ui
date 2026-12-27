## MODIFIED Requirements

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

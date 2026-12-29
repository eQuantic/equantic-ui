## ADDED Requirements

### Requirement: A part look states a populated diff, a caret and a state's type

`PartStyle` SHALL state `Populated`, a `PartDiff` applied while the control the part is in is populated, and `Caret`,
a `ThemeColor` for the caret of an entry inside the part. `PartDiff` SHALL state `Role` and `Type`, a style winning over
a role. Each SHALL merge member by member as the other members do, and SHALL reach the box through `ApplyTo` and
`Resolve`, the colours read from the theme. A part drawn disabled SHALL take every member its disabled condition states
over the look at rest, its type included, and over its populated look, where a member both state SHALL be the
condition's.

#### Scenario: A state's role

- **WHEN** a part states `Focus = new PartDiff { Role = TypeRole.Caption }`
- **THEN** the box's focus diff carries the theme's `Caption` style as its `Type`

#### Scenario: A disabled condition's role

- **WHEN** a part that rests in `BodyL` states `Disabled = new PartDiff { Role = TypeRole.Caption }` and is drawn disabled
- **THEN** a text in the box that names no type is set in the theme's `Caption`

#### Scenario: A nearer look that names a role

- **WHEN** a look states `Focus = new PartDiff { Type = x }` and a nearer one `Focus = new PartDiff { Role = TypeRole.Caption }`
- **THEN** the merged diff carries the role and no style cut for the look under it

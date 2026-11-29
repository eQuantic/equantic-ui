## ADDED Requirements

### Requirement: A glyph is a node

`VisualNode` SHALL convert implicitly from `Icons` and from `IconGlyph`, each to the `Icon` of the glyph naming no
size, colour or label, so it is drawn at its box's icon size in its box's ink. A null `Icons?` SHALL convert to no
node. In a twin, each conversion SHALL be the runtime's `VisualNode.fromIcons` and `VisualNode.fromIconGlyph`.

#### Scenario: A curated glyph where a node is taken

- **WHEN** C# writes `VisualNode a = Icons.Mail;` (measured, SDK 10.0.301)
- **THEN** `a` is an `Icon` of the curated `Mail` glyph with no size and no colour

#### Scenario: A pack glyph where a node is taken

- **WHEN** C# writes `IconGlyph g = Icons.Heart; VisualNode b = g;`
- **THEN** `b` is an `Icon` of `g`, and C# picks the operator from `IconGlyph` with no ambiguity

#### Scenario: A list of mixed content

- **WHEN** C# writes `IReadOnlyList<VisualNode> l = [Icons.Search, "x"];`
- **THEN** `l` holds an `Icon` and a `Text`, in that order, in C# and in the transpiled twin

#### Scenario: A null glyph

- **WHEN** C# writes `Icons? n = null; VisualNode? e = n;`
- **THEN** `e` is null, in C# (lifted, measured) and in the twin

### Requirement: A text that names no heading level takes its box's

A `Text` whose `HeadingLevel` is null SHALL take the nearest box's `Content.HeadingLevel` when it took that box's role,
and 0 (no heading) otherwise. A text that names its own level, 0 included, SHALL keep it. An inner box that names a
role without a level SHALL NOT inherit the outer level. Every producer (the web on the server and in the browser,
Photon's semantics, email) SHALL resolve it the same way.

#### Scenario: A plain text in a heading box

- **WHEN** a box states `Content = { Role = Title, HeadingLevel = 1 }` and holds `Text("Inbox")`
- **THEN** the web lowers an `h1`, Photon announces a level-1 heading "Inbox", and email writes an `h1`

#### Scenario: A text that names its own role

- **WHEN** the same box holds `Text("beta", TypeRole.Caption)`
- **THEN** it is not a heading on any producer

#### Scenario: A text that refuses the heading

- **WHEN** the same box holds `Text("Inbox", headingLevel: 0)`
- **THEN** it is not a heading on any producer

#### Scenario: Nothing stated

- **WHEN** a `Text("Body")` stands in no box that states a heading level
- **THEN** it is not a heading, as every pinned output records

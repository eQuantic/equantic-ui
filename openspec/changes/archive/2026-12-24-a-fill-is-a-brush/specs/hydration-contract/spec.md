## ADDED Requirements

### Requirement: A value declared as a closed set crosses as the kind it holds

A value that crosses under a declared type that is a closed hierarchy of the vocabulary (an abstract record whose
kinds are all in its own assembly and which names its kind as data) SHALL be written with the members of the kind
it holds, and a list of such values element by element, by one writer that finds the hierarchies in the assembly.
The browser SHALL revive each as its kind's twin. A solid brush SHALL cross as the token it holds.

A Server Action's argument SHALL read a brush back as the kind its `brushKind` names, a bare token as a solid, with
every member it was written with, and SHALL answer what a kind refuses as it answers any malformed argument. The
browser SHALL write a brush as the server reads it.

#### Scenario: Every kind of brush

- **WHEN** a page's state holds one brush of each kind, and the page is served and hydrated
- **THEN** each is, in the browser, the twin of its kind with every member it was built with

#### Scenario: A layered brush

- **WHEN** a page's state holds `Brush.Layered(colour, new GridPattern(56, line), Brush.Linear(GradientDirection.ToRight,
  a, b))`
- **THEN** the browser's layers are a solid, a grid with its cell of 56 and a linear gradient with its two stops, in
  that order, and lowering it there writes the bytes the server wrote

#### Scenario: A fill that is a colour

- **WHEN** a box's style with `Background = theme.Surface` crosses
- **THEN** its background on the wire is the token's own form, byte for byte what it was before

#### Scenario: A colour that stops elsewhere

- **WHEN** a box's style with `Background = new SolidBrush(theme.Surface) { ClipTo = BoxArea.Padding }` crosses
- **THEN** its background carries its kind, its colour and both areas, and the browser rebuilds a solid that stops
  at the padding edge

#### Scenario: A brush a Server Action is handed

- **WHEN** a style of each kind of brush, a clipped colour and a layered brush clipped as a whole is written and read
  back with the options the Server Action endpoint reads arguments with
- **THEN** writing what was read gives the bytes that were written

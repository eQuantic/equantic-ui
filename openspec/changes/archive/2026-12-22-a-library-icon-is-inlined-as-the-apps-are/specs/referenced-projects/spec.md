# Spec delta

## ADDED Requirements

### Requirement: A glyph a library names is inlined as the app's own

A glyph of an icon pack that a referenced project's code names SHALL be written in the project's module as the glyph's
data, read from the pack's source, as one the app's code names is. It SHALL hold whether or not the app's own code names
the pack, and the pack's class SHALL be neither named by a module nor written as one. A constant of the pack SHALL be
written as its value, where the project's code names it and where the glyph's own value does. A glyph whose value is not
made of constants alone, and any other member of a pack's class that a referenced project's code calls or reads, SHALL be
refused as a package's member is (EQ2004). A save of the app's files SHALL compile no type of a project that names a pack, and a build
after an edit to the pack SHALL read it again.

#### Scenario: A page places a library's component that draws a glyph

- **WHEN** a library's component returns `Icon(LucideIcons.Hand)`, and a page of the app places the component
- **THEN** the page draws the path data `LucideIcons.Hand` holds, and nothing of the bundle names `LucideIcons`

#### Scenario: The app names a glyph of the same pack

- **WHEN** the page also returns `Icon(LucideIcons.Camera)`
- **THEN** it draws both glyphs, each from the pack's data

#### Scenario: A glyph made of the pack's constants

- **WHEN** a library's component returns `Icon(AcmeIcons.Nod)`, whose value is `new("nod", NodPath)` over a private
  constant of the pack
- **THEN** the module holds the constant's value, and names no class of the pack

#### Scenario: A glyph the pack computes

- **WHEN** a library's component returns `Icon(AcmeIcons.Turn)`, whose value is `new("turn", Turned(NodPath))`
- **THEN** the build fails with EQ2004, naming the glyph

#### Scenario: A pack's helper method

- **WHEN** a library's component returns `Icon(AcmeIcons.ByName("wave"))`, a method of a pack that is not the SDK's
- **THEN** the build fails with EQ2004, naming the method

#### Scenario: A save of the page

- **WHEN** a served eqc compiles the page again after a save that changed its text alone
- **THEN** it keeps the library's compilation, and compiles no type of the library

#### Scenario: An edit to the pack

- **WHEN** the pack's source changes the data of a glyph the library names, between two builds of one process
- **THEN** the second build writes the library's module with the new data

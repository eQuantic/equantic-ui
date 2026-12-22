## ADDED Requirements

### Requirement: The catalog's glyph content is a list that only shrinks

`CatalogCustomizationTests` SHALL fail when a component of the catalog, or an item type of the catalog that a
component takes through a constructor parameter or a property, has a member that carries a glyph and that no
family's file under `tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/` lists as `glyph`. A member carries
a glyph when it is a settable property the catalog declares, or a constructor parameter that no settable property of
its name carries, and its type is an `Icons`, an `IconGlyph`, an `Icon` node or an `IconButton`, nullable or not, a
sequence of them, a map whose values are, or a delegate that answers one. The failure SHALL name the member and the
family's file it belongs in. A member that takes a `VisualNode`, or a builder that answers one, SHALL never be listed.

#### Scenario: A component gains a glyph property

- **WHEN** `Card` gains `public Icons? Leading { get; init; }` and no family's file lists `Card.Leading`
- **THEN** the test fails naming `Card.Leading  glyph` and `lists-and-tables.baseline.txt`

#### Scenario: Icon buttons and an icon node

- **WHEN** a component takes `IReadOnlyList<IconButton>? Actions` and `Icon? Illustration` as settable properties
- **THEN** the census names `Actions` and `Illustration` as `glyph`

#### Scenario: An item that carries only a glyph

- **WHEN** a component takes a list of an item type whose only content is an `IconGlyph`
- **THEN** the census names the item's member as `glyph`, under the item's type, and a family owns the item

#### Scenario: A member that takes a node

- **WHEN** a component takes `VisualNode? leading` and a get-only `Icons Shape`
- **THEN** the census names neither

## MODIFIED Requirements

### Requirement: Every component belongs to one family

Each family's file SHALL name, on `# owns:` lines, the components it holds and the item types that carry text or a
glyph through them. The test SHALL fail when a component of the catalog, or an item type with an entry, is owned by
no family or by more than one, when an entry sits in a file that does not own its type, and when a file owns a name
that is neither a component nor an item that carries text or a glyph.

#### Scenario: A new component nobody placed

- **WHEN** the catalog gains a component `Gauge` that no `# owns:` line names
- **THEN** the test fails naming `Gauge`, before it reads any entry

#### Scenario: An entry in another family's file

- **WHEN** `Card  style` is moved from `lists-and-tables.baseline.txt` to `navigation.baseline.txt`
- **THEN** the test fails naming `navigation.baseline.txt` and `Card  style`

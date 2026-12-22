## ADDED Requirements

### Requirement: A glyph named alone is the glyph its class names

A glyph of an icon pack named alone under a `using static` SHALL be written as its qualified spelling is, as its
construction where it is used, with no reference to the pack. A static glyph the app may assign SHALL be read, and one of
the class it is named in, or of a base of it, SHALL be read from that class's twin.

#### Scenario: Under a using static

- **WHEN** a page with `using static eQuantic.UI.Lucide.LucideIcons;` draws `Icon(Hand)`
- **THEN** the module holds the glyph's construction and no import of the pack, where it named a module nobody writes

#### Scenario: One the app assigns

- **WHEN** a class declares `public static IconGlyph Current = …` and assigns it
- **THEN** a read of `Current` answers what was last assigned

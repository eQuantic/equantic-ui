# vector-shapes Specification

## Purpose
How a vector path is painted from its data, a drawing's shape or an icon's glyph, the same on the web and on
every Photon rasterizer.

## Requirements

### Requirement: A shape fills by its own rule on every target

A vector shape or an icon glyph that asks for the even-odd rule SHALL paint only the points inside an odd number of its outlines, on every target. The web SHALL write `fill-rule="evenodd"` on its path, and every Photon rasterizer SHALL fill it by the same rule. A shape that asks for none SHALL fill by the nonzero rule. A stroke SHALL be the union of its outline whatever the rule.

#### Scenario: A ring of two circles turned the same way, at even-odd

- **WHEN** a ring whose two circles are turned the same way fills by the even-odd rule
- **THEN** its centre is left empty and its rim is painted, on the web and on Photon's rasterizer

#### Scenario: The same ring at nonzero

- **WHEN** the same ring fills by the nonzero rule
- **THEN** its centre is painted

#### Scenario: A drawing's shape

- **WHEN** a drawing's shape asks for the even-odd rule
- **THEN** the glyph Photon rasterizes it from carries the rule

#### Scenario: An icon on the web

- **WHEN** an icon whose glyph asks for the even-odd rule is lowered on the web, by the C# realizer or by the runtime
- **THEN** its path carries `fill-rule="evenodd"`, the same on both

### Requirement: A vector's gradient is declared in the container the document holds

The web SHALL declare each vector gradient once in the document's `#eq-vectors` container, and SHALL believe declared only
what that container holds. When the container it used goes away and the document holds another, the registry SHALL
read that one's ids alone, so a gradient only the old one held is declared again.

#### Scenario: A container replaced by one that already has its defs

- **WHEN** a gradient was declared, and the container is replaced by another whose `<defs>` does not hold it
- **THEN** the next shape that names it declares it in the new container

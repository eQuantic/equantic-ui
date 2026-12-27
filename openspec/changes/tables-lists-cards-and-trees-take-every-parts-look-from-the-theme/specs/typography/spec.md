## ADDED Requirements

### Requirement: A text states its case, and the tree holds its words as written

A `TypeStyle` SHALL state a `TextCase` (`AsWritten`, `Uppercase` or `Lowercase`), and a box SHALL state one for the
texts inside it that name none (`ContentStyle.Case`), laid over the style their role resolves to. Every realizer
SHALL draw a text in its case, measured and cut as drawn, and SHALL leave the text's own words as written: in the
web's document, in what a copy takes, and in the name Photon's semantics node carries. The mapping SHALL be
Unicode's full case mapping with the content language's rules, the one a browser applies, on every target. No component of the catalog SHALL rewrite a string to change its case.

#### Scenario: A heading in capitals

- **WHEN** a box states `Content = new ContentStyle { Role = TypeRole.Caption, Case = TextCase.Uppercase }` around
  `Text("Amount")`
- **THEN** both targets draw "AMOUNT" in the theme's Caption role, at the same width, the web's document holds
  "Amount", and Photon's semantics node is named "Amount"

#### Scenario: A role that is always in capitals

- **WHEN** a theme's Overline role is a `TypeStyle` with `Case = TextCase.Uppercase` and a page draws
  `Text("Section", TypeRole.Overline)`
- **THEN** both targets draw "SECTION"

#### Scenario: A heading in Turkish

- **WHEN** the page's culture is Turkish and a text in capitals holds "bilgi"
- **THEN** both targets draw the dotted capital I of Turkish, and neither draws the capital I of English

#### Scenario: A letter whose capital is two letters

- **WHEN** a text in capitals holds "straße"
- **THEN** both targets draw "STRASSE", at the same width, and the text's own words are still "straße"

#### Scenario: A realizer that does not draw the case

- **WHEN** a realizer ignores `TypeStyle.Case`
- **THEN** the style coverage suite fails naming the member and the realizer

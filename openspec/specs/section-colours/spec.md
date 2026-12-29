# section-colours Specification

## Purpose
The colours a target picks for itself inside a section with a `Theme` of its own: the ink of what names none, and what it
draws around a control. A colour a component names is `context.Theme`'s and is not this capability's.

## Requirements

### Requirement: What names no colour takes the section's ink

A text, an icon or a drawing that names no colour SHALL be drawn in the foreground in effect above it, and where none is
in effect in the `TextPrimary` of the nearest `Theme`, on the web and on Photon. A foreground is in effect when a box above
states one, at rest or in the state it is in, inside the section or outside it.

#### Scenario: A dark section of a light page

- **WHEN** `new Theme(brand, new Column(new Text("a")))` is drawn in a page whose theme answers another `TextPrimary`
- **THEN** the text is drawn in `brand.TextPrimary`, on the web and on Photon

#### Scenario: A section inside a box with a foreground

- **WHEN** a box states `Foreground` and holds a `Theme` with another `TextPrimary` over a text that names no colour
- **THEN** the text is drawn in the box's foreground

#### Scenario: A foreground only a state says

- **WHEN** a box states no foreground at rest and one under `Hover`, and holds a section over a text that names no colour
- **THEN** the text is drawn in the section's `TextPrimary` at rest, and in the state's foreground while the box is hovered

#### Scenario: A collapsing header that is a section's own root

- **WHEN** a `Theme`'s child is a box that states a foreground only under `Collapsed`, in a header that collapses
- **THEN** its text is drawn in the section's `TextPrimary` while the header is expanded, and blends from it as it collapses

#### Scenario: A section whose child is a control

- **WHEN** a `Theme`'s child is a `Pressable` over a text that names no colour
- **THEN** the text is drawn in the section's `TextPrimary`

### Requirement: What a target draws around a control takes the section's colours

The focus ring and its gap, a field's text, caret, selection and placeholder, the caret of a code surface and of a sheet
surface, the text a selection covers, and a table's scrollbars SHALL take the colours of the nearest `Theme`, on the web
and on Photon. On the web the browser's own scrollbars inside a section SHALL take the section's when its theme states
them, and the platform's when it states none under a theme that does.

#### Scenario: A field in a section

- **WHEN** a `TextEntry` stands in a section whose theme answers its own `TextPrimary`, `FocusRing` and `Placeholder`
- **THEN** its text, its caret, its focus ring and its placeholder are drawn in the section's colours

#### Scenario: A focus ring drawn inside its control

- **WHEN** a control with no room for a ring around it has the keyboard's focus
- **THEN** the ring drawn inside it is in the colours of the section the control stands in, and not of a section it holds

#### Scenario: A section with no selected text colour

- **WHEN** the page's theme answers `OnSelection` and a section's theme answers none
- **THEN** a text selected in the section keeps its own colour, over the section's `Selection`

#### Scenario: A field whose theme's selection is opaque

- **WHEN** a section's theme answers an opaque `Selection` and an `OnSelection`, and characters of a field in it are selected
- **THEN** the band stands under the text, and the selected characters are drawn in `OnSelection`, on the web and on Photon

#### Scenario: A section that states its scrollbars

- **WHEN** a section's theme answers a `ScrollbarThumb` and the page's theme answers none
- **THEN** a scroller in the section has a `scrollbar-color` of the section's pair, and one outside it has none

### Requirement: A section's colours follow the mode and the contrast

A section's colours SHALL be declared at every level the target tells apart: Standard and More on the web, Standard, Medium
and More on Photon, in the light and the dark mode. Two themes that differ only at More SHALL be two scopes.

#### Scenario: More contrast in a real browser

- **WHEN** a page with a section is read under `prefers-contrast: more`
- **THEN** the section's text and its focus ring are drawn in the More pairs of the section's theme

### Requirement: The web scopes a section's colours on its child's own element

Where the colours of a `Theme` differ from the ones in effect where it stands, the web SHALL declare every `--eq-color-*` of
the theme on its child's own element, in ONE class that two sections with the same colours share, and SHALL add no element.
Where they are the same it SHALL write nothing. The nearest section SHALL win on an element that two sections share. The
colours declared, the ones the theme's stylesheet declares on `:root` and the ones a literal is read back to SHALL come from
one list.

#### Scenario: A theme that changes no colour

- **WHEN** a page wraps a list in `new Theme(context.Theme.With(list: …), rows)`
- **THEN** its markup and its rules are the ones it had without the colour scope

#### Scenario: A colour the page's theme names otherwise

- **WHEN** a component in a section writes a literal colour equal to a token of the page's theme that the section's theme
  answers otherwise
- **THEN** the declaration keeps the literal, and is not read back to a variable that means another colour in the section

#### Scenario: The two producers

- **WHEN** the server and the browser draw the same section
- **THEN** their classes and their rules are the same, byte for byte, and hydration changes nothing

#### Scenario: A component of a section drawn again alone

- **WHEN** a component inside a section, or its child itself, builds again and is lowered alone
- **THEN** its element keeps the section's scope and its ink, and its declarations are read through the section's colours

### Requirement: A copy that leaves its section keeps its colours

An item carried under the pointer and a layer that plays its exit are laid under the document's body, outside the section.
They SHALL keep the colours of the section they left, at every contrast level.

#### Scenario: A carried row

- **WHEN** a row of a sortable list in a section is carried
- **THEN** the copy under the pointer draws its ink and every colour it reads by variable in the section's

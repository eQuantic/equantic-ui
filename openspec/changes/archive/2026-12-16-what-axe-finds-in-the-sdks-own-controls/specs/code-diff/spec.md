## ADDED Requirements

### Requirement: What a code surface draws takes no Tab stop

What a code surface draws is the field's own text, hidden from a reader, who hears it as the field's value. Nothing drawn
in it SHALL be a Tab stop, on the web and on Photon: a fold's row stays a target for a pointer, and the keyboard reaches
what it hides through the field, as the caret opens a fold it moves into.

#### Scenario: A diff with folds

- **WHEN** a diff of 40 lines with one change in the middle is drawn
- **THEN** no element under the drawing's `aria-hidden` takes the keyboard on the web, the folds carry `tabindex="-1"`,
  and Photon's stops inside each side are the side alone, while its folds still take a press

### Requirement: A changed word reads in every theme

The text of a word a diff marks as changed SHALL be drawn in the theme's primary text, on both targets, and the word's
wash SHALL be weak enough that the primary text reads on it at 4.5:1 or more in every bundled theme and in Material
themes made from a seed, light and dark, at either contrast. The rest of a changed line keeps its syntax colours.

#### Scenario: A changed digit

- **WHEN** a diff of `var total = 7;` against `var total = 9;` is drawn
- **THEN** the 7 and the 9 are drawn in the theme's primary text, and each `var` in the theme's keyword colour

#### Scenario: Every theme

- **WHEN** the primary text is measured on a changed word's wash, for an added and a removed word, light and dark, at
  either contrast, in Photon's theme, Material's and Material's from a red, a green and a violet seed
- **THEN** it reads at 4.5:1 or more in every case

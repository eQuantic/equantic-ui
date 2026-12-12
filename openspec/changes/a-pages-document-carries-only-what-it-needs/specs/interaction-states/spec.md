## ADDED Requirements

### Requirement: A control's reset of the user agent's button is one class

Every pressable SHALL carry the class `eq-press`, enabled or not, on both web producers, in the same place of its class
attribute, and the theme's stylesheet SHALL state its rule once: no padding, background or border, the inherited face
and colour, start alignment and `pointer-events: auto`. An enabled pressable SHALL take `cursor: pointer` from
`eq-pressable`. A pressable SHALL NOT name an atomic class for any of these.

#### Scenario: A button and a disabled one

- **WHEN** a page draws an enabled `Pressable` and a disabled one
- **THEN** the first's class attribute starts `eq-pressable eq-press` and the second's `eq-press`, neither names an
  atomic class for padding, background, border, font, colour, alignment, pointer-events or cursor, and the page
  hydrates with no difference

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

### Requirement: What every layout box declares is one class

Every `Box`, `Row` and `Column` SHALL carry the class `eq-box` first in its class attribute, on both web producers, and
the theme's stylesheet SHALL state its rule once, before every other class rule: `box-sizing: border-box` and
`pointer-events: auto`. A layout box SHALL NOT name an atomic class for either, except a box that paints nothing, which
SHALL keep its atomic `pointer-events: none`, outranking the rule.

#### Scenario: A box that paints and a row that does not

- **WHEN** a page draws a `Box` with a background inside a `Row` with none
- **THEN** both class attributes start `eq-box`, the box names no atomic class for `box-sizing` or `pointer-events`, the
  row names the atomic `pointer-events: none`, a press on the row's empty part reaches what is behind it, and the page
  hydrates with no difference

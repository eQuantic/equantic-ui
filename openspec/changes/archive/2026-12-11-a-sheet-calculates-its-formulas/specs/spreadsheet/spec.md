## MODIFIED Requirements

### Requirement: AutoComplete offers the column's own text

While a cell is being entered, when what was typed is the start of exactly one text that the column holds in the
cells above and below it without a gap, the entry SHALL show the rest of that text, selected after the caret;
typing on SHALL replace it, Backspace SHALL take it away, and Enter or Tab SHALL commit the whole text. A start
that matches several texts, or a number, SHALL offer nothing. A formula being typed, an entry the sheet's calculator
claims, SHALL offer nothing, and the text of a cell that holds a formula SHALL never be offered, as Excel's AutoComplete
leaves formulas alone.

#### Scenario: One name in the column

- **WHEN** B2:B4 hold `Lisbon`, `Porto` and `Braga`, B5 is active and `Po` is typed
- **THEN** the entry shows `Porto` with `rto` selected, and Enter writes `Porto` into B5

#### Scenario: Two names that start alike

- **WHEN** B2:B3 hold `Paris` and `Porto`, B4 is active and `P` is typed
- **THEN** the entry shows `P` and offers nothing

#### Scenario: A formula is left alone

- **WHEN** B2 holds `=IF(A2=1,"Chase","Ok")`, B3:B4 hold `Ordered` and `Shipped`, B5 is active and `=IF(` is typed
- **THEN** the entry shows `=IF(` and offers nothing, and `O` typed instead offers `Ordered`


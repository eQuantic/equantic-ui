## MODIFIED Requirements

### Requirement: A text field takes every knob as an argument

`TextEntry`, `TextInput`, `NumberInput` and `MoneyInput` SHALL take every knob as a constructor parameter that their
factories mirror, and SHALL keep no init accessor for one, so that a screen sets each knob as an argument and an
object initializer that sets one does not compile. `TextEntry`'s factory SHALL have no parameter its constructor does
not have. The ready-made fields SHALL take `focusNode` and `autofocus` so, and no callback for the focus: a `Focus`
around the field hears it.

#### Scenario: A rename field

- **WHEN** a screen wants a field that takes the keyboard when it appears, selects its text and commits on Enter
- **THEN** it writes `Focus(TextEntry(name, Rename, label: "Name", onSubmit: Commit, selectOnFocus: true), autofocus: true)`,
  and `new TextEntry(name, Rename) { SelectOnFocus = true }` does not compile

#### Scenario: A form field that is checked when it is left

- **WHEN** a form disables its fields while it saves and checks a field when the focus leaves it
- **THEN** it writes `Focus(TextInput(email, SetEmail, "Email", disabled: saving), onFocusChange: Check)`, and
  `NumberInput(…, disabled: saving)` and `MoneyInput(…, disabled: saving)` the same way

#### Scenario: The baseline drains

- **WHEN** the factory contract's test runs on this change
- **THEN** no knob of `TextEntry`, `TextInput`, `NumberInput` or `MoneyInput` is in the knob baseline, and the
  regenerator removed their sixteen lines

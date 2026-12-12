# Proposal

Closes #2142, a slice of #2122.

## Why

The text fields took most of their knobs only through an object initializer: a screen that wanted a rename field
wrote `new TextEntry(name, Rename) { SelectOnFocus = true, Autofocus = true, OnSubmit = Commit }`, against the rule
that trees are written with factories. The knob rule (#2074) measured sixteen of them with no factory parameter:
`TextEntry` ten, `TextInput` four, `NumberInput` and `MoneyInput` one each. Four more of `TextEntry`'s (`Label`,
`Placeholder`, `Disabled`, `Obscure`) were reached by a factory tail, which leaves the initializer as a second door to
the same knob. Edgar's decision for #2122 is that a knob is a constructor argument, never a factory tail.

## What Changes

- **Every knob of `TextEntry` is a constructor argument**, after `value` and `onChanged`: `label`, `placeholder`,
  `disabled` and `obscure` in the order the factory's tail had them, then `description`, `invalid`, `onSubmit`,
  `onFocusChanged`, `kind`, `formatter`, `role`, `autofocus`, `selectOnFocus` and `lines`. Its properties are
  read-only, and the factory mirrors the constructor with no tail.
- **`TextInput` takes `disabled`, `autofocus`, `obscure` and `onFocusChanged`**, and `NumberInput` and `MoneyInput`
  take `disabled`, as constructor arguments their factories mirror. Their properties lose their init accessors.
- No member is kept beside the new shape: an initializer that sets one of these knobs no longer compiles.

## Impact

- `eQuantic.UI.Primitives`: `TextEntry`'s constructor and properties (a contract break, in preview).
- `eQuantic.UI.Components`: `TextInput`, `NumberInput`, `MoneyInput`, their factories and `TextEntry`'s, and every
  component that builds a text entry.
- `eQuantic.UI.Runtime`: the vocabulary's `TextEntry`, the regenerated twins and the runtime's own call sites.
- The samples and tests that set a knob through an initializer.
- `tests/eQuantic.UI.Web.Tests/Coverage/factory-knobs.baseline.txt` loses the slice's sixteen lines.
- The wiki's pages that show a text field, and Upgrading.

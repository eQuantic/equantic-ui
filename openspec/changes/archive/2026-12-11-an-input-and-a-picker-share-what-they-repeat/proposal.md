# Proposal

Refs #2198, a Task under #208, in its second pull request: the issue stays open for the pairs the baseline still holds
(the spreadsheet's are #2239). The first one (#2236) brought `NoRepeatedCodeTests` and its baseline.

## Why

The guard measured two pairs of components that the transpiled twins are written from:

- `MoneyInput` and `NumberInput` share 21 windows of six lines. Most of them are one concept written twice: a number
  being typed into a field of text. Each component kept its own buffer of what the reader had typed, its own rule for
  when the buffer is a number the field takes, its own complaint (the example, the range message), its own rule for when
  a parent's rebuild keeps the buffer, and its own copy of the settling on focus. A change to one (the minus sign of
  #2107 and #2116 touched both) had to be found in the other.
- `DatePicker` and `DateTimePicker` share 3 windows.

## What Changes

- `MoneyInput` and `NumberInput` each hold a `NumberEntry` (internal, in `src/eQuantic.UI.Components`): what is typed,
  what the field shows, whether the text is a number the field takes (`Takes`), what the field says is wrong with it
  (`Complaint`), whether leaving settles it (`Settles`) and whether a rebuild keeps it (`Adopt`). Each component says
  only what is its own: how its number is read (`Read`), written (`Write`), what an example of one looks like
  (`Expected`) and how a bound is named in a message (`Name`, `WithUnit`). `MoneyInput` assigns its currency before it asks
  the entry to adopt, so the buffer is read in the currency the app hands, as it was.
- The entry works in `long`, which is `MoneyInput`'s own number; `NumberInput` widens its `int` bounds and value on the
  way in and narrows the number it hands on, which the entry read from an `int` in the first place.
- The pair `MoneyInput` and `NumberInput` goes from 21 windows to 17 in `repeated-code.baseline.txt`, and the baseline
  says what the 17 are: the declaration, the assignment and the adoption of the same eight `TextInput` settings, which
  cannot be written once without a public base type.
- The pair `DatePicker` and `DateTimePicker` stays at 3, and the baseline says why: its windows are the constructor's
  assignments and five declared settings, which `DateTimePicker` hands to the `DatePicker` it builds. No behaviour is
  written twice.
- The transpiled twins of `MoneyInput` and `NumberInput` are regenerated, and `NumberEntry` has one of its own.
- Nothing a developer using the SDK writes changes, and no public C# surface moves.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: no requirement of the product moves, so the change sets `skip_specs`. The two fields behave exactly as before,
on the web and on Photon.)

## Impact

- **Components**: `MoneyInput`, `NumberInput` and the new internal `NumberEntry`.
- **Served runtime**: grows by the bytes recorded as the change's delta (`ServedRuntimeBudgetTests`): the entry is a
  type of its own in the bundle.
- **Behaviour**: unchanged. The components' own tests, `component-parity.spec.ts` with its fixture unregenerated, the
  conformance suite and the Photon tests pass.
- **Public surface**: none.

- **2026-12-11 · A number being typed is written once**: a Task under #208
  ([#2198](https://github.com/eQuantic/equantic-ui/issues/2198)), second pull request. `MoneyInput` and `NumberInput` each
  kept a buffer of what the reader had typed, the rule for when it is a number the field takes, its complaint, the rule for
  when a parent's rebuild keeps it and the settling on focus. They are now one internal `NumberEntry`, and each component
  says only how its number is read, written, exemplified and named in a message. The pair goes from 21 repeated windows to
  17 in `repeated-code.baseline.txt`, and the baseline says what the 17 are: the declaration, assignment and adoption of the
  same eight `TextInput` settings, which cannot be written once without a public base type. `DatePicker` and
  `DateTimePicker` stay at 3 windows, with their reason: constructor assignments and five declared settings, no behaviour.
  Behaviour is unchanged on the web and on Photon. Proposed and archived through OpenSpec with no spec delta.

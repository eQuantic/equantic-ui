- **2026-12-01 · A mask engine answers what .NET's MaskedTextProvider answers**: the first of the five pull requests of
  the masked field. `eQuantic.UI.Masking`, an assembly both SDKs deliver with its namespace in scope, holds the mask
  engine, held to a corpus of 86 cases measured from .NET 10's real `MaskedTextProvider` and from winforms'
  `MaskedTextBox` composites transcribed over it, pinned and regenerated only under `EQ_UPDATE_MASK_CORPUS=1`, and run
  again under .NET and by its twin in the served bundle. `MaskFormatter` edits as `MaskedTextBox` edits, insert and
  overwrite, Backspace and Delete over a literal, a paste fitted character by character, held to the real composites
  over 2,000 seeded edits per corpus mask, and keeps an undo history `MaskedTextBox` does not have, cut when the page
  writes the field. The vocabulary gains the hook: `ITextInputFormatter`, `TextEdit`, `TextEditKind`, `TextCommand`
  and `TextEntry.Formatter`, which `TextInput` and `FormInput` hand on, and `TextEditingValue` moves to
  `eQuantic.UI.Primitives`. eqc carries a culture's `DateSeparator` and `TimeSeparator`, which were EQ2004. No host
  asks the formatter yet: the web's and Photon's halves follow
  ([#1966](https://github.com/eQuantic/equantic-ui/issues/1966), #1968 to #1974). Proposed and archived through
  OpenSpec (`openspec/specs/mask-engine`).

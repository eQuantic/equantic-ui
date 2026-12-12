# Tasks

## 1. The node and the host

- [x] 1.1 `TextSelection` and `SemanticNode.Selection`, appended, with the API declared (the old constructor and `Deconstruct` retired)
- [x] 1.2 A code surface's node carries its `Reading` selection, and the field being edited its caret and anchor (`PhotonHost.Semantics`). Verify: `UiaTextTests`. Shift and two arrows from the start say (0, 2), another field says nothing, and without the host's fill the tests fail
- [x] 1.3 A password field's value is its dots. Verify: `UiaTextTests` reads six dots and a caret at 5, and fails when the value is the secret

## 2. Windows

- [x] 2.1 The units: character as a grapheme, word with its trailing spaces, line at any break, document. Verify: `UiaTextTests`, with an emoji whose skin tone is four code units, and CRLF, LF and CR breaks
- [x] 2.2 `ITextProvider` and `ITextRangeProvider`, their IIDs set before the tables that read them. Verify: `UiaClientTests` drives a real `CUIAutomation` client through every new slot against a Photon window, and a slot answering the wrong call fails it
- [x] 2.3 `TextSelectionChanged` and `TextChanged` from the tree's diff. Verify: a caret that moved raises the selection event and changes no property, and without the event the test fails

## 3. Documentation

- [x] 3.1 The wiki's Photon page, in its five languages: "Where a field's caret stands", under the mark of 0.2.0-preview.81
- [x] 3.2 One ledger entry under `docs/ledger/` citing #2180

Android (`setTextSelection` and the text-selection-changed event), macOS (`accessibilitySelectedTextRange`) and iOS read the same node in changes of their own, under #2180.

## 1. The edit a service answers

- [x] 1.1 `CodeTextEdit` and `CodeDocumentEdit` in the contract, the find's rewrite made of them, and the check that refuses an overlap
- [x] 1.2 `CodeEditorController.EditRequested`, beside `OpenRequested`

## 2. The occurrences

- [x] 2.1 `CodeOccurrence`, its kind and `ICodeOccurrenceProvider`, and the word's own provider over the find's search
- [x] 2.2 `CodeOccurrences`: the delay, the generation, what drops and what keeps, the first answer taken
- [x] 2.3 The two washes in the editor's marks, for the lines in view, and `HighlightOccurrences`
- [x] 2.4 The word's provider measured over 50,000 lines, in .NET and in the browser's twin

## 3. The rename

- [x] 3.1 `ICodeRenameProvider`, its target, its answer and its refusal
- [x] 3.2 `CodeRename`: the key, the field's state, accepting, refusing, and what ends it
- [x] 3.3 The field under the name, its keyboard and its card, and the strings in every language the SDK speaks
- [x] 3.4 `CodeCommand.Rename` on F2, with `CanExecute` and the keymap's pin

## 4. The editor

- [x] 4.1 One method hands every kind of provider to its session, the seven there and the two new ones, taking out only what it put in
- [x] 4.2 `OccurrenceProviders`, `RenameProviders`, `OnEditRequested`

## 5. The twin

- [x] 5.1 The new types transpile, and the runtime type-checks and passes
- [x] 5.2 Roslyn's occurrences and renames of a real file, replayed on both sides by seeded sessions

## 6. Proof and documentation

- [x] 6.1 Keystroke sequences on the controller, on Photon and in the browser's DOM
- [x] 6.2 The dashboard's code screen hands both providers, driven in a browser
- [x] 6.3 The wiki's CodeEditor page in its five languages, the plan and a ledger entry citing #1121
- [x] 6.4 The public API's files, the runtime's delta, and what the company site says of the editor
- [x] 6.5 The change archived before the merge

## 1. The map

- [x] 1.1 `CodeLineCells` takes its line's hints: the caret's cell, where a character begins and ends, the press
- [x] 1.2 The bands, the marks and the widest line through it

## 2. The session

- [x] 2.1 `ICodeInlayHintProvider`, `CodeInlayHint`, `CodeInlayHintKind`, and `CodeInlayHints` on the controller
- [x] 2.2 Asked about the view and a page around it, on opening, on a scroll past it and after an edit
- [x] 2.3 Carried through every edit

## 3. The editor

- [x] 3.1 The block draws a hint among the runs of its line, covered by a selection as the text is
- [x] 3.2 `InlayHintProviders` and `ShowInlayHints`

## 4. Proof and documentation

- [x] 4.1 The engine's tests, by keystroke sequences, and a hint's place on Photon and in the browser's DOM
- [x] 4.2 The twin over a real file, by seeded sessions
- [ ] 4.3 The dashboard's code screen hands a provider, driven in a browser
- [x] 4.4 The wiki's CodeEditor page in its five languages, the plan and a ledger entry citing #1124
- [ ] 4.5 The public API's files, the runtime's delta, and what the company site says of the editor
- [ ] 4.6 The change archived before the merge

## 1. The engine

- [x] 1.1 `CodeSemanticToken` and `ICodeSemanticTokenProvider`
- [x] 1.2 The layer over the grammar's tokens: by line, in order, moved by an edit, measured over 50,000 lines
- [x] 1.3 `CodeSemanticTokens`: when it asks, the first answer taken, an answer moved through what was edited since
- [x] 1.4 The completion asks the grammar alone what the caret is in

## 2. The theme

- [x] 2.1 `CodeTokenKind.Parameter`, the palette's answer for it, and the web's theme data and twin
- [x] 2.2 Photon's own colours for a function and a parameter, held to their contrast on the code's surface in every mode

## 3. The editor

- [x] 3.1 `CodeEditor.SemanticTokenProviders`, handed over by the one method the others use

## 4. The question of every session

- [x] 4.1 What a session has out with its providers written once, `ProviderQuestion`, in the branches under this one and here

## 5. Proof and documentation

- [x] 5.1 The engine's tests, the glyphs' colours on Photon and in the browser's DOM
- [x] 5.2 Roslyn's classification of a real file, drawn on both sides through seeded edits
- [x] 5.3 The dashboard's code screen hands a provider, driven in a browser
- [x] 5.4 The wiki's CodeEditor page in its five languages, the plan and a ledger entry citing #1123
- [ ] 5.5 The public API's files, the runtime's delta, and what the company site says of the editor
- [ ] 5.6 The change archived before the merge

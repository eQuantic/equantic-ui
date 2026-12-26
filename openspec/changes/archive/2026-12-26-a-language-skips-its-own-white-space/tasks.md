# Tasks

## 1. The lexers

- [x] 1.1 `JsonLanguage`, `XmlLanguage` and `PythonLanguage` skip their own white space, and the twins are regenerated. Verify: `CodeTokenizerTests` and `code-editor.spec.ts` ask each language for every UTF-16 code unit, and fail on the old lexers
- [x] 1.2 C# and TypeScript stay as they are, pinned by the same tests. Verify: Roslyn, tsc and a JavaScript engine are measured over every code unit

## 2. What goes with it

- [x] 2.1 The served runtime's delta, and the repeated-code baseline
- [x] 2.2 The ledger entry under `docs/ledger/`, citing #3035. The wiki and the company site are searched for what the change alters

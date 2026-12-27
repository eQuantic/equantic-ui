## 1. The count and the box

- [x] 1.1 `CodeLineCells` counts an element of Hangul by its blocks, in .NET and in the twin
- [x] 1.2 `CodeBlock` boxes an element of more than one cell at its own width

## 2. Proof

- [x] 2.1 The widths measured on macOS, Windows and Linux before the choice
- [x] 2.2 `HangulTakesTwoCellsForEachBlockItIsDrawnAs` and `TheGlyphAfterHangulIsDrawnAfterItsBlocks` fail over the old engine
- [x] 2.3 `EveryRunOfHangulIsAsWideAsItsComposition_OnBothSides`, 781 runs against NFC, and every single character against bun
- [x] 2.4 `code-hangul.spec.ts`: a browser draws what follows where the caret stands, and does not without the fix

## 3. Around the change

- [x] 3.1 The wiki's CodeEditorInternals in five languages, and Upgrading in both, on the wiki's branch
- [x] 3.2 The ledger

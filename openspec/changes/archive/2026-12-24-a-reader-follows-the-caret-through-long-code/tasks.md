## 1. The model and the node

- [x] 1.1 `ICodeSurfaceModel.ReadWhole()` in the vocabulary, the code editor's controller, the formula bar and the name box
- [x] 1.2 `SemanticNode.Whole`, filled for a code surface whose value is a part of its text
- [x] 1.3 `FieldReading`: the text and selection a node is read by, a page of a text past a limit, and what changed between two
  frames. `FieldEdits.Edited` goes
- [x] 1.4 Proof: `FieldReadingTests` fails on the lines alone and with the most plausible wrong pages, over a random walk of
  thousands of moves and edits through a document many pages long

## 2. The shells

- [x] 2.1 Android's node, edits and moves read from it, told of the field typed into, and a node with a value and no caret says its
  value again
- [x] 2.2 Windows' document, spans, value and events read from it, and characters found from the line's start
- [x] 2.3 Proof: a caret moving down a 40-line document on an emulator, before and after, by the events a service is told
  (`uiautomator events`), a sheet whose active cell moves and is typed into, and a UI Automation client holding a span across
  the same moves on Windows

## 3. Documentation

- [x] 3.1 The wiki's Photon page in its five languages, the Upgrading entry, the ledger entry, and the company site searched

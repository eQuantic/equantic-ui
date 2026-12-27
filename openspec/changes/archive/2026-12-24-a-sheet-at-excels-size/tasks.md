# Tasks

## 1. An insert keeps every cell on the sheet (#2268)

- [x] 1.1 `Insert` refuses, and answers, when a held cell would leave the sheet
- [x] 1.2 `Delete` takes the lines the sheet has, and answers
- [x] 1.3 The undo of both puts back the lines and their sizes
- [x] 1.4 A sheet is never larger than Excel's, whoever sets its size

## 2. A copy costs what it holds (#2269)

- [x] 2.1 The text is written from the held cells, and ends with them where the selection reaches the sheet's end
- [x] 2.2 The sheet remembers the held cells and the size of the selection, and its paste empties the rest
- [x] 2.3 An empty cell copies as an empty line, and a copy longer than a string is refused

## 3. Proof

- [x] 3.1 The engine's tests, each failing without its line and with the most plausible wrong one
- [x] 3.2 The same steps in .NET and in the browser's twin, at Excel's size (`FormulaStructureTwinTests`)
- [x] 3.3 A copy, a cut and a paste measured at Excel's size on both targets
- [x] 3.4 The sample's sheet in a browser: ⌘A, ⌘C and ⌘V, and an empty cell copied over a full one (`sheet-clipboard.spec.ts`)

## 4. Documentation

- [x] 4.1 Lists and Data and Upgrading, in the five languages
- [x] 4.2 One entry under `docs/ledger/`
- [x] 4.3 The company site read for what it says of the spreadsheet

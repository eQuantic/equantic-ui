## 1. The first window

- [x] 1.1 `CodeBlock.ViewportOf`: the measured height, or the least of what the component states and 4,320 dp
- [x] 1.2 `CodeEditor` and `CodeDiff` window their first build by it, side by side and inline, and the twins with them
- [x] 1.3 The web's scroll view says where it stands in the element it adopts (`scroll-viewports.ts`)

## 2. Proof

- [x] 2.1 `AFilesFirstFrame_BuildsNoLineThatNoViewCouldShow` fails without it, for a Fill, a fixed and a capped editor and a
  diff in both its views
- [x] 2.2 `AFilesFirstFrame_HasNoBlankLine_HoweverTallTheWindow` fails over a guess of one ordinary window
- [x] 2.3 `ALongFilesPage_HoldsTheLinesAViewCanShow`: the HTML a server writes
- [x] 2.4 A long file opened in a browser, and scrolled
- [x] 2.5 A file kept under a tab, on both targets, and a pane closed to no height, which each fail without `OnUnmount` and the
  viewport's own word
- [x] 2.6 A file moved within its page (`code-view-shown-again.spec.ts`), and a view that says where it stands as it comes on
  screen, scrolled before its code came or shown later (`scroll-viewport.spec.ts`)

## 3. Around the change

- [x] 3.1 The served runtime's budget and the pages' records
- [x] 3.2 The wiki in five languages, and Upgrading in both, on the wiki's branch
- [x] 3.3 The ledger, and the company site searched for what the change alters

# Tasks

## 1. The browser

- [x] 1.1 A record says whether anything built since it was lowered, and stands when nothing did (`lowered-records.ts`,
      `lowering/walk.ts`)
- [x] 1.2 Each node kind says whether it stands (`lowering/registry.ts`)
- [x] 1.3 An ancestor that writes below a child's root is given nodes of its own
- [x] 1.4 The reconciler returns on a list of children it already wrote
- [x] 1.5 A page's `setState` builds its own position
- [x] 1.6 A component that moved among its siblings stands, with what it holds
- [x] 1.7 `standing.spec.ts`: counts, and pages changed at random compared with a render of every position

## 2. The vocabulary and the catalog

- [x] 2.1 `Memo`, its factory and its twin
- [x] 2.2 `Table.RowKey` and `Table.RowValue`, and one hairline
- [x] 2.3 `memo.spec.ts`, `table-rows.spec.ts`, `MemoTests`
- [x] 2.4 A row of code and its number are memos, a line coloured again has a list of tokens of its own, and
      `code-rows.spec.ts` counts the rows a key draws

## 3. Measured and written

- [x] 3.1 The benchmark's grid tells its table its rows
- [x] 3.2 The sort and the edit measured with the harness, unthrottled and on the weak 4G, before and after on one runner
- [x] 3.3 The ledger, the served runtime's delta, the wiki's page for `Memo` and the table in five languages

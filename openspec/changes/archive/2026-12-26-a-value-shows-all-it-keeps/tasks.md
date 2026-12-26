## 1. The value crosses whole (#3001)

- [x] 1.1 `SheetValue.Text` has its own store and a private setter, and keeps no characters as none
- [x] 1.2 The twin is regenerated from the C#
- [x] 1.3 A page loads a value in a field, one never set, one inside a step and one of each kind in a list, and asks an
  action for the list: the server's page and the browser's build, executed on both sides, say the same

## 2. The guard

- [x] 2.1 Every public struct and record of the contract is read whole, and one that keeps what the wire does not fill fails
- [x] 2.2 The ones that keep more are listed, each with what brings it back or why no page loads it

## 3. Proof and documentation

- [x] 3.1 The tests fail with the old field, with a store that has no setter, and with a setter that takes `""` as it is
- [x] 3.2 The served runtime's core measured against the change it stands on
- [x] 3.3 A ledger entry under `docs/ledger/`. The wiki says nothing of how a value crosses that this changes, and the company
  site says nothing of the spreadsheet

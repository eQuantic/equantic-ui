## 1. The file is named by its worktree

- [x] 1.1 A folder above the file is compared with the worktree as a folder. Verify: `board.py --self-test` passes on macOS with the usual temporary folder, and fails with the comparison of text put back, on a temporary folder that is a link and on one that is not
- [x] 1.2 A link in the worktree keeps its name, and a file outside keeps its whole path. Verify: the self-test fails with the whole path resolved, with the file's folder resolved, and with a prefix that has no separator

## 2. Documentation

- [x] 2.1 The board's README says what it does with that path, and one entry for the ledger cites #2657

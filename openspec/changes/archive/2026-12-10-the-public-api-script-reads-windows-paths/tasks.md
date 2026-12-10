# Tasks

## 1. The fix

- [x] 1.1 Both parsers convert the path the build printed with `unix_path` (`cygpath -u` where it exists)
- [x] 1.2 RS0017 is told Shipped from Unshipped by the file's name; a shipped entry gets its `*REMOVED*` line and stays in Shipped
- [x] 1.3 An RS0016 or RS0017 no project's declaration files can take is listed, and `update` fails

## 2. Proof, on Windows 11 under Git for Windows' bash

- [x] 2.1 Planted: a public type with a property in `eQuantic.UI.Primitives`, and a Shipped entry with no member behind it. Verify:
  - the fixed script declares the two entries, writes `*REMOVED*` for the third and keeps it in Shipped, and exits 0;
  - the original script declares nothing, deletes the entry from Shipped, writes no `*REMOVED*` line, and exits 0;
  - the fixed script without its path conversion exits 1, naming the three diagnostics, and leaves Shipped untouched

## 3. Documentation

- [x] 3.1 One ledger entry under `docs/ledger/` citing #2186

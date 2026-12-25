- **2026-12-23 · eqc starts a bun that was just written once nothing holds it open**: Linux refuses to start a file any
  process has open for writing, and one forked at that moment holds it until it execs. The SDKs' `RunProgram` has waited
  for that since #2680, and eqc starts bun by itself, so a bundle failed with "Text file busy" and put a healthy pull
  request out of the merge queue. What decides to ask again is one source now, `BusyProgram` in `src/Shared`, compiled
  into the SDKs' tasks, eqc and the package that hydrates a page in a test, and a guard fails on a program the product
  starts around it. Proposed and archived through OpenSpec (`openspec/specs/build-programs`),
  [#2805](https://github.com/eQuantic/equantic-ui/issues/2805).

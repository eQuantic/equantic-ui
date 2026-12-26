- **2026-12-26 · The BCL audit asks the runtime for what it grades**: a Task under #160
  ([#3034](https://github.com/eQuantic/equantic-ui/issues/3034)). The audit graded a .NET member `eq` when its JavaScript
  contained `$eq.`, so nine date and time members nobody had written stood in the record as covered until #839 gave five
  of them twins and refused four, and the audit that had passed them stayed as it was. It resolves every path a probe
  names against the runtime the server serves now, under the embedded bun, and one that resolves to nothing is
  `missing:$eq.…`, which fails the audit and is never recorded, a regeneration included. Every path the compiler
  declares is resolved too, and a probe eqc wrote no body for fails where it read as `native`. The audit and its record
  moved to the conformance suite, where the engine and the served bundle are. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).

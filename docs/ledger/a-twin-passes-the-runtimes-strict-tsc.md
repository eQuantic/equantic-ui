- **2026-11-28 · A twin passes the runtime's strict tsc, for a function that reaches itself and a parameter nobody
  reads**: a method or a local function that calls itself, directly or through another, crossed with its return left
  to inference, which TypeScript cannot give a return that depends on the function itself (TS7023, TS7022). Such a
  function now declares the return C# declares (`Recursion`, `MethodLowering.Returns`). A lambda, an anonymous method
  and a local function kept a parameter their body never reads, which `noUnusedParameters` refused (TS6133): it now
  takes an underscore in its place, by the one rule a method had (`UnreadParameters`), so two discards are `_` and `__`
  where they were one name twice, and an anonymous method's parameters say their types
  ([#1991](https://github.com/eQuantic/equantic-ui/issues/1991),
  [#1992](https://github.com/eQuantic/equantic-ui/issues/1992)). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).

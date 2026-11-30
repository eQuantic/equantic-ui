- **2026-11-29 · A local inferred from this is its class**: a local C# infers from `this` (`var n = this`) crossed with
  no type, so TypeScript typed it as the polymorphic `this` and the runtime's `tsc` refused another instance assigned to
  it (TS2322), the next of a walk or a sibling, where #1483 had fixed a declared one. It crosses typed as the class, and
  as the class or null only where a value assigned to it later may be null by C#'s flow state, so a closure that reads
  it reads an instance ([#1995](https://github.com/eQuantic/equantic-ui/issues/1995)). Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-statements`).

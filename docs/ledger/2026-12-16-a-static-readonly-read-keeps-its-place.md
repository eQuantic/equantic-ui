- **2026-12-16 · eqc passes a read of a `static readonly` field where it is written**: a named call written out of its
  signature's order holds each argument that does something in a temporary so they run as written, and excused only a
  constant and a lambda. A read of a `static readonly` field of a type with no static constructor of its own
  (`beforefieldinit`, so the runtime may initialize it at any time before the first read) runs nothing, and joins them,
  decided from the field's symbol in the bound tree, through implicit conversions only, and for a type read from an
  assembly (the vocabulary) from the `beforefieldinit` flag of its definition, since Roslyn lists no static constructor
  there. A field of a type that declares a static constructor, which .NET
  runs at the first read, and a static field that is not read-only keep their temporary: both sides executed in
  `WrittenArgumentOrderConformanceTests`. Slice 4 of
  [#2448](https://github.com/eQuantic/equantic-ui/issues/2448), so the spacing steps can become `static readonly`
  without growing a temporary in the twin of every out-of-order call that passes one,
  [#2470](https://github.com/eQuantic/equantic-ui/issues/2470). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).

- **2026-12-16 · eqc passes a read of a `static readonly` field where it is written**: a named call written out of its
  signature's order holds each argument that does something in a temporary so they run as written, and excused only a
  constant and a lambda. A read of a `static readonly` field of a type that shows no initialization joins them: a type
  of source whose statics the emitter keeps as plain fields (`TypeInitializer.Orders` is false), or a type read from
  an assembly that is `beforefieldinit` and whose static constructor only builds values, read from its IL. A type
  whose initializer runs at the first read keeps its temporary (the twin runs a non-constant initializer lazily at
  the first read, which .NET never does after an argument written later), and so does a read through a user-defined,
  tuple or explicit conversion, the one C# inserts at the parameter included, for a constant as for a field. Both sides
  executed in `WrittenArgumentOrderConformanceTests`. Slice 4 of
  [#2448](https://github.com/eQuantic/equantic-ui/issues/2448), so the spacing steps can become `static readonly`
  without growing a temporary in the twin of every out-of-order call that passes one,
  [#2470](https://github.com/eQuantic/equantic-ui/issues/2470). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).

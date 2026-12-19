# Tasks

## 1. Measured

- [x] 1.1 A private enum nested in a class of the vocabulary. Verify: its twin imports `$KindValue`, and the runtime's `tsc` fails with TS2305
- [x] 1.2 A static field holding an array of a public enum. Verify: on today's main it is annotated `$ProbeErrorValue[]` and imports it

## 2. Fixed

- [x] 2.1 `VocabularyUnionFor` names a union only for a top-level, non-`file` enum, as the generator writes them

## 3. Proof

- [x] 3.1 `EmittedTypeSurfaceTests` both ways: the nested, `file`, internal and array cases fail with main's rule
- [x] 3.2 The runtime's `tsc` over a probe class in `eQuantic.UI.Sheet`: TS2305 with main's rule, no error with this one
- [ ] 3.3 The full suites: Compiler, Web, Server and Conformance

## 4. Documentation

- [x] 4.1 One ledger entry under `docs/ledger/` citing #2203

# Tasks

## 1. The compiler boxes it

- [x] 1.1 A conversion of an enum member or a float to `Enum` or to an interface writes `$eq.box`, and the patterns, the constants and the unboxings over those types ask the box. Verify: the conformance cases of the issue, both sides
- [x] 1.2 `Equals`, `HasFlag` and `CompareTo` on a value held as `Enum`, and a flag held as `Enum`, are translated; a typed member's `HasFlag(Perm.Write)` stays the bitwise test. Verify: the cases over `Enum`, and no component pin moves
- [x] 1.3 A static's constant, the receiver of an extension under `?.`, and `ValueType.Equals` of a string. Verify: the cases of each, on both sides, typed and untyped

## 2. The runtime answers

- [x] 2.1 `$eq.enums.hasFlag` and `$eq.enums.compareTo` by the box, another enum's and a null refused in .NET's words. Verify: `box.spec.ts`, a uint's and a ulong's high bit included
- [x] 2.2 A typed `Equals` through a generic interface compares what the box holds. Verify: `box.spec.ts` and the case over `IEquatable<float>`

## 3. Proof

- [x] 3.1 `BoxedThroughAnInterfaceConformanceTests`: each case fails before the fix and passes after, typed and untyped
- [x] 3.2 The wrong variant, boxed through an interface and not through `Enum`, fails the cases over `Enum` alone
- [x] 3.3 The served runtime's growth recorded
- [x] 3.4 The ledger entry, and the wiki's SupportedFeatures in its five languages, its limit naming #755
- [x] 3.5 The full suites, in CI on Linux and Windows

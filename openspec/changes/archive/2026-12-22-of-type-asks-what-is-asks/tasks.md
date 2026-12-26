# Tasks

## 1. One type test

- [x] 1.1 `TypeCheck` takes the type the value is held as, and `OfType` calls it. Verify: every type of `OfTypeConformanceTests` keeps as many elements, and the same ones, as `is` accepts, on both sides
- [x] 1.2 A nullable type, a `List<T>` and an array are tested. Verify: `is`, `as` and `OfType` over each

## 2. The element

- [x] 2.1 A member or a float leaves its box in `OfType` and in `Cast`, and enters one on its way into `object`. Verify: the member compares with itself and gives its number
- [x] 2.2 What the element's type settles: no conversion keeps none, a type parameter settles nothing, and an array of an integer is one of its other sign and of its enums. Verify: each beside the same over a list, on both sides
- [x] 2.3 `Cast` between an enum and the number under it, and nothing where .NET refuses. Verify: `Enum.GetValues<Tone>().Cast<int>()`

## 3. Proof

- [x] 3.1 The conformance cases fail over the compiler as it was
- [x] 3.2 The IR and the introduced-functions baselines shrink
- [x] 3.3 The ledger entry, and the wiki's Compiler page in its five languages
- [x] 3.4 The full suites, in CI on Linux and Windows

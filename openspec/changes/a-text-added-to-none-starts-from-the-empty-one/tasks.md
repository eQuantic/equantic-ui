# Tasks

## 1. The compiler

- [x] 1.1 A `+=` of text starts from the empty text where the target may hold none
- [x] 1.2 The same behind `?.`, and over an `object`
- [x] 1.3 An array's element read into a text is guarded whatever its type is annotated

## 2. Proof

- [x] 2.1 Each target and each value runs as .NET runs it, with and without annotations (`NullTextAppendedConformanceTests`)
- [x] 2.2 A target known to hold a text keeps its output (`TextAppendedToANullTargetTests`)
- [ ] 2.3 The tests fail on main's compiler, and on one that believes an array's element and an object's annotation
- [ ] 2.4 The whole suites, and the emission pins

## 3. Documentation

- [x] 3.1 The wiki's Compiler page, in its five languages
- [x] 3.2 The ledger entry, under `docs/ledger/`

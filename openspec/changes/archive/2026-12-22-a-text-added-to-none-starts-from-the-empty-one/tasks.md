# Tasks

## 1. The compiler

- [x] 1.1 A `+=` of text starts from the empty text where the target may hold none
- [x] 1.2 The same behind `?.`, and over an `object`
- [x] 1.3 An array's element read into a text is guarded whatever its type is annotated, and where it is handed on
- [x] 1.4 A text something else can write is what it was declared to be, whatever flow says of it
- [x] 1.5 A target in a tuple, in parentheses or behind a guard is evaluated once
- [x] 1.6 A member is believed only while the object it is read off is the same one
- [x] 1.7 A struct's own conversion to a text, a nullable one's included
- [x] 1.8 A value written behind a guard is no other name's, and a path through an entry reads it as .NET does

## 2. Proof

- [x] 2.1 Each target and each value runs as .NET runs it, with and without annotations (`NullTextAppendedConformanceTests`)
- [x] 2.2 A target known to hold a text keeps its output (`TextAppendedToANullTargetTests`)
- [x] 2.3 The tests fail on main's compiler, and on one that believes an array's element and an object's annotation
- [x] 2.4 The whole suites, and the emission pins

## 3. Documentation

- [x] 3.1 The wiki's Compiler page, in its five languages
- [x] 3.2 The ledger entry, under `docs/ledger/`

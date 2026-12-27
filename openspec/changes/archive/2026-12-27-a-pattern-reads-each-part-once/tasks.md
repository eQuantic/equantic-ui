# Tasks

## 1. The list a list pattern is asked of (#3062)

- [x] 1.1 The count, the elements and the slice are read through the members the bound pattern names.
- [x] 1.2 A null matches no list pattern, and a `..` alone takes a list of any length without counting it.
- [x] 1.3 The pattern after a `..` is asked, and bound, of what it leaves.
- [x] 1.4 An indexer that takes an `Index` or a `Range` is refused where its access is.
- [x] 1.5 Conformance rows with the reads in their order, in TypeScript and in plain JavaScript.

## 2. Each part once (#3063)

- [x] 2.1 What a guard, a getter, an indexer, a count, a slice or a `Deconstruct` runs is asked whether it may write.
- [x] 2.2 Where one may, every part that can change is read by a name of the operation's, and a struct reached is a copy.
- [x] 2.3 A part a pattern only names is read in its place where a member read after it may write.
- [x] 2.4 A record's own `Deconstruct` reads its properties at once where that can be told.
- [x] 2.5 An element named from both ends is one part once a pattern before it told the length.
- [x] 2.6 Conformance rows, and each wrong version of the fix fails one of them.

## 3. Names in parentheses

- [x] 3.1 `var (a, b)`, nested and with discards, tests and binds as `(var a, var b)`.
- [x] 3.2 Conformance rows over a tuple, a record, a struct, an app's `Deconstruct` and a null.

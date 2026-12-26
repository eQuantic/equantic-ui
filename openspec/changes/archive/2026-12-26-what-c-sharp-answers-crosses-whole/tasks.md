# Tasks

## 1. Partial methods (#2969)

- [x] 1.1 No emitter writes the defining half of a partial method or constructor, whichever half stands first.
- [x] 1.2 A call of a partial method nobody implements is dropped with its arguments.
- [x] 1.3 Conformance rows for a component, an `HtmlElement`, a class, a static class, a record and a struct.

## 2. Sum (#2959)

- [x] 2.1 A selector that declares a variable is a function of its own, for each numeric type.
- [x] 2.2 Conformance rows for the issue's table.

## 3. What writes a struct (#2963)

- [x] 3.1 A getter, an indexer's accessors and an event's are read as a method is, by the scan and by the copies.
- [x] 3.2 A foreach and a using variable are written by their own members.
- [x] 3.3 A value behind `?.` over a nullable, and one a pattern reads, is a copy.
- [x] 3.4 Conformance rows, in TypeScript and in plain JavaScript.

## 4. A variable by its name (#2962)

- [x] 4.1 A member written, a whole value given, a compound, a step, a deconstruction, an out, a ref and a guarded write ask
      whether the place is `this`.
- [x] 4.2 Conformance rows for a static, a field, an element and a value one of them holds.

## 5. Proof

- [x] 5.1 Each wrong version of the rules fails a row.
- [x] 5.2 The committed twins and baselines are written again and read.

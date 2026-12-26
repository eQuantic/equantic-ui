# Tasks

## 1. The writes

- [x] 1.1 A write lists what it evaluates, and holds what has to run before the copy
- [x] 1.2 A `??=` evaluates what its target is reached through once
- [x] 1.3 An element of an array is written through the runtime, which refuses a position the array has not
- [x] 1.4 An assignment behind `?.` is the plain one, over the receiver the guard took

## 2. The methods

- [x] 2.1 What the receiver is decides whether a method that writes its value runs on it or on a copy
- [x] 2.2 The text, the hash and the `==` of a value follow the same rule
- [x] 2.3 An iterator and an async method that write their value start from a copy of it

## 3. The proof

- [x] 3.1 Conformance rows for each, in TypeScript and in plain JavaScript, that fail over the base's compiler
- [x] 3.2 Specs of the two runtime functions

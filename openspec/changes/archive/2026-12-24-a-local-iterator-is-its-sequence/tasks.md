# Tasks

## 1. The lowering

- [x] 1.1 One place lowers a function's block, and asks the block whether it yields
- [x] 1.2 A method, an accessor, an operator and a local function go through it
- [x] 1.3 The buffer is put back after a nested function, and has a name no variable of C#'s can take
- [x] 1.4 A `yield` with no buffer in force fails the build

## 2. The proof

- [x] 2.1 Conformance rows: a parameter, a captured variable, `yield break`, LINQ, recursion, nesting, `finally`, operators
- [x] 2.2 EQ2005 for an endless one in a local function, a property and an operator
- [x] 2.3 The rows fail over the base's compiler, but for the one that holds a name only this change ever used

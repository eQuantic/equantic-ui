# Tasks

## 1. The rule

- [x] 1.1 The model's flow graph answers whether a loop is left
- [x] 1.2 A throw, a statement's or an expression's, ends a loop unless a `catch` inside it is sure to take it, and the arm
      that takes every value left does not
- [x] 1.3 The rules that read shapes go

## 2. The proof

- [x] 2.1 The issue's three rows, a constant condition, a jump inside the loop and code that cannot run, in `IteratorTests`
- [x] 2.2 Those that end answer as .NET does, in `IteratorBodyConformanceTests`: by a label, by `?? throw`, by a throw a
      `catch` of another type lets go, by what a `for` steps by, and by a `catch` around the loop

## 1. The call

- [x] 1.1 Write what C# hands for each argument a call leaves out, after the last it gives and before a named one, where the call runs what it finds, calls a partial method or leaves out a caller-info parameter (`BoundArguments.HandedForOmitted`), read from the bound tree.
- [x] 1.2 Write an indexer's omitted key through the same reader (`BoundArguments.LeftOut`).

## 2. The hand-off

- [x] 2.1 Count an array handed between a `params` parameter and a plain one as a hand-off where both are the array they are in C# (`ExplicitImplementations.HoldsTheSameArray`).

## 3. Proof

- [x] 3.1 Conformance rows, both sides executed, one for each shape of the call (`OmittedArgumentConformanceTests`), run with the change and without it.
- [x] 3.2 Compiler tests: which calls write a default and which are written as they were, a component's among them (`OmittedArgumentTests`), and the hand-offs that share one name (`ExplicitImplementationTests`).

## 4. Documentation

- [x] 4.1 The EQ1007 row of `docs/DIAGNOSTICS.md` and the wiki's Diagnostics page, in every language it is written in, and a ledger entry citing the issue.

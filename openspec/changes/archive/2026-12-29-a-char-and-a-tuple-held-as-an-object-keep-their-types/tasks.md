# Tasks

## 1. The box

- [x] 1.1 A char is boxed where C# boxes it, and leaves the box where C# unboxes it
- [x] 1.2 A tuple and a pair box the items that need it, and give them back unboxed
- [x] 1.3 A value boxed only to be printed is left as it is

## 2. What reads a box

- [x] 2.1 `Equals`, a hash, a key of a set and a dictionary, `Distinct`, `CompareTo` and an ordering
- [x] 2.2 Type tests, patterns, `as`, `OfType` and casts of a tuple and a pair
- [x] 2.3 `Convert` of a char held as an object

## 3. Proof and texts

- [x] 3.1 `BoxedCharAndTupleConformanceTests`: a row for each, both sides run
- [x] 3.2 The size and the speed of a value boxed to be printed, measured: it takes no box, so its code is what it was. A box for it would
  have cost 20 ns a value where the text costs 3. A char kept in an `object[]` costs 3.7 ns where the text cost 1.3, and two of them compared
  10.6 where two texts cost 3.2 (bun on an M-series Mac, ten million of each)
- [x] 3.3 The ledger, the wiki in its five languages, the company site searched: it says nothing of a value held as an `object`

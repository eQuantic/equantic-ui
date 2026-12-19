# Tasks

## 1. The guard

- [x] 1.1 `SizeSeamsTests` derives the pass-through targets from the vocabulary's conversions from a number, and every
      constructor parameter and settable property of those types, and names each one without a case in its failure
- [x] 1.2 `size-seams.spec.ts` holds one case per derived member, the twin built as eqc emits it

## 2. What the guard found

- [x] 2.1 The `BoxStyle` twin makes a number set as `MaxWidth` or `MaxHeight` the fixed size C# made, a zero included,
      and leaves both Hug unless set

## 3. Held

- [x] 3.1 The guard and the spec pass with #2407's canvas twin, and the canvas cases fail with the twin it replaced
- [x] 3.2 A twin that drops its normalization fails its case, and a case for a member that does not exist fails the guard
